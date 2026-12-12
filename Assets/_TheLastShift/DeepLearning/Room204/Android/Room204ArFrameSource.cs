using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace TheLastShift.Room204.Android
{
    /// <summary>Copies a frame from the AR session already owned by Android ECHO Scanner.</summary>
    public sealed class Room204ArFrameSource : IDisposable
    {
        private const int Size = Room204RecognitionAdapter.InputSize;
        private readonly Color32[] pixels = new Color32[Size * Size];
        private NativeArray<byte> converted;
        private bool disposed;

        /// <summary>Call on the Unity thread with the same orientation as the Scanner's preview.</summary>
        public bool TrySubmitLatest(ARCameraManager camera, Room204RecognitionAdapter adapter, long leaseId,
            int clockwiseRotation, bool rowsStartAtTop = true, bool flipSourceVertically = false,
            bool flipUprightHorizontally = false)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(Room204ArFrameSource));
            if (camera == null)
                throw new ArgumentNullException(nameof(camera));
            if (adapter == null)
                throw new ArgumentNullException(nameof(adapter));

            return adapter.TrySubmitCapture(leaseId, () =>
            {
                if (!camera.TryAcquireLatestCpuImage(out var image))
                    return null;

                using (image)
                {
                    if (!image.FormatSupported(TextureFormat.RGBA32))
                        throw new NotSupportedException("The AR camera cannot convert this frame to RGBA32.");

                    int side = Math.Min(image.width, image.height) & ~1;
                    if (side < 2)
                        return null;

                    var parameters = new XRCpuImage.ConversionParams
                    {
                        inputRect = new RectInt(((image.width - side) / 2) & ~1, ((image.height - side) / 2) & ~1, side, side),
                        outputDimensions = new Vector2Int(Size, Size),
                        outputFormat = TextureFormat.RGBA32,
                        transformation = XRCpuImage.Transformation.None,
                    };

                    if (!converted.IsCreated)
                        converted = new NativeArray<byte>(Size * Size * 4, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                    unsafe
                    {
                        image.Convert(parameters, (IntPtr)converted.GetUnsafePtr(), converted.Length);
                    }
                    converted.Reinterpret<Color32>(1).CopyTo(pixels);
                    return new Room204ScannerFrame(pixels, Size, Size, clockwiseRotation, rowsStartAtTop,
                        flipSourceVertically, flipUprightHorizontally);
                }
            });
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            if (converted.IsCreated)
                converted.Dispose();
        }
    }
}
