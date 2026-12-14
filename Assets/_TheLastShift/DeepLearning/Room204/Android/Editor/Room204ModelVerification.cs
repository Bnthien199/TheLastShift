using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using TheLastShift.Progression;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEngine;

namespace TheLastShift.Room204.Android.Editor
{
    internal static class Room204ModelVerification
    {
        private const string AssetDirectory = "Assets/_TheLastShift/DeepLearning/Room204/Android/Models";
        private const string OnnxName = "room204_scanner.onnx";
        private const string ByteName = "room204_scanner.bytes";

        [Serializable]
        private sealed class CaseList
        {
            public GoldenCase[] cases;
        }

        [Serializable]
        private sealed class GoldenCase
        {
            public string file;
            public string expectedLabel;
            public string predictedClassId;
            public float confidence;
            public bool acceptedByModel;
            public string reasonCode;
        }

        [Serializable]
        private sealed class ManifestHash
        {
            public string modelVersion;
            public string sha256;
        }

        [Serializable]
        private sealed class Verification
        {
            public string unityVersion;
            public string modelVersion;
            public int goldenCases;
            public int goldenMatched;
            public float maximumAbsoluteScoreDifference;
            public bool rotatedGoldenMatched;
            public int benchmarkSamples;
            public double preprocessP50Ms;
            public double preprocessP95Ms;
            public double inferenceP50Ms;
            public double inferenceP95Ms;
        }

