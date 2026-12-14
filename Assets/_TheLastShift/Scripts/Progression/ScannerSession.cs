using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;

namespace TheLastShift.Progression
{
    // CircuitSolved: điện thoại đã gửi circuit.completed hợp lệ, PC chờ MissionRun ghi kết quả.
    // Giữ thứ tự enum: Terminal dựa vào Phase >= Completed.
    public enum ScannerPhase { Pairing, RecognizeAA, VerifyFunction, ScanMarker, CircuitReady, CircuitSolved, Completed, Cancelled, Expired }

    public sealed class ScannerSession
    {
        public const string Contract = "echo-scanner";
        public const int Version = 1;
        public const string Puzzle = "room204_circuit";
        public const string Marker = "echo_204_bench_v1";
        public const string Clue = "echo_204_wiring_v1";
        public readonly string SessionId = Token(16);
        public readonly string RunId, RequestId;
        internal readonly byte[] PairKey = RandomBytes(32);
        readonly Func<double> now;
        readonly Func<string, double?> threshold;
        readonly double started;
        readonly DateTimeOffset pairExpiryUtc;
        readonly Dictionary<string, (byte[] fingerprint, string reason)> events = new();
        string deviceId, resumeToken, phaseToken = Token(16);
        double lastMessage, disconnectedAt;
        int revision;
        public event Action Changed;
        // Mỗi dự đoán hợp lệ về định dạng (kể cả bị từ chối vì sai vật thể hoặc độ tin cậy thấp): nhãn, độ tin cậy, chấp nhận, model.
        public event Action<string, double, bool, string> RecognitionObserved;
        public ScannerPhase Phase { get; private set; }
        public bool Connected { get; private set; }
        public string CameraStatus { get; private set; }
        internal bool Terminal => Phase >= ScannerPhase.Completed;
        // Đã có điện thoại ghép bằng mã QR của phiên này.
        public bool Paired => deviceId != null;
        public string RecognitionEventId { get; private set; }
        public string ModelVersion { get; private set; }
        public string MarkerEventId { get; private set; }
        internal bool FunctionVerified { get; private set; }
        // Nhãn pin model đã nhận diện (battery_aa hoặc battery_aaa) và độ tin cậy, để UI giải thích cho người chơi.
        public string RecognizedClassId { get; private set; }
        public double RecognitionConfidence { get; private set; }
        // Ngưỡng tin cậy đã duyệt cho một phiên bản model (null nếu model chưa được duyệt).
        public double? ThresholdFor(string modelVersion) => string.IsNullOrEmpty(modelVersion) ? null : threshold(modelVersion);
        // Bằng chứng mạch do điện thoại gửi qua circuit.completed.
        public string CircuitEventId { get; private set; }
        public int CircuitAttempts { get; private set; }
        public long CircuitDurationMs { get; private set; }
        public const int MaxCircuitAttempts = 999;
        public const long MaxCircuitDurationMs = 600000;

        public ScannerSession(string runId, string requestId, Func<double> clock, Func<string, double?> approvedThreshold)
        {
            RunId = runId;
            RequestId = requestId;
            now = clock;
            threshold = approvedThreshold;
            started = now();
            pairExpiryUtc = DateTimeOffset.UtcNow.AddSeconds(120);
        }

        internal static byte[] RandomBytes(int size)
        {
            var data = new byte[size];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(data);
            return data;
        }

