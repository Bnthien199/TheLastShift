using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class CloudEventsTests
    {
        static readonly DateTime At = new DateTime(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc);

        [Test]
        public void EventsMatchApiSchema()
        {
            var stage = CloudEvents.StageCompleted("run1234", MissionStage.PowerFailure, 312.46, At);
            Assert.That((string)stage["type"], Is.EqualTo("mission.stage_completed"));
            Assert.That((string)stage["stage"], Is.EqualTo("PowerFailure"));
            Assert.That((double)stage["elapsedSeconds"], Is.EqualTo(312.5));
            Assert.That((string)stage["occurredAtUtc"], Is.EqualTo("2026-12-11T08:30:00.000Z"));

            var recognition = CloudEvents.Recognition("run1234", "battery_aaa", .87349, true, "mnv2-v1", At);
            Assert.That((double)recognition["confidence"], Is.EqualTo(.8735));
            Assert.That(CloudEvents.Recognition("run1234", "usb_cable", .9, true, "m", At), Is.Null);
            Assert.That(CloudEvents.Recognition("run1234", "key", .9, false, "", At), Is.Null);

            var circuit = CloudEvents.CircuitCompleted("run1234", 0, 900000, true, At);
            Assert.That((int)circuit["attempts"], Is.EqualTo(1));
            Assert.That((long)circuit["durationMs"], Is.EqualTo(600000));
            Assert.That((string)circuit["source"], Is.EqualTo("phone_ar"));

            var scores = new[]
            {
                new CompetencyResult { category = "STEM", normalizedAssessedScore = 87.5 },
                new CompetencyResult { category = "Logic", normalizedAssessedScore = null },
                new CompetencyResult { category = "AI Literacy", normalizedAssessedScore = 100 }
            };
            var report = CloudEvents.Competency("run1234", scores, At);
            Assert.That((double)report["stem"], Is.EqualTo(87.5));
            Assert.That(report["logic"].Type, Is.EqualTo(JTokenType.Null));
            Assert.That((double)report["aiLiteracy"], Is.EqualTo(100));

            Assert.That((string)CloudEvents.RunFinished("run1234", "GameOver", 61, At)["status"], Is.EqualTo("GameOver"));
            Assert.Throws<ArgumentOutOfRangeException>(() => CloudEvents.RunFinished("run1234", "Won", 1, At));
        }

        [Test]
        public void StageEvidenceIsParsed()
        {
            Assert.That(CloudEvents.TryParseStage("mission_completed/Recovery", out var stage), Is.True);
            Assert.That(stage, Is.EqualTo(MissionStage.Recovery));
            Assert.That(CloudEvents.TryParseStage("mission_completed/42", out _), Is.False);
            Assert.That(CloudEvents.TryParseStage("mission_completed/Unknown", out _), Is.False);
            Assert.That(CloudEvents.TryParseStage("power_restored", out _), Is.False);
            Assert.That(CloudEvents.TryParseStage(null, out _), Is.False);
        }

        [Test]
        public void ScannerReportsEveryWellFormedPrediction()
        {
            var seen = new List<(string label, double confidence, bool accepted)>();
            var session = new ScannerSession("run1234", "request", () => 0, _ => .8);
            session.RecognitionObserved += (label, confidence, accepted, _) => seen.Add((label, confidence, accepted));
            var start = session.Establish("pair", null, null);
            JObject Send(string label, double confidence)
            {
                var message = (JObject)start.DeepClone();
                message.Remove("resumeToken");
                message["type"] = "recognition.result";
                message["eventId"] = Guid.NewGuid().ToString("N");
                message["payload"] = new JObject { ["modelVersion"] = "m", ["predictedClassId"] = label,
                    ["confidence"] = confidence, ["acceptedByModel"] = true };
                return session.Receive(message, Encoding.UTF8.GetBytes(message.ToString(Formatting.None)));
            }
            Assert.That((string)Send("key", .95)["reason"], Is.EqualTo("WRONG_OBJECT"));
            Assert.That((string)Send("usb_cable", .95)["reason"], Is.EqualTo("WRONG_OBJECT"));
            Assert.That((string)Send("battery_aa", .5)["reason"], Is.EqualTo("CONFIDENCE_LOW"));
            Assert.That((string)Send("battery_aa", .9)["status"], Is.EqualTo("accepted"));
            Assert.That(seen, Is.EqualTo(new[] { ("key", .95, false), ("battery_aa", .5, false), ("battery_aa", .9, true) }));
        }
    }
}
