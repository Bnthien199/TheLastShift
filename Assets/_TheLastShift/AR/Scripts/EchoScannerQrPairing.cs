using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Vuforia;
using ZXing;
using ZXing.Common;
using VuforiaImage = Vuforia.Image;

namespace TheLastShift.AR
{
    /// <summary>
    /// Reads the PC pairing QR from the camera frames Vuforia already owns, decoding them with ZXing.Net.
    /// Vuforia's own barcode observer never detected the dense pairing QR on device, so it is not used.
    /// The controller registers the RGB888 frame format; this component only reads frames while scanning.
    /// </summary>
    public sealed class EchoScannerQrPairing : MonoBehaviour
    {
        [SerializeField] float scanTimeoutSeconds = 60f;
        [SerializeField] float decodeIntervalSeconds = .2f;

        public event Action<string> PairingReceived;
        public event Action<string> ScanFailed;

        bool scanning;
        float scanStarted, lastCapture;
        int attempts;
        byte[] luminance;
        Task<string> decoding;
        BarcodeReaderGeneric reader;

        public bool Scanning => scanning;

        public void Scan()
        {
            if (scanning) return;
            var vuforia = VuforiaBehaviour.Instance;
            if (!VuforiaApplication.Instance.IsRunning || vuforia == null)
            {
                ScanFailed?.Invoke("Camera Vuforia chưa chạy. Chờ camera khởi động rồi thử lại.");
                return;
            }
            reader ??= new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    PossibleFormats = new[] { BarcodeFormat.QR_CODE },
                    TryHarder = true,
                    CharacterSet = "UTF-8"
                }
            };
            scanning = true;
            attempts = 0;
            scanStarted = Time.realtimeSinceStartup;
            lastCapture = 0;
            vuforia.World.OnStateUpdated -= OnVuforiaUpdated;
            vuforia.World.OnStateUpdated += OnVuforiaUpdated;
            // Refocus for a close screen: continuous focus can settle on the background.
            vuforia.CameraDevice.SetFocusMode(FocusMode.FOCUS_MODE_TRIGGERAUTO);
            vuforia.CameraDevice.SetFocusMode(FocusMode.FOCUS_MODE_CONTINUOUSAUTO);
            ScanFailed?.Invoke("Hướng camera vào mã QR trên màn hình phòng 204, cách khoảng 20–30 cm, giữ yên…");
        }

        // Vuforia only guarantees the camera image inside its state update, so frames are copied here.
        void OnVuforiaUpdated()
        {
            if (!scanning || decoding != null || Time.realtimeSinceStartup - lastCapture < decodeIntervalSeconds) return;
            lastCapture = Time.realtimeSinceStartup;
            VuforiaImage image = VuforiaBehaviour.Instance.CameraDevice.GetCameraImage(PixelFormat.RGB888);
            if (image == null || image.Width <= 0 || image.Height <= 0) return;
            int width = image.Width, height = image.Height;
            int stride = image.Stride > 0 ? image.Stride : width * 3;
            byte[] rgb = image.Pixels;
            if (rgb == null || rgb.Length < stride * (height - 1) + width * 3) return;
            if (luminance == null || luminance.Length != width * height) luminance = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                int row = y * stride, target = y * width;
                for (int x = 0; x < width; x++)
                {
                    int i = row + x * 3;
                    // Integer Rec.601 luma.
                    luminance[target + x] = (byte)((rgb[i] * 77 + rgb[i + 1] * 150 + rgb[i + 2] * 29) >> 8);
                }
            }
            byte[] frame = (byte[])luminance.Clone();
            attempts++;
            var decoder = reader;
            decoding = Task.Run(() =>
            {
                var source = new RGBLuminanceSource(frame, width, height, RGBLuminanceSource.BitmapFormat.Gray8);
                return decoder.Decode(source)?.Text;
            });
        }

        void Update()
        {
            if (!scanning) return;
            if (decoding != null && decoding.IsCompleted)
            {
                string text = decoding.Status == TaskStatus.RanToCompletion ? decoding.Result : null;
                if (decoding.IsFaulted) Debug.LogWarning("ECHO Scanner QR decode error: " + decoding.Exception?.GetBaseException().Message);
                decoding = null;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    Debug.Log($"ECHO Scanner QR decoded after {attempts} frame(s), {text.Length} chars.");
                    StopScanning();
                    OnQrScanResult(text);
                    return;
                }
            }
            if (Time.realtimeSinceStartup - scanStarted > scanTimeoutSeconds)
            {
                Debug.Log($"ECHO Scanner QR timeout after {attempts} decoded frame(s).");
                StopScanning();
                ScanFailed?.Invoke("Không đọc được mã QR. Đưa mã vào giữa khung hình, giảm độ sáng màn hình PC nếu bị lóa, rồi bấm QUÉT QR GHÉP VỚI PC để thử lại.");
            }
        }

        void StopScanning()
        {
            scanning = false;
            if (VuforiaBehaviour.Instance != null) VuforiaBehaviour.Instance.World.OnStateUpdated -= OnVuforiaUpdated;
        }

        // The QR contains the session key, so malformed input is rejected here.
        public void OnQrScanResult(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) { ScanFailed?.Invoke("Đã hủy quét QR."); return; }
            try
            {
                JObject value = JObject.Parse(raw);
                if ((string)value["contract"] != "echo-scanner" || (int?)value["version"] != 1 ||
                    string.IsNullOrWhiteSpace((string)value["address"]) ||
                    string.IsNullOrWhiteSpace((string)value["sessionId"]) ||
                    string.IsNullOrWhiteSpace((string)value["pairKey"]))
                    throw new System.FormatException();
                PairingReceived?.Invoke(value.ToString(Newtonsoft.Json.Formatting.None));
            }
            catch { ScanFailed?.Invoke("QR này không phải mã ghép cặp ECHO Scanner."); }
        }

        void OnDestroy() => StopScanning();
    }
}
