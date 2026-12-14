using NUnit.Framework;
using TheLastShift.UI;

namespace TheLastShift.Tests
{
    public sealed class MinimapMathTests
    {
        static readonly float[] Bases = { 0f, 4f, 7.9f };

        [TestCase(0.1f, 0)]
        [TestCase(3.2f, 0)]   // giữa cầu thang tầng 1-2, chưa tới chiếu nghỉ
        [TestCase(3.5f, 1)]
        [TestCase(4.05f, 1)]
        [TestCase(7.9f, 2)]
        [TestCase(-1f, 0)]
        public void FloorFollowsPlayerFeet(float feetY, int expected) =>
            Assert.That(MinimapMath.FloorFor(feetY, Bases), Is.EqualTo(expected));

        [Test]
        public void FloorForWithoutFloorsIsMinusOne() =>
            Assert.That(MinimapMath.FloorFor(1, new float[0]), Is.EqualTo(-1));

        [TestCase("204 · Khôi phục thiết bị ECHO tại bàn kỹ thuật.", "204")]
        [TestCase("101 · Tìm đèn pin.", "101")]
        [TestCase("Dùng trạm 301, thu chứng cứ 303 rồi ghép và xác minh.", null)]
        [TestCase("1408 là mật mã", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void ObjectiveRoomIsLeadingRoomNumber(string objective, string expected) =>
            Assert.That(MinimapMath.ObjectiveRoom(objective), Is.EqualTo(expected));

        [TestCase("Room204_Control", "204")]
        [TestCase("Room101", "101")]
        [TestCase("Room105Text", null)]
        [TestCase("Room101Sign", null)]
        [TestCase("RoomFloorLabel", null)]
        public void RoomNumberFromObjectName(string name, string expected) =>
            Assert.That(MinimapMath.RoomNumber(name), Is.EqualTo(expected));

        [TestCase("Floor01", 0)]
        [TestCase("Floor03", 2)]
        [TestCase("Floor03_Corridor", -1)]
        [TestCase("Floor00", -1)]
        [TestCase("Floor", -1)]
        public void FloorIndexFromObjectName(string name, int expected) =>
            Assert.That(MinimapMath.FloorIndex(name), Is.EqualTo(expected));

        [Test]
        public void DominantHeightPicksLargestFloorArea()
        {
            // Tầng 3: sàn chính ở 8 m, cầu thang nối từ tầng 2 (4 m) và bục máy nhỏ.
            var flats = new[] { (4.0f, 3f), (8.0f, 60f), (8.02f, 40f), (9.6f, 6f), (6.4f, 2f) };
            Assert.That(MinimapMath.DominantHeight(flats, -1), Is.EqualTo(8f).Within(.001f));
            Assert.That(MinimapMath.DominantHeight(new (float, float)[0], 3.5f), Is.EqualTo(3.5f));
        }

        [TestCase(-0.2f, 0)]
        [TestCase(2.5f, 0)]
        [TestCase(3.7f, 1)]
        [TestCase(7.7f, 2)]
        [TestCase(11f, 2)]
        [TestCase(-1f, -1)]
        public void ObjectsAreAssignedByTheirBottom(float minY, int expected) =>
            Assert.That(MinimapMath.FloorForObject(minY, Bases), Is.EqualTo(expected));

        [TestCase("Room204_Control", "Điều khiển")]
        [TestCase("Room301_EchoResearchLab", "Lab ECHO")]
        [TestCase("Room306_ColdStorage", "Cold Storage")]
        [TestCase("Room101", "")]
        [TestCase("Floor02", "")]
        public void RoomTitleIsVietnameseOrSplitWords(string name, string expected) =>
            Assert.That(MinimapMath.RoomTitle(name), Is.EqualTo(expected));

        [Test]
        public void FillRectClipsAndKeepsThinWallsVisible()
        {
            var pixels = new uint[10 * 10];
            // Tường dày 0,1 m ở 2 px/m vẫn chiếm một cột pixel.
            MinimapMath.FillRect(pixels, 10, 10, 0, 0, 2, 1.0f, 0f, 1.1f, 5f, 7);
            Assert.That(pixels[0 * 10 + 2], Is.EqualTo(7u));
            Assert.That(pixels[9 * 10 + 2], Is.EqualTo(7u));
            Assert.That(pixels[0 * 10 + 3], Is.EqualTo(0u));
            // Hình ngoài khung bị cắt, không ném lỗi.
            MinimapMath.FillRect(pixels, 10, 10, 0, 0, 2, -5f, -5f, 100f, 0.4f, 9);
            Assert.That(pixels[0], Is.EqualTo(9u));
            Assert.That(pixels[9], Is.EqualTo(9u));
            MinimapMath.WorldToMap(3, 1, -2, 0, 5, out float px, out float py);
            Assert.That(px, Is.EqualTo(25f)); Assert.That(py, Is.EqualTo(5f));
        }
    }
}
