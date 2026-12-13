using System;
using TheLastShift.Room204.Android;
using UnityEngine;
using UnityEngine.UI;
using Vuforia;
using VuforiaImage = Vuforia.Image;

namespace TheLastShift.AR
{
    /// <summary>
    /// Isolated hardware test for Vuforia image tracking plus the Room 204 classifier.
    /// This scene uses Vuforia's camera and does not start AR Foundation or ARCore.
    /// </summary>
    public sealed class EchoScannerVuforiaDeviceTest : MonoBehaviour
    {
        [SerializeField] TextAsset runtimeModel;
        [SerializeField] TextAsset modelManifest;
        [SerializeField] Texture2D markerTexture;
        [SerializeField] Text status;
        [SerializeField] Button scanButton;
        [SerializeField] float markerWidthMeters = .16f;

        Room204RecognitionAdapter recognition;
        Texture2D cameraTexture;
        ImageTargetBehaviour markerTarget;
        long nextLease;
        bool formatRegistered;
        bool scanRequested;
        bool busy;
        bool markerTracking;

        void Awake()
        {
            scanButton.interactable = false;
            scanButton.onClick.AddListener(RequestScan);
            try
            {
                recognition = new Room204RecognitionAdapter(runtimeModel, modelManifest);
                SetStatus("Model sẵn sàng. Đang khởi động camera Vuforia…");
            }
            catch (Exception e)
            {
                SetStatus("Không nạp được model: " + e.Message);
                return;
            }

            VuforiaApplication.Instance.OnVuforiaStarted += OnVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaStopped += OnVuforiaStopped;
            // Delayed initialization keeps Vuforia out of the PC game; this test scene starts it explicitly.
            if (!VuforiaApplication.Instance.IsInitialized) VuforiaApplication.Instance.Initialize();
        }

        void Start()
        {
            if (VuforiaApplication.Instance.IsRunning)
                OnVuforiaStarted();
        }

        void OnVuforiaStarted()
        {
            if (VuforiaBehaviour.Instance == null)
            {
                SetStatus("Không tìm thấy Vuforia AR Camera.");
                return;
            }

            if (!formatRegistered)
            {
                formatRegistered = VuforiaBehaviour.Instance.CameraDevice.SetFrameFormat(PixelFormat.RGB888, true);
                if (!formatRegistered)
                {
                    SetStatus("Vuforia không cấp được frame RGB888 trên thiết bị này.");
                    return;
                }
            }

            VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
            VuforiaBehaviour.Instance.World.OnStateUpdated += OnVuforiaUpdated;

            if (markerTarget == null && markerTexture != null)
            {
                markerTarget = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(
                    markerTexture, markerWidthMeters, "echo_204_bench_v1");
                markerTarget.OnTargetStatusChanged += OnTargetStatusChanged;
                markerTarget.gameObject.AddComponent<DefaultObserverEventHandler>();
                CreateMarkerAugmentation(markerTarget.transform);
            }

            scanButton.interactable = true;
            SetStatus("Camera Vuforia đã bật. Hướng vào marker in sẵn, sau đó đưa pin AA/AAA vào giữa khung hình.");
        }

        void CreateMarkerAugmentation(Transform target)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Vuforia AR tracking indicator";
            cube.transform.SetParent(target, false);
            cube.transform.localPosition = new Vector3(0, 0, .025f);
            cube.transform.localScale = new Vector3(.045f, .045f, .02f);
            var collider = cube.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
        {
            markerTracking = targetStatus.Status is Status.TRACKED or Status.EXTENDED_TRACKED;
            if (markerTracking)
                SetStatus("Đã bắt marker AR. Đưa pin vào giữa khung hình rồi nhấn QUÉT PIN.");
            else
                SetStatus("Chưa thấy marker. Đặt marker phẳng, đủ sáng và cách camera khoảng 20–50 cm.");
        }

        void RequestScan()
        {
            if (busy || !VuforiaApplication.Instance.IsRunning)
                return;
            scanRequested = true;
            scanButton.interactable = false;
            SetStatus("Đang chụp frame từ camera Vuforia…");
        }

        void OnVuforiaUpdated()
        {
            if (!scanRequested || busy)
                return;

            scanRequested = false;
            busy = true;
            try
            {
                var image = VuforiaBehaviour.Instance.CameraDevice.GetCameraImage(PixelFormat.RGB888);
                if (VuforiaImage.IsNullOrEmpty(image))
                {
                    SetStatus("Chưa có frame camera. Giữ ứng dụng mở rồi thử lại.");
                    return;
                }

                if (cameraTexture == null || cameraTexture.width != image.Width || cameraTexture.height != image.Height)
                {
                    if (cameraTexture != null)
                        Destroy(cameraTexture);
                    cameraTexture = new Texture2D(image.Width, image.Height, TextureFormat.RGB24, false);
                }

                image.CopyToTexture(cameraTexture, true);
                var pixels = cameraTexture.GetPixels32();
                int rotation = Screen.width < Screen.height && image.Width > image.Height ? 90 : 0;
                var frame = new Room204ScannerFrame(pixels, image.Width, image.Height, rotation,
                    rowsStartAtTop: false);
                long lease = ++nextLease;
                if (!recognition.TryOpenLease(lease) || !recognition.TrySubmitFrame(lease, frame) ||
                    !recognition.ProcessPendingFrame() ||
                    !recognition.TryTakeResult(lease, out Room204RecognitionObservation result))
                {
                    SetStatus("Không lấy được kết quả. Hãy thử quét lại.");
                    return;
                }

                var payload = result.Payload;
                string accepted = payload.acceptedByModel ? "ĐẠT NGƯỠNG PIN" : "CHƯA CHẤP NHẬN";
                SetStatus($"{accepted}\nLoại: {payload.predictedClassId}\nĐộ tin cậy: {payload.confidence:P1}\n" +
                          $"Tiền xử lý: {result.PreprocessMilliseconds:F1} ms · Model: {result.InferenceMilliseconds:F1} ms\n" +
                          $"Marker AR: {(markerTracking ? "đang bám" : "chưa thấy")}");
                Debug.Log(result.ToBenchmarkLogLine());
            }
            catch (Exception e)
            {
                SetStatus("Lỗi quét: " + e.Message);
            }
            finally
            {
                if (recognition != null && nextLease > 0)
                    recognition.RevokeLeaseAsync(nextLease).GetAwaiter().GetResult();
                busy = false;
                if (VuforiaApplication.Instance.IsRunning)
                    scanButton.interactable = true;
            }
        }

        void OnVuforiaStopped()
        {
            if (VuforiaBehaviour.Instance != null)
                VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
            formatRegistered = false;
            scanButton.interactable = false;
            SetStatus("Camera Vuforia đã dừng.");
        }

        void SetStatus(string message)
        {
            if (status != null)
                status.text = message;
        }

        void OnDestroy()
        {
            if (VuforiaBehaviour.Instance != null)
            {
                VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
                if (markerTarget != null)
                    markerTarget.OnTargetStatusChanged -= OnTargetStatusChanged;
                if (formatRegistered && VuforiaApplication.Instance.IsRunning)
                    VuforiaBehaviour.Instance.CameraDevice.SetFrameFormat(PixelFormat.RGB888, false);
            }

            VuforiaApplication.Instance.OnVuforiaStarted -= OnVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaStopped -= OnVuforiaStopped;
            scanButton.onClick.RemoveListener(RequestScan);
            if (recognition != null)
                recognition.Dispose();
            if (cameraTexture != null)
                Destroy(cameraTexture);
        }
    }
}
