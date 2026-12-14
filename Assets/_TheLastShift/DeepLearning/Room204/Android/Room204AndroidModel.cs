using System;
using System.IO;
using System.Security.Cryptography;
using TheLastShift.Progression;
using Unity.InferenceEngine;
using UnityEngine;

namespace TheLastShift.Room204.Android
{
    internal interface IRoom204RecognitionModel : IDisposable
    {
        float MinimumPowerConfidence { get; }
        Room204RecognitionPayload Recognize(Color32[] square);
    }

    internal sealed class Room204AndroidModel : IRoom204RecognitionModel
    {
        private readonly Worker worker;
        private readonly ModelInfo model;
        private readonly float[] pixels = new float[Room204RecognitionAdapter.InputSize * Room204RecognitionAdapter.InputSize * 3];

        [Serializable]
        private sealed class ModelInfo
        {
            public string modelVersion;
            public string runtimeSha256;
            public string[] classIndexOrder;
            public float batteryAaMinConfidence;
            public float minPowerMargin;
            public float minPowerMass;
            public float minMeanLuma;
            public float minLumaContrast;
            public int centerCropSize;
            public float centerCropBlend;
        }

        public float MinimumPowerConfidence => model.batteryAaMinConfidence;

        public Room204AndroidModel(TextAsset runtimeModel, TextAsset modelManifest)
        {
            if (runtimeModel == null || modelManifest == null)
                throw new ArgumentException("Assign the Room 204 model and its matching manifest.");

            model = JsonUtility.FromJson<ModelInfo>(modelManifest.text);
            if (model == null || string.IsNullOrWhiteSpace(model.modelVersion) || model.modelVersion.Length > 80 ||
                model.classIndexOrder == null || model.classIndexOrder.Length != ScannerLabels.All.Count ||
                !IsScore(model.batteryAaMinConfidence) || model.batteryAaMinConfidence <= 0f ||
                !IsScore(model.minPowerMargin) || !IsScore(model.minPowerMass) ||
                !(model.minMeanLuma > 0f && model.minMeanLuma <= 255f) ||
                !(model.minLumaContrast > 0f && model.minLumaContrast <= 127.5f) ||
                !IsScore(model.centerCropBlend) || (model.centerCropBlend > 0f &&
                (model.centerCropSize < 2 || model.centerCropSize >= Room204RecognitionAdapter.InputSize ||
                 model.centerCropSize % 2 != 0)))
                throw new InvalidDataException("The Room 204 model manifest is invalid.");

            for (int index = 0; index < ScannerLabels.All.Count; index++)
                if (model.classIndexOrder[index] != ScannerLabels.All[index])
                    throw new InvalidDataException("The model class order must match ScannerLabels.All.");

            byte[] bytes = runtimeModel.bytes;
            using var sha256 = SHA256.Create();
            string hash = BitConverter.ToString(sha256.ComputeHash(bytes)).Replace("-", "");
            if (!string.Equals(hash, model.runtimeSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The runtime model and manifest hashes differ.");

            using var stream = new MemoryStream(bytes, writable: false);
            worker = new Worker(ModelLoader.Load(stream), BackendType.CPU);
        }

        public Room204RecognitionPayload Recognize(Color32[] square)
        {
            const int size = Room204RecognitionAdapter.InputSize;
            double sum = 0, squares = 0;
            for (int row = 0; row < size; row++)
            for (int column = 0; column < size; column++)
            {
                var color = square[(size - 1 - row) * size + column];
                int index = (row * size + column) * 3;
                pixels[index] = color.r;
                pixels[index + 1] = color.g;
                pixels[index + 2] = color.b;
                double luma = color.r * .2126 + color.g * .7152 + color.b * .0722;
                sum += luma;
                squares += luma * luma;
            }

            double mean = sum / square.Length;
            double contrast = Math.Sqrt(Math.Max(0, squares / square.Length - mean * mean));
            if (mean < model.minMeanLuma || contrast < model.minLumaContrast)
                return Result(ScannerLabels.Other, 0f, false, "CONFIDENCE_LOW");

            var scores = Infer();
            if (model.centerCropBlend > 0f)
            {
                LoadCenterView(square, model.centerCropSize);
                var center = Infer();
                for (int index = 0; index < scores.Length; index++)
                    scores[index] = scores[index] * (1f - model.centerCropBlend) + center[index] * model.centerCropBlend;
            }

            int top = 0;
            float best = -1f, bestNonPower = -1f;
            float powerMass = 0f;
            for (int index = 0; index < scores.Length; index++)
            {
                float score = scores[index];
                if (!IsScore(score))
                    throw new InvalidDataException("A model score is outside the expected [0,1] range.");
                if (score > best)
                {
                    best = score;
                    top = index;
                }
                if (ScannerLabels.IsPowerCell(ScannerLabels.All[index]))
                    powerMass += score;
                else if (score > bestNonPower)
                    bestNonPower = score;
            }

            string label = ScannerLabels.All[top];
            if (label == ScannerLabels.Other)
                return Result(label, best, false, "CONFIDENCE_LOW");
            if (!ScannerLabels.IsPowerCell(label))
                return Result(label, best, false, "WRONG_OBJECT");
            float powerScore = model.minPowerMass > 0f ? powerMass : best;
            if (best < MinimumPowerConfidence || powerScore < model.minPowerMass ||
                powerScore - bestNonPower < model.minPowerMargin)
                return Result(label, best, false, "CONFIDENCE_LOW");
            return Result(label, best, true, null);
        }

        private float[] Infer()
        {
            const int size = Room204RecognitionAdapter.InputSize;
            using var input = new Tensor<float>(new TensorShape(1, size, size, 3), pixels);
            worker.Schedule(input);
            if (worker.PeekOutput() is not Tensor<float> output)
                throw new InvalidDataException("The Scanner model must produce float scores.");
            using var snapshot = (Tensor<float>)output.ReadbackAndClone();
            var scores = snapshot.DownloadToArray();
            if (scores.Length != ScannerLabels.All.Count)
                throw new InvalidDataException("Unexpected Scanner model output size.");
            return scores;
        }

        private void LoadCenterView(Color32[] square, int cropSize)
        {
            const int size = Room204RecognitionAdapter.InputSize;
            int offset = (size - cropSize) / 2;
            int index = 0;
            for (int row = 0; row < size; row++)
            {
                int inputRow = offset + (2 * row + 1) * cropSize / (2 * size);
                int origin = (size - 1 - inputRow) * size;
                for (int column = 0; column < size; column++)
                {
                    int inputColumn = offset + (2 * column + 1) * cropSize / (2 * size);
                    var color = square[origin + inputColumn];
                    pixels[index++] = color.r;
                    pixels[index++] = color.g;
                    pixels[index++] = color.b;
                }
            }
        }

        private Room204RecognitionPayload Result(string classId, float score, bool accepted, string reason) => new()
        {
            modelVersion = model.modelVersion,
            predictedClassId = classId,
            confidence = score,
            acceptedByModel = accepted,
            reasonCode = reason,
        };

        private static bool IsScore(float value) => value >= 0f && value <= 1f;

        public void Dispose() => worker.Dispose();
    }
}
