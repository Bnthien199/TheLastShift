using NUnit.Framework;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class RecognitionReadoutTests
    {
        [Test]
        public void AcceptedBatteryShowsNameAndPercent()
        {
            var r = new RecognitionReadout("battery_aa", .874, .8, true, "echo-aa-v3");
            Assert.That(r.Line, Is.EqualTo("Nhận diện: Pin AA – 87%"));
            Assert.That(r.Verdict, Is.EqualTo(RecognitionVerdict.Accepted));
            Assert.That(r.Detail.StartsWith("Đạt ngưỡng 80%"), Is.True, r.Detail);
        }

        [Test]
        public void JustBelowThresholdNeverDisplaysAsReachingIt()
        {
            // 79,6% bị từ chối với ngưỡng 80%: không được hiện "80%".
            var r = new RecognitionReadout("battery_aaa", .796, .8, false, "m");
            Assert.That(r.Percent, Is.EqualTo(79));
            Assert.That(r.ThresholdPercent, Is.EqualTo(80));
            Assert.That(r.Line, Is.EqualTo("Nhận diện: Pin AAA – 79%"));
            Assert.That(r.Verdict, Is.EqualTo(RecognitionVerdict.BelowThreshold));
            Assert.That(r.Detail.StartsWith("Dưới ngưỡng 80%"), Is.True, r.Detail);
        }

        [Test]
        public void ThresholdIsRoundedUp()
        {
            var r = new RecognitionReadout("battery_aa", .5, .755, false, "m");
            Assert.That(r.ThresholdPercent, Is.EqualTo(76));
            Assert.That(new RecognitionReadout("battery_aa", .5, .8, false, "m").ThresholdPercent, Is.EqualTo(80));
        }

        [Test]
        public void HighScoreRejectedByModelExplainsWhy()
        {
            var r = new RecognitionReadout("battery_aa", .93, .8, false, "m");
            Assert.That(r.Verdict, Is.EqualTo(RecognitionVerdict.BelowThreshold));
            Assert.That(r.Detail.StartsWith("Model chưa xác nhận"), Is.True, r.Detail);
        }

        [TestCase("cable", "Nhận diện: Dây điện / cáp USB – 91%")]
        [TestCase("key", "Nhận diện: Chìa khóa – 91%")]
        [TestCase("other", "Nhận diện: Vật thể chưa xác định – 91%")]
        public void OtherObjectsAreNotPowerCells(string label, string line)
        {
            var r = new RecognitionReadout(label, .91, .8, false, "m");
            Assert.That(r.Line, Is.EqualTo(line));
            Assert.That(r.Verdict, Is.EqualTo(RecognitionVerdict.NotPowerCell));
            Assert.That(r.Detail.StartsWith("Không phải pin"), Is.True, r.Detail);
        }

        [TestCase(-0.2, 0)]
        [TestCase(1.4, 100)]
        [TestCase(double.NaN, 0)]
        [TestCase(1.0, 100)]
        public void ConfidenceIsClamped(double confidence, int percent) =>
            Assert.That(new RecognitionReadout("battery_aa", confidence, .8, false, "m").Percent, Is.EqualTo(percent));

        [Test]
        public void UnknownThresholdStillReadable()
        {
            var r = new RecognitionReadout("battery_aa", .88, null, true, "m");
            Assert.That(r.ThresholdPercent, Is.Null);
            Assert.That(r.Detail.StartsWith("Đạt ngưỡng của model"), Is.True, r.Detail);
        }
    }
}
