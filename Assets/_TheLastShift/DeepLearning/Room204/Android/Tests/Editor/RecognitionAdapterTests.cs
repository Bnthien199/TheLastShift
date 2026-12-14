using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TheLastShift.Room204.Android
{
    public sealed class RecognitionAdapterTests
    {
        [Test]
        public void LoadsReviewedRuntimeModelAndManifest()
        {
            var model = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_scanner.bytes");
            var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_TheLastShift/DeepLearning/Room204/Android/Models/room204_model_manifest.json");

            using var adapter = new Room204RecognitionAdapter(model, manifest);
        }

        [Test]
        public void CropRotationAndMirroringFollowTheFrameContract()
        {
            var pixels = Enumerable.Range(1, 8).Select(Red).ToArray();
            var upright = new Color32[4];
            new Room204ScannerFrame(pixels, 4, 2).CopyUprightSquare(upright, 2);
            Assert.That(upright.Select(pixel => pixel.r), Is.EqualTo(new byte[] { 2, 3, 6, 7 }));

            new Room204ScannerFrame(pixels, 4, 2, 90).CopyUprightSquare(upright, 2);
            Assert.That(upright.Select(pixel => pixel.r), Is.EqualTo(new byte[] { 3, 7, 2, 6 }));

            new Room204ScannerFrame(pixels, 4, 2, 270).CopyUprightSquare(upright, 2);
            Assert.That(upright.Select(pixel => pixel.r), Is.EqualTo(new byte[] { 6, 2, 7, 3 }));

            var topDown = pixels.Skip(4).Concat(pixels.Take(4)).ToArray();
            new Room204ScannerFrame(topDown, 4, 2, 90, rowsStartAtTop: true,
                flipUprightHorizontally: true).CopyUprightSquare(upright, 2);
            Assert.That(upright.Select(pixel => pixel.r), Is.EqualTo(new byte[] { 7, 3, 6, 2 }));

            new Room204ScannerFrame(topDown, 4, 2, flipSourceVertically: true).CopyUprightSquare(upright, 2);
            Assert.That(upright.Select(pixel => pixel.r), Is.EqualTo(new byte[] { 2, 3, 6, 7 }));
        }

        [Test]
        public void CopiesFrameAndPublishesOneResultForItsLease()
        {
            var backend = new Backend(pixels =>
            {
                Assert.That(pixels[0].r, Is.EqualTo(73));
                return Accepted();
            });
            using var adapter = new Room204RecognitionAdapter(backend);
            var input = new[] { Red(73) };
            var frame = new Room204ScannerFrame(input, 1, 1);
            Assert.That(adapter.TryOpenLease(1), Is.True);
            Assert.That(adapter.TrySubmitFrame(2, frame), Is.False);
            Assert.That(adapter.TrySubmitFrame(1, frame), Is.True);
            Assert.That(adapter.TrySubmitFrame(1, frame), Is.False);
            input[0] = Red(9);
            Assert.That(adapter.ProcessPendingFrame(), Is.True);
            Assert.That(adapter.TryTakeResult(2, out _), Is.False);
            Assert.That(adapter.TryTakeResult(1, out var result), Is.True);
            Assert.That(result.Payload.acceptedByModel, Is.True);
            Assert.That(result.Payload.predictedClassId, Is.EqualTo("battery_aa"));
            Assert.That(adapter.TryTakeResult(1, out _), Is.False);
        }

        [Test]
        public void RevokingClearsQueuedAndUnreadFrames()
        {
            var backend = new Backend(_ => Accepted());
            using var adapter = new Room204RecognitionAdapter(backend);
            var frame = new Room204ScannerFrame(new[] { Red(20) }, 1, 1);
            Assert.That(adapter.TryOpenLease(1), Is.True);
            Assert.That(adapter.TrySubmitFrame(1, frame), Is.True);
            Assert.That(adapter.RevokeLeaseAsync(1).Result, Is.True);
            Assert.That(adapter.ProcessPendingFrame(), Is.False);
            Assert.That(backend.Inferences, Is.Zero);
            Assert.That(adapter.TryOpenLease(1), Is.False);
            Assert.That(adapter.TryOpenLease(2), Is.True);
            Assert.That(adapter.RevokeLeaseAsync(1).Result, Is.False);
            Assert.That(adapter.TrySubmitFrame(2, frame), Is.True);
            Assert.That(adapter.ProcessPendingFrame(), Is.True);
            Assert.That(adapter.RevokeLeaseAsync(2).Result, Is.True);
            Assert.That(adapter.TryTakeResult(2, out _), Is.False);
        }

        [Test]
        public void RevokeWaitsForInFlightWorkAndDropsItsResult()
        {
            Task<bool> ack = null;
            Room204RecognitionAdapter adapter = null;
            var frame = new Room204ScannerFrame(new[] { Red(20) }, 1, 1);
            var backend = new Backend(_ =>
            {
                Task.Run(() =>
                {
                    ack = adapter.RevokeLeaseAsync(1);
                    Assert.That(ack.IsCompleted, Is.False);
                    Assert.That(adapter.TrySubmitFrame(1, frame), Is.False);
                    Assert.That(adapter.TryOpenLease(2), Is.False);
                }).GetAwaiter().GetResult();
                return Accepted();
            });
            using (adapter = new Room204RecognitionAdapter(backend))
            {
                Assert.That(adapter.TryOpenLease(1), Is.True);
                Assert.That(adapter.TrySubmitFrame(1, frame), Is.True);
                Assert.That(adapter.ProcessPendingFrame(), Is.True);
                Assert.That(ack.IsCompletedSuccessfully, Is.True);
                Assert.That(ack.Result, Is.True);
                Assert.That(adapter.TryTakeResult(1, out _), Is.False);
                Assert.That(adapter.TryOpenLease(2), Is.True);
            }
        }


        [Test]
        public void CaptureCallbackRunsOnlyForItsCurrentLease()
        {
            using var adapter = new Room204RecognitionAdapter(new Backend(_ => Accepted()));
            int captures = 0;
            Room204ScannerFrame? Capture()
            {
                captures++;
                return new Room204ScannerFrame(new[] { Red(25) }, 1, 1);
            }

            Assert.That(adapter.TryOpenLease(21), Is.True);
            Assert.That(adapter.TrySubmitCapture(20, Capture), Is.False);
            Assert.That(adapter.TrySubmitCapture(21, () => null), Is.False);
            Assert.That(adapter.TrySubmitCapture(21, Capture), Is.True);
            Assert.That(adapter.TrySubmitCapture(21, Capture), Is.False);
            Assert.That(adapter.RevokeLeaseAsync(21).Result, Is.True);
            Assert.That(adapter.TrySubmitCapture(21, Capture), Is.False);
            Assert.That(captures, Is.EqualTo(1));
            Assert.That(adapter.ProcessPendingFrame(), Is.False);
        }

        private static Room204RecognitionPayload Accepted() => new() {
            modelVersion = "test", predictedClassId = "battery_aa", confidence = .9f, acceptedByModel = true,
        };

        private static Color32 Red(int value) => new((byte)value, 0, 0, 255);

        private sealed class Backend : IRoom204RecognitionModel
        {
            private readonly Func<Color32[], Room204RecognitionPayload> recognize;
            public int Inferences { get; private set; }
            public float MinimumPowerConfidence => .8f;

            public Backend(Func<Color32[], Room204RecognitionPayload> recognize) => this.recognize = recognize;

            public Room204RecognitionPayload Recognize(Color32[] square)
            {
                Inferences++;
                return recognize(square);
            }

            public void Dispose() {}
        }
    }
}
