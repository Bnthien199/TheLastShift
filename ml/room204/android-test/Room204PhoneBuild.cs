using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TheLastShift.Room204.Android;
using TheLastShift.Room204.DeviceTest;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

internal static class Room204PhoneBuild
{
    private const string ModelFolder = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models";
    private const string ScenePath = "Assets/Room204DeviceTest/Room204DeviceTest.unity";

    public static void Build()
    {
        string output = System.Environment.GetEnvironmentVariable("ROOM204_APK_PATH");
        if (string.IsNullOrWhiteSpace(output) || !Path.IsPathFullyQualified(output) || Path.GetExtension(output) != ".apk")
            throw new ArgumentException("Set ROOM204_APK_PATH to the absolute path of an output APK.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Launch Unity batch mode with -buildTarget Android.");

        var model = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ModelFolder}/room204_scanner.bytes");
        var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>($"{ModelFolder}/room204_model_manifest.json");
        // Validate the model and manifest before serializing the scene.
        using (new Room204RecognitionAdapter(model, manifest)) { }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var background = new GameObject("Background").AddComponent<Camera>();
        background.clearFlags = CameraClearFlags.SolidColor;
        background.backgroundColor = new Color(.035f, .067f, .10f);
        background.cullingMask = 0;
        var test = new GameObject("Room 204 device test").AddComponent<Room204PhoneTest>();
        using (var fields = new SerializedObject(test))
        {
            fields.FindProperty("model").objectReferenceValue = model;
            fields.FindProperty("manifest").objectReferenceValue = manifest;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new IOException("The Android test scene could not be saved.");

        PlayerSettings.companyName = "The Last Shift";
        PlayerSettings.productName = "ECHO Scanner 204 Test";
        PlayerSettings.bundleVersion = "1.1.1";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thelastshift.room204test");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.bundleVersionCode = 12;
        PlayerSettings.Android.useCustomKeystore = false;
        EditorUserBuildSettings.buildAppBundle = false;
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(Path.GetDirectoryName(output));

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = BuildTarget.Android,
            locationPathName = output,
            options = BuildOptions.StrictMode,
        });
        if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
            throw new InvalidOperationException($"Android test build failed: {report.summary.result}.");

        Debug.Log($"ROOM204_ANDROID_BUILD_OK bytes={report.summary.totalSize} build={report.summary.totalTime.TotalSeconds:F1}s");
    }
}

public sealed class Room204OfflineManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "com.thelastshift.room204test")
            return;

        string manifestPath = Path.Combine(Directory.GetParent(unityLibrary).FullName,
            "launcher", "src", "main", "AndroidManifest.xml");
        XNamespace android = "http://schemas.android.com/apk/res/android";
        XNamespace tools = "http://schemas.android.com/tools";
        const string internet = "android.permission.INTERNET";
        var manifest = XDocument.Load(manifestPath);
        var root = manifest.Root ?? throw new InvalidDataException("Missing launcher manifest element.");
        foreach (var entry in root.Elements("uses-permission").Where(p => (string)p.Attribute(android + "name") == internet).ToArray())
            entry.Remove();

        root.Add(new XElement("uses-permission", new XAttribute(android + "name", internet),
            new XAttribute(tools + "node", "remove")));
        manifest.Save(manifestPath);
    }
}
