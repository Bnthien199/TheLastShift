using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vuforia;
using TheLastShift.AR;

namespace TheLastShift.EditorTools
{
    /// <summary>Builds the ECHO Scanner Android scene on Vuforia. ARCore / AR Foundation are not used by this scene.</summary>
    public static class EchoScannerSceneBuilder
    {
        const string Root = "Assets/_TheLastShift/AR/";
        const string ScenePath = Root + "Scenes/EchoScanner.unity";
        const string MarkerPath = Root + "Art/EchoBenchMarker.png";
        const string ProfilePath = Root + "BuildProfiles/EchoScannerAndroid.asset";
        const string VuforiaConfigurationPath = "Assets/Resources/VuforiaConfiguration.asset";
        const string RuntimeModelPath = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_scanner.bytes";
        const string ModelManifestPath = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_model_manifest.json";

        [MenuItem("The Last Shift/ECHO Scanner/Create isolated AR scene and profile")]
        public static void Create()
        {
            EnsureFolder(Root + "Scenes");
            EnsureFolder(Root + "BuildProfiles");
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath) == null) throw new InvalidOperationException("Marker PNG missing: " + MarkerPath);
            ConfigureMarkerImport();
            AssetDatabase.ImportAsset(MarkerPath, ImportAssetOptions.ForceUpdate);
            Texture2D markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath);
            if (!markerTexture.isReadable) throw new InvalidOperationException("EchoBenchMarker.png must be readable for Vuforia's runtime Image Target.");
            ConfigureVuforia();

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            BuildScene(scene, markerTexture);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
            CreateAndroidProfile();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ECHO Scanner Vuforia scene created. Build profile is isolated from the project's global scene list.");
        }

        const string ApkPath = "Builds/EchoScanner/ECHO-Scanner-204.apk";
        const string PackageId = "com.thelastshift.scanner";

        /// <summary>Builds the Vuforia Scanner as a development APK (ARM64, Android 10+) and restores the Android player settings afterwards.</summary>
        [MenuItem("The Last Shift/ECHO Scanner/Build ECHO Scanner APK")]
        public static void BuildApk()
        {
            if (!System.IO.File.Exists(ScenePath)) Create();
            ConfigureVuforia();
            AssetDatabase.SaveAssets();
            var android = NamedBuildTarget.Android;
            string previousId = PlayerSettings.GetApplicationIdentifier(android);
            var previousBackend = PlayerSettings.GetScriptingBackend(android);
            var previousArchitectures = PlayerSettings.Android.targetArchitectures;
            var previousMinSdk = PlayerSettings.Android.minSdkVersion;
            var previousOrientation = PlayerSettings.defaultInterfaceOrientation;
            string output = System.IO.Path.GetFullPath(ApkPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, PackageId);
                PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                // Vuforia's video background breaks on rotation; the Scanner app is portrait-only.
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
                    PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("ECHO Scanner APK build failed: " + report.summary.result + ", errors=" + report.summary.totalErrors);
                Debug.Log("ECHO Scanner APK built: " + output + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, previousId);
                PlayerSettings.SetScriptingBackend(android, previousBackend);
                PlayerSettings.Android.targetArchitectures = previousArchitectures;
                PlayerSettings.Android.minSdkVersion = previousMinSdk;
                PlayerSettings.defaultInterfaceOrientation = previousOrientation;
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Vuforia must not ask for ARCore. A license key may be supplied through VUFORIA_LICENSE_KEY instead of being typed in the asset.</summary>
        static void ConfigureVuforia()
        {
            var config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(VuforiaConfigurationPath);
            if (config == null)
            {
                Debug.LogWarning("Vuforia configuration asset not found at " + VuforiaConfigurationPath + ". Open Vuforia Engine configuration once to create it.");
                return;
            }
            config.DeviceTracker.ARCoreRequirementSetting = VuforiaConfiguration.DeviceTrackerConfiguration.ARCoreRequirement.DONT_USE;
            config.DeviceTracker.AutoImportArcoreSetting = false;
            config.DeviceTracker.AutoInitAndStartTracker = true;
            var serialized = new SerializedObject(config);
            // Only the Scanner scenes call VuforiaApplication.Initialize(); the PC game must not start Vuforia.
            var delayed = serialized.FindProperty("vuforia.delayedInitialization");
            if (delayed != null) delayed.boolValue = true;
            var license = serialized.FindProperty("vuforia.vuforiaLicenseKey");
            string fromEnvironment = System.Environment.GetEnvironmentVariable("VUFORIA_LICENSE_KEY");
            if (license != null && !string.IsNullOrWhiteSpace(fromEnvironment)) license.stringValue = fromEnvironment.Trim();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            if (license == null || string.IsNullOrWhiteSpace(license.stringValue))
                Debug.LogWarning("Vuforia license key is empty. Add it in Vuforia Engine configuration (or VUFORIA_LICENSE_KEY) before building the APK.");
        }

        static void BuildScene(Scene scene, Texture2D markerTexture)
        {
            var cameraObject = new GameObject("Vuforia AR Camera", typeof(Camera), typeof(AudioListener));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 2000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = false;
            cameraObject.AddComponent<VuforiaBehaviour>();

            var app = new GameObject("ECHO Scanner App");
            SceneManager.MoveGameObjectToScene(app, scene);
            var pairing = app.AddComponent<EchoScannerQrPairing>();
            var controller = app.AddComponent<EchoScannerAppController>();
            var controllerObject = new SerializedObject(controller);
            controllerObject.FindProperty("qrPairing").objectReferenceValue = pairing;
            controllerObject.FindProperty("arCamera").objectReferenceValue = camera;
            controllerObject.FindProperty("markerTexture").objectReferenceValue = markerTexture;
            controllerObject.FindProperty("markerWidthMeters").floatValue = .16f;
            controllerObject.FindProperty("runtimeModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(RuntimeModelPath);
            controllerObject.FindProperty("modelManifest").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelManifestPath);
            controllerObject.FindProperty("extraClockwiseRotation").intValue = 0;
            controllerObject.ApplyModifiedPropertiesWithoutUndo();

            var lightObject = new GameObject("Directional Light", typeof(Light));
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void ConfigureMarkerImport()
        {
            var importer = AssetImporter.GetAtPath(MarkerPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        static void CreateAndroidProfile()
        {
            var installed = BuildProfile.GetInstalledPlatformModules();
            var android = installed.FirstOrDefault(p => p.displayName.StartsWith("Android", StringComparison.OrdinalIgnoreCase));
            if (android.platformGuid.Equals(default(GUID)))
            {
                Debug.LogWarning("Android Build Support is not installed. The scene is ready; install Android Build Support to create its isolated profile.");
                return;
            }
            var profile = BuildProfile.GetBuildProfileAtPath(ProfilePath);
            if (profile == null) profile = BuildProfile.CreateBuildProfile(android.platformGuid, "ECHO Scanner Android");
            if (profile == null) throw new InvalidOperationException("Unity could not create the Android Build Profile.");
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            string currentPath = AssetDatabase.GetAssetPath(profile);
            if (string.IsNullOrEmpty(currentPath)) AssetDatabase.CreateAsset(profile, ProfilePath);
            else if (!string.Equals(currentPath, ProfilePath, StringComparison.OrdinalIgnoreCase) &&
                     AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath) == null)
                AssetDatabase.MoveAsset(currentPath, ProfilePath);
            EditorUtility.SetDirty(profile);
            Debug.Log("ECHO Scanner Android profile scenes: " + string.Join(", ", profile.scenes.Select(s => s.path)));
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
