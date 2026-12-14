using System;
using System.Collections.Generic;

namespace TheLastShift.Progression
{
    // Bộ nhãn chốt ngày 10/12 cho model ECHO Scanner. Đồng bộ với docs/INTEGRATION_CONTRACT.md.
    // Thứ tự mảng All là thứ tự đầu ra (logit index) của model ONNX.
    public static class ScannerLabels
    {
        public const string BatteryAA = "battery_aa";
        public const string BatteryAAA = "battery_aaa";
        public const string Cable = "cable";
        public const string Key = "key";
        public const string PlasticCard = "plastic_card";
        public const string Flashlight = "flashlight";
        // Lớp nền: ảnh không chứa vật thể nào trong danh mục. Không bao giờ được chấp nhận.
        public const string Other = "other";

        public static readonly IReadOnlyList<string> All = Array.AsReadOnly(new[]
        {
            BatteryAA, BatteryAAA, Cable, Key, PlasticCard, Flashlight, Other
        });

        // Pin AA và AAA đều là pin 1,5 V, cùng mở khóa khoang nguồn của thiết bị ECHO.
        public static bool IsPowerCell(string id) => id == BatteryAA || id == BatteryAAA;

        public static bool IsKnown(string id) => id != null && ((IList<string>)All).Contains(id);

        public static string DisplayName(string id) => id switch
        {
            BatteryAA => "pin AA",
            BatteryAAA => "pin AAA",
            Cable => "dây điện / cáp USB",
            Key => "chìa khóa",
            PlasticCard => "thẻ nhựa",
            Flashlight => "đèn pin",
            _ => "vật thể chưa xác định"
        };
    }
}
