using System;
using System.Collections.Generic;

namespace TheLastShift.Progression
{
    public enum MissionStage { NightShift, PowerFailure, Investigation, Recovery, Subject017, Escape, FinalReport }
    public enum MissionState { Locked, Available, InProgress, Completed }
    public enum RecoveryMode { AndroidTechnology, WindowsBench, PCScanner }
    public enum RecoveryStatus { Pending, Completed, Failed, Cancelled }

    // Stable stage order defines a chain. A dependency can only point to the preceding stage.
    public sealed class MissionRun
    {
        private static readonly string[] objectives =
        {
            "101 · Đọc thông báo ca trực và tìm đèn pin.",
            "104 · Tìm thẻ, lắp hai cầu chì và khởi động máy phát.",
            "204 · Đọc hồ sơ 201 và nhập mật mã ở 203.",
            "204 · Khôi phục thiết bị ECHO tại bàn kỹ thuật.",
            "Dùng trạm 301, thu chứng cứ 303 rồi ghép và xác minh.",
            "Dùng console 204, lấy chìa tại 205 và trở về cửa 101.",
            "Hoàn tất ca trực."
        };
        private readonly HashSet<string> facts = new HashSet<string>(StringComparer.Ordinal);
        private int completed;
        private RecoveryRequest active;
        private RecoveryRequest camera;
        private bool closed;
        public string RunId { get; } = Guid.NewGuid().ToString("N");
        public RecoveryMode Mode { get; private set; }
        public MissionRun(RecoveryMode mode) { Mode = mode; }
        // PC chạy tuyến AR (ECHO Scanner) mặc định. Khi chưa có điện thoại hoặc model, người chơi chuyển sang
        // bàn sửa PC trước khi khôi phục xong; các hành động học tập đã ghi được chuyển sang chế độ mới để báo cáo đủ.
        public bool FallBackToBench()
        {
            if (closed || Mode != RecoveryMode.PCScanner || Done(MissionStage.Recovery) || camera != null) return false;
            Cancel();
            Mode = RecoveryMode.WindowsBench;
            for (int i = 0; i < actions.Count; i++) actions[i] = actions[i].WithMode(Mode);
            Changed?.Invoke();
            return true;
        }
        public string Objective
        {
            get
            {
                if (completed == (int)MissionStage.NightShift)
                {
                    if (Has("security_shift_101")) return "101 · Tìm đèn pin.";
                    if (Has("flashlight")) return "101 · Đọc thông báo ca trực.";
                }
                if (completed == (int)MissionStage.PowerFailure)
                {
                    if (!Has("security_keycard")) return "102 · Tìm thẻ an ninh.";
                    if (!Has("fuse_01")) return "103 · Tìm cầu chì thứ nhất.";
                    if (!Has("fuse_02")) return "104 · Tìm cầu chì thứ hai.";
                    return "104 · Kiểm tra hộp cầu chì và khởi động máy phát.";
                }
                if (completed == (int)MissionStage.Investigation && Has("patient_echo_017"))
                    return "203 · Dùng hồ sơ đã thu để nhập mã ECHO.";
                if (completed == (int)MissionStage.Escape && Has("isolation_unlocked"))
                    return Has("escape_key") ? "101 · Trở về cửa chính để thoát." : "205 · Lấy chìa khóa thoát hiểm.";
                if (completed == (int)MissionStage.Recovery && active == null)
                    return Mode == RecoveryMode.WindowsBench ? "204 · Kiểm tra bàn sửa chữa ECHO." :
                        Mode == RecoveryMode.PCScanner ? "204 · Ghép ECHO Scanner để quét AR thiết bị ECHO." : "204 · Đang chờ mô-đun nhận diện và AR.";
                if (completed == (int)MissionStage.Subject017)
                {
                    if (!Has("station_used")) return "301 · Tra cứu tại trạm nghiên cứu.";
                    if (!Has("evidence_303")) return "303 · Thu chứng cứ tại giường thí nghiệm.";
                    return "301 · Trở lại trạm để ghép và xác minh chứng cứ.";
                }
                return completed < objectives.Length ? objectives[completed] : "";
            }
        }
        public static bool IsOptionalObjective(string id) => id == "echo_research_105" || id == "photograph_017";
        public static MissionStage? Dependency(MissionStage stage)
        {
            int index = (int)stage;
            if (index < 0 || index >= objectives.Length) throw new ArgumentOutOfRangeException(nameof(stage));
            return index == 0 ? (MissionStage?)null : (MissionStage)(index - 1);
        }
        public bool Has(string id) => facts.Contains(id);
        public bool Authorized301 => Done(MissionStage.Recovery);
        public bool CanOpen205 => Done(MissionStage.Subject017);
        public bool Done(MissionStage stage) => completed > (int)stage;
        public readonly struct LearningAction
        {
            public readonly string RunId, MissionId, EventId, CriterionId, ActionResult;
            public readonly RecoveryMode ExecutionMode;
            internal LearningAction(MissionRun run,MissionStage stage,string id,string criterion,string result="verified")
            { RunId=run.RunId; MissionId=stage.ToString(); EventId=id; CriterionId=criterion; ExecutionMode=run.Mode; ActionResult=result; }
            private LearningAction(LearningAction a,RecoveryMode mode)
            { RunId=a.RunId; MissionId=a.MissionId; EventId=a.EventId; CriterionId=a.CriterionId; ExecutionMode=mode; ActionResult=a.ActionResult; }
            internal LearningAction WithMode(RecoveryMode mode)=>new LearningAction(this,mode);
        }
        private readonly List<LearningAction> actions=new List<LearningAction>();
        public IReadOnlyList<LearningAction> LearningActions=>actions.AsReadOnly();
        private readonly HashSet<string> failedAttempts=new HashSet<string>();
        internal void Incorrect(MissionStage stage,string criterion,string action)
        {
            if(closed || Done(stage) || State(stage)==MissionState.Locked || !failedAttempts.Add(action))return;
            actions.Add(new LearningAction(this,stage,action,criterion,"incorrect"));
        }
        private void CaptureLearning(string id)
        {
            switch(id)
            {
                case "power_restored": actions.Add(new LearningAction(this,MissionStage.PowerFailure,id,"STEM-01"));break;
                case "patient_echo_017": case "keypad_solved": actions.Add(new LearningAction(this,MissionStage.Investigation,id,null));break;
                case "date_rule_verified": actions.Add(new LearningAction(this,MissionStage.Investigation,id,"LOG-01"));break;
                case "object_function_verified": actions.Add(new LearningAction(this,MissionStage.Recovery,id,"STEM-02"));break;
                case "battery_polarity_correct": case "windows_bench_completed": case "recognition_accepted": case "ar_clue_discovered": case "scanner_function_verified":
                    actions.Add(new LearningAction(this,MissionStage.Recovery,id,null));break;
                case "ar_circuit_verified": actions.Add(new LearningAction(this,MissionStage.Recovery,id,"STEM-04"));break;
                case "circuit_recovery/AndroidTechnology": case "circuit_recovery/WindowsBench": case "circuit_recovery/PCScanner":
                    actions.Add(new LearningAction(this,MissionStage.Recovery,id,"STEM-03"));break;
                case "station_used": case "evidence_303": actions.Add(new LearningAction(this,MissionStage.Subject017,id,null));break;
                case "analysis_verified": actions.Add(new LearningAction(this,MissionStage.Subject017,id,"LOG-02"));break;
            }
        }
        public event Action<string> Evidence;
        public event Action Changed;
        public event Action<string> RunFinished;
        public event Action<RecoveryRequest, RecoveryStatus, string> RecoveryEnded;
        public event Action<RecoveryRequest> RequestCancelled;
        public MissionState State(MissionStage stage)
        {
            if (Done(stage)) return MissionState.Completed;
            if ((int)stage != completed) return MissionState.Locked;
            bool started = stage == MissionStage.NightShift || stage == MissionStage.PowerFailure && Has("security_keycard")
                || stage == MissionStage.Investigation && Has("patient_echo_017") || stage == MissionStage.Recovery && active != null
                || stage == MissionStage.Subject017 && (Has("station_used") || Has("evidence_303"))
                || stage == MissionStage.Escape && Has("isolation_unlocked");
            return started ? MissionState.InProgress : MissionState.Available;
        }
        private bool Record(string id)
        {
            if (closed || !facts.Add(id)) return false;
            CaptureLearning(id);
            Evidence?.Invoke(id);
            return true;
        }
        internal void Observe(string id)
        {
            if (!Record(id)) return;
            Advance();
        }
        private bool Satisfied(MissionStage stage)
        {
            switch (stage)
            {
                case MissionStage.NightShift: return Has("flashlight") && Has("security_shift_101");
                case MissionStage.PowerFailure: return Has("security_keycard") && Has("fuse_01") && Has("fuse_02") && Has("power_restored");
                case MissionStage.Investigation: return Has("patient_echo_017") && Has("keypad_solved");
                case MissionStage.Recovery: return Has("device_restored");
                case MissionStage.Subject017: return Has("station_used") && Has("evidence_303") && Has("analysis_verified");
                case MissionStage.Escape: return Has("isolation_unlocked") && Has("escape_key") && Has("exit_open");
                case MissionStage.FinalReport: return Has("ending_started");
                default: return false;
            }
        }
        private void Advance()
        {
            while (completed < objectives.Length && Satisfied((MissionStage)completed))
            {
                var stage = (MissionStage)completed++;
                Record("mission_completed/" + stage);
                if (stage == MissionStage.FinalReport) RunFinished?.Invoke(RunId);
            }
            Changed?.Invoke();
        }
        internal bool UseStation()
        {
            if (!Authorized301 || !Record("station_used")) return false;
            Advance();
            return true;
        }
        public bool AcceptAnalysis(string runId, bool verified)
        {
            if (runId != RunId || !verified || !Has("station_used") || !Has("evidence_303") || !Record("analysis_verified")) return false;
            Advance();
            return true;
        }
        internal bool IsActiveRequest(RecoveryRequest request)=>!closed && request!=null && active==request;
        public RecoveryRequest BeginRecovery()
        {
            if (closed || completed != (int)MissionStage.Recovery || active != null || camera != null) return null;
            active = new RecoveryRequest(RunId, Mode);
            Changed?.Invoke();
            return active;
        }
        // The camera owner must suspend gameplay before requesting permissions.
        public bool AcquireCamera(RecoveryRequest request, bool gameplaySuspended)
        {
            if (active == null || request != active || Mode != RecoveryMode.AndroidTechnology || camera != null || !gameplaySuspended) return false;
            camera = active;
            active.CameraUsed = true;
            return true;
        }
        public bool ReleaseCamera(RecoveryRequest request)
        {
            if (camera == null || camera != request) return false;
            camera = null;
            return true;
        }
        // A technology adapter calls this only for an observed learner decision on validated inference.
        // Publication waits for the matching camera-backed recovery result.
        public string AssessedModelVersion {get;private set;}
        public bool ReviewPrediction(RecoveryRequest request,string version,bool reviewCorrect,bool? independentCheckCorrect)
        {
            if(closed || request==null || request!=active || Mode!=RecoveryMode.AndroidTechnology ||
                !request.CameraUsed || string.IsNullOrWhiteSpace(version) || version.Length>80)return false;
            if(request.ModelVersion!=null && request.ModelVersion!=version)return false;
            request.ModelVersion=version;
            request.ReviewCorrect=request.ReviewCorrect==true || reviewCorrect;
            if(independentCheckCorrect.HasValue)
                request.CrossCheckCorrect=request.CrossCheckCorrect==true || independentCheckCorrect.Value;
            return true;
        }
        private void PublishDecision(bool? correct,string criterion,string name)
        {
            if(correct==true)actions.Add(new LearningAction(this,MissionStage.Recovery,name,criterion));
            else if(correct==false)Incorrect(MissionStage.Recovery,criterion,name+"_incorrect");
        }
        // circuit: mạch giải trên bàn PC (dự phòng). Truyền null khi điện thoại đã gửi circuit.completed.
        internal bool SubmitScanner(RecoveryRequest request, ScannerSession session, RepairCircuit circuit)
        {
            if (Mode != RecoveryMode.PCScanner || request == null || active != request || session == null ||
                session.RunId != RunId || session.RequestId != request.RequestId) return false;
            session.Tick();
            if (session.RecognitionEventId == null || session.MarkerEventId == null || !session.FunctionVerified) return false;
            bool solvedOnPhone = session.Phase == ScannerPhase.CircuitSolved && session.CircuitEventId != null;
            bool solvedOnPc = session.Phase == ScannerPhase.CircuitReady && circuit != null && circuit.Fault() == null;
            if (!solvedOnPhone && !solvedOnPc) return false;
            var result = new RecoveryResult
            {
                Version = RecoveryRequest.Version, MissionId = RecoveryRequest.MissionId,
                RunId = RunId, RequestId = request.RequestId, Mode = Mode, Status = RecoveryStatus.Completed,
                BatteryAA = true, FunctionVerified = true, Polarity = true, Wired = true,
                SwitchClosed = true, CircuitPassed = true
            };
            bool accepted = SubmitCore(request, result, session);
            if (accepted) session.Complete();
            return accepted;
        }

