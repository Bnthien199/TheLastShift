using System;
using System.Collections.Generic;
using UnityEngine;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Inspect;
using TheLastShift.UI;
namespace TheLastShift.Progression
{
    [DisallowMultipleComponent]
    public sealed class GameProgressionManager : MonoBehaviour, IGameFlagProvider
    {
        public const string PowerRestored="POWER_RESTORED", KeypadSolved="KEYPAD_SOLVED", IsolationUnlocked="ISOLATION_UNLOCKED";
        [SerializeField] private DoorController[] flagDoors;
        [SerializeField] private DoorController exitDoor;
        [SerializeField] private PlayerInventory inventory;

        public RunReportSession Reports {get;private set;}
        public RecoveryModuleFlow Modules {get;private set;}
        public MissionRun Missions { get; private set; }
        public CloudReporter Cloud { get; private set; }
        public MinimapView Minimap { get; private set; }
        public ExplanationCardView Explanations { get; private set; }
        public TheLastShift.AI.HospitalNoiseDirector Noise { get; private set; }
        public PuzzleFixtures Fixtures { get; private set; }
        private DocumentInteractable[] documents;
        internal bool ReadJournalSource(JournalRecord entry,out string title,out string body)
        {
            title=entry.Title; body=entry.Body;
            if(title.Length>0) return true;
            foreach(var doc in documents)
                if(doc && doc.Document && doc.Document.Id==entry.Gate && doc.HasBeenRead)
                { title=doc.Document.Title; body=doc.Document.Body; return true; }
            if(inventory) foreach(var item in inventory.Items)
                if(item && item.Id==entry.Gate){title=item.DisplayName; body=item.Description; return true;}
            return false;
        }
        private GameplayHUD hud;
        // Test tự động đặt chế độ cố định (ví dụ bàn PC) để kịch bản cũ chạy như trước.
        public static RecoveryMode? ModeOverride { get; set; }
        // PC (Windows) mặc định dùng tuyến AR với ECHO Scanner; "-echo-bench" để chạy thẳng bàn sửa PC.
        public static RecoveryMode DefaultMode(RuntimePlatform platform, string[] args)
        {
            if (platform == RuntimePlatform.Android) return RecoveryMode.AndroidTechnology;
            bool windows = platform == RuntimePlatform.WindowsPlayer || platform == RuntimePlatform.WindowsEditor;
            bool bench = args != null && System.Array.IndexOf(args, "-echo-bench") >= 0;
            return windows && !bench ? RecoveryMode.PCScanner : RecoveryMode.WindowsBench;
        }
        public SmartHintView Hints {get; private set;}
        public FieldWorkstation Workstation {get; private set;}
        private IsolationConsole console;
        internal void Notify(string message) => hud?.ShowNotification(message);
        private UIStateManager ui;
        private void OnUIState(UIState state) { if (state == UIState.GameOver) Missions.Close(); }
        private void Awake() => InitializeRun();
        private void InitializeRun()
        {
            if (Missions != null) return;
            Missions = new MissionRun(ModeOverride ?? DefaultMode(Application.platform, System.Environment.GetCommandLineArgs()));
            Reports=new RunReportSession(Missions,LearningReportStore.ForPlayer());
        }
        private void OnItem(ItemDefinition item)
        {
            switch (item.Id)
            {
                case "flashlight": case "fuse_01": case "fuse_02": case "security_keycard": case "escape_key":
                    Missions.Observe(item.Id); break;
            }
        }
        private void OnDocument(DocumentDefinition document)
        {
            switch (document.Id)
            {
                case "security_shift_101": case "patient_echo_017": case "echo_research_105": case "photograph_017":
                    Missions.Observe(document.Id); break;
            }
        }
        private void Update(){Modules?.Tick();}
        private void OnApplicationPause(bool paused){if(paused)Modules?.Cancel("ApplicationBackground");}
        private void UpdateObjective() => hud?.ShowObjective(Missions.Objective);
        private void OnDestroy()
        {
            Reports?.Dispose();
            if(console && Workstation){console.RecoveryRequested-=Workstation.OpenRecovery;console.RecoveryRequested-=Workstation.OpenModules;}
            Modules?.Dispose();
            if (ui != null) ui.StateChanged -= OnUIState;
            if (inventory != null) inventory.ItemAdded -= OnItem;
            if (documents != null) foreach (var doc in documents) if (doc != null) doc.FirstRead -= OnDocument;
            if (Missions != null) { Missions.Changed -= UpdateObjective; Missions.Close(); }
        }
        public event Action<string> FlagChanged;
        public event Action ExitReadyChanged;
        public bool ExitReady { get; private set; }
        public bool IsFlagSet(string id)
        {
            if (Missions == null) return false;
            switch (id)
            {
                case PowerRestored: return Missions.Has("power_restored");
                case KeypadSolved: return Missions.Has("keypad_solved");
                case IsolationUnlocked: return Missions.Has("isolation_unlocked");
                default: return false;
            }
        }
        public bool SetFlag(string id)
        {
            if (id!=PowerRestored && id!=KeypadSolved && id!=IsolationUnlocked) return false;
            InitializeRun();
            if (IsFlagSet(id)) return false;
            if (id == KeypadSolved && (!Missions.Done(MissionStage.PowerFailure) || !Missions.Has("patient_echo_017"))) return false;
            if (id == IsolationUnlocked && (!Missions.CanOpen205 || !IsFlagSet(KeypadSolved))) return false;
            Missions.Observe(id.ToLowerInvariant());
            FlagChanged?.Invoke(id); return true;
        }
        private void Start()
        {
            if (inventory != null)
            {
                inventory.ItemAdded += OnItem;
                foreach (var item in inventory.Items) OnItem(item);
            }
            documents = FindObjectsByType<DocumentInteractable>(FindObjectsSortMode.None);
            foreach (var doc in documents)
            {
                doc.FirstRead += OnDocument;
                if (doc.HasBeenRead) OnDocument(doc.Document);
            }
            ui = FindFirstObjectByType<UIStateManager>();
            if (ui != null) ui.StateChanged += OnUIState;
            hud = FindFirstObjectByType<GameplayHUD>();
            if(ui)
            {
                Workstation=gameObject.AddComponent<FieldWorkstation>();
                var panel=FindFirstObjectByType<PuzzlePanel>(FindObjectsInactive.Include);
                Workstation.Initialize(this,ui,panel.OverlayParent);
                console=FindFirstObjectByType<IsolationConsole>();
                // Chế độ có thể đổi từ AR sang bàn PC giữa chừng, nên chọn tuyến theo yêu cầu lúc mở.
                if(console && Missions.Mode!=RecoveryMode.AndroidTechnology) console.RecoveryRequested+=Workstation.OpenRecovery;
                if(Missions.Mode==RecoveryMode.AndroidTechnology)
                {
                    Modules=new RecoveryModuleFlow(Missions,RecoveryCameraGate.Device,()=>ui && ui.State==UIState.Puzzle && Time.timeScale==0,()=>Time.realtimeSinceStartupAsDouble);
                    if(console) console.RecoveryRequested+=Workstation.OpenModules;
                }
                panel.Workstation=Workstation;
                Hints=gameObject.AddComponent<SmartHintView>();
                Hints.Initialize(this,ui,panel,FindFirstObjectByType<FuseBoxController>());
                Explanations=gameObject.AddComponent<ExplanationCardView>();
                Explanations.Initialize(this,ui,panel.OverlayParent,Hints);
            }
            if (hud != null)
            {
                var player = FindFirstObjectByType<TheLastShift.Player.FirstPersonController>();
                Minimap = gameObject.AddComponent<MinimapView>();
                Minimap.Initialize(hud, ui, Missions, player != null ? player.transform : null);
            }
            Fixtures = gameObject.AddComponent<PuzzleFixtures>();
            Fixtures.Initialize(Missions);
            Noise = gameObject.AddComponent<TheLastShift.AI.HospitalNoiseDirector>();
            Noise.Initialize(this, ui, hud, inventory);
            Cloud = gameObject.AddComponent<CloudReporter>();
            Cloud.Initialize(Missions, Reports, ui);
            Missions.Changed += UpdateObjective;
            UpdateObjective();
            // All DoorController.Awake calls have completed before dependency injection.
            if(flagDoors!=null) foreach(var door in flagDoors) if(door!=null) door.SetGameFlagProvider(this);
        }
        private void OnEnable(){ if(exitDoor!=null) exitDoor.StateChanged+=OnExitState; }
        private void OnDisable(){ if(exitDoor!=null) exitDoor.StateChanged-=OnExitState; }
        private void OnExitState(DoorState state)
        {
            if(state!=DoorState.Open || ExitReady || inventory==null || !inventory.HasItem("escape_key")) return;
            if (Missions == null || !Missions.CanOpen205 || !IsFlagSet(IsolationUnlocked)) return;
            Missions.Observe("exit_open");
            if (!Missions.Done(MissionStage.Escape)) return;
            ExitReady=true; ExitReadyChanged?.Invoke();
        }
    }
}