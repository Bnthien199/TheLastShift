using System;
using Newtonsoft.Json.Linq;
using TheLastShift.Progression;
using TheLastShift.Room204.Android;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Vuforia;
using VuforiaImage = Vuforia.Image;

namespace TheLastShift.AR
{
    /// <summary>
    /// ECHO Scanner app for room 204, running on Vuforia (no ARCore / Google Play Services for AR).
    /// Vuforia owns the camera: it reads the pairing QR, supplies frames to the Room 204 model and tracks the printed marker.
    /// </summary>
    public sealed class EchoScannerAppController : MonoBehaviour
    {
        [SerializeField] EchoScannerQrPairing qrPairing;
        [SerializeField] Camera arCamera;
        [SerializeField] Texture2D markerTexture;
        [SerializeField] float markerWidthMeters = .16f;
        [SerializeField] TextAsset runtimeModel;
        [SerializeField] TextAsset modelManifest;
        [Tooltip("Extra clockwise rotation added on top of the screen-orientation rotation. Use 180 for phones whose camera sensor is mounted upside down.")]
        [SerializeField, Range(0, 270)] int extraClockwiseRotation;
        [SerializeField] bool flipUprightHorizontally;

        Canvas overlay;
        Text status;
        Button pairButton, scanButton, cancelButton;
        EchoScannerTcpClient client;
        EchoCircuitARBoard board;
        ImageTargetBehaviour marker;
        Room204RecognitionAdapter recognition;
        Color32[] framePixels;
        long nextRecognitionLease;
        float markerSince;
        bool markerTracked, markerVisible;
        bool markerEventSent;
        bool frameFormatRegistered;
        bool scanRequested, scanning;
        string lastCameraStatus;
        string lastAcceptedBattery;

        string CurrentPhase
        {
            get { var value = client?.LatestSnapshot; return (string)value?["phase"] ?? "Pairing"; }
        }

        void Awake()
        {
            // Vuforia cannot follow auto-rotation reliably (view orientation errors, half-black video); the Scanner is portrait-only.
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = Screen.autorotateToPortraitUpsideDown = false;
            Screen.orientation = ScreenOrientation.Portrait;
            BuildOverlay();
            try
            {
                if (runtimeModel != null && modelManifest != null)
                {
                    recognition = new Room204RecognitionAdapter(runtimeModel, modelManifest);
                    Show("Đã nạp model phòng 204. Đang khởi động camera Vuforia…");
                }
                else Show("Chưa gán model phòng 204 cho ECHO Scanner.");
            }
            catch (Exception e) { Show("Không nạp được model: " + e.Message); }

            qrPairing.PairingReceived += Pair;
            qrPairing.ScanFailed += Show;
            VuforiaApplication.Instance.OnVuforiaInitialized += OnVuforiaInitialized;
            VuforiaApplication.Instance.OnVuforiaStarted += OnVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaPaused += OnVuforiaPaused;
            VuforiaApplication.Instance.OnVuforiaStopped += OnVuforiaStopped;
            // Vuforia uses delayed initialization so the PC game never loads it; only the Scanner app starts it.
            if (!VuforiaApplication.Instance.IsInitialized) VuforiaApplication.Instance.Initialize();
        }

        void Start()
        {
            if (VuforiaApplication.Instance.IsRunning) OnVuforiaStarted();
        }

        // ---------- Vuforia lifecycle ----------

        void OnVuforiaInitialized(VuforiaInitError error)
        {
            if (error == VuforiaInitError.NONE) return;
            PublishCameraStatus("Unsupported");
            Show(error switch
            {
                VuforiaInitError.PERMISSION_ERROR => "Ứng dụng chưa được cấp quyền camera. Vào Cài đặt > Ứng dụng để cho phép camera rồi mở lại.",
                VuforiaInitError.DEVICE_NOT_SUPPORTED => "Điện thoại này không hỗ trợ Vuforia.",
                VuforiaInitError.LICENSE_CONFIG_MISSING_KEY or VuforiaInitError.LICENSE_CONFIG_INVALID_KEY or
                    VuforiaInitError.LICENSE_ERROR or VuforiaInitError.LICENSE_CONFIG_KEY_CANCELED =>
                    "Khóa license Vuforia bị thiếu hoặc không hợp lệ trong bản build này.",
                VuforiaInitError.LICENSE_CONFIG_NO_NETWORK_PERMANENT or VuforiaInitError.LICENSE_CONFIG_NO_NETWORK_TRANSIENT =>
                    "Vuforia cần mạng để kiểm tra license. Bật Wi-Fi rồi mở lại ứng dụng.",
                _ => "Không khởi động được Vuforia: " + error
            });
        }

        void OnVuforiaStarted()
        {
            var vuforia = VuforiaBehaviour.Instance;
            if (vuforia == null) { Show("Không tìm thấy Vuforia AR Camera trong scene."); return; }

            // Sharper frames help the pairing QR (dense, read off a monitor) and the battery model.
            bool qualityMode = vuforia.CameraDevice.SetCameraMode(CameraMode.MODE_OPTIMIZE_QUALITY);
            bool focusMode = vuforia.CameraDevice.SetFocusMode(FocusMode.FOCUS_MODE_CONTINUOUSAUTO);
            var video = vuforia.CameraDevice.GetVideoMode();
            Debug.Log($"ECHO Scanner camera: quality={qualityMode} continuousFocus={focusMode} video={video.width}x{video.height}@{video.frameRate}");

            if (!frameFormatRegistered)
                frameFormatRegistered = vuforia.CameraDevice.SetFrameFormat(PixelFormat.RGB888, true);
            if (!frameFormatRegistered) Show("Vuforia không cấp được khung ảnh RGB888 cho model trên máy này.");

            vuforia.World.OnStateUpdated -= OnVuforiaUpdated;
            vuforia.World.OnStateUpdated += OnVuforiaUpdated;

            if (marker == null && markerTexture != null)
            {
                marker = vuforia.ObserverFactory.CreateImageTarget(markerTexture, markerWidthMeters, ScannerSession.Marker);
                marker.OnTargetStatusChanged += OnMarkerStatusChanged;
            }

            PublishCameraStatus("Active");
            if (client == null) Show("Camera sẵn sàng. Bấm QUÉT QR GHÉP VỚI PC và hướng camera vào mã QR trên màn hình phòng 204.");
        }

        void OnVuforiaPaused(bool paused)
        {
            PublishCameraStatus(paused ? "Paused" : "Active");
            if (paused) { scanRequested = false; SetMarkerLost(); }
        }

        void OnVuforiaStopped()
        {
            if (VuforiaBehaviour.Instance != null) VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
            frameFormatRegistered = false;
            scanRequested = false;
            SetMarkerLost();
            PublishCameraStatus("Paused");
        }

        void OnApplicationPause(bool paused)
        {
            // The contract requires frames to stop when the app goes to the background.
            if (paused) scanRequested = false;
        }

        // ---------- Frame loop ----------

        void Update()
        {
            client?.Pump();

            if (markerTracked)
            {
                if (markerSince <= 0) markerSince = Time.realtimeSinceStartup;
                if (!markerEventSent && client != null && CurrentPhase == "ScanMarker" &&
                    Time.realtimeSinceStartup - markerSince >= .5f)
                {
                    markerEventSent = client.Send("marker.clue_discovered", new JObject
                    {
                        ["markerId"] = ScannerSession.Marker, ["clueId"] = ScannerSession.Clue,
                        ["trackingStatus"] = "Tracking",
                        ["trackedForMs"] = Math.Max(500, (int)((Time.realtimeSinceStartup - markerSince) * 1000)),
                        ["cluePresented"] = true
                    });
                    if (markerEventSent) Show("Đã nhận marker. Mạch AR sẽ mở sau khi PC xác nhận.");
                }
            }
            else markerSince = 0;

            if (markerVisible && CurrentPhase is "CircuitReady" or "CircuitSolved")
            {
                if (board == null && CurrentPhase == "CircuitReady") CreateBoard();
                board?.SetTracking(true);
            }
            else board?.SetTracking(false);

            if (scanButton != null)
                scanButton.interactable = !scanning && !scanRequested && client != null && CurrentPhase == "RecognizeAA" &&
                                          recognition != null && frameFormatRegistered;
        }

