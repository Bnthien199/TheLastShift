namespace TheLastShift.Progression
{
    // A polarized indicator is the load. Opening the switch makes the circuit safe to edit.
    public sealed class RepairCircuit
    {
        public string Component { get; private set; }
        public bool InSupplyBay { get; private set; }
        public bool PositiveAligned { get; private set; }
        public bool SupplyLead { get; private set; }
        public bool ReturnLead { get; private set; }
        public bool Closed { get; private set; }
        public bool Select(string id)
        {
            if (Closed) return false;
            Component = id; InSupplyBay = false; PositiveAligned = false;
            return ScannerLabels.IsPowerCell(id);
        }
        public bool Fit(bool supplyBay)
        {
            if (Closed) return false;
            InSupplyBay = supplyBay && ScannerLabels.IsPowerCell(Component);
            return InSupplyBay;
        }
        public bool Rotate() { if (Closed || !InSupplyBay) return false; PositiveAligned = !PositiveAligned; return true; }
        public bool Connect(bool supply, bool matchingSocket)
        {
            if (Closed) return false;
            if (supply) SupplyLead = matchingSocket; else ReturnLead = matchingSocket;
            return matchingSocket;
        }
        public void ToggleSwitch() => Closed = !Closed;
        public string Fault()
        {
            if (!ScannerLabels.IsPowerCell(Component)) return "Chưa có nguồn phù hợp.";
            if (!InSupplyBay) return "Linh kiện chưa nằm trong khoang cấp nguồn.";
            if (!PositiveAligned) return "Đầu + chưa khớp. Tải báo phân cực chưa hoạt động.";
            if (!SupplyLead || !ReturnLead) return "Mạch hở. Kiểm tra dây cấp và dây hồi.";
            if (!Closed) return "Công tắc đang mở.";
            return null;
        }
        public RecoveryResult Test(RecoveryRequest r)
        {
            if (r == null || r.Mode != RecoveryMode.WindowsBench || Fault() != null) return null;
            return new RecoveryResult { Version=RecoveryRequest.Version, MissionId=RecoveryRequest.MissionId,
                RunId=r.RunId, RequestId=r.RequestId, Mode=r.Mode, Status=RecoveryStatus.Completed,
                BatteryAA=ScannerLabels.IsPowerCell(Component), FunctionVerified=InSupplyBay, Polarity=PositiveAligned,
                Wired=SupplyLead && ReturnLead, SwitchClosed=Closed, CircuitPassed=true };
        }
    }
}
