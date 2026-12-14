using System.Collections.Generic;

namespace TheLastShift.Progression
{
    public sealed class HintEntry
    {
        public MissionStage Mission { get; }
        public string ObjectiveId { get; }
        private readonly string[] levels;
        internal HintEntry(MissionStage mission, string objective, params string[] levels)
        { Mission = mission; ObjectiveId = objective; this.levels = levels; }
        public string Content(int level) => level >= 1 && level <= 3 ? levels[level - 1] : "";
        public string HintId(int level) => Mission + "/" + ObjectiveId + "/" + level;
    }

    public static class SmartHintCatalog
    {
        private static readonly Dictionary<string,HintEntry> entries = new Dictionary<string,HintEntry>
        {
            { "shift", new HintEntry(MissionStage.NightShift, "shift", "Kiểm tra thông tin nhận ca ở quầy.", "Thông báo trực ghi nhiệm vụ đầu tiên của bạn.", "Đọc thông báo ca trực ở phòng 101.") },
            { "torch", new HintEntry(MissionStage.NightShift, "torch", "Tìm cách tự chiếu sáng ở khu tiếp nhận.", "Dụng cụ cầm tay ở 101 sẽ giúp bạn kiểm tra các phòng mất điện.", "Nhặt đèn pin trong phòng 101.") },
            { "card", new HintEntry(MissionStage.PowerFailure, "card", "Kiểm tra khu an ninh.", "Nhân viên an ninh giữ quyền tiếp cận khu kỹ thuật.", "Lấy thẻ an ninh ở 102.") },
            { "f01", new HintEntry(MissionStage.PowerFailure, "f01", "Tìm linh kiện đầu tiên trong kho hồ sơ.", "Dãy phòng trước khu kỹ thuật còn một cầu chì rời.", "Thu cầu chì F01 ở 103.") },
            { "f02", new HintEntry(MissionStage.PowerFailure, "f02", "Kiểm tra khu kỹ thuật.", "Cầu chì còn thiếu ở gần nơi phân phối điện.", "Thu cầu chì F02 ở 104.") },
            { "sheet", new HintEntry(MissionStage.PowerFailure, "sheet", "Kiểm tra mặt trong nắp tủ điện.", "Phiếu bảo trì cho biết thứ tự an toàn và chức năng từng nhánh.", "Mở hộp cầu chì 104 và chọn đọc phiếu bảo trì.") },
            { "isolate", new HintEntry(MissionStage.PowerFailure, "isolate", "Xem điều kiện an toàn trên phiếu.", "Phải cách ly tủ trước khi lắp linh kiện.", "Chọn kiểm tra và ngắt tủ điện.") },
            { "lamp", new HintEntry(MissionStage.PowerFailure, "lamp", "Kiểm tra nhánh đèn còn trống.", "Đối chiếu số trên cầu chì với ký hiệu nhánh chiếu sáng.", "Cầm F01 rồi chọn khe đèn.") },
            { "control", new HintEntry(MissionStage.PowerFailure, "control", "Kiểm tra nhánh điều khiển.", "Mạch điều khiển có cầu chì riêng ghi trên phiếu.", "Cầm F02 rồi chọn khe điều khiển.") },
            { "seal", new HintEntry(MissionStage.PowerFailure, "seal", "Kiểm tra nắp tủ sau khi lắp.", "Hai nhánh đủ cầu chì mới cho phép đóng tủ.", "Chọn kiểm tra và đóng nắp tại 104.") },
            { "generator", new HintEntry(MissionStage.PowerFailure, "generator", "Lắng nghe máy phát ở khu kỹ thuật.", "Tủ đã an toàn nhưng máy phát cần được khởi động tại chỗ.", "Rời tủ và tương tác với máy phát 104.") },
            { "file", new HintEntry(MissionStage.Investigation, "file", "Tìm nguồn thông tin ở khu bệnh nhân.", "Bộ đọc chỉ chấp nhận dữ liệu từ hồ sơ đã đọc.", "Tại 201, tương tác và đọc hồ sơ bệnh nhân.") },
            { "date", new HintEntry(MissionStage.Investigation, "date", "Kiểm tra thời điểm sự cố trong hồ sơ.", "Bộ đọc yêu cầu ngày rồi tháng, mỗi trường hai chữ số.", "Ở 203, chọn trích ngày và tháng sự cố. 14/08 cho mã 1408.") },
            { "code", new HintEntry(MissionStage.Investigation, "code", "Kiểm tra thứ tự chữ số trên màn hình.", "Giữ số 0 đứng trước tháng có một chữ số.", "Nhập 1408 rồi xác nhận trên bàn phím.") },
            { "bench", new HintEntry(MissionStage.Recovery, "bench", "Kiểm tra thiết bị ECHO.", "Cần khôi phục mạch thiết bị để trạm 301 nhận quyền.", "Mở bàn sửa chữa tại 204.") },
            { "component", new HintEntry(MissionStage.Recovery, "component", "Tìm vật có thể cấp điện.", "Khoang có hai tiếp điểm cho linh kiện lưu trữ năng lượng.", "Chọn pin AA hoặc AAA.") },
            { "fit", new HintEntry(MissionStage.Recovery, "fit", "So chức năng linh kiện với khoang.", "Cổng dữ liệu không cấp năng lượng cho thiết bị.", "Lắp pin vào khoang nguồn.") },
            { "open", new HintEntry(MissionStage.Recovery, "open", "Kiểm tra công tắc trước khi sửa dây hoặc pin.", "Công tắc đóng sẽ khóa việc chỉnh mạch.", "Mở công tắc rồi chỉnh phần còn thiếu.") },
            { "polarity", new HintEntry(MissionStage.Recovery, "polarity", "Nhìn hai đầu pin.", "Đầu có dấu cộng phải tiếp xúc đúng miếng kim loại.", "Đảo pin để cực dương hướng về tiếp điểm đồng.") },
            { "supply", new HintEntry(MissionStage.Recovery, "supply", "Kiểm tra dây cấp.", "Dây cấp đi từ nguồn đến đầu vào của tải.", "Cầm dây P và chọn cọc IN.") },
            { "returnlead", new HintEntry(MissionStage.Recovery, "returnlead", "Tìm đường hồi của tải.", "Dòng điện cần đường về sau khi ra khỏi tải.", "Cầm dây OUT và chọn cọc R.") },
            { "switch", new HintEntry(MissionStage.Recovery, "switch", "Kiểm tra công tắc của mạch.", "Cả hai dây đã có đường dẫn nhưng mạch vẫn hở.", "Đóng công tắc sau khi nối đủ hai dây.") },
            { "test", new HintEntry(MissionStage.Recovery, "test", "Quan sát đèn kiểm tra.", "Trạm chỉ được cấp quyền sau phép thử thiết bị.", "Chọn Kiểm tra thiết bị ở 204.") },
            { "scanner", new HintEntry(MissionStage.Recovery, "scanner", "Kiểm tra trạng thái Scanner.", "Theo dõi hướng dẫn hiện tại ở trạm 204.", "Hoàn thành bước đang chờ trên PC hoặc Scanner.") },
            { "android", new HintEntry(MissionStage.Recovery, "android", "Trạm đang chờ mô-đun nhận diện và AR.", "Phiên bản này chưa cung cấp dữ liệu nhận diện vật thể, chức năng hay marker.", "Trên Android, chờ mô-đun gửi kết quả nhận diện và xác minh mạch. Có thể dùng tuyến bàn sửa chữa khi chơi bản Windows.") },
            { "station", new HintEntry(MissionStage.Subject017, "station", "Kiểm tra trạm đã được cấp quyền.", "Tra đúng mã bệnh nhân để truy xuất lời kể độc lập với vật chứng.", "Dùng trạm 301, chọn hồ sơ ECHO-017.") },
            { "bed", new HintEntry(MissionStage.Subject017, "bed", "Tìm dấu tích vật lý ở khu thí nghiệm.", "Lời kể cần được đối chiếu với dấu vết trên thiết bị giữ bệnh nhân.", "Tương tác với đai giường ở 303 để thu nhãn chu kỳ.") },
            { "compare", new HintEntry(MissionStage.Subject017, "compare", "Đối chiếu hai nguồn tại trạm.", "Chọn lời kể mô tả hiện tượng lặp lại, rồi tìm vật chứng cùng chủ đề.", "Ở 301, truy xuất ECHO-017, chọn đối chiếu rồi chọn lời kể lặp lại của 017.") },
            { "verify", new HintEntry(MissionStage.Subject017, "verify", "Kiểm tra nguồn vật chứng đã chọn.", "Dấu chu kỳ trên đai giữ liên quan trực tiếp tới lời kể lặp lại.", "Ghép lời kể lặp lại với nhãn chu kỳ trên đai giường 303.") },
            { "unlock", new HintEntry(MissionStage.Escape, "unlock", "Kiểm tra phản hồi của console.", "Kết quả phân tích đã cho phép vận hành khóa cách ly.", "Dùng console 204 để mở phòng 205.") },
            { "key", new HintEntry(MissionStage.Escape, "key", "Kiểm tra khu cách ly vừa mở.", "Vật dụng trong phòng giúp mở lối ra tầng một.", "Nhặt chìa khóa thoát hiểm tại 205.") },
            { "exit", new HintEntry(MissionStage.Escape, "exit", "Tìm đường về tầng tiếp nhận.", "Chìa khóa vừa lấy dành cho cửa ra chính.", "Quay về cửa chính 101 và dùng chìa để thoát.") },
            { "ending", new HintEntry(MissionStage.FinalReport, "ending", "Ca trực đã hoàn tất.", "Theo dõi đoạn kết ECHO đến phần danh đề.", "Có thể đến Credits bằng Bỏ qua, sau đó chọn xem lại hoặc về menu.") },
        };

