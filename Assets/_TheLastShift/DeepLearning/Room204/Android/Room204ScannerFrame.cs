using System;
using UnityEngine;

namespace TheLastShift.Room204.Android
{
    public readonly struct Room204ScannerFrame
    {
        public readonly Color32[] Pixels;
        public readonly int Width;
        public readonly int Height;
        public readonly int ClockwiseRotation;
        public readonly bool RowsStartAtTop;
        public readonly bool FlipSourceVertically;
        public readonly bool FlipUprightHorizontally;

        public Room204ScannerFrame(Color32[] pixels, int width, int height, int clockwiseRotation = 0,
            bool rowsStartAtTop = false, bool flipSourceVertically = false, bool flipUprightHorizontally = false)
        {
            if (width < 1 || height < 1 || pixels == null || (long)width * height != pixels.Length)
                throw new ArgumentException("Expected tightly packed RGBA pixels matching the frame dimensions.");

            Pixels = pixels;
            Width = width;
            Height = height;
            ClockwiseRotation = ((clockwiseRotation % 360) + 360) % 360;
            if (ClockwiseRotation % 90 != 0)
                throw new ArgumentOutOfRangeException(nameof(clockwiseRotation), "Use a multiple of 90 degrees.");

            RowsStartAtTop = rowsStartAtTop;
            FlipSourceVertically = flipSourceVertically;
            FlipUprightHorizontally = flipUprightHorizontally;
        }

        /// <summary>Produces a centered upright square in Unity bottom-to-top row order.</summary>
        public void CopyUprightSquare(Color32[] destination, int size)
        {
            if (Pixels == null)
                throw new InvalidOperationException("A camera frame has not been supplied.");
            if (size < 1 || destination == null || (long)size * size != destination.Length ||
                ReferenceEquals(destination, Pixels))
                throw new ArgumentException("Expected a separate output buffer matching the square dimensions.");

            bool swapped = ClockwiseRotation == 90 || ClockwiseRotation == 270;
            int uprightWidth = swapped ? Height : Width;
            int uprightHeight = swapped ? Width : Height;
            int side = Math.Min(uprightWidth, uprightHeight);
            float step = (float)side / size;
            float xStart = (uprightWidth - side + step - 1f) * .5f;
            float yStart = (uprightHeight - side + step - 1f) * .5f;
            for (int row = 0; row < size; row++)
            {
                float y = yStart + row * step;
                for (int column = 0; column < size; column++)
                {
                    float x = xStart + column * step;
                    if (FlipUprightHorizontally)
                        x = uprightWidth - 1 - x;

                    destination[row * size + column] = ClockwiseRotation switch
                    {
                        90 => Sample(Width - 1 - y, x),
                        180 => Sample(Width - 1 - x, Height - 1 - y),
                        270 => Sample(y, Height - 1 - x),
                        _ => Sample(x, y),
                    };
                }
            }
        }

        private Color32 Sample(float x, float y)
        {
            if (RowsStartAtTop ^ FlipSourceVertically)
                y = Height - 1 - y;
            x = Math.Clamp(x, 0, Width - 1);
            y = Math.Clamp(y, 0, Height - 1);
            int x0 = (int)x;
            int y0 = (int)y;
            int x1 = Math.Min(x0 + 1, Width - 1);
            int y1 = Math.Min(y0 + 1, Height - 1);
            var firstRow = Color32.Lerp(Pixels[y0 * Width + x0], Pixels[y0 * Width + x1], x - x0);
            var secondRow = Color32.Lerp(Pixels[y1 * Width + x0], Pixels[y1 * Width + x1], x - x0);
            return Color32.Lerp(firstRow, secondRow, y - y0);
        }
    }
}
