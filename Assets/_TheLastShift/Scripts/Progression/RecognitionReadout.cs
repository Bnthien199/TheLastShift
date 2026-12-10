using System;

namespace TheLastShift.Progression
{
    public enum RecognitionVerdict { Accepted, BelowThreshold, NotPowerCell }

    // Cách hiển thị một kết quả nhận diện AI cho người chơi: dùng chung cho trạm 204 trên PC,
    // luồng Android và lớp phủ AR, để mọi màn hình nói cùng một con số.
    public readonly struct RecognitionReadout
    {
        public readonly string ClassId, ModelVersion;
        public readonly double Confidence;
        public readonly double? Threshold;
        public readonly RecognitionVerdict Verdict;

        public RecognitionReadout(string classId, double confidence, double? threshold, bool accepted, string modelVersion)
        {
            ClassId = classId;
            Confidence = double.IsNaN(confidence) ? 0 : Math.Max(0, Math.Min(1, confidence));
            Threshold = threshold.HasValue && !double.IsNaN(threshold.Value) ? Math.Max(0, Math.Min(1, threshold.Value)) : (double?)null;
            ModelVersion = modelVersion;
            Verdict = accepted ? RecognitionVerdict.Accepted
                : ScannerLabels.IsPowerCell(classId) ? RecognitionVerdict.BelowThreshold : RecognitionVerdict.NotPowerCell;
        }

        // Làm tròn xuống để 79,6% không hiện thành "80%" khi ngưỡng là 80% mà vẫn bị từ chối.
        public int Percent => (int)Math.Floor(Confidence * 100 + 1e-9);
        // Làm tròn lên để ngưỡng hiển thị không bao giờ thấp hơn ngưỡng thật.
        public int? ThresholdPercent => Threshold.HasValue ? (int)Math.Ceiling(Threshold.Value * 100 - 1e-9) : (int?)null;

        public string ObjectName
        {
            get
            {
                string name = ScannerLabels.DisplayName(ClassId);
                return name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);
            }
        }

        // Ví dụ: "Nhận diện: Pin AA – 87%".
        public string Line => "Nhận diện: " + ObjectName + " – " + Percent + "%";

        public string Detail
        {
            get
            {
                string limit = ThresholdPercent.HasValue ? "ngưỡng " + ThresholdPercent.Value + "%" : "ngưỡng của model";
                switch (Verdict)
                {
                    case RecognitionVerdict.Accepted:
                        return "Đạt " + limit + ". Hãy tự kiểm chứng chức năng trước khi dùng.";
                    case RecognitionVerdict.BelowThreshold:
                        // Điểm đủ cao nhưng model tự đánh dấu chưa chấp nhận (acceptedByModel = false).
                        if (Threshold.HasValue && Confidence >= Threshold.Value)
                            return "Model chưa xác nhận kết quả này. Xoay vật sang góc khác rồi thử lại.";
                        return "Dưới " + limit + ", AI chưa đủ chắc chắn. Đưa vật gần camera, đủ sáng rồi thử lại.";
                    default:
                        return "Không phải pin. Chọn vật thể có thể cấp điện cho tải.";
                }
            }
        }
    }
}