        public bool Submit(RecoveryRequest request, RecoveryResult result) =>
            Mode != RecoveryMode.PCScanner && SubmitCore(request, result, null);

        bool SubmitCore(RecoveryRequest request, RecoveryResult result, ScannerSession scanner)
        {
            if (active == null || active != request || result == null || result.Version != RecoveryRequest.Version ||
                result.RequestId != active.RequestId || result.RunId != RunId || result.Mode != Mode ||
                result.MissionId != RecoveryRequest.MissionId) return false;
            if (result.Status == RecoveryStatus.Pending) return false;
            if (result.Status != RecoveryStatus.Completed)
            {
                Cancel();
                RecoveryEnded?.Invoke(request, result.Status, result.ErrorCode);
                return false;
            }
            if (camera != null) return false;
            bool valid = result.BatteryAA && result.FunctionVerified && result.Polarity && result.Wired &&
                result.SwitchClosed && result.CircuitPassed && (Mode == RecoveryMode.WindowsBench || scanner != null ||
                (request.CameraUsed && result.RecognitionAccepted && result.MarkerTracked));
            active = null;
            if (valid)
            {
                if (Mode==RecoveryMode.AndroidTechnology && result.RecognitionAccepted)
                {
                    Record("recognition_accepted");AssessedModelVersion=request.ModelVersion;
                    PublishDecision(request.ReviewCorrect,"AI-01","prediction_reviewed");
                    PublishDecision(request.CrossCheckCorrect,"AI-02","prediction_cross_checked");
                }
                if (scanner != null)
                {
                    AssessedModelVersion = scanner.ModelVersion;
                    Record("recognition_accepted");
                    Record("scanner_function_verified");
                    Record("ar_clue_discovered");
                    if (scanner.Phase == ScannerPhase.CircuitSolved) Record("ar_circuit_verified");
                    PublishDecision(true, "AI-02", "prediction_cross_checked");
                }
                if (Mode == RecoveryMode.AndroidTechnology) Record("ar_circuit_verified");
                if(Mode==RecoveryMode.WindowsBench) Record("windows_bench_completed");
                Record("battery_polarity_correct");
                Record("object_function_verified");
                Record("circuit_recovery/" + Mode);
                Observe("device_restored");
            }
            else Changed?.Invoke();
            RecoveryEnded?.Invoke(request, valid ? RecoveryStatus.Completed : RecoveryStatus.Failed,
                valid ? null : "IncompleteRecoveryEvidence");
            return valid;
        }
        public void Cancel()
        {
            var old = active;
            active = null;
            if (old != null) { RequestCancelled?.Invoke(old); Changed?.Invoke(); }
        }
        internal void Close() { closed = true; Cancel(); }
    }

    public sealed class RecoveryRequest
    {
        public const int Version = 1;
        public const string MissionId = "echo-device-ar";
        public readonly string RunId, RequestId;
        public readonly RecoveryMode Mode;
        internal bool CameraUsed;
        internal string ModelVersion;
        internal bool? ReviewCorrect,CrossCheckCorrect;
        internal RecoveryRequest(string runId, RecoveryMode mode)
        {
            RunId = runId; Mode = mode; RequestId = Guid.NewGuid().ToString("N");
        }
    }
    // Producer sends observations from its validated interaction, with the original request envelope.
    public sealed class RecoveryResult
    {
        public int Version;
        public string RunId, MissionId, RequestId, ErrorCode;
        public RecoveryMode Mode;
        public RecoveryStatus Status;
        public bool BatteryAA, FunctionVerified, Polarity, Wired, SwitchClosed, CircuitPassed;
        public bool RecognitionAccepted, MarkerTracked;
    }
}
