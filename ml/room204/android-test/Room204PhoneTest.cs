using System;
using System.Diagnostics;
using TheLastShift.Progression;
using TheLastShift.Room204.Android;
using UnityEngine;
using Debug = UnityEngine.Debug;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace TheLastShift.Room204.DeviceTest
{
    public sealed class Room204PhoneTest : MonoBehaviour
    {
        [SerializeField] private TextAsset model;
        [SerializeField] private TextAsset manifest;

        private const int Side = Room204RecognitionAdapter.InputSize;
        private const float Width = 480;
        private const float Height = 854;
        private static readonly Color Background = new(.035f, .067f, .10f);
        private static readonly Color Card = new(.085f, .133f, .18f);
        private static readonly Color Muted = new(.66f, .75f, .82f);
        private static readonly Color Green = new(.46f, .94f, .71f);
        private static readonly Color Orange = new(1f, .75f, .46f);
        private static readonly string[] Choices = { "Pin AA", "Pin AAA", "Cáp USB", "Chìa khóa", "Thẻ nhựa", "Đèn pin", "Vật khác" };

        private readonly string testSession = Guid.NewGuid().ToString("N");
        private readonly Color32[] previewPixels = new Color32[Side * Side];
        private Color32[] cameraPixels;
        private Texture2D preview;
        private Room204RecognitionAdapter adapter;
        private WebCamTexture cameraInput;
        private Room204RecognitionObservation? result;
        private long lease, scanPressedAt;
        private int expectedIndex;
        private string pendingExpected;
        private bool cameraWanted, paused, permissionPending, scanQueued, ready;
        private float nextPreview, cameraStarted, lastFrame;
        private string cameraStatus = "Bật camera sau để bắt đầu.";
        private string modelVersion;
        private GUIStyle titleStyle, bodyStyle, subStyle, buttonStyle, choiceStyle;
        private static string CaptureSource => Application.platform == RuntimePlatform.Android ? "android_camera" : "editor_camera";

#if UNITY_ANDROID && !UNITY_EDITOR
        private PermissionCallbacks permissionCallbacks;
#endif

        [Serializable]
        private sealed class ModelVersion { public string modelVersion; }

        private void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            preview = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            try
            {
                long start = Stopwatch.GetTimestamp();
                adapter = new Room204RecognitionAdapter(model, manifest);
                modelVersion = JsonUtility.FromJson<ModelVersion>(manifest.text).modelVersion;
                Debug.Log(FormattableString.Invariant(
                    $"ROOM204_DL_READY run={testSession} model={modelVersion} source={CaptureSource} backend=CPU model_load_ms={ElapsedMs(start):F3}"));
            }
            catch (Exception exception)
            {
                cameraStatus = "Không tải được model phòng 204.";
                Debug.LogException(exception);
            }
        }

        private void RequestCamera()
        {
            if (permissionPending)
                return;
            cameraWanted = true;
            result = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                permissionPending = true;
                permissionCallbacks = new PermissionCallbacks();
                permissionCallbacks.PermissionGranted += _ => permissionPending = false;
                permissionCallbacks.PermissionDenied += _ => CameraPermissionDenied();
                permissionCallbacks.PermissionRequestDismissed += _ => CameraPermissionDenied();
                Permission.RequestUserPermission(Permission.Camera, permissionCallbacks);
                cameraStatus = "Đang chờ quyền camera.";
            }
#endif
        }

        private void CameraPermissionDenied()
        {
            cameraWanted = false;
            permissionPending = false;
            cameraStatus = "Cấp quyền Camera cho ứng dụng trong Cài đặt rồi thử lại.";
        }

        private void StartCamera()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                CameraPermissionDenied();
                return;
            }
