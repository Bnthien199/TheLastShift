using NUnit.Framework;
using TheLastShift.Audio;

namespace TheLastShift.Tests
{
    public sealed class FootstepCadenceTests
    {
        static int Steps(FootstepCadence c, float speed, float seconds, bool grounded = true, float dt = 1f / 60)
        {
            int n = 0;
            for (float t = 0; t < seconds; t += dt) if (c.Advance(speed, dt, grounded)) n++;
            return n;
        }

        [Test]
        public void WalkingAndSprintingProduceExpectedRhythm()
        {
            // Đi bộ 3 m/s trong 4 s: 12 m / 1,6 m ≈ 7 bước (+ bước đầu sớm).
            Assert.That(Steps(new FootstepCadence(), 3f, 4f), Is.InRange(7, 8));
            // Chạy 5 m/s trong 4 s: 20 m / 1,9 m ≈ 10–11 bước, dày hơn đi bộ.
            Assert.That(Steps(new FootstepCadence(), 5f, 4f), Is.InRange(10, 11));
        }

        [Test]
        public void StandingStillOrAirborneIsSilent()
        {
            Assert.That(Steps(new FootstepCadence(), 0f, 3f), Is.EqualTo(0));
            Assert.That(Steps(new FootstepCadence(), .3f, 3f), Is.EqualTo(0));
            Assert.That(Steps(new FootstepCadence(), 3f, 3f, grounded: false), Is.EqualTo(0));
        }

        [Test]
        public void FirstStepComesQuicklyAndLongFrameDoesNotBurst()
        {
            var c = new FootstepCadence();
            Assert.That(Steps(c, 3f, .3f), Is.EqualTo(1)); // nửa sải chân 0,8 m sau ~0,27 s
            var hitch = new FootstepCadence();
            Assert.That(hitch.Advance(5f, 2f, true), Is.True);   // khung giật 2 s chỉ phát một bước
            Assert.That(hitch.Advance(5f, 1f / 60, true), Is.False);
        }

        [Test]
        public void StrideGrowsWithSpeed()
        {
            Assert.That(FootstepCadence.StrideFor(1f), Is.EqualTo(FootstepCadence.WalkStride));
            Assert.That(FootstepCadence.StrideFor(9f), Is.EqualTo(FootstepCadence.SprintStride));
            Assert.That(FootstepCadence.StrideFor(4f), Is.InRange(FootstepCadence.WalkStride, FootstepCadence.SprintStride));
        }
    }
}