        void ScanBattery()
        {
            if (client == null || CurrentPhase != "RecognizeAA" || recognition == null || !frameFormatRegistered) return;
            scanRequested = true;
            Show("Đang chụp khung hình…");
        }

        // Vuforia only guarantees the camera image inside its state-update callback, so capture happens here.
        void OnVuforiaUpdated()
        {
            if (!scanRequested || scanning) return;
            scanRequested = false;
            scanning = true;
            long lease = ++nextRecognitionLease;
            bool leaseOpened = false;
            try
            {
                if (CurrentPhase != "RecognizeAA") return;
                if (!recognition.TryOpenLease(lease)) throw new InvalidOperationException("Model đang xử lý lượt quét trước.");
                leaseOpened = true;

                VuforiaImage image = VuforiaBehaviour.Instance.CameraDevice.GetCameraImage(PixelFormat.RGB888);
                if (image == null || image.Width <= 0 || image.Height <= 0) throw new InvalidOperationException("Chưa có khung hình từ camera. Hãy thử quét lại.");
                var frame = new Room204ScannerFrame(CopyRgb(image), image.Width, image.Height, CaptureRotation(),
                    rowsStartAtTop: true, flipSourceVertically: false, flipUprightHorizontally: flipUprightHorizontally);

                if (!recognition.TrySubmitFrame(lease, frame) || !recognition.ProcessPendingFrame() ||
                    !recognition.TryTakeResult(lease, out Room204RecognitionObservation observation))
                    throw new InvalidOperationException("Chưa lấy được kết quả từ camera. Hãy thử quét lại.");

                Room204RecognitionPayload result = observation.Payload;
                RecognitionReadout readout = observation.ToReadout();
                lastAcceptedBattery = result.acceptedByModel ? result.predictedClassId : null;
                var payload = new JObject
                {
                    ["modelVersion"] = result.modelVersion, ["predictedClassId"] = result.predictedClassId,
                    ["confidence"] = result.confidence, ["acceptedByModel"] = result.acceptedByModel
                };
                if (!client.Send("recognition.result", payload)) throw new InvalidOperationException("Chưa kết nối PC hoặc phiên đã đổi.");
                Debug.Log(observation.ToBenchmarkLogLine());
                Show(readout.Line + " · " + readout.Detail);
            }
            catch (Exception e) { Show(e.Message); }
            finally
            {
                // Inference is synchronous on this thread, so the lease drains immediately.
                if (leaseOpened) recognition.RevokeLeaseAsync(lease).GetAwaiter().GetResult();
                scanning = false;
            }
        }

        /// <summary>Copies Vuforia's RGB888 buffer (rows top-first, possibly padded) into a reusable Color32 array.</summary>
        Color32[] CopyRgb(VuforiaImage image)
        {
            int width = image.Width, height = image.Height;
            int stride = image.Stride > 0 ? image.Stride : width * 3;
            byte[] source = image.Pixels;
            if (source == null || source.Length < stride * (height - 1) + width * 3)
                throw new InvalidOperationException("Khung hình camera không đầy đủ.");
            if (framePixels == null || framePixels.Length != width * height) framePixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                int row = y * stride, target = y * width;
                for (int x = 0; x < width; x++)
                {
                    int i = row + x * 3;
                    framePixels[target + x] = new Color32(source[i], source[i + 1], source[i + 2], 255);
                }
            }
            return framePixels;
        }