        public static HintEntry Resolve(MissionRun run, FuseBoxController fuse = null, RepairCircuit circuit = null,
            bool enteringCode = false, bool comparingTrace = false)
        {
            if (run == null) return null;
            string key = NextObjective(run, fuse, circuit, enteringCode, comparingTrace);
            return key == null ? null : entries[key];
        }

        private static string NextObjective(MissionRun r, FuseBoxController f, RepairCircuit c, bool keypad, bool trace)
        {
            if (!r.Done(MissionStage.NightShift)) return r.Has("security_shift_101") ? "torch" : "shift";
            if (!r.Done(MissionStage.PowerFailure))
            {
                if (!r.Has("security_keycard")) return "card";
                if (!r.Has("fuse_01")) return "f01";
                if (!r.Has("fuse_02")) return "f02";
                if (f == null || !f.MaintenanceRead) return "sheet";
                if (!f.Isolated) return "isolate";
                if (!f.IsInstalled("fuse_01")) return "lamp";
                if (!f.IsInstalled("fuse_02")) return "control";
                return f.Sealed ? "generator" : "seal";
            }
            if (!r.Done(MissionStage.Investigation))
                return !r.Has("patient_echo_017") ? "file" : keypad ? "code" : "date";
            if (!r.Done(MissionStage.Recovery))
            {
                if (r.Mode == RecoveryMode.AndroidTechnology) return "android";
                if (r.Mode == RecoveryMode.PCScanner && c == null) return "scanner";
                if (c == null) return "bench";
                if (!ScannerLabels.IsPowerCell(c.Component)) return "component";
                if (!c.InSupplyBay) return "fit";
                if (c.Closed && (!c.PositiveAligned || !c.SupplyLead || !c.ReturnLead)) return "open";
                if (!c.PositiveAligned) return "polarity";
                if (!c.SupplyLead) return "supply";
                if (!c.ReturnLead) return "returnlead";
                return c.Closed ? "test" : "switch";
            }
            if (!r.Done(MissionStage.Subject017))
            {
                if (!r.Has("station_used")) return "station";
                if (!r.Has("evidence_303")) return "bed";
                return trace ? "verify" : "compare";
            }
            if (!r.Done(MissionStage.Escape))
                return !r.Has("isolation_unlocked") ? "unlock" : r.Has("escape_key") ? "exit" : "key";
            return r.Has("ending_started") ? "ending" : null;
        }
    }
}
