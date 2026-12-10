using System;
using UnityEngine;

namespace TheLastShift.AI
{
    public enum NoiseKind { Footstep, Sprint, Door, Document, Pickup, Keypad, Machine }

    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly NoiseKind Kind;
        public NoiseEvent(Vector3 position, float radius, NoiseKind kind) { Position = position; Radius = radius; Kind = kind; }
    }

    // Kênh tiếng động của bệnh viện: người chơi phát tiếng, quái vật cùng tầng nghe và đi tìm.
    public static class HospitalNoise
    {
        public const float FloorTolerance = 2.2f;   // một tầng cao 4 m
        public const float OccludedGain = 0.55f;    // tường hoặc cửa chắn giữa nguồn và tai
        public static event Action<NoiseEvent> Emitted;
        public static int EmittedCount { get; private set; }
        public static NoiseEvent Last { get; private set; }

        // Bán kính nghe thấy (m) cho từng loại tiếng.
        public static float RadiusOf(NoiseKind kind)
        {
            switch (kind)
            {
                case NoiseKind.Footstep: return 6f;
                case NoiseKind.Sprint: return 13f;
                case NoiseKind.Door: return 10f;
                case NoiseKind.Document: return 9f;
                case NoiseKind.Pickup: return 6f;
                case NoiseKind.Keypad: return 10f;
                case NoiseKind.Machine: return 30f;
                default: return 0f;
            }
        }

        public static void Emit(Vector3 position, NoiseKind kind) => Emit(position, RadiusOf(kind), kind);

        public static void Emit(Vector3 position, float radius, NoiseKind kind)
        {
            if (!(radius > 0) || float.IsInfinity(radius)) return;
            var noise = new NoiseEvent(position, radius, kind);
            Last = noise;
            EmittedCount++;
            Emitted?.Invoke(noise);
        }

        public static bool SameFloor(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < FloorTolerance;

        // Tai ở vị trí ear có nghe thấy tiếng này không (khoảng cách thẳng, giảm bán kính khi bị che).
        public static bool Audible(Vector3 ear, NoiseEvent noise, bool occluded)
        {
            if (!SameFloor(ear, noise.Position)) return false;
            float radius = occluded ? noise.Radius * OccludedGain : noise.Radius;
            var flat = noise.Position - ear; flat.y = 0;
            return flat.sqrMagnitude <= radius * radius;
        }

        // Tiếng bước chân theo tốc độ thật của người chơi; ngồi thì không phát tiếng.
        public static NoiseKind? FootstepFor(float speed, bool crouching, float sprintThreshold = 3.4f)
        {
            if (crouching || speed < 0.2f) return null;
            return speed >= sprintThreshold ? NoiseKind.Sprint : NoiseKind.Footstep;
        }
    }
}