        /// <summary>Android camera frames arrive in the sensor's landscape orientation; rotate them to match the screen.</summary>
        int CaptureRotation()
        {
            int screen = Screen.orientation switch
            {
                ScreenOrientation.Portrait => 90,
                ScreenOrientation.PortraitUpsideDown => 270,
                ScreenOrientation.LandscapeRight => 180,
                _ => 0
            };
            return (screen + extraClockwiseRotation) % 360;
        }

        // ---------- Marker ----------

        void OnMarkerStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
        {
            bool tracked = targetStatus.Status == Status.TRACKED;
            markerVisible = targetStatus.Status is Status.TRACKED or Status.EXTENDED_TRACKED;
            if (tracked && !markerTracked) markerSince = Time.realtimeSinceStartup;
            markerTracked = tracked;
            if (!markerVisible && CurrentPhase is "ScanMarker" or "CircuitReady")
                Show("Mất marker. Đặt marker phẳng, đủ sáng và cách camera khoảng 20–50 cm.");
        }

        void SetMarkerLost()
        {
            markerTracked = markerVisible = false;
            markerSince = 0;
            board?.SetTracking(false);
        }

        void CreateBoard()
        {
            if (board != null || marker == null || client == null) return;
            string battery = (string)client.LatestSnapshot?["recognizedClassId"];
            // The PC snapshot intentionally omits model evidence; use the app's latest accepted prediction.
            if (string.IsNullOrWhiteSpace(battery)) battery = lastAcceptedBattery;
            if (string.IsNullOrWhiteSpace(battery)) return;
            board = marker.gameObject.AddComponent<EchoCircuitARBoard>();
            board.Initialize(marker.transform, arCamera, battery, client);
        }

        void DestroyBoard()
        {
            if (board != null) Destroy(board.CanvasObject);
            if (board != null) Destroy(board);
            board = null;
        }

        // ---------- Pairing and PC messages ----------

        void Pair(string json)
        {
            try
            {
                client?.Dispose();
                DestroyBoard();
                markerEventSent = false;
                lastAcceptedBattery = null;
                client = new EchoScannerTcpClient(json);
                client.Message += OnScannerMessage;
                client.ConnectionChanged += Show;
                client.Start();
                pairButton.interactable = false;
                lastCameraStatus = null;
                Show("Đang ghép với PC. Điện thoại và PC cần cùng mạng Wi-Fi.");
            }
            catch (Exception e) { Show("Không ghép được: " + e.Message); }
        }

        void OnScannerMessage(JObject message)
        {
            string phase = (string)message["phase"];
            if ((string)message["type"] == "session")
                PublishCameraStatus(VuforiaApplication.Instance.IsRunning ? "Active" : "Paused");
            if ((string)message["type"] == "ack" && (string)message["status"] != "accepted" &&
                (string)message["eventId"] != null && (string)message["reason"] == "PHASE_STALE") markerEventSent = false;
            switch (phase)
            {
                case "RecognizeAA": Show("Đã kết nối PC. Đưa pin AA/AAA vào giữa khung hình rồi bấm QUÉT PIN."); break;
                case "VerifyFunction": Show("PC đã nhận kết quả. Trả lời câu hỏi chức năng trên PC, sau đó quét marker mạch in."); break;
                case "ScanMarker": Show("Đặt marker echo_204_bench_v1 phẳng dưới camera và giữ trong khung hình."); break;
                case "CircuitReady": Show("Marker đã xác nhận. Lắp mạch trên bảng AR."); if (markerVisible) CreateBoard(); break;
                case "CircuitSolved": Show("Đã gửi kết quả mạch. Quay lại PC để hoàn tất."); break;
                case "Completed": EndSession("Thiết bị ECHO đã được khôi phục. Bạn có thể quay lại PC."); break;
                case "Cancelled": EndSession("Phiên quét đã bị hủy."); break;
                case "Expired": EndSession("Phiên quét đã hết hạn. Mở mã QR ghép cặp mới trên PC."); break;
            }
        }

