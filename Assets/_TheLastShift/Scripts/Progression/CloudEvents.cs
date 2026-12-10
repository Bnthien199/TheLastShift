using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace TheLastShift.Progression
{
    // Dựng body JSON cho POST /v1/events của service api (services/api/app/events.py).
    // Thuần C# để test được trong EditMode; CloudReporter lo phần gửi qua mạng.
    public static class CloudEvents
    {
        static JObject Base(string runId, string type, DateTime utc) => new JObject
        {
            ["runId"] = runId,
            ["type"] = type,
            ["occurredAtUtc"] = utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)
        };

        static double Clamp(double value, double min, double max) =>
            double.IsNaN(value) || double.IsInfinity(value) ? min : Math.Max(min, Math.Min(max, value));

        public static JObject StageCompleted(string runId, MissionStage stage, double elapsedSeconds, DateTime utc)
        {
            var json = Base(runId, "mission.stage_completed", utc);
            json["stage"] = stage.ToString();
            json["elapsedSeconds"] = Math.Round(Clamp(elapsedSeconds, 0, 86400), 1);
            return json;
        }

        public static JObject Recognition(string runId, string label, double confidence, bool accepted, string modelVersion, DateTime utc)
        {
            if (!ScannerLabels.IsKnown(label) || string.IsNullOrWhiteSpace(modelVersion) || modelVersion.Length > 80) return null;
            var json = Base(runId, "recognition.result", utc);
            json["label"] = label;
            json["confidence"] = Math.Round(Clamp(confidence, 0, 1), 4);
            json["accepted"] = accepted;
            json["modelVersion"] = modelVersion;
            return json;
        }

        public static JObject CircuitCompleted(string runId, int attempts, long durationMs, bool fromPhone, DateTime utc)
        {
            var json = Base(runId, "circuit.completed", utc);
            json["attempts"] = Math.Max(1, Math.Min(999, attempts));
            json["durationMs"] = Math.Max(0, Math.Min(600000, durationMs));
            json["source"] = fromPhone ? "phone_ar" : "pc_bench";
            return json;
        }

        public static JObject Competency(string runId, CompetencyResult[] scores, DateTime utc)
        {
            JToken Score(string category)
            {
                double? value = scores?.FirstOrDefault(s => s.category == category)?.normalizedAssessedScore;
                return value.HasValue ? new JValue(Math.Round(Clamp(value.Value, 0, 100), 1)) : JValue.CreateNull();
            }
            var json = Base(runId, "competency.report", utc);
            json["stem"] = Score("STEM");
            json["logic"] = Score("Logic");
            json["aiLiteracy"] = Score("AI Literacy");
            return json;
        }

        public static JObject RunFinished(string runId, string status, double durationSeconds, DateTime utc)
        {
            if (status is not ("Completed" or "GameOver" or "Quit")) throw new ArgumentOutOfRangeException(nameof(status));
            var json = Base(runId, "run.finished", utc);
            json["status"] = status;
            json["durationSeconds"] = Math.Round(Clamp(durationSeconds, 0, 86400), 1);
            return json;
        }

        // MissionRun ghi "mission_completed/<Stage>" mỗi khi qua một màn.
        public static bool TryParseStage(string evidenceId, out MissionStage stage)
        {
            stage = default;
            const string prefix = "mission_completed/";
            return evidenceId != null && evidenceId.StartsWith(prefix, StringComparison.Ordinal) &&
                   Enum.TryParse(evidenceId.Substring(prefix.Length), false, out stage) &&
                   Enum.IsDefined(typeof(MissionStage), stage);
        }
    }
}
