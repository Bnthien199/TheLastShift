using System.Collections.Generic;

namespace TheLastShift.Progression
{
    public sealed class JournalRecord
    {
        public readonly string Id, Gate, Source, Title, Body;
        public readonly MissionStage Mission;
        public readonly bool Knowledge;
        internal JournalRecord(string id,string gate,MissionStage mission,string source,string title,string body,bool knowledge)
        { Id=id; Gate=gate; Mission=mission; Source=source; Title=title; Body=body; Knowledge=knowledge; }
        public bool Available(MissionRun run,bool sheet,bool bench)
        {
            if(run==null) return false;
            switch(Gate)
            {
                case "sheet": return sheet;
                case "bench": return bench;
                case "stage04": return run.Done(MissionStage.Investigation);
                default: return run.Has(Gate);
            }
        }
    }

    public static class JournalCatalog
    {
        public static readonly IReadOnlyList<JournalRecord> Records=System.Array.AsReadOnly(new JournalRecord[]{
            new JournalRecord("shift","security_shift_101",MissionStage.NightShift,"101 · Quầy tiếp nhận","","",false),
            new JournalRecord("f01","fuse_01",MissionStage.PowerFailure,"103 · Kho hồ sơ","","",false),
            new JournalRecord("f02","fuse_02",MissionStage.PowerFailure,"104 · Kỹ thuật","","",false),
            new JournalRecord("maintenance","sheet",MissionStage.PowerFailure,"104 · Nắp tủ","Phiếu bảo trì","Ngắt tủ trước khi lắp. F01 cấp nhánh đèn, F02 cấp nhánh điều khiển. Lắp đủ hai nhánh rồi đóng nắp.",false),
            new JournalRecord("patient","patient_echo_017",MissionStage.Investigation,"201 · Hồ sơ bệnh nhân","","",false),
            new JournalRecord("format","patient_echo_017",MissionStage.Investigation,"201 · Hồ sơ bệnh nhân","Quy ước DDMM","Bộ đọc ghép hai chữ số ngày rồi hai chữ số tháng của sự cố.",false),
            new JournalRecord("device","bench",MissionStage.Recovery,"204 · Bàn kỹ thuật","Phiếu thiết bị ECHO","Khoang nguồn dùng pin AA. Cực + hướng về tiếp điểm đồng. Nối P tới IN, OUT tới R. Đóng công tắc rồi kiểm tra thiết bị.",false),
            new JournalRecord("station","station_used",MissionStage.Subject017,"301 · Trạm nghiên cứu","Dữ liệu ECHO-017","Hồ sơ ghi lời kể về ca trực đêm lặp lại. Nhật ký thí nghiệm yêu cầu một nguồn độc lập ở 303.",false),
            new JournalRecord("optional","observation_302",MissionStage.Subject017,"302 · Sổ quan sát","Ghi chú quan sát","Phân biệt ký ức được kể lại với dấu vết trên thiết bị.",false),
            new JournalRecord("bed","evidence_303",MissionStage.Subject017,"303 · Giường thí nghiệm","Nhãn chu kỳ","Đai giường mang nhãn chu kỳ ECHO-017.",false),
            new JournalRecord("ward","echo_research_105",MissionStage.PowerFailure,"105 · Hồ sơ nghiên cứu","","",false),
            new JournalRecord("photo","photograph_017",MissionStage.Escape,"205 · Ảnh hiện trường","","",false),
            new JournalRecord("details","security_shift_101",MissionStage.NightShift,"Tham khảo · Suy luận","Đọc dữ kiện","Xác định ai ghi thông tin, sự việc diễn ra ở đâu và chi tiết nào liên quan tới việc đang làm.",true),
            new JournalRecord("fuses","sheet",MissionStage.PowerFailure,"Tham khảo · STEM","Bảo vệ từng nhánh","Cầu chì bảo vệ nhánh mạch khi dòng vượt mức. Đối chiếu ký hiệu nhánh trước khi lắp.",true),
            new JournalRecord("dates","patient_echo_017",MissionStage.Investigation,"Tham khảo · Suy luận","Chọn trường dữ liệu","Ngày sự cố và năm lập hồ sơ là các trường khác nhau. DDMM giữ cả số 0 ở đầu ngày hoặc tháng.",true),
            new JournalRecord("source","bench",MissionStage.Recovery,"Tham khảo · STEM","Nguồn và cực tính","Pin tạo chênh lệch điện thế giữa hai cực. Với tải phân cực, lắp đúng chiều là một điều kiện để thiết bị hoạt động.",true),
            new JournalRecord("closed","bench",MissionStage.Recovery,"Tham khảo · STEM","Mạch điện kín","Dây cấp, tải, dây hồi và công tắc tạo thành đường dẫn. Một tiếp điểm bị ngắt sẽ làm hở mạch.",true),
            new JournalRecord("literacy","stage04",MissionStage.Recovery,"Tham khảo · AI Literacy","Nhận diện và xác minh","Nhãn dự đoán và độ tin cậy chỉ là gợi ý. Góc nhìn hoặc ánh sáng có thể gây nhận sai; kết quả unknown cần được kiểm tra lại. Đối chiếu chức năng cấp nguồn độc lập trước khi kết luận.",true),
            new JournalRecord("win","windows_bench_completed",MissionStage.Recovery,"Thực hành · Windows","Kiểm tra linh kiện","Đã hoàn thành phép thử mạch trên bàn Windows. Lượt thao tác này xác minh chức năng qua mạch; nhận diện bằng camera và AR chưa được thực hiện ở bàn này.",true),
            new JournalRecord("recognition","recognition_accepted",MissionStage.Recovery,"Thực hành · Nhận diện","Kết quả nhận diện","Mô-đun nhận diện đã trả kết quả được chấp nhận trong lượt hiện tại.",true),
            new JournalRecord("ar","ar_circuit_verified",MissionStage.Recovery,"Đã xác minh · AR","Mạch AR","Mô-đun AR đã gửi kết quả xác minh mạch hợp lệ.",true),
            new JournalRecord("sources","station_used",MissionStage.Subject017,"Tham khảo · Suy luận","Đối chiếu nguồn","Lời kể và vật chứng được thu độc lập. Tìm chi tiết chung trước khi ghép hai nguồn.",true),
            new JournalRecord("verified","analysis_verified",MissionStage.Subject017,"Đã xác minh · Suy luận","Xác minh kết luận","Trạm đã xác nhận mối liên hệ giữa lời kể lặp lại và nhãn chu kỳ trên đai giường.",true),
        });
    }
}
