using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class ScannerIntegrationTests
    {
        static MissionRun AtRecovery()
        {
            var run = new MissionRun(RecoveryMode.PCScanner);
            foreach (string fact in new[] { "security_shift_101", "flashlight", "security_keycard", "fuse_01",
                         "fuse_02", "power_restored", "patient_echo_017", "keypad_solved" })
                run.Observe(fact);
            return run;
        }

        static JObject Recognition(double confidence = .95, string label = "battery_aa", string model = "fixture")
            => new() { ["modelVersion"] = model, ["predictedClassId"] = label, ["confidence"] = confidence, ["acceptedByModel"] = true };

        static JObject Marker(string marker = ScannerSession.Marker) => new()
        {
            ["markerId"] = marker, ["clueId"] = ScannerSession.Clue, ["trackingStatus"] = "Tracking",
            ["trackedForMs"] = 540, ["cluePresented"] = true
        };

        static JObject Event(JObject snapshot, string type, JObject payload)
        {
            var message = (JObject)snapshot.DeepClone();
            message.Remove("resumeToken");
            message["type"] = type;
            message["eventId"] = Guid.NewGuid().ToString("N");
            message["payload"] = payload;
            return message;
        }

        static JObject Apply(ScannerSession session, JObject message) =>
            session.Receive(message, Encoding.UTF8.GetBytes(message.ToString(Formatting.None)));

        static void Status(JObject ack, string status, string reason = null)
        {
            Assert.That((string)ack["status"], Is.EqualTo(status));
            Assert.That((string)ack["reason"], Is.EqualTo(reason));
        }

        [Test]
        public void PhaseTokensAndPcCircuitGateRejectBypasses()
        {
            var run = AtRecovery();
            var request = run.BeginRecovery();
            Assert.That(request, Is.Not.Null);
            double now = 0;
            var session = new ScannerSession(run.RunId, request.RequestId, () => now, id => id == "fixture" ? .8 : null);
            var start = session.Establish("pair", null, null);
            var circuit = new RepairCircuit();
            circuit.Select("battery_aa");
            circuit.Fit(true);
            circuit.Rotate();
            circuit.Connect(true, true);
            circuit.Connect(false, true);
            circuit.ToggleSwitch();
            Assert.That(run.SubmitScanner(request, session, circuit), Is.False);
            Assert.That(run.Submit(request, new RecoveryResult { CircuitPassed = true }), Is.False);
            Status(Apply(session, Event(start,"marker.clue_discovered",Marker())), "stale", "PHASE_STALE");
            Status(Apply(session, Event(start,"recognition.result",Recognition(.2))), "rejected","CONFIDENCE_LOW");
            Status(Apply(session, Event(start,"recognition.result",Recognition(label:"cable"))), "rejected","WRONG_OBJECT");
            Status(Apply(session, Event(start,"recognition.result",Recognition(model:"unknown"))), "rejected","MODEL_UNAPPROVED");
            var invalid = Event(start, "recognition.result", Recognition());
            invalid["requestId"] = "different";
            Status(Apply(session, invalid), "rejected", "ID_MISMATCH");
            var first = Event(start,"recognition.result",Recognition());
            Status(Apply(session, first), "accepted");
            Status(Apply(session, first), "duplicate");
            var conflicting = (JObject)first.DeepClone();
            conflicting["payload"] = Recognition(.99);
            Status(Apply(session, conflicting), "rejected", "EVENT_ID_CONFLICT");
            Status(Apply(session, Event(start,"recognition.result",Recognition())), "stale","PHASE_STALE");
            Assert.That(session.VerifyFunction(false), Is.False);
            Assert.That(run.SubmitScanner(request, session, circuit), Is.False);
            Assert.That(session.VerifyFunction(true), Is.True);
            var scan = session.Snapshot("snapshot");
            Status(Apply(session, Event(scan, "marker.clue_discovered", Marker("qr_wrong"))), "rejected","WRONG_MARKER");
            Status(Apply(session, Event(scan, "circuit.verified", new JObject())), "rejected", "BAD_PAYLOAD");
            Assert.That(run.Authorized301, Is.False);
            Status(Apply(session, Event(scan, "marker.clue_discovered", Marker())), "accepted");
            circuit.ToggleSwitch();
            Assert.That(run.SubmitScanner(request, session, circuit), Is.False);
            circuit.ToggleSwitch();
            session.Disconnect();
            Assert.That(run.SubmitScanner(request, session, circuit), Is.True);
            Assert.That(run.SubmitScanner(request, session, circuit), Is.False);
            Assert.That(run.Authorized301, Is.True);
            Assert.That(run.Has("ar_clue_discovered"), Is.True);
            Assert.That(run.Has("ar_circuit_verified"), Is.False);
        }

        static JObject Circuit(string component = "battery_aaa", string marker = ScannerSession.Marker,
            bool polarity = true, long attempts = 2) => new()
        {
            ["markerId"] = marker, ["componentClassId"] = component, ["polarityCorrect"] = polarity,
            ["supplyLead"] = true, ["returnLead"] = true, ["switchClosed"] = true,
            ["attempts"] = attempts, ["durationMs"] = 41250
        };

        [Test]
        public void PhoneCircuitCompletedSubmitsWithoutPcBench()
        {
            var run = AtRecovery();
            var request = run.BeginRecovery();
            double now = 0;
            var session = new ScannerSession(run.RunId, request.RequestId, () => now, id => id == "fixture" ? .8 : null);
            var start = session.Establish("pair", null, null);
            Status(Apply(session, Event(start, "recognition.result", Recognition(.87, "battery_aaa"))), "accepted");
            Assert.That(session.RecognizedClassId, Is.EqualTo("battery_aaa"));
            Assert.That(session.RecognitionConfidence, Is.EqualTo(.87).Within(1e-9));
            Assert.That(session.VerifyFunction(true), Is.True);
            var scan = session.Snapshot("snapshot");
            Status(Apply(session, Event(scan, "circuit.completed", Circuit())), "stale", "PHASE_STALE");
            Status(Apply(session, Event(scan, "marker.clue_discovered", Marker())), "accepted");
            var ready = session.Snapshot("snapshot");
            Assert.That(run.SubmitScanner(request, session, null), Is.False);
            Status(Apply(session, Event(ready, "circuit.completed", Circuit(component: "battery_aa"))), "rejected", "WRONG_OBJECT");
            Status(Apply(session, Event(ready, "circuit.completed", Circuit(marker: "qr_wrong"))), "rejected", "WRONG_MARKER");
            Status(Apply(session, Event(ready, "circuit.completed", Circuit(polarity: false))), "rejected", "CIRCUIT_INCOMPLETE");
            Status(Apply(session, Event(ready, "circuit.completed", Circuit(attempts: 0))), "rejected", "BAD_PAYLOAD");
            var missing = Circuit();
            missing.Remove("switchClosed");
            Status(Apply(session, Event(ready, "circuit.completed", missing)), "rejected", "BAD_PAYLOAD");
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.CircuitReady));
            var done = Event(ready, "circuit.completed", Circuit());
            Status(Apply(session, done), "accepted");
            Status(Apply(session, done), "duplicate");
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.CircuitSolved));
            Assert.That(session.CircuitAttempts, Is.EqualTo(2));
            Status(Apply(session, Event(session.Snapshot("snapshot"), "circuit.completed", Circuit())), "stale", "PHASE_STALE");
            session.Disconnect();
            now += 61;
            session.Tick();
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.CircuitSolved));
            Assert.That(run.SubmitScanner(request, session, null), Is.True);
            Assert.That(session.Phase, Is.EqualTo(ScannerPhase.Completed));
            Assert.That(run.SubmitScanner(request, session, null), Is.False);
            Assert.That(run.Authorized301, Is.True);
            Assert.That(run.Has("ar_circuit_verified"), Is.True);
            var events = run.LearningActions.Select(a => new EvidenceRecord { runId = a.RunId,
                executionMode = a.ExecutionMode.ToString(), eventId = a.EventId, criterionId = a.CriterionId, result = a.ActionResult });
            var stem = LearningAssessment.Score(run.RunId, run.Mode, events)[0];
            Assert.That(stem.criteria.Single(c => c.id == "STEM-04").earnedPoints, Is.EqualTo(20));
        }

        [Test]
        public void LabelSetMatchesContract()
        {
            Assert.That(ScannerLabels.All, Is.EqualTo(new[]
                { "battery_aa", "battery_aaa", "cable", "key", "plastic_card", "flashlight", "other" }));
            Assert.That(ScannerLabels.All.Where(ScannerLabels.IsPowerCell), Is.EqualTo(new[] { "battery_aa", "battery_aaa" }));
        }

        [Test]
        public void PairTimeoutReconnectTimeoutAndCancellationAreIsolated()
        {
            double now = 0;
            var first = new ScannerSession("run","request",() => now,_ => .8);
            now = 121;
            Assert.That(first.Establish("pair",null,null), Is.Null);
            Assert.That(first.Phase, Is.EqualTo(ScannerPhase.Expired));
            now = 0;
            var second = new ScannerSession("run","request2",() => now,_ => .8);
            var paired = second.Establish("pair", null, null);
            now = 16;
            second.Tick();
            Assert.That(second.Connected, Is.False);
            Assert.That(second.Establish("pair",null,null), Is.Null);
            Assert.That(second.Establish("reconnect",(string)paired["deviceId"],"wrong"), Is.Null);
            var resumed = second.Establish("reconnect",(string)paired["deviceId"],(string)paired["resumeToken"]);
            Assert.That((string)resumed["phaseToken"], Is.EqualTo((string)paired["phaseToken"]));
            second.Cancel();
            Assert.That(second.Establish("reconnect",(string)paired["deviceId"],(string)paired["resumeToken"]), Is.Null);
            Assert.That(second.SessionId, Is.Not.EqualTo(first.SessionId));
            var third = new ScannerSession("run", "request3", () => now, _ => .8);
            var thirdPair = third.Establish("pair",null,null);
            third.Disconnect();
            now += 60;
            Assert.That(third.Establish("reconnect",(string)thirdPair["deviceId"],(string)thirdPair["resumeToken"]), Is.Null);
            Assert.That(third.Phase, Is.EqualTo(ScannerPhase.Expired));
        }

        [Test]
        public void TcpRoundTripAuthenticatesAndResendsAcceptedEventAfterReconnect()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var session = new ScannerSession("run", "request", () => clock.Elapsed.TotalSeconds, _ => .8);
            using var server = new ScannerLan(session, IPAddress.Loopback);
            int port = server.Endpoint.Port;
            var work = Task.Run(() =>
            {
                using (var wrong = new TcpClient("127.0.0.1", port))
                {
                    var stream = wrong.GetStream();
                    ScannerWire.Write(stream, new JObject { ["type"]="hello" }, new byte[32], "handshake-c2s");
                    Assert.Throws<EndOfStreamException>(() => ScannerWire.Read(stream,new byte[32],"handshake-s2c",3000,out _));
                }
                JObject state;
                JObject sent;
                using (var client = new TcpClient("127.0.0.1", port))
                {
                    var channel = Connect(client, session, null);
                    state = channel.snapshot;
                    sent = Event(state,"recognition.result",Recognition());
                    ScannerWire.Write(client.GetStream(),sent,channel.up,"c2s");
                    Status(ScannerWire.Read(client.GetStream(),channel.down,"s2c",3000,out _),"accepted");
                }
                using (var client = new TcpClient("127.0.0.1",port))
                {
                    var channel = Connect(client,session,state);
                    Assert.That((string)channel.snapshot["phase"],Is.EqualTo("VerifyFunction"));
                    ScannerWire.Write(client.GetStream(),sent,channel.up,"c2s");
                    var duplicate = ScannerWire.Read(client.GetStream(),channel.down,"s2c",3000,out _);
                    Status(duplicate,"duplicate");
                    var cancel = Event(duplicate, "session.cancel", new JObject());
                    ScannerWire.Write(client.GetStream(),cancel,channel.up,"c2s");
                    var final = ScannerWire.Read(client.GetStream(),channel.down,"s2c",3000,out _);
                    Status(final,"accepted");
                    Assert.That((string)final["phase"],Is.EqualTo("Cancelled"));
                }
            });
            while (!work.IsCompleted && clock.Elapsed.TotalSeconds < 12) { server.Pump(); Thread.Sleep(2); }
            Assert.That(work.IsCompleted, Is.True);
            work.GetAwaiter().GetResult();
        }

        static (JObject snapshot, byte[] up, byte[] down) Connect(TcpClient client, ScannerSession session, JObject previous)
        {
            string op = previous == null ? "pair" : "reconnect";
            byte[] clientNonce = ScannerSession.RandomBytes(32);
            string nonce = ScannerSession.Base64Url(clientNonce);
            var hello = new JObject
            {
                ["type"]="hello", ["contract"]=ScannerSession.Contract, ["version"]=1, ["sessionId"]=session.SessionId,
                ["operation"]=op, ["clientNonce"]=nonce, ["deviceId"]=previous?["deviceId"], ["resumeToken"]=previous?["resumeToken"]
            };
            var stream = client.GetStream();
            ScannerWire.Write(stream,hello,session.PairKey,"handshake-c2s");
            var challenge = ScannerWire.Read(stream,session.PairKey,"handshake-s2c",3000,out _);
            string pc = (string)challenge["serverNonce"];
            Assert.That((string)challenge["proof"],Is.EqualTo(ScannerSession.Base64Url(
                ScannerWire.Proof(session.PairKey,session.SessionId,nonce,pc,"s2c",op))));
            ScannerWire.Write(stream,new JObject { ["type"]="proof", ["proof"]=ScannerSession.Base64Url(
                ScannerWire.Proof(session.PairKey,session.SessionId,nonce,pc,"c2s",op)) },session.PairKey,"handshake-c2s");
            var pcBytes = ScannerWire.Decode(pc);
            var up = ScannerWire.TrafficKey(session.PairKey,pcBytes,clientNonce,"c2s");
            var down = ScannerWire.TrafficKey(session.PairKey,pcBytes,clientNonce,"s2c");
            return (ScannerWire.Read(stream,down,"s2c",3000,out _),up,down);
        }
    }
}
