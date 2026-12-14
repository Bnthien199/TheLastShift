using System;
using System.Collections.Generic;

namespace TheLastShift.UI
{
    // Phần tính toán của bản đồ mini, không phụ thuộc Unity để test trong EditMode.
    public static class MinimapMath
    {
        // Tầng hiện tại: tầng cao nhất có cao độ sàn không vượt quá chân người chơi (cho phép lệch 0,6 m trên cầu thang).
        public static int FloorFor(float feetY, IReadOnlyList<float> floorBaseY)
        {
            if (floorBaseY == null || floorBaseY.Count == 0) return -1;
            int best = 0;
            for (int i = 1; i < floorBaseY.Count; i++)
                if (feetY + 0.6f >= floorBaseY[i] && floorBaseY[i] >= floorBaseY[best]) best = i;
            return best;
        }

        // Đổi tọa độ thế giới (x, z) sang pixel bản đồ. Trục z hướng lên trên ảnh.
        public static void WorldToMap(float x, float z, float minX, float minZ, float pixelsPerMeter,
            out float px, out float py)
        {
            px = (x - minX) * pixelsPerMeter;
            py = (z - minZ) * pixelsPerMeter;
        }

        // Tô hình chữ nhật thế giới [x0,x1]x[z0,z1] vào mảng pixel (gốc dưới-trái như Texture2D).
        public static void FillRect(uint[] pixels, int width, int height, float minX, float minZ, float pixelsPerMeter,
            float x0, float z0, float x1, float z1, uint color)
        {
            int ax = Clamp((int)Math.Floor((Math.Min(x0, x1) - minX) * pixelsPerMeter), width);
            int bx = Clamp((int)Math.Ceiling((Math.Max(x0, x1) - minX) * pixelsPerMeter), width);
            int ay = Clamp((int)Math.Floor((Math.Min(z0, z1) - minZ) * pixelsPerMeter), height);
            int by = Clamp((int)Math.Ceiling((Math.Max(z0, z1) - minZ) * pixelsPerMeter), height);
            if (bx == ax && bx < width) bx++;  // vật mỏng hơn một pixel vẫn hiện
            if (by == ay && by < height) by++;
            for (int y = ay; y < by; y++)
                for (int x = ax; x < bx; x++)
                    pixels[y * width + x] = color;
        }

        static int Clamp(int value, int size) => value < 0 ? 0 : value > size ? size : value;

        // "204 · Khôi phục thiết bị ECHO" -> "204". Trả null nếu mục tiêu không bắt đầu bằng số phòng.
        public static string ObjectiveRoom(string objective)
        {
            if (string.IsNullOrEmpty(objective) || objective.Length < 3) return null;
            for (int i = 0; i < 3; i++) if (objective[i] < '0' || objective[i] > '9') return null;
            if (objective.Length > 3 && char.IsDigit(objective[3])) return null;
            return objective.Substring(0, 3);
        }

        // "Room204_Control" -> "204"; "Floor02" -> null.
        public static string RoomNumber(string objectName)
        {
            if (objectName == null || !objectName.StartsWith("Room", StringComparison.Ordinal) || objectName.Length < 7) return null;
            string digits = objectName.Substring(4, 3);
            foreach (char c in digits) if (c < '0' || c > '9') return null;
            return objectName.Length == 7 || objectName[7] == '_' ? digits : null;
        }

        // Cao độ mặt sàn của một tầng: mặt phẳng mỏng có tổng diện tích lớn nhất (làm tròn 0,1 m).
        // Không dựa vào nhãn phòng vì tầng 3 không có RoomFloorLabel.
        public static float DominantHeight(IEnumerable<(float top, float area)> flats, float fallback)
        {
            var buckets = new Dictionary<int, float>();
            foreach (var (top, area) in flats)
            {
                int key = (int)Math.Round(top * 10);
                buckets.TryGetValue(key, out float sum);
                buckets[key] = sum + area;
            }
            int best = int.MinValue; float bestArea = 0;
            foreach (var kv in buckets)
                if (kv.Value > bestArea || kv.Value == bestArea && kv.Key < best) { best = kv.Key; bestArea = kv.Value; }
            return best == int.MinValue ? fallback : best / 10f;
        }

        // Vật thể thuộc tầng nào, theo đáy của nó: tầng cao nhất có sàn không cao hơn đáy vật quá 0,4 m.
        public static int FloorForObject(float minY, IReadOnlyList<float> floorBaseY)
        {
            int result = -1;
            if (floorBaseY == null) return result;
            for (int i = 0; i < floorBaseY.Count; i++)
                if (minY >= floorBaseY[i] - 0.4f && (result < 0 || floorBaseY[i] > floorBaseY[result])) result = i;
            return result;
        }

        static readonly Dictionary<string, string> RoomNames = new Dictionary<string, string>
        {
            ["Reception"] = "Lễ tân", ["Security"] = "An ninh", ["Archive"] = "Lưu trữ",
            ["Engineering"] = "Kỹ thuật", ["OldWard"] = "Khu cũ", ["PatientWard"] = "Phòng bệnh",
            ["Operating"] = "Phòng mổ", ["Laboratory"] = "Thí nghiệm", ["Control"] = "Điều khiển",
            ["Isolation"] = "Cách ly", ["EchoResearchLab"] = "Lab ECHO", ["Observation"] = "Quan sát",
            ["ExperimentChamber"] = "Thực nghiệm", ["RestrictedArchive"] = "Lưu trữ mật"
        };

        // "Room204_Control" -> "Điều khiển"; tên chưa có trong bảng thì tách chữ hoa: "Room306_ColdStorage" -> "Cold Storage".
        public static string RoomTitle(string objectName)
        {
            if (RoomNumber(objectName) == null || objectName.Length <= 8) return "";
            string key = objectName.Substring(8);
            if (RoomNames.TryGetValue(key, out string vi)) return vi;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < key.Length; i++)
            {
                if (i > 0 && char.IsUpper(key[i]) && !char.IsUpper(key[i - 1])) sb.Append(' ');
                sb.Append(key[i] == '_' ? ' ' : key[i]);
            }
            return sb.ToString();
        }

        // "Floor02" -> 1 (chỉ số tầng từ 0); tên khác -> -1.
        public static int FloorIndex(string objectName)
        {
            if (objectName == null || objectName.Length != 7 || !objectName.StartsWith("Floor0", StringComparison.Ordinal)) return -1;
            char c = objectName[6];
            return c >= '1' && c <= '9' ? c - '1' : -1;
        }
    }
}