        public static void Run()
        {
            string modelDirectory = System.Environment.GetEnvironmentVariable("ROOM204_DL_MODEL_DIR");
            if (string.IsNullOrWhiteSpace(modelDirectory))
                throw new InvalidOperationException("Set ROOM204_DL_MODEL_DIR to the trained model folder.");

            string manifest = File.ReadAllText(Path.Combine(modelDirectory,"model_manifest.source.json"));
            var metadata = JsonUtility.FromJson<ManifestHash>(manifest);
            string onnx = Path.Combine(modelDirectory,OnnxName);
            if (metadata == null || metadata.sha256 != Hash(onnx) || !manifest.Contains("__RUNTIME_SHA256__"))
                throw new InvalidDataException("The source manifest does not match the supplied ONNX.");
            Directory.CreateDirectory(AssetDirectory);
            AssetDatabase.Refresh();

            string importPath = $"{AssetDirectory}/room204_scanner.temporary.onnx";
            if (File.Exists(importPath))
                throw new IOException("The temporary ONNX path is already in use.");
            string runtimePath = $"{AssetDirectory}/{ByteName}";
            string manifestPath = $"{AssetDirectory}/room204_model_manifest.json";
            try
            {
                File.Copy(onnx,importPath);
                AssetDatabase.ImportAsset(importPath,ImportAssetOptions.ForceSynchronousImport);
                var imported = AssetDatabase.LoadAssetAtPath<ModelAsset>(importPath);
                if (imported == null)
                    throw new InvalidOperationException("Sentis could not import MobileNetV2.");

                ModelWriter.Save(runtimePath,imported);
                AssetDatabase.ImportAsset(runtimePath,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                File.WriteAllText(manifestPath,manifest.Replace("__RUNTIME_SHA256__",Hash(runtimePath)));
                AssetDatabase.ImportAsset(manifestPath,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                using var adapter = new Room204RecognitionAdapter(
                    AssetDatabase.LoadAssetAtPath<TextAsset>(runtimePath),
                    AssetDatabase.LoadAssetAtPath<TextAsset>(manifestPath));
                var summary = Check(adapter,modelDirectory,metadata.modelVersion);
                File.Copy(runtimePath,Path.Combine(modelDirectory,ByteName),overwrite:true);
                File.Copy(manifestPath,Path.Combine(modelDirectory,"room204_model_manifest.json"),overwrite:true);
                File.WriteAllText(Path.Combine(modelDirectory,"unity_editor_check.json"),JsonUtility.ToJson(summary,true));
                Debug.Log($"ROOM204_DL_EDITOR_OK fixtures={summary.goldenMatched} rotation={summary.rotatedGoldenMatched} backend=CPU");
            }
            finally
            {
                AssetDatabase.DeleteAsset(importPath);
            }
        }

        private static Verification Check(Room204RecognitionAdapter adapter, string directory, string version)
        {
            var result = new Verification { unityVersion=Application.unityVersion, modelVersion=version };
            var fixtureDirectory = Path.Combine(directory,"golden");
            var cases = JsonUtility.FromJson<CaseList>(File.ReadAllText(Path.Combine(fixtureDirectory,"results.json"))).cases;
            if (cases == null || cases.Length < ScannerLabels.All.Count || !adapter.TryOpenLease(1))
                throw new InvalidDataException("The model golden test set is incomplete.");

            result.goldenCases = cases.Length;
            Color32[] positive = null;
            GoldenCase positiveExpected = null;
            bool aa = false, aaa = false, rejected = false;
            try
            {
                foreach (var item in cases)
                {
                    var pixels = LoadFixture(fixtureDirectory,item.file);
                    var frame = new Room204ScannerFrame(pixels,Room204RecognitionAdapter.InputSize,Room204RecognitionAdapter.InputSize);
                    var observed = Analyze(adapter,frame);
                    result.maximumAbsoluteScoreDifference = Mathf.Max(result.maximumAbsoluteScoreDifference,Verify(item,observed.Payload));
                    result.goldenMatched++;
                    if (observed.Payload.acceptedByModel)
                    {
                        aa |= item.expectedLabel == ScannerLabels.BatteryAA;
                        aaa |= item.expectedLabel == ScannerLabels.BatteryAAA;
                        positive ??= pixels;
                        positiveExpected ??= item;
                    }
                    else
                        rejected = true;

                    Debug.Log($"ROOM204_DL_GOLDEN file={item.file} {observed.ToBenchmarkLogLine()}");
                }
                if (!aa || !aaa || !rejected || positive == null)
                    throw new InvalidDataException("The fixture set must exercise both accepted battery types and rejection.");

                const int side=Room204RecognitionAdapter.InputSize;
                const int margin=12;
                int width=side+2*margin;
                var sideways=new Color32[width*side];
                for (int y=0; y<side; y++)
                for (int x=0; x<side; x++)
                    sideways[x*width+margin+side-1-y]=positive[y*side+x];
                var rotated=Analyze(adapter,new Room204ScannerFrame(sideways,width,side,90));
                Verify(positiveExpected,rotated.Payload);
                result.rotatedGoldenMatched=true;

                const int warmPasses=5;
                const int measuredPasses=30;
                var prep=new double[measuredPasses];
                var inference=new double[measuredPasses];
                var benchmark=new Room204ScannerFrame(positive,side,side);
                for (int i=-warmPasses;i<measuredPasses;i++)
                {
                    var timing=Analyze(adapter,benchmark);
                    if (i<0) continue;
                    prep[i]=timing.PreprocessMilliseconds;
                    inference[i]=timing.InferenceMilliseconds;
                }
                Array.Sort(prep);
                Array.Sort(inference);
                result.benchmarkSamples=measuredPasses;
                result.preprocessP50Ms=Quantile(prep,.50);
                result.preprocessP95Ms=Quantile(prep,.95);
                result.inferenceP50Ms=Quantile(inference,.50);
                result.inferenceP95Ms=Quantile(inference,.95);
            }
            finally
            {
                if (!adapter.RevokeLeaseAsync(1).GetAwaiter().GetResult())
                    throw new InvalidOperationException("The test lease did not drain.");
            }
            return result;
        }

        private static Room204RecognitionObservation Analyze(Room204RecognitionAdapter adapter, Room204ScannerFrame frame)
        {
            if (!adapter.TrySubmitFrame(1,frame) || !adapter.ProcessPendingFrame() || !adapter.TryTakeResult(1,out var outcome))
                throw new InvalidOperationException("The verification frame did not reach the model.");
            return outcome;
        }

        private static float Verify(GoldenCase item, Room204RecognitionPayload output)
        {
            float difference=Mathf.Abs(output.confidence-item.confidence);
            if (output.predictedClassId!=item.predictedClassId || output.acceptedByModel!=item.acceptedByModel ||
                (output.reasonCode??"")!=(item.reasonCode??"") || difference>.002f)
                throw new InvalidDataException($"{item.file}: expected {item.predictedClassId}/{item.confidence:F6}/{item.acceptedByModel}, got {output.predictedClassId}/{output.confidence:F6}/{output.acceptedByModel}.");
            return difference;
        }

        private static Color32[] LoadFixture(string path,string name)
        {
            if (Path.GetFileName(name)!=name)
                throw new InvalidDataException("Golden image names must be relative file names.");
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if (!ImageConversion.LoadImage(texture,File.ReadAllBytes(Path.Combine(path,name))) ||
                    texture.width!=Room204RecognitionAdapter.InputSize || texture.height!=texture.width)
                    throw new InvalidDataException("Expected a 224 x 224 verification image.");
                return texture.GetPixels32();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static double Quantile(double[] ordered,double p) => ordered[(int)Math.Ceiling(ordered.Length*p)-1];

        private static string Hash(string file)
        {
            using var stream=File.OpenRead(file);
            using var digest=SHA256.Create();
            return BitConverter.ToString(digest.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
    }
}
