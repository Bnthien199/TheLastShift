using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vuforia;

namespace TheLastShift.EditorTools
{
    public static class EchoScannerVuforiaDeviceTestBuilder
    {
        const string Root = "Assets/_TheLastShift/AR/";
        const string ScenePath = Root + "Scenes/VuforiaRoom204DeviceTest.unity";
        const string MarkerPath = Root + "Art/EchoBenchMarker.png";
        const string ModelPath = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_scanner.bytes";
        const string ManifestPath = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_model_manifest.json";
        const string OutputPath = "Builds/VuforiaRoom204Test/VuforiaRoom204Test.apk";
        const string PackageId = "org.thelastshift.echo.vuforiatest";

        [MenuItem("The Last Shift/ECHO Scanner/Build Vuforia A14 recognition test")]
        public static void BuildVuforiaA14RecognitionTest()
        {
            ConfigureVuforia();
            CreateScene();
            BuildApk();
        }

        static void ConfigureVuforia()
        {
            string licenseKey = System.Environment.GetEnvironmentVariable("VUF_TEST_LICENSE_KEY");
            if (string.IsNullOrWhiteSpace(licenseKey))
                throw new InvalidOperationException("Vuforia license key is missing from the temporary build environment.");

            const string configurationPath = "Assets/Resources/VuforiaConfiguration.asset";
            var config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(configurationPath);
            if (config == null)
                throw new FileNotFoundException("Vuforia Resources configuration asset was not found.", configurationPath);
            config.DeviceTracker.ARCoreRequirementSetting = VuforiaConfiguration.DeviceTrackerConfiguration.ARCoreRequirement.DONT_USE;
            config.DeviceTracker.AutoImportArcoreSetting = false;
            config.DeviceTracker.AutoInitAndStartTracker = true;
            // Vuforia's nested configuration is a value wrapper; persist the serialized
            // root field explicitly so the player Resources asset receives the app key.
            var serializedConfig = new SerializedObject(config);
            var delayed = serializedConfig.FindProperty("vuforia.delayedInitialization");
            if (delayed != null) delayed.boolValue = true;
            var serializedLicense = serializedConfig.FindProperty("vuforia.vuforiaLicenseKey");
            if (serializedLicense == null)
                throw new InvalidOperationException("Vuforia license field was not found in the configuration asset.");
            serializedLicense.stringValue = licenseKey;
            serializedConfig.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            serializedConfig.Update();
            if (serializedConfig.FindProperty("vuforia.vuforiaLicenseKey").stringValue.Length == 0)
                throw new InvalidOperationException("Vuforia license key did not persist in the Resources configuration asset.");
            Debug.Log("Vuforia configured with an app license; ARCore requirement is DONT_USE.");
        }

        static void CreateScene()
        {
            var marker = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath);
            var runtimeModel = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
            var modelManifest = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            if (marker == null || runtimeModel == null || modelManifest == null)
                throw new FileNotFoundException("Marker or Room 204 Android model assets are missing.");
            if (!marker.isReadable)
                throw new InvalidOperationException("EchoBenchMarker.png must be readable for Vuforia's instant Image Target.");
            if (marker.width > 2048 || marker.height > 2048)
                throw new InvalidOperationException("Vuforia instant Image Targets require images no larger than 2048 x 2048.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildCamera();
            BuildOverlay(runtimeModel, modelManifest, marker);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Saved isolated Vuforia device test scene: " + ScenePath);
        }

        static void BuildCamera()
        {
            var cameraObject = new GameObject("Vuforia AR Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 2000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.depth = 1f;
            camera.allowHDR = false;
            cameraObject.AddComponent<VuforiaBehaviour>();
        }

        static void BuildOverlay(TextAsset runtimeModel, TextAsset modelManifest, Texture2D marker)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var root = new GameObject("VuforiaDeviceTestCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .5f;

            var panel = MakeRect("TestPanel", root.transform, new Vector2(1000, 520));
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
            panel.pivot = new Vector2(.5f, 0);
            panel.anchoredPosition = new Vector2(0, 36);
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.025f, .035f, .05f, .91f);

            MakeText("TestTitle", panel, "ECHO · VUFORIA + ROOM 204", 34,
                new Vector2(920, 60), new Vector2(0, 210), TextAnchor.MiddleCenter,
                new Color(1f, .84f, .36f));
            var status = MakeText("TestStatus", panel, "Đang nạp Vuforia và model nhận diện…", 28,
                new Vector2(920, 180), new Vector2(0, 80), TextAnchor.MiddleCenter, Color.white);
            var scanButton = MakeButton(panel, "ScanBattery", "QUÉT PIN AA / AAA", new Vector2(0, -100));
            MakeText("TestInstructions", panel,
                "In marker EchoBenchMarker 16 × 16 cm. Đặt phẳng, đủ sáng; chạm QUÉT PIN khi pin ở giữa camera.",
                22, new Vector2(900, 90), new Vector2(0, -208), TextAnchor.MiddleCenter,
                new Color(.78f, .82f, .88f));

            var controllerObject = new GameObject("Vuforia Room 204 Device Test");
            var controller = controllerObject.AddComponent<TheLastShift.AR.EchoScannerVuforiaDeviceTest>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("runtimeModel").objectReferenceValue = runtimeModel;
            serialized.FindProperty("modelManifest").objectReferenceValue = modelManifest;
            serialized.FindProperty("markerTexture").objectReferenceValue = marker;
            serialized.FindProperty("status").objectReferenceValue = status;
            serialized.FindProperty("scanButton").objectReferenceValue = scanButton;
            serialized.FindProperty("markerWidthMeters").floatValue = .16f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static RectTransform MakeRect(string name, Transform parent, Vector2 size)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            var rect = (RectTransform)gameObject.transform;
            rect.sizeDelta = size;
            return rect;
        }

        static Text MakeText(string name, Transform parent, string value, int fontSize, Vector2 size,
            Vector2 position, TextAnchor alignment, Color color)
        {
            var rect = MakeRect(name, parent, size);
            rect.anchoredPosition = position;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 position)
        {
            var rect = MakeRect(name, parent, new Vector2(720, 92));
            rect.anchoredPosition = position;
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(.78f, .18f, .2f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            MakeText("Label", rect, label, 30, new Vector2(690, 80), Vector2.zero,
                TextAnchor.MiddleCenter, Color.white);
            return button;
        }

        static void BuildApk()
        {
            var previousBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            var previousArchitectures = PlayerSettings.Android.targetArchitectures;
            var previousMinSdk = PlayerSettings.Android.minSdkVersion;
            var previousIdentifier = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            string outputPath = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

            try
            {
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development | BuildOptions.CompressWithLz4
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Android build failed: " + report.summary.result +
                                                        "; errors=" + report.summary.totalErrors);

                Debug.Log("Vuforia A14 device test APK built: " + outputPath +
                          " (" + report.summary.totalSize + " bytes)");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, previousIdentifier);
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, previousBackend);
                PlayerSettings.Android.targetArchitectures = previousArchitectures;
                PlayerSettings.Android.minSdkVersion = previousMinSdk;
                if (previousTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
