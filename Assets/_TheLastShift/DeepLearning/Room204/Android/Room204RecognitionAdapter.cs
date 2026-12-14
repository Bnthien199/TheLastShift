using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using TheLastShift.Progression;
using UnityEngine;

namespace TheLastShift.Room204.Android
{
    [Serializable]
    public struct Room204RecognitionPayload
    {
        public string modelVersion;
        public string predictedClassId;
        public float confidence;
        public bool acceptedByModel;
        public string reasonCode;
    }

    public readonly struct Room204RecognitionObservation
    {
        public readonly Room204RecognitionPayload Payload;
        public readonly double PreprocessMilliseconds;
        public readonly double InferenceMilliseconds;

        public readonly float MinimumPowerConfidence;

        internal Room204RecognitionObservation(Room204RecognitionPayload payload, double preprocessMs, double inferenceMs,
            float minimumPowerConfidence)
        {
            Payload = payload;
            PreprocessMilliseconds = preprocessMs;
            InferenceMilliseconds = inferenceMs;
            MinimumPowerConfidence = minimumPowerConfidence;
        }

        public RecognitionReadout ToReadout() => new(Payload.predictedClassId, Payload.confidence,
            MinimumPowerConfidence, Payload.acceptedByModel, Payload.modelVersion);

        public string ToBenchmarkLogLine() => FormattableString.Invariant(
            $"ROOM204_DL model={Payload.modelVersion} class={Payload.predictedClassId} accepted={Payload.acceptedByModel} score={Payload.confidence:F6} preprocess_ms={PreprocessMilliseconds:F3} inference_ms={InferenceMilliseconds:F3}");
    }

    public sealed class Room204RecognitionAdapter : IDisposable
    {
        public const int InputSize = 224;
        private static readonly Task<bool> InvalidLease = Task.FromResult(false);
        private readonly object gate = new();
        private readonly IRoom204RecognitionModel classifier;
        private readonly int unityThread;
        private readonly Color32[] square = new Color32[InputSize * InputSize];
        private long lastLease;
        private long activeLease;
        private TaskCompletionSource<bool> drain;
        private bool disposed;
        private bool pending;
        private bool processing;
        private bool completed;
        private double preprocessMs;
        private Room204RecognitionObservation outcome;

        /// <summary>Create and dispose on the Unity thread. The host owns the camera and these asset references.</summary>
        public Room204RecognitionAdapter(TextAsset runtimeModel, TextAsset modelManifest)
            : this(new Room204AndroidModel(runtimeModel, modelManifest))
        {
        }

        internal Room204RecognitionAdapter(IRoom204RecognitionModel classifier)
        {
            this.classifier = classifier ?? throw new ArgumentNullException(nameof(classifier));
            unityThread = Thread.CurrentThread.ManagedThreadId;
        }

        /// <summary>The scanner supplies increasing positive IDs, one for each new recognition lease.</summary>
        public bool TryOpenLease(long leaseId)
        {
            lock (gate)
            {
                if (disposed || activeLease != 0 || processing || leaseId <= lastLease)
                    return false;

                lastLease = activeLease = leaseId;
                drain = null;
                return true;
            }
        }

        /// <summary>Copies the frame before returning. One observation can be pending or unread at a time.</summary>
        public bool TrySubmitFrame(long leaseId, Room204ScannerFrame frame)
        {
            lock (gate)
            {
                if (!CanSubmit(leaseId))
                    return false;

                long start = Stopwatch.GetTimestamp();
                frame.CopyUprightSquare(square, InputSize);
                preprocessMs = MillisecondsSince(start);
                pending = true;
                return true;
            }
        }

        internal bool TrySubmitCapture(long leaseId, Func<Room204ScannerFrame?> capture)
        {
            RequireUnityThread();
            lock (gate)
            {
                if (!CanSubmit(leaseId))
                    return false;

                long start = Stopwatch.GetTimestamp();
                if (capture() is not Room204ScannerFrame frame)
                    return false;

                frame.CopyUprightSquare(square, InputSize);
                preprocessMs = MillisecondsSince(start);
                pending = true;
                return true;
            }
        }

        private bool CanSubmit(long leaseId) =>
            !disposed && leaseId != 0 && activeLease == leaseId && !pending && !processing && !completed;

        /// <summary>Called by Android Scanner on the Unity thread. Inference and readback finish before this returns.</summary>
        public bool ProcessPendingFrame()
        {
            RequireUnityThread();
            long leaseId;
            lock (gate)
            {
                if (disposed || !pending)
                    return false;

                leaseId = activeLease;
                pending = false;
                processing = true;
            }

            bool succeeded = false;
            Room204RecognitionObservation observation = default;
            try
            {
                long start = Stopwatch.GetTimestamp();
                observation = new Room204RecognitionObservation(
                    classifier.Recognize(square), preprocessMs, MillisecondsSince(start), classifier.MinimumPowerConfidence);
                succeeded = true;
                return true;
            }
            finally
            {
                lock (gate)
                {
                    if (succeeded && activeLease == leaseId)
                    {
                        outcome = observation;
                        completed = true;
                    }

                    processing = false;
                    drain?.TrySetResult(true);
                }
            }
        }

        /// <summary>The Scanner consumes results on the Unity thread while it still owns the matching phase and lease.</summary>
        public bool TryTakeResult(long leaseId, out Room204RecognitionObservation observation)
        {
            RequireUnityThread();
            lock (gate)
            {
                if (disposed || leaseId == 0 || activeLease != leaseId || !completed)
                {
                    observation = default;
                    return false;
                }

                observation = outcome;
                outcome = default;
                completed = false;
                return true;
            }
        }

        /// <summary>Returns true after this lease stops accepting frames and inference/readback have drained.</summary>
        public Task<bool> RevokeLeaseAsync(long leaseId)
        {
            lock (gate)
            {
                if (disposed || leaseId == 0 || leaseId != lastLease)
                    return InvalidLease;
                if (drain != null)
                    return drain.Task;

                activeLease = 0;
                pending = false;
                completed = false;
                outcome = default;
                drain = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                if (!processing)
                    drain.TrySetResult(true);
                return drain.Task;
            }
        }

        public void Dispose()
        {
            RequireUnityThread();
            lock (gate)
            {
                if (disposed)
                    return;
                if (processing)
                    throw new InvalidOperationException("Wait for the current lease to drain before disposing the model.");

                disposed = true;
                activeLease = 0;
                pending = false;
                completed = false;
                outcome = default;
            }

            classifier.Dispose();
        }

        private static double MillisecondsSince(long start) =>
            (Stopwatch.GetTimestamp() - start) * (1000d / Stopwatch.Frequency);

        private void RequireUnityThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != unityThread)
                throw new InvalidOperationException("Room 204 inference must run on the Unity thread.");
        }
    }
}