#endif
            foreach (var candidate in WebCamTexture.devices)
            {
                if (candidate.isFrontFacing)
                    continue;

                cameraInput = new WebCamTexture(candidate.name, 640, 480, 15);
                cameraInput.Play();
                cameraStarted = lastFrame = Time.realtimeSinceStartup;
                cameraStatus = "Đang mở camera sau…";
                return;
            }

            cameraWanted = false;
            cameraStatus = "Ứng dụng không tìm thấy camera sau.";
        }

        private void Update()
        {
            if (paused || !cameraWanted || permissionPending || adapter == null)
                return;
            try
            {
                if (cameraInput == null)
                    StartCamera();
                else
                    UpdateCamera();
            }
            catch (Exception exception)
            {
                StopCamera("runtime_error");
                cameraWanted = false;
                cameraStatus = "Lỗi camera hoặc model. Bật lại camera để thử lại.";
                Debug.LogException(exception);
            }
        }

        private void UpdateCamera()
        {
            float now = Time.realtimeSinceStartup;
            if (!cameraInput.didUpdateThisFrame || cameraInput.width < 32 || cameraInput.height < 32)
            {
                if (now - Mathf.Max(cameraStarted, lastFrame) > 7)
                {
                    StopCamera("camera_timeout");
                    cameraWanted = false;
                    cameraStatus = "Camera không gửi ảnh. Kiểm tra quyền rồi thử lại.";
                }
                return;
            }

            lastFrame = now;
            if (!scanQueued && now < nextPreview)
                return;
            nextPreview = now + .09f;

            int width = cameraInput.width;
            int height = cameraInput.height;
            if (cameraPixels == null || cameraPixels.Length != width * height)
                cameraPixels = new Color32[width * height];
            long start = Stopwatch.GetTimestamp();
            cameraPixels = cameraInput.GetPixels32(cameraPixels);
            double captureMs = ElapsedMs(start);
            var frame = new Room204ScannerFrame(cameraPixels, width, height, cameraInput.videoRotationAngle,
                flipSourceVertically: cameraInput.videoVerticallyMirrored);
            frame.CopyUprightSquare(previewPixels, Side);
            preview.SetPixels32(previewPixels);
            preview.Apply(updateMipmaps: false);
            ready = true;
            cameraStatus = "Đặt cả viên pin vào giữa ô, giữ rõ hai đầu.";
            if (scanQueued)
            {
                Scan(frame, captureMs);
                scanQueued = false;
            }
        }

        private void Scan(Room204ScannerFrame frame, double captureMs)
        {
            long scanLease = ++lease;
            if (!adapter.TryOpenLease(scanLease))
                throw new InvalidOperationException("Could not open a scanner lease.");
            try
            {
                if (!adapter.TrySubmitFrame(scanLease, frame) || !adapter.ProcessPendingFrame() ||
                    !adapter.TryTakeResult(scanLease, out var observed))
                    throw new InvalidOperationException("No result for the active scan.");

                result = observed;
                Debug.Log(observed.ToBenchmarkLogLine() + FormattableString.Invariant(
                    $" expected={pendingExpected} camera_ms={captureMs:F3} end_to_end_ms={ElapsedMs(scanPressedAt):F3} width={frame.Width} height={frame.Height} rotation={frame.ClockwiseRotation} run={testSession} source={CaptureSource}"));
            }
            finally
            {
                adapter.RevokeLeaseAsync(scanLease).GetAwaiter().GetResult();
            }
        }

        private void OnApplicationPause(bool pause)
        {
            paused = pause;
            if (pause)
                StopCamera("background");
        }

        private static double ElapsedMs(long start) => (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;

        private void QueueScan()
        {
            pendingExpected = ScannerLabels.All[expectedIndex];
            scanPressedAt = Stopwatch.GetTimestamp();
            scanQueued = true;
            result = null;
        }

        private void StopCamera(string reason)
        {
            if (scanQueued)
                Debug.Log($"ROOM204_DL_ABORT run={testSession} model={modelVersion} source={CaptureSource} expected={pendingExpected} reason={reason}");
            ready = scanQueued = false;
            cameraPixels = null;
            if (cameraInput == null)
                return;
            cameraInput.Stop();
            Destroy(cameraInput);
            cameraInput = null;
        }

        private void OnDestroy()
        {
            StopCamera("closed");
            adapter?.Dispose();
            if (preview != null)
                Destroy(preview);
        }

        private static GUIStyle TextStyle(int size, Color color, FontStyle weight = FontStyle.Normal) =>
            new(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true, normal = { textColor = color } };

        private void OnGUI()
        {
            titleStyle ??= TextStyle(33, Color.white, FontStyle.Bold);
            bodyStyle ??= TextStyle(21, Color.white, FontStyle.Bold);
            subStyle ??= TextStyle(17, Muted);
            buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 21, fontStyle = FontStyle.Bold };
            choiceStyle ??= new GUIStyle(buttonStyle) { fontSize = 17 };

            var full = new Rect(0, 0, Screen.width, Screen.height);
            Fill(full, Background);
            var safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            if (scale <= 0)
                return;
            var original = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x + (safe.width - Width * scale) / 2,
                Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));

            GUI.Label(new Rect(24, 15, 432, 49), "ECHO Scanner · Phòng 204", titleStyle);
            GUI.Label(new Rect(25, 67, 430, 29), modelVersion ?? "Kiểm thử nhận diện pin", subStyle);
            Fill(new Rect(48, 102, 384, 384), Card);
            if (ready)
                GUI.DrawTexture(new Rect(50, 104, 380, 380), preview, ScaleMode.StretchToFill, false);
            else
                GUI.Label(new Rect(83, 270, 320, 61), "Ô quét camera", bodyStyle);
            GUI.Label(new Rect(24, 499, 432, 51), cameraStatus, subStyle);

            GUI.Label(new Rect(24, 553, 432, 27), "Vật đang thử", subStyle);
            expectedIndex = GUI.SelectionGrid(new Rect(24, 582, 432, 74), expectedIndex, Choices, 4, choiceStyle);
            GUI.enabled = adapter != null && !permissionPending && !scanQueued && (ready || !cameraWanted);
            if (GUI.Button(new Rect(24, 669, 432, 52), ready ? "Quét" : "Bật camera", buttonStyle))
            {
                if (ready)
                    QueueScan();
                else
                    RequestCamera();
            }
            GUI.enabled = true;

            Fill(new Rect(24, 735, 432, 104), Card);
            if (result is Room204RecognitionObservation observation)
            {
                var readout = observation.ToReadout();
                bool accepted = observation.Payload.acceptedByModel;
                bodyStyle.normal.textColor = accepted ? Green : Orange;
                GUI.Label(new Rect(37, 743, 407, 29), accepted ? "Qua bước nhận diện" : "Chưa qua bước nhận diện", bodyStyle);
                bodyStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(37, 775, 407, 34), readout.Line, bodyStyle);
                GUI.Label(new Rect(37, 808, 407, 26), $"Inference {observation.InferenceMilliseconds:F1} ms", subStyle);
            }
            else
                GUI.Label(new Rect(37, 764, 407, 40), "Kết quả sẽ hiện sau khi quét.", subStyle);

            GUI.matrix = original;
        }

        private static void Fill(Rect area, Color color)
        {
            var style = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = style;
        }
    }
}
