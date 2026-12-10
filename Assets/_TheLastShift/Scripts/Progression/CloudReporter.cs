using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using TheLastShift.UI;
using UnityEngine;
using UnityEngine.Networking;

namespace TheLastShift.Progression
{
    // Gửi sự kiện lượt chơi tới service api (docker compose up api), api giữ key và đẩy lên Adafruit IO.
    // Không bao giờ chặn gameplay: api tắt hoặc lỗi thì chỉ ghi một cảnh báo rồi bỏ qua.
    //   -tls-cloud-url http://127.0.0.1:8080   (mặc định; hoặc biến môi trường TLS_CLOUD_URL)
    //   -tls-cloud-token <GAME_TOKEN>          (hoặc TLS_CLOUD_TOKEN)
    //   -tls-cloud-off                         tắt hẳn
    [DisallowMultipleComponent]
    public sealed class CloudReporter : MonoBehaviour
    {
        const int QueueLimit = 64;
        const int TimeoutSeconds = 3;
        readonly Queue<JObject> queue = new Queue<JObject>();
        MissionRun run;
        RunReportSession reports;
        UIStateManager ui;
        string endpoint, token;
        double startedAt;
        bool sending, warned, finished;
        string lastRecognitionKey;

        public bool Enabled { get; private set; }
        public int Sent { get; private set; }
        public int Failed { get; private set; }

        internal static string Setting(string argument, string environment) =>
            ScannerConfiguration.Argument(argument) ?? System.Environment.GetEnvironmentVariable(environment);

        public void Initialize(MissionRun missions, RunReportSession reportSession, UIStateManager uiState)
        {
            run = missions;
            reports = reportSession;
            ui = uiState;
            startedAt = Time.realtimeSinceStartupAsDouble;
            string url = Setting("-tls-cloud-url", "TLS_CLOUD_URL");
            bool off = Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tls-cloud-off") >= 0;
            // Test tự động (batch mode) không gọi mạng trừ khi chỉ định URL rõ ràng.
            Enabled = !off && (url != null || !Application.isBatchMode);
            if (!Enabled) return;
            endpoint = (url ?? "http://127.0.0.1:8080").TrimEnd('/') + "/v1/events";
            token = Setting("-tls-cloud-token", "TLS_CLOUD_TOKEN");
            run.Evidence += OnEvidence;
            run.RunFinished += OnRunFinished;
            if (ui != null) ui.StateChanged += OnUIState;
        }

        double Elapsed => Time.realtimeSinceStartupAsDouble - startedAt;

        void OnEvidence(string id)
        {
            if (CloudEvents.TryParseStage(id, out var stage) && stage != MissionStage.FinalReport)
                Enqueue(CloudEvents.StageCompleted(run.RunId, stage, Elapsed, DateTime.UtcNow));
        }

        // RunReportSession đăng ký RunFinished trước (trong Awake), nên Snapshot đã có điểm khi tới đây.
        void OnRunFinished(string id)
        {
            if (id != run.RunId || finished) return;
            finished = true;
            if (reports?.Snapshot != null)
                Enqueue(CloudEvents.Competency(run.RunId, reports.Snapshot.competencies, DateTime.UtcNow));
            Enqueue(CloudEvents.RunFinished(run.RunId, "Completed", Elapsed, DateTime.UtcNow));
        }

        void OnUIState(UIState state)
        {
            if (state != UIState.GameOver || finished) return;
            finished = true;
            Enqueue(CloudEvents.RunFinished(run.RunId, "GameOver", Elapsed, DateTime.UtcNow));
        }

        public void ReportRecognition(string label, double confidence, bool accepted, string modelVersion)
        {
            // Điện thoại có thể gửi lại cùng kết quả sau khi kết nối lại; chỉ báo một lần.
            string key = label + "|" + confidence.ToString("R") + "|" + accepted + "|" + modelVersion;
            if (key == lastRecognitionKey) return;
            lastRecognitionKey = key;
            Enqueue(CloudEvents.Recognition(run.RunId, label, confidence, accepted, modelVersion, DateTime.UtcNow));
        }

        public void ReportCircuit(int attempts, long durationMs, bool fromPhone) =>
            Enqueue(CloudEvents.CircuitCompleted(run.RunId, attempts, durationMs, fromPhone, DateTime.UtcNow));

        void Enqueue(JObject body)
        {
            if (!Enabled || body == null) return;
            if (queue.Count >= QueueLimit) queue.Dequeue();
            queue.Enqueue(body);
            if (!sending && isActiveAndEnabled) StartCoroutine(Drain());
        }

        IEnumerator Drain()
        {
            sending = true;
            while (queue.Count > 0)
            {
                var body = queue.Dequeue();
                using var request = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST)
                {
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None))),
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = TimeoutSeconds
                };
                request.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrEmpty(token)) request.SetRequestHeader("X-Game-Token", token);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) { Sent++; continue; }
                Failed++;
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning($"CloudReporter: không gửi được tới {endpoint} ({request.responseCode} {request.error}). " +
                                     "Game vẫn chạy bình thường; kiểm tra 'docker compose up api'.");
                }
            }
            sending = false;
        }

        void OnDestroy()
        {
            if (run != null) { run.Evidence -= OnEvidence; run.RunFinished -= OnRunFinished; }
            if (ui != null) ui.StateChanged -= OnUIState;
        }
    }
}
