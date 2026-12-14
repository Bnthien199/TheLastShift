using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Net.Codecrete.QrCodeGenerator;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastShift.Progression
{
    public sealed partial class FieldWorkstation
    {
        ScannerSession scanner;
        ScannerLan scannerLan;
        RawImage scannerQr;
        Texture2D scannerQrTexture;
        RectTransform recognitionBox, recognitionFill, recognitionTick;
        Image recognitionFillImage;
        Text recognitionLine, recognitionDetail;
        const float RecognitionBarWidth = 420;
        // Kết quả nhận diện gần nhất của phiên Scanner (kể cả lần bị từ chối), để người chơi thấy AI chắc chắn đến đâu.
        public RecognitionReadout? ScannerRecognition { get; private set; }
        internal string ScannerStartError { get; private set; }
        public string ScannerHint => scanner?.Phase switch
        {
            ScannerPhase.Pairing => "Quét QR phiên bằng ECHO Scanner trên cùng mạng LAN.",
            ScannerPhase.RecognizeAA => "Đưa vật thể cần kiểm tra vào vùng nhận diện trên Scanner.",
            ScannerPhase.VerifyFunction => "Chọn chức năng của vật thể dựa trên hiểu biết của bạn.",
            ScannerPhase.ScanMarker => "Quét ảnh marker kỹ thuật bằng ECHO Scanner.",
            ScannerPhase.CircuitReady => "Lắp mạch trên bảng AR của ECHO Scanner. Nếu Scanner gặp sự cố, lắp trên bàn PC.",
            ScannerPhase.CircuitSolved => "Scanner đã gửi kết quả mạch. Đang ghi nhận.",
            ScannerPhase.Expired or ScannerPhase.Cancelled => "Rời trạm và mở phiên mới.",
            _ => "Mở thiết bị ECHO ở phòng 204 để ghép cặp Scanner."
        };
        public bool ScannerCircuitAvailable => scanner?.Phase == ScannerPhase.CircuitReady;

        public void OpenScanner(RecoveryRequest recovery)
        {
            if (recovery.Mode != RecoveryMode.PCScanner || !Open("204   /   ECHO SCANNER"))
            {
                Run.Cancel();
                return;
            }
            request = recovery;
            TechnicalSheetSeen = false;
            ScannerRecognition = null;
            StartPairing(recovery);
        }

        // Mở một phiên ghép mới (phiên, listener LAN, mã QR) cho cùng yêu cầu khôi phục.
        // Dùng khi mở trạm và khi mã QR cũ hết hạn mà chưa có điện thoại nào ghép.
        void StartPairing(RecoveryRequest recovery)
        {
            ScannerStartError = null;
            string opening = "cấu hình";
            try
            {
                ScannerConfiguration.DefaultModelsPath = Path.Combine(Application.streamingAssetsPath, "EchoScanner", "models.json");
                var config = ScannerConfiguration.Load();
                scanner = new ScannerSession(recovery.RunId, recovery.RequestId, () => Time.realtimeSinceStartupAsDouble, config.Threshold);
                opening = "listener LAN";
                scannerLan = new ScannerLan(scanner, config.Address);
                opening = "mã QR";
                CreatePairingImage(scanner.PairingQr(scannerLan.Endpoint.Address.ToString(), scannerLan.Endpoint.Port));
                scanner.Changed += DrawScanner;
                scanner.RecognitionObserved += ReportRecognition;
                DrawScanner();
            }
            catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException or
                                      SocketException or NetworkInformationException or Newtonsoft.Json.JsonException or ArgumentException)
            {
                ScannerStartError = opening + " (" + e.GetType().Name + ")";
                if (opening == "cấu hình" && e is InvalidOperationException) ScannerStartError += " — " + e.Message;
                CloseScanner();
                request = null;
                Run.Cancel();
                // Lỗi cấu hình đã có câu giải thích tiếng Việt; lỗi mạng/IO thì nói bước nào hỏng.
                string reason = e is InvalidOperationException && !string.IsNullOrWhiteSpace(e.Message)
                    ? e.Message.TrimEnd('.') : "Không mở được " + opening + " (" + e.GetType().Name + ")";
                Page("Chưa mở được ECHO Scanner (AR).\n" + reason + ".\nKhi có điện thoại và model, rời trạm rồi mở lại, hoặc sửa thiết bị ngay trên bàn PC.");
                BenchFallbackChoice();
            }
        }

        // Thay mã QR hiện tại bằng mã mới; phiên cũ bị hủy nên điện thoại không thể dùng lại mã cũ.
        void RenewPairing()
        {
            if (request == null || !Run.IsActiveRequest(request)) return;
            CloseScanner();
            StartPairing(request);
            if (scanner != null) feedback.text = "Đã tạo mã QR mới. Quét lại bằng ECHO Scanner.";
        }

        // Dự phòng khi chưa có điện thoại hoặc model: chuyển hẳn sang bàn sửa PC cho lượt chơi này.
        void BenchFallbackChoice() => Choice("Không có điện thoại: sửa trên bàn PC", UseBench);

        void UseBench()
        {
            CloseScanner();
            request = null;
            if (!Run.FallBackToBench()) { feedback.text = "Không chuyển được sang bàn PC lúc này."; return; }
            var bench = Run.BeginRecovery();
            if (bench == null) { feedback.text = "Thiết bị chưa sẵn sàng. Rời trạm rồi mở lại."; return; }
            feedback.text = "";
            StartBench(bench);
        }

        void CreatePairingImage(string payload)
        {
            // Low ECC keeps the 224-character pairing payload at 53 modules instead of 61, so the phone camera can resolve it off a monitor.
            var qr = QrCode.EncodeText(payload, QrCode.Ecc.Low);
            const int quiet = 4;
            int size = qr.Size + 2 * quiet;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool within = x >= quiet && x < size - quiet && y >= quiet && y < size - quiet;
                    pixels[(size - 1 - y) * size + x] = within && qr.GetModule(x - quiet, y - quiet)
                        ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
                }
            if (scannerQr == null)
            {
                scannerQr = UI.EchoDossierLayout.Rect(panel.transform, "ScannerPairingQr", 380, 380, 265, 40)
                    .gameObject.AddComponent<RawImage>();
                scannerQr.raycastTarget = false;
            }
            scannerQrTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            scannerQrTexture.SetPixels32(pixels);
            scannerQrTexture.Apply(false, true);
            scannerQr.texture = scannerQrTexture;
        }

        void DrawScanner()
        {
            DrawRecognition();
            if (scannerQr != null) scannerQr.gameObject.SetActive(scanner.Phase == ScannerPhase.Pairing);
            switch (scanner.Phase)
            {
                case ScannerPhase.Pairing:
                    Page("ECHO Scanner (AR)\n" + ScannerHint + " QR dùng một lần, hết hạn sau 120 giây và tự đổi mã mới.\nSau khi ghép: quét pin bằng camera, chọn chức năng, quét marker rồi lắp mạch trên bảng AR.");
                    BenchFallbackChoice();
                    // Cột phải nằm dưới ảnh QR: bỏ qua ô bên phải để nút mới xuống hàng ở cột trái.
                    if (count % 2 == 1) count++;
                    Choice("Tạo mã QR mới", RenewPairing);
                    break;
                case ScannerPhase.RecognizeAA:
                case ScannerPhase.ScanMarker:
                    Page(!scanner.Connected ? "Mất kết nối. Mở lại Scanner trong 60 giây." :
                        scanner.CameraStatus switch
                        {
                            "PermissionDenied" => "Scanner chưa có quyền camera. Cấp quyền trên Android rồi mở lại bước quét.",
                            "Unsupported" => "Thiết bị không hỗ trợ bước quét cần thiết.",
                            "Paused" or "Closed" => "Camera Scanner đã dừng. Mở lại Scanner để tiếp tục.",
                            _ => ScannerHint
                        });
                    break;
                case ScannerPhase.VerifyFunction:
                    Page("Vật thể vừa nhận diện có chức năng gì trong thiết bị?");
                    Choice("Lưu và truyền dữ liệu", () => VerifyScannerFunction(false));
                    Choice("Cấp điện cho tải", () => VerifyScannerFunction(true));
                    Choice("Giữ chặt cơ cấu khóa", () => VerifyScannerFunction(false));
                    break;
                case ScannerPhase.CircuitReady:
                    if (circuit == null)
                    {
                        TechnicalSheetSeen = true;
                        circuit = new RepairCircuit();
                        benchTests = 0; benchStarted = Time.realtimeSinceStartup;
                        circuit.Select(scanner.RecognizedClassId);
                        if (model == null) model = new BenchModel(panel.transform);
                        model.Show(circuit);
                        ScannerFit();
                    }
                    break;
                case ScannerPhase.CircuitSolved:
                    ScannerCircuitFromPhone();
                    break;
                case ScannerPhase.Cancelled:
                case ScannerPhase.Expired:
                    // Mã QR hết hạn khi chưa có điện thoại ghép: đổi mã mới ngay, không bắt người chơi rời trạm.
                    if (scanner.Phase == ScannerPhase.Expired && !scanner.Paired && request != null && Run.IsActiveRequest(request))
                    {
                        RenewPairing();
                        break;
                    }
                    TechnicalSheetSeen = false;
                    model?.Hide();
                    circuit = null;
                    request = null;
                    Run.Cancel();
                    Page("Phiên Scanner đã kết thúc. Rời trạm và mở lại để bắt đầu phiên mới.");
                    break;
            }
        }

        void VerifyScannerFunction(bool suppliesPower)
        {
            if (scanner.VerifyFunction(suppliesPower)) { feedback.text = ""; return; }
            if (scanner.Phase != ScannerPhase.VerifyFunction) return;
            Run.Incorrect(MissionStage.Recovery, "AI-02", "prediction_cross_checked_incorrect");
            feedback.text = "Xem lại chức năng của vật thể rồi thử lại.";
        }

        void ReportRecognition(string label, double confidence, bool accepted, string modelVersion)
        {
            core.Cloud?.ReportRecognition(label, confidence, accepted, modelVersion);
            if (scanner == null) return;
            ScannerRecognition = new RecognitionReadout(label, confidence, scanner.ThresholdFor(modelVersion), accepted, modelVersion);
            DrawRecognition();
        }

        void BuildRecognition()
        {
            const float W = 470, H = 160;
            recognitionBox = UI.EchoDossierLayout.Block(panel.transform, "ScannerRecognition", UI.EchoDossierLayout.Deep, W, H, 245, 132).rectTransform;
            UI.EchoDossierLayout.Block(recognitionBox, "Tab", UI.EchoUIStyle.Accent, 4, H - 24, -W * .5f + 14, 0);
            UI.EchoDossierLayout.Label(recognitionBox, font, "Header", "NHẬN DIỆN AI  ·  ECHO SCANNER", 16, W - 50, 24, 8, 56, UI.EchoDossierLayout.Muted);
            recognitionLine = UI.EchoDossierLayout.Label(recognitionBox, font, "Line", "", 28, W - 50, 40, 8, 24, UI.EchoUIStyle.Ink);
            recognitionLine.fontStyle = FontStyle.Bold;
            UI.EchoDossierLayout.Block(recognitionBox, "Bar", UI.EchoDossierLayout.Field, RecognitionBarWidth, 12, 8, -10);
            recognitionFill = UI.EchoDossierLayout.Block(recognitionBox, "BarFill", UI.EchoUIStyle.Accent, 0, 12, 0, -10).rectTransform;
            recognitionFillImage = recognitionFill.GetComponent<Image>();
            recognitionFill.pivot = new Vector2(0, .5f);
            recognitionTick = UI.EchoDossierLayout.Block(recognitionBox, "Threshold", UI.EchoUIStyle.Ink, 2, 24, 0, -10).rectTransform;
            recognitionDetail = UI.EchoDossierLayout.Label(recognitionBox, font, "Detail", "", 17, W - 50, 46, 8, -48, UI.EchoUIStyle.Ink, TextAnchor.UpperLeft);
            recognitionDetail.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void DrawRecognition()
        {
            bool show = scanner != null && scanner.Phase != ScannerPhase.Pairing && scanner.Phase != ScannerPhase.Cancelled &&
                        scanner.Phase != ScannerPhase.Expired && (ScannerRecognition != null || scanner.Phase == ScannerPhase.RecognizeAA);
            if (!show) { if (recognitionBox != null) recognitionBox.gameObject.SetActive(false); return; }
            if (recognitionBox == null) BuildRecognition();
            recognitionBox.gameObject.SetActive(true);
            float left = 8 - RecognitionBarWidth * .5f;
            if (ScannerRecognition is not RecognitionReadout r)
            {
                recognitionLine.text = "Nhận diện: đang chờ Scanner…";
                recognitionDetail.text = "Đưa vật thể vào khung camera của ECHO Scanner.";
                recognitionFill.sizeDelta = new Vector2(0, 12);
                recognitionTick.gameObject.SetActive(false);
                return;
            }
            recognitionLine.text = r.Line;
            recognitionDetail.text = r.Detail;
            recognitionFillImage.color = r.Verdict switch
            {
                RecognitionVerdict.Accepted => UI.EchoUIStyle.Accent,
                RecognitionVerdict.BelowThreshold => UI.EchoUIStyle.Warning,
                _ => UI.EchoDossierLayout.Rust
            };
            recognitionFill.anchoredPosition = new Vector2(left, -10);
            recognitionFill.sizeDelta = new Vector2(RecognitionBarWidth * (float)r.Confidence, 12);
            recognitionTick.gameObject.SetActive(r.Threshold.HasValue);
            if (r.Threshold.HasValue) recognitionTick.anchoredPosition = new Vector2(left + RecognitionBarWidth * (float)r.Threshold.Value, -10);
        }

        // Điện thoại đã giải câu đố mạch AR và gửi circuit.completed hợp lệ.
        void ScannerCircuitFromPhone()
        {
            if (request == null) return;
            if (!Run.SubmitScanner(request, scanner, null))
            {
                feedback.text = "Yêu cầu đã hết hiệu lực. Rời trạm để thử lại.";
                return;
            }
            request = null;
            core.Cloud?.ReportCircuit(scanner.CircuitAttempts, scanner.CircuitDurationMs, true);
            if (model == null) model = new BenchModel(panel.transform);
            if (circuit != null) model.Show(circuit);
            model.IndicateSuccess();
            audioFeedback?.PlayBenchResult(true);
            Page("Scanner xác nhận mạch AR hoạt động sau " + scanner.CircuitAttempts + " lần thử. Trạm nghiên cứu 301 đã được cấp quyền.");
            feedback.text = "Đèn kiểm tra sáng ổn định.";
        }

        void ScannerFit()
        {
            Page("Đã có " + ScannerLabels.DisplayName(scanner.RecognizedClassId) +
                 " và sơ đồ từ Scanner. Lắp mạch trên bảng AR của Scanner, hoặc chọn đúng khoang trên bàn PC.");
            Choice("Lắp vào cổng dữ liệu", () => { circuit.Fit(false); feedback.text = "Sai khoang."; });
            Choice("Lắp vào khoang nguồn", () => { circuit.Fit(true); feedback.text = ""; Wiring(); });
        }

        void CloseScanner()
        {
            if (scanner != null)
            {
                scanner.Changed -= DrawScanner;
                scanner.RecognitionObserved -= ReportRecognition;
                scanner.Cancel();
                scannerLan?.End(scanner.Snapshot("session.ended"));
                scanner = null;
            }
            else scannerLan?.Dispose();
            scannerLan = null;
            if (scannerQr != null) { scannerQr.texture = null; scannerQr.gameObject.SetActive(false); }
            if (recognitionBox != null) recognitionBox.gameObject.SetActive(false);
            if (scannerQrTexture != null) { Destroy(scannerQrTexture); scannerQrTexture = null; }
        }
    }
}
