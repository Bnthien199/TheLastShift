namespace TheLastShift.Audio
{
    // Nhịp bước chân theo quãng đường đi được, không theo thời gian: đứng yên thì im, chạy thì dày hơn.
    // Thuần C# để test trong EditMode.
    public sealed class FootstepCadence
    {
        public const float WalkStride = 1.6f;    // 3 m/s -> ~0,53 s/bước
        public const float SprintStride = 1.9f;  // 5 m/s -> ~0,38 s/bước
        public const float WalkSpeed = 3f, SprintSpeed = 5f;
        public const float MinimumSpeed = .4f;   // trượt nhẹ khi va tường không tính là bước

        float travelled;
        // Bước đầu tiên vang lên sau nửa sải chân, để vừa bấm đi là có tiếng.
        public void Reset() => travelled = WalkStride * .5f;
        public FootstepCadence() => Reset();

        public static float StrideFor(float speed)
        {
            float k = (speed - WalkSpeed) / (SprintSpeed - WalkSpeed);
            k = k < 0 ? 0 : k > 1 ? 1 : k;
            return WalkStride + (SprintStride - WalkStride) * k;
        }

        // Trả về true khi tới lúc phát một bước.
        public bool Advance(float horizontalSpeed, float deltaTime, bool grounded)
        {
            if (!grounded || horizontalSpeed < MinimumSpeed || deltaTime <= 0)
            {
                if (horizontalSpeed < MinimumSpeed) Reset();
                return false;
            }
            travelled += horizontalSpeed * deltaTime;
            float stride = StrideFor(horizontalSpeed);
            if (travelled < stride) return false;
            travelled -= stride;
            if (travelled > stride) travelled = 0; // khung hình giật dài không xả nhiều bước dồn
            return true;
        }
    }
}
