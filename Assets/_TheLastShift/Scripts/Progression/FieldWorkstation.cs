using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastShift.UI;
using TheLastShift.Inventory;

namespace TheLastShift.Progression
{
    // Uses the existing overlay owner. Buttons only issue actions on the active panel.
    public sealed partial class FieldWorkstation : MonoBehaviour
    {
        private GameProgressionManager core;
        private UIStateManager ui;
        private GameObject panel;
        private Text title, note, feedback;
        private readonly Button[] buttons = new Button[8];
        private int count;
        private Font font;
        private RepairCircuit circuit;
        private BenchModel model;
        private RecoveryRequest request;
        private PlayerInventory inventory;
        private FuseBoxController fuse;
        private PuzzlePanel keypad;
        private string selected, trace;
        private bool ownsTime, supplyLead;
        private float previousScale;
        private TheLastShift.Environment.EnvironmentAudioController audioFeedback;
        private MissionRun Run => core.Missions;
        // Available to the later hint presenter only while the associated record is open.
        public string CurrentTask => ownsTime ? note.text : "";
        internal bool TechnicalSheetSeen { get; private set; }
        internal RepairCircuit HintCircuit => ownsTime && request != null ? circuit : null;
        internal bool ChoosingTrace => ownsTime && trace != null;
        public string Hint(int level) => ownsTime ? core.Hints?.Current?.Content(level) ?? "" : "";
        private Transform overlayParent;
        internal void Initialize(GameProgressionManager owner, UIStateManager state,Transform parent)
        {
            core=owner; ui=state; overlayParent=parent;
            audioFeedback=FindFirstObjectByType<TheLastShift.Environment.EnvironmentAudioController>();
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ui.StateChanged+=OnState;
            if (Run.Mode is RecoveryMode.WindowsBench or RecoveryMode.PCScanner)
            {
                Build();
                model = new BenchModel(panel.transform);
                model.PreparePreview();
            }
        }
        private void Build()
        {
            panel=EchoDossierLayout.Block(overlayParent,"FieldWorkstation",EchoDossierLayout.Paper,1050,650,0,0).gameObject;
            panel.GetComponent<Image>().raycastTarget=true;
            panel.SetActive(false);
            title=Label("Title",30,960,55,0,267);
            note=Label("Record",22,490,185,-235,130);
            feedback=Label("Feedback",21,950,60,0,-187);
            for(int i=0;i<buttons.Length;i++)
                buttons[i]=ButtonAt("Action"+i, i%2==0?-245:245, 22-48*(i/2),465);
            var close=ButtonAt("Close",0,-263,280);
            close.GetComponentInChildren<Text>().text="Rời trạm   [Esc]";
            close.onClick.AddListener(()=>ui.CloseOverlay());
        }
        private Text Label(string id,int size,int w,int h,int x,int y) =>
            EchoDossierLayout.Label(panel.transform,font,id,"",size,w,h,x,y,EchoUIStyle.Ink);
        private Button ButtonAt(string id,int x,int y,int w)
        {
            var rect=EchoDossierLayout.Rect(panel.transform,id,w,42,x,y);
            var img=rect.gameObject.AddComponent<Image>(); img.color=EchoDossierLayout.Field;
            var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=img;
            EchoDossierLayout.Label(rect,font,"Label","",20,w-15,42,0,0,EchoUIStyle.Ink,TextAnchor.MiddleCenter);
            return button;
        }
        private bool Open(string heading)
        {
            if(!panel) Build();
            if(!ui.TryOpenPuzzle(panel)) return false;
            previousScale=Time.timeScale; Time.timeScale=0; ownsTime=true;
            title.text=heading; feedback.text=""; selected=null; trace=null;
            return true;
        }
        private bool modulePage,finishModulePage;
        private void LateUpdate()
        {
            scannerLan?.Pump();
            if(!finishModulePage)return;finishModulePage=false;
            if(modulePage && !core.Modules.Holding)
            {
                string message=core.Modules.Status;
                ui.CloseOverlay();core.Notify(message);
            }
        }
        public void OpenModules(RecoveryRequest recovery)
        {
            if(core.Modules==null || !Open("204   /   THIẾT BỊ ECHO")){Run.Cancel();return;}
            modulePage=true;ui.ModuleInteraction=true;ui.DeferPuzzleClose=DeferModuleClose;
            core.Modules.Changed+=DrawModule;
            if(!core.Modules.Begin(recovery)){Run.Cancel();ui.CloseOverlay();}
        }
        private bool DeferModuleClose()
        {
            if(!modulePage)return false;
            core.Modules.Cancel();
            return core.Modules.Holding;
        }
        private void DrawModule()
        {
            var flow=core.Modules;
            if(!modulePage)return;
            Page(flow.Status);
            feedback.text="";
            switch(flow.Phase)
            {
                case RecoveryPhase.Reading:
                    Choice("Đọc phiếu kỹ thuật",()=>{
                        TechnicalSheetSeen=true;
                        Page("Pin AA cấp nguồn cho tải. Đối chiếu vật thể và hai tiếp điểm trước khi kiểm tra trên marker.");
                        Choice("Kiểm tra mô-đun và camera",flow.ConfirmSheet);
                    });break;
                case RecoveryPhase.VerifyFunction:
                    Choice("Truyền dữ liệu",()=>flow.VerifyFunction(false));
                    Choice("Cấp nguồn",()=>flow.VerifyFunction(true));break;
                case RecoveryPhase.CameraError:Choice("Yêu cầu nhả lại",flow.RetryRelease);break;
                case RecoveryPhase.Completed:case RecoveryPhase.Cancelled:
                    finishModulePage=true;break;
                default:Choice("Hủy yêu cầu",()=>flow.Cancel());break;
            }
        }
        private void EndModulePage()
        {
            if(!modulePage)return;modulePage=false;finishModulePage=false;
            if(core && core.Modules!=null)core.Modules.Changed-=DrawModule;
            if(ui){ui.ModuleInteraction=false;ui.DeferPuzzleClose=null;}
        }
        private void OnState(UIState state)
        {
            if(state==UIState.Puzzle || !ownsTime) return;
            CloseScanner();
            if (Run.Mode == RecoveryMode.PCScanner && !Run.Authorized301) TechnicalSheetSeen = false;
            EndModulePage();ownsTime=false; Time.timeScale=previousScale;
            if(request!=null){ Run.Cancel(); request=null; }
            model?.Hide();
            circuit=null;
        }
        private void OnDestroy()
        {
            CloseScanner();
            EndModulePage();
            if(ui!=null) ui.StateChanged-=OnState;
            if(ownsTime) Time.timeScale=previousScale;
            model?.Dispose();
        }
        private void Page(string description)
        {
            note.text=description; count=0;
            foreach(var button in buttons){button.onClick.RemoveAllListeners();button.gameObject.SetActive(false);}
        }
        private void Choice(string caption,Action action)
        {
            var button=buttons[count++];
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<Text>().text=caption;
            button.onClick.AddListener(()=>{if(ownsTime && panel.activeInHierarchy) action();});
        }
        public bool OpenPower(PlayerInventory inv,FuseBoxController box)
        {
            if(!Open("104   /   TỦ PHÂN PHỐI")) return false;
            inventory=inv; fuse=box;
            Page("Bên trong nắp tủ có phiếu bảo trì. Hai nhánh đang ngắt.");
            Choice("Đọc phiếu bảo trì",()=>{
                fuse.ReadMaintenance();
                Page("Phiếu bảo trì · Ngắt tủ trước khi lắp. Nhánh đèn nhận F01, nhánh điều khiển nhận F02. Lắp đủ rồi đóng nắp trước khi khởi động.");
                Choice("Kiểm tra và ngắt tủ",()=>{fuse.Isolate(); PowerSlots();});
            });
            return true;
        }
        private void PowerSlots()
        {
            Page("Nhánh đèn · F01     /     Điều khiển · F02\nChọn cầu chì rồi chọn vị trí lắp.");
            Choice("Cầm cầu chì 01",()=>{selected="fuse_01";feedback.text="Đang chọn F01.";});
            Choice("Cầm cầu chì 02",()=>{selected="fuse_02";feedback.text="Đang chọn F02.";});
            Choice("Khe đèn",()=>Install("fuse_01"));Choice("Khe điều khiển",()=>Install("fuse_02"));
            Choice("Kiểm tra và đóng nắp",()=>{feedback.text=fuse.Seal()?"Tủ đã đóng an toàn. Rời trạm để khởi động máy phát.":"Cần lắp đủ hai nhánh.";});
        }
        private void Install(string slot)
        {
            if(selected!=slot){if(selected!=null && inventory.HasItem(selected)) Run.Incorrect(MissionStage.PowerFailure,"STEM-01","fuse_slot_rejected");feedback.text="Ký hiệu trên cầu chì chưa khớp nhánh.";return;}
            fuse.TryInstall(slot,inventory); feedback.text=fuse.LastFeedback;
        }
        public bool OpenCode(PlayerInventory inv,PuzzlePanel original)
        {
            if(!Open("203   /   NGUỒN DỮ LIỆU")) return false;
            inventory=inv;keypad=original;
            Page(Run.Has("patient_echo_017")?"Hồ sơ 201 · Sự cố ngày 14/08/2014. Bộ đọc yêu cầu hai chữ số ngày rồi hai chữ số tháng. Chọn trường hồ sơ để đối chiếu.":"Chưa có hồ sơ bệnh nhân trong nhật ký.");
            if(Run.Has("patient_echo_017")){
                Choice("Trích ngày và tháng sự cố",()=>EnterCode(true));
                Choice("Trích năm lập hồ sơ",()=>{Run.Incorrect(MissionStage.Investigation,"LOG-01","date_field_rejected");feedback.text="Bộ đọc cần hai trường ngày và tháng."; });
            }
            Choice("Dùng bàn phím",()=>EnterCode(false));
            return true;
        }
        private void EnterCode(bool verified)
        {
            ui.CloseOverlay();
            keypad.OpenCodeEntry(inventory,verified);
        }
        // Console 204 gọi hàm này; chọn tuyến theo chế độ hiện tại (AR có thể đã chuyển sang bàn PC).
        public void OpenRecovery(RecoveryRequest r)
        {
            if(r==null)return;
            if(r.Mode==RecoveryMode.PCScanner)OpenScanner(r); else OpenRepair(r);
        }
        public void OpenRepair(RecoveryRequest r)
        {
            if(r.Mode!=RecoveryMode.WindowsBench || !Open("204   /   THIẾT BỊ NGHIÊN CỨU ECHO")){Run.Cancel();return;}
            StartBench(r);
        }
        private void StartBench(RecoveryRequest r)
        {
            title.text="204   /   THIẾT BỊ NGHIÊN CỨU ECHO";
            request=r; circuit=new RepairCircuit(); benchTests=0; benchStarted=Time.realtimeSinceStartup;
            if(model==null) model=new BenchModel(panel.transform);
            model.Show(circuit); RepairTray(); TechnicalSheetSeen=true;
        }
        private void RepairTray()
        {
            Page("Phiếu kỹ thuật · Khoang nguồn dùng một pin 1,5 V (AA hoặc AAA). Cực + hướng về tiếp điểm đồng. Dây cấp nối P→IN, dây hồi nối OUT→R. Đóng công tắc rồi kiểm tra đèn báo phân cực.");
            ObjectChoice("Pin AA",ScannerLabels.BatteryAA); ObjectChoice("Pin AAA",ScannerLabels.BatteryAAA); ObjectChoice("Cáp USB",ScannerLabels.Cable);ObjectChoice("Chìa khóa",ScannerLabels.Key);
            ObjectChoice("Đèn pin","flashlight");ObjectChoice("Thẻ nhựa","plastic_card");
        }
        private void ObjectChoice(string label,string id) => Choice(label,()=>{
            if(!circuit.Select(id)){Run.Incorrect(MissionStage.Recovery,"STEM-02","source_rejected");feedback.text="Linh kiện này không cấp nguồn cho khoang pin.";return;}
            Page("Đã cầm "+ScannerLabels.DisplayName(id)+". Đối chiếu chức năng linh kiện với hai khoang trên thiết bị.");
            Choice("Lắp vào cổng dữ liệu",()=>{circuit.Fit(false);feedback.text="Cổng dữ liệu không có cặp tiếp điểm nguồn.";});
            Choice("Lắp vào khoang nguồn",()=>{circuit.Fit(true);feedback.text="Đối chiếu dấu + trên pin và tiếp điểm đồng."; Wiring();});
        });
        private void Wiring()
        {
            model.Show(circuit);
            Page("P → IN   /   OUT → R\n"+(circuit.PositiveAligned?"Pin: + hướng tiếp điểm đồng.":"Pin: − hướng tiếp điểm đồng.")+
                 (circuit.Closed?"   Công tắc đóng.":"   Công tắc mở."));
            Choice("Đảo chiều pin",()=>{feedback.text=circuit.Rotate()?"Đã đảo pin.":"Mở công tắc trước khi chỉnh."; Wiring();});
            Choice("Đổi trạng thái công tắc",()=>{circuit.ToggleSwitch();Wiring();});
            Choice("Cầm dây P",()=>Socket(true));Choice("Cầm dây OUT",()=>Socket(false));
            Choice("Kiểm tra thiết bị",TestDevice);
            Choice("Tháo mạch và làm lại", () =>
            {
                circuit = new RepairCircuit();
                if (scanner != null) circuit.Select(scanner.RecognizedClassId);
                model.Show(circuit);
                feedback.text = "Đã ngắt và tháo mạch.";
                if (scanner != null) ScannerFit(); else RepairTray();
            });
        }
        private void Socket(bool supply)
        {
            supplyLead=supply;
            Page("Đang cầm đầu dây "+(supply?"P":"OUT")+". Chọn cọc đích theo phiếu kỹ thuật.");
            Choice("Cọc IN",()=>Wire(true));Choice("Cọc R",()=>Wire(false));
        }
        private void Wire(bool input)
        {
            feedback.text=circuit.Connect(supplyLead,supplyLead==input)?"Đã nối dây.":"Đấu nối chưa hợp lệ. Kiểm tra sơ đồ và mở công tắc.";
            Wiring();
        }
        private int benchTests;
        private float benchStarted = -1;
        private void TestDevice()
        {
            benchTests++;
            if (benchStarted < 0) benchStarted = Time.realtimeSinceStartup;
            var result = scanner == null ? circuit.Test(request) : null;
            if (scanner == null ? result == null : circuit.Fault() != null) {Run.Incorrect(MissionStage.Recovery,"STEM-03","circuit_test_failed");feedback.text=circuit.Fault();audioFeedback?.PlayBenchResult(false);return;}
            if (!(scanner == null ? Run.Submit(request,result) : Run.SubmitScanner(request, scanner, circuit))) {feedback.text="Yêu cầu đã hết hiệu lực. Rời trạm để thử lại.";return;}
            request=null; model.IndicateSuccess(); audioFeedback?.PlayBenchResult(true);
            core.Cloud?.ReportCircuit(benchTests, (long)((Time.realtimeSinceStartup - benchStarted) * 1000), false);
            benchTests = 0; benchStarted = -1;
            Page("Thiết bị hoạt động. Trạm nghiên cứu 301 đã được cấp quyền.");
            feedback.text="Đèn kiểm tra sáng ổn định.";
        }
        public bool OpenResearch()
        {
            if(!Run.Authorized301 || !Open("301   /   MÁY TRA CỨU"))return false;
            Page("Mục lục · Truy xuất hồ sơ đối tượng theo mã bệnh nhân đã đọc ở 201.");
            Choice("ECHO-128",()=>feedback.text="Không khớp mã bệnh nhân.");
            Choice("ECHO-017",()=>{
                Run.UseStation();
                Page("Hồ sơ 017 · Lời kể về ca trực đêm lặp lại. Nhật ký thí nghiệm cần một nguồn độc lập ở phòng 303.");
                if(Run.Has("evidence_303")) Choice("Đối chiếu vật chứng",Compare);
                else feedback.text="Thu chứng cứ tại giường thí nghiệm 303 rồi quay lại.";
            });
            return true;
        }
        private void Compare()
        {
            trace=null;
            Page("Chọn nguồn hồ sơ để so sánh với dấu vết hiện trường.");
            Choice("Bảng phân phối điện",()=>{trace="power";SelectTrace();});
            Choice("Lời kể lặp lại của 017",()=>{trace="memory";SelectTrace();});
        }
        private void SelectTrace()
        {
            Page("Chọn bằng chứng độc lập liên quan đến hồ sơ vừa chọn.");
            Choice("Nhãn chu kỳ trên đai giường 303",()=>Verify(true));
            Choice("Số khe trên hộp cầu chì",()=>Verify(false));
        }
        private void Verify(bool bed)
        {
            if(!Run.AcceptAnalysis(Run.RunId,trace=="memory" && bed)){
                if(Run.Has("station_used") && Run.Has("evidence_303"))Run.Incorrect(MissionStage.Subject017,"LOG-02","pair_rejected");
                feedback.text="Hai nguồn chưa cùng mô tả thí nghiệm. Đối chiếu lại.";Compare();return;
            }
            Page("Đối chiếu hoàn tất. Console 204 đã nhận hồ sơ điều tra.");
            feedback.text="Đã xác minh liên hệ giữa hồ sơ và vật chứng.";
        }
    }
}