        internal static string Base64Url(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        internal static string Token(int size) => Base64Url(RandomBytes(size));
        public string PairingQr(string address, int port) => new JObject
        {
            ["contract"] = Contract, ["version"] = Version, ["address"] = address, ["port"] = port,
            ["sessionId"] = SessionId, ["pairKey"] = Base64Url(PairKey),
            ["expiresAtUtc"] = pairExpiryUtc.ToString("O", CultureInfo.InvariantCulture)
        }.ToString(Newtonsoft.Json.Formatting.None);

        void Advance(ScannerPhase phase)
        {
            Phase = phase;
            phaseToken = Token(16);
            revision++;
            Changed?.Invoke();
        }

        public void Tick()
        {
            if (Terminal) return;
            double current = now();
            if (Connected && current - lastMessage >= 15) Disconnect();
            if (current - started >= 600 || Phase == ScannerPhase.Pairing && current - started >= 120 ||
                deviceId != null && !Connected && Phase is not (ScannerPhase.CircuitReady or ScannerPhase.CircuitSolved) &&
                current - disconnectedAt >= 60)
                Advance(ScannerPhase.Expired);
        }

        internal JObject Establish(string operation, string device, string resume)
        {
            Tick();
            if (Terminal || Connected) return null;
            if (operation == "pair" && Phase == ScannerPhase.Pairing)
            {
                deviceId = Token(16);
                resumeToken = Token(32);
                Connected = true;
                lastMessage = now();
                Advance(ScannerPhase.RecognizeAA);
            }
            else if (operation == "reconnect" && deviceId != null && device == deviceId && resume == resumeToken &&
                     now() - disconnectedAt < 60)
            {
                Connected = true;
                lastMessage = now();
                revision++;
                Changed?.Invoke();
            }
            else return null;
            var frame = Snapshot("session");
            frame["resumeToken"] = resumeToken;
            return frame;
        }

        internal void Disconnect()
        {
            if (!Connected) return;
            Connected = false;
            disconnectedAt = now();
            revision++;
            Changed?.Invoke();
        }

        internal JObject Snapshot(string type) => new()
        {
            ["contract"] = Contract, ["version"] = Version, ["type"] = type,
            ["sessionId"] = SessionId, ["deviceId"] = deviceId, ["runId"] = RunId, ["requestId"] = RequestId,
            ["missionId"] = RecoveryRequest.MissionId, ["puzzleId"] = Puzzle, ["mode"] = "PCScanner",
            ["phase"] = Phase.ToString(), ["phaseToken"] = phaseToken, ["revision"] = revision,
            ["connected"] = Connected
        };

        internal JObject Receive(JObject message, byte[] raw)
        {
            Tick();
            if (Terminal || !Connected) return null;
            string eventId = String(message, "eventId");
            if (String(message, "contract") != Contract || Integer(message, "version") != Version)
                return Ack(eventId, "rejected", "VERSION_UNSUPPORTED");
            if (String(message, "sessionId") != SessionId || String(message, "deviceId") != deviceId ||
                String(message, "runId") != RunId || String(message, "requestId") != RequestId ||
                String(message, "missionId") != RecoveryRequest.MissionId || String(message, "puzzleId") != Puzzle)
                return Ack(eventId, "rejected", "ID_MISMATCH");

            lastMessage = now();
            string type = String(message, "type");
            if (type == "heartbeat") return Snapshot("snapshot");
            if (eventId == null || eventId.Length < 16 || eventId.Length > 64)
                return Ack(null, "rejected", "BAD_PAYLOAD");
            byte[] fingerprint;
            using (var hash = SHA256.Create()) fingerprint = hash.ComputeHash(raw);
            if (events.TryGetValue(eventId, out var previous))
            {
                if (!ScannerWire.FixedEquals(previous.fingerprint, fingerprint))
                    return Ack(eventId, "rejected", "EVENT_ID_CONFLICT");
                var duplicate = Ack(eventId, "duplicate", previous.reason);
                duplicate["originalStatus"] = previous.reason == null ? "accepted" :
                    previous.reason == "PHASE_STALE" ? "stale" : "rejected";
                return duplicate;
            }

            if (events.Count >= 512)
            {
                var rejected = Ack(eventId, "rejected", "SESSION_EVENT_LIMIT");
                Cancel();
                return rejected;
            }

            string reason = String(message, "phaseToken") != phaseToken ? "PHASE_STALE" :
                Apply(type, message["payload"] as JObject, eventId);
            events.Add(eventId, (fingerprint, reason));
            return Ack(eventId, reason == null ? "accepted" : reason == "PHASE_STALE" ? "stale" : "rejected", reason);
        }

        string Apply(string type, JObject payload, string eventId)
        {
            if (payload == null) return "BAD_PAYLOAD";
            if (type == "session.cancel") { Cancel(); return null; }
            if (type == "camera.status")
            {
                string status = String(payload, "status");
                if (status is not ("PermissionDenied" or "Unsupported" or "Paused" or "Closed" or "Active"))
                    return "BAD_PAYLOAD";
                if (CameraStatus != status)
                {
                    CameraStatus = status;
                    revision++;
                    Changed?.Invoke();
                }
                return null;
            }
            if (type == "recognition.result")
            {
                if (Phase != ScannerPhase.RecognizeAA) return "PHASE_STALE";
                string model = String(payload, "modelVersion");
                if (string.IsNullOrWhiteSpace(model) || model.Length > 80) return "BAD_PAYLOAD";
                double? minimum = threshold(model);
                if (minimum == null) return "MODEL_UNAPPROVED";
                string label = String(payload, "predictedClassId");
                if (!ScannerLabels.IsPowerCell(label) && !ScannerLabels.IsKnown(label)) return "WRONG_OBJECT";
                if (payload["confidence"]?.Type is not (JTokenType.Float or JTokenType.Integer) ||
                    payload["acceptedByModel"]?.Type != JTokenType.Boolean) return "BAD_PAYLOAD";
                double confidence = (double)payload["confidence"];
                if (double.IsNaN(confidence) || double.IsInfinity(confidence) || confidence < 0 || confidence > 1)
                    return "BAD_PAYLOAD";
                bool accepted = ScannerLabels.IsPowerCell(label) && (bool)payload["acceptedByModel"] && confidence >= minimum.Value;
                RecognitionObserved?.Invoke(label, confidence, accepted, model);
                if (!ScannerLabels.IsPowerCell(label)) return "WRONG_OBJECT";
                if (!(bool)payload["acceptedByModel"] || confidence < minimum.Value) return "CONFIDENCE_LOW";
                RecognitionEventId = eventId;
                ModelVersion = model;
                RecognizedClassId = String(payload, "predictedClassId");
                RecognitionConfidence = confidence;
                Advance(ScannerPhase.VerifyFunction);
                return null;
            }
            if (type == "marker.clue_discovered")
            {
                if (Phase != ScannerPhase.ScanMarker || !FunctionVerified) return "PHASE_STALE";
                if (String(payload, "markerId") != Marker || String(payload, "clueId") != Clue) return "WRONG_MARKER";
                if (String(payload, "trackingStatus") != "Tracking" || Integer(payload, "trackedForMs") < 500 ||
                    payload["cluePresented"]?.Type != JTokenType.Boolean || !(bool)payload["cluePresented"]) return "BAD_PAYLOAD";
                MarkerEventId = eventId;
                Advance(ScannerPhase.CircuitReady);
                return null;
            }
            if (type == "circuit.completed")
            {
                // Điện thoại tự kiểm tra luật mạch trong câu đố AR; PC chỉ nhận kết quả cuối của đúng lượt.
                if (Phase != ScannerPhase.CircuitReady || MarkerEventId == null) return "PHASE_STALE";
                if (String(payload, "markerId") != Marker) return "WRONG_MARKER";
                if (String(payload, "componentClassId") != RecognizedClassId) return "WRONG_OBJECT";
                foreach (string flag in new[] { "polarityCorrect", "supplyLead", "returnLead", "switchClosed" })
                    if (payload[flag]?.Type != JTokenType.Boolean) return "BAD_PAYLOAD";
                long attempts = Integer(payload, "attempts"), duration = Integer(payload, "durationMs");
                if (attempts < 1 || attempts > MaxCircuitAttempts || duration < 0 || duration > MaxCircuitDurationMs)
                    return "BAD_PAYLOAD";
                if (!(bool)payload["polarityCorrect"] || !(bool)payload["supplyLead"] || !(bool)payload["returnLead"] ||
                    !(bool)payload["switchClosed"]) return "CIRCUIT_INCOMPLETE";
                CircuitEventId = eventId;
                CircuitAttempts = (int)attempts;
                CircuitDurationMs = duration;
                Advance(ScannerPhase.CircuitSolved);
                return null;
            }
            return "BAD_PAYLOAD";
        }

        public bool VerifyFunction(bool suppliesPower)
        {
            Tick();
            if (Phase != ScannerPhase.VerifyFunction || !suppliesPower) return false;
            FunctionVerified = true;
            Advance(ScannerPhase.ScanMarker);
            return true;
        }

        internal void Complete() { if (Phase is ScannerPhase.CircuitReady or ScannerPhase.CircuitSolved) Advance(ScannerPhase.Completed); }
        public void Cancel() { if (!Terminal) Advance(ScannerPhase.Cancelled); }

        JObject Ack(string id, string status, string reason)
        {
            var json = Snapshot("ack");
            json["eventId"] = id;
            json["status"] = status;
            json["reason"] = reason;
            return json;
        }

        internal static string String(JObject json, string name) =>
            json[name]?.Type == JTokenType.String ? (string)json[name] : null;
        internal static long Integer(JObject json, string name) =>
            json[name]?.Type == JTokenType.Integer && long.TryParse(json[name].ToString(), out var value) ? value : -1;
    }
}