        void EndSession(string message)
        {
            pairButton.interactable = true;
            scanRequested = false;
            DestroyBoard();
            Show(message);
        }

        void CancelSession()
        {
            client?.Send("session.cancel", new JObject());
            client?.Dispose(); client = null; markerEventSent = false; scanRequested = false;
            DestroyBoard();
            pairButton.interactable = true;
            Show("Đã đóng phiên. Ghép lại bằng QR mới từ phòng 204.");
        }

        void PublishCameraStatus(string statusValue)
        {
            if (statusValue == lastCameraStatus) return;
            if (client != null && client.Send("camera.status", new JObject { ["status"] = statusValue }))
                lastCameraStatus = statusValue;
        }

        // ---------- UI ----------

        void BuildOverlay()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem = go.GetComponent<EventSystem>();
            }
            else if (eventSystem.GetComponent<InputSystemUIInputModule>() == null) eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();

            var root = new GameObject("EchoScannerOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay = root.GetComponent<Canvas>(); overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .45f;
            var panel = Rect(root.transform, "TopPanel", new Vector2(1000, 420), new Vector2(0, -240));
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1); panel.pivot = new Vector2(.5f, .5f);
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.035f, .05f, .055f, .84f);
            status = Label(panel, "Status", "Đang khởi động camera Vuforia…", 28, new Vector2(930, 140), new Vector2(0, 120));
            pairButton = Button(panel, "PairWithPc", "QUÉT QR GHÉP VỚI PC", new Vector2(0, 15), new Vector2(690, 90), () => qrPairing.Scan());
            scanButton = Button(panel, "ScanObject", "QUÉT PIN", new Vector2(-170, -110), new Vector2(390, 78), ScanBattery);
            cancelButton = Button(panel, "Cancel", "HỦY PHIÊN", new Vector2(260, -110), new Vector2(270, 78), CancelSession);
            scanButton.interactable = false;
        }

        void Show(string message) { if (status != null && !string.IsNullOrWhiteSpace(message)) status.text = message; }

        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        { var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(parent, false); var r = (RectTransform)g.transform; r.sizeDelta = size; r.anchoredPosition = position; return r; }

        static Text Label(Transform parent, string name, string value, int fontSize, Vector2 size, Vector2 position)
        { var r = Rect(parent, name, size, position); var t = r.gameObject.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.text = value; t.fontSize = fontSize; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false; return t; }

        static Button Button(Transform parent, string name, string label, Vector2 position, Vector2 size, Action action)
        { var r = Rect(parent, name, size, position); var image = r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(.36f, .2f, .16f); var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = image; Label(r, "Label", label, 22, size - new Vector2(10, 8), Vector2.zero); if (action != null) button.onClick.AddListener(() => action()); return button; }

        void OnDestroy()
        {
            var app = VuforiaApplication.Instance;
            app.OnVuforiaInitialized -= OnVuforiaInitialized;
            app.OnVuforiaStarted -= OnVuforiaStarted;
            app.OnVuforiaPaused -= OnVuforiaPaused;
            app.OnVuforiaStopped -= OnVuforiaStopped;
            if (VuforiaBehaviour.Instance != null)
            {
                VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
                if (frameFormatRegistered && app.IsRunning)
                    VuforiaBehaviour.Instance.CameraDevice.SetFrameFormat(PixelFormat.RGB888, false);
            }
            if (marker != null) marker.OnTargetStatusChanged -= OnMarkerStatusChanged;
            if (qrPairing != null) { qrPairing.PairingReceived -= Pair; qrPairing.ScanFailed -= Show; }
            client?.Dispose();
            recognition?.Dispose();
        }
    }
}
