using System;
using System.Collections.Generic;

namespace TheLastShift.Progression
{
    // Thẻ giải thích kiến thức hiện sau khi người chơi giải xong một câu đố.
    public sealed class ExplanationCard
    {
        public string Id { get; }
        public string Trigger { get; }      // fact trong MissionRun kích hoạt thẻ
        public string Criterion { get; }    // tiêu chí đánh giá liên quan (STEM-01, LOG-01, ...)
        public int Order { get; }
        public string Title { get; }
        public string WhatYouDid { get; }
        public string Concept { get; }
        public string RealWorld { get; }
        internal ExplanationCard(int order, string id, string trigger, string criterion, string title,
            string did, string concept, string realWorld)
        {
            Order = order; Id = id; Trigger = trigger; Criterion = criterion; Title = title;
            WhatYouDid = did; Concept = concept; RealWorld = realWorld;
        }
    }

    public static class ExplanationCatalog
    {
        private static readonly ExplanationCard[] cards =
        {
            new ExplanationCard(0, "fuse_branches", "power_restored", "STEM-01",
                "Cầu chì và mạch nhánh",
                "Bạn ngắt tủ điện trước khi thao tác, lắp F01 vào nhánh đèn, F02 vào nhánh điều khiển, đóng nắp rồi khởi động máy phát.",
                "Cầu chì là một đoạn dây mảnh mắc nối tiếp với tải. Khi dòng điện vượt mức cho phép, dây nóng chảy và làm hở mạch để bảo vệ thiết bị. Mỗi nhánh có cầu chì riêng nên sự cố ở nhánh này không làm mất điện cả tủ. Máy phát biến cơ năng thành điện năng nhờ hiện tượng cảm ứng điện từ.",
                "Aptomat (CB) trong nhà làm đúng việc của cầu chì nhưng bật lại được. Thợ điện luôn ngắt nguồn trước khi sửa chữa."),
            new ExplanationCard(1, "date_code", "keypad_solved", "LOG-01",
                "Trích xuất dữ liệu và định dạng",
                "Bạn lấy ngày sự cố 14/08 trong hồ sơ 201 và đổi thành mã 1408 theo quy tắc ngày rồi tháng.",
                "Cùng một dữ liệu có thể được viết theo nhiều định dạng. Máy chỉ chấp nhận đúng quy tắc đã định: mỗi trường có độ dài cố định, thiếu chữ số thì thêm số 0 ở đầu (8 thành 08). Đúng thông tin nhưng sai định dạng vẫn là sai.",
                "Máy tính thường lưu ngày theo chuẩn ISO 8601 (2026-08-14). Biểu mẫu ngân hàng hay mã PIN cũng kiểm tra độ dài và định dạng."),
            new ExplanationCard(2, "closed_circuit", "device_restored", "STEM-02 · STEM-03",
                "Mạch kín và cực của pin",
                "Bạn chọn pin làm nguồn (không phải cáp), lắp đúng cực, nối dây cấp từ nguồn vào tải, dây hồi từ tải về nguồn rồi đóng công tắc.",
                "Dòng điện chỉ chạy khi có một vòng kín: nguồn, dây cấp, tải, dây hồi rồi quay về nguồn. Công tắc mở hay một dây bị tuột đều làm hở mạch. Pin có cực dương (+) và cực âm (−); lắp ngược thì thiết bị không chạy, thậm chí hỏng. Pin AA và AAA cùng 1,5 V, chỉ khác kích thước và dung lượng.",
                "Đèn pin, điều khiển TV hay đồ chơi đều có khoang pin đánh dấu + và −, và một công tắc để đóng ngắt mạch."),
            new ExplanationCard(3, "ai_confidence", "recognition_accepted", "AI-01 · AI-02",
                "AI nhận diện và độ tin cậy",
                "Mô hình trên điện thoại nhận diện vật thể, rồi bạn kiểm chứng lại bằng phép thử chức năng trước khi dùng kết quả.",
                "Mô hình phân loại ảnh trả về một nhãn kèm độ tin cậy, đó là một xác suất chứ không phải sự chắc chắn. Ánh sáng, góc chụp hay hai vật giống nhau (pin AA và AAA) đều có thể làm AI sai dù độ tin cậy cao. Vì vậy con người cần kiểm chứng bằng một cách độc lập trước khi hành động.",
                "Xe tự lái, phần mềm đọc phim X-quang hay bộ lọc thư rác đều cần ngưỡng tin cậy và người giám sát khi kết quả không chắc."),
            new ExplanationCard(4, "independent_sources", "analysis_verified", "LOG-02",
                "Đối chiếu hai nguồn độc lập",
                "Bạn ghép lời kể lặp lại của Subject 017 với nhãn chu kỳ trên đai giường 303 để xác minh sự việc.",
                "Một nguồn đơn lẻ có thể sai, thiếu hoặc thiên lệch. Kết luận đáng tin hơn khi hai nguồn độc lập, ở đây là lời kể và vật chứng, cùng chỉ về một hướng. Nếu hai nguồn mâu thuẫn, cần tìm thêm bằng chứng trước khi kết luận.",
                "Nhà báo kiểm chứng tin qua ít nhất hai nguồn. Bác sĩ đối chiếu triệu chứng bệnh nhân kể với kết quả xét nghiệm."),
        };

        public static IReadOnlyList<ExplanationCard> All => cards;

        public static ExplanationCard ForTrigger(string fact)
        {
            if (string.IsNullOrEmpty(fact)) return null;
            foreach (var card in cards) if (card.Trigger == fact) return card;
            return null;
        }
    }

    // Hàng đợi thẻ: mỗi thẻ chỉ hiện một lần, nhiều thẻ cùng lúc thì theo thứ tự bài học.
    public sealed class ExplanationQueue
    {
        private readonly List<ExplanationCard> pending = new List<ExplanationCard>();
        private readonly HashSet<string> offered = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> seen = new List<string>();
        private bool showing;
        public int Count => pending.Count;
        public ExplanationCard Current => pending.Count > 0 ? pending[0] : null;
        public IReadOnlyList<string> Seen => seen;

        public bool Offer(string fact)
        {
            var card = ExplanationCatalog.ForTrigger(fact);
            if (card == null || !offered.Add(card.Id)) return false;
            int index = pending.Count, lowest = showing ? 1 : 0;
            // Không chen lên trước thẻ đang hiển thị.
            while (index > lowest && pending[index - 1].Order > card.Order) index--;
            pending.Insert(index, card);
            return true;
        }

        public void MarkShowing() { if (pending.Count > 0) showing = true; }

        public ExplanationCard Advance()
        {
            if (pending.Count == 0) return null;
            seen.Add(pending[0].Id);
            pending.RemoveAt(0);
            showing = false;
            return Current;
        }
    }
}
