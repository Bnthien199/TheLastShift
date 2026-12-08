using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastShift.Progression;

namespace TheLastShift.UI
{
    public sealed class SmartHintView : MonoBehaviour
    {
        private GameProgressionManager core;
        private UIStateManager ui;
        private PuzzlePanel puzzle;
        private FuseBoxController fuse;
        private LevelCompletionView completion;
        private RectTransform shield;
        private Button journalLauncher, launcher, previous, next, close;
        private Text title, body, levelLabel;
        private GameObject previousFocus;
        private ResearchJournal journal;
        private GameObject compact;
        private bool returnToCompact;
        private Text unavailable;
        private Coroutine notice;
        public bool JournalOpen => journal!=null && journal.Visible;
        private Font font;
        private bool openedPause;
        private static int nextRequestId;
        private int generation;
        private string runId;
        private HintEntry displayed;
        private static readonly string[] titles = { "Ca trực đêm", "Sự cố điện", "Điều tra ECHO", "Khôi phục thiết bị", "Hồ sơ Subject 017", "Lối thoát cuối cùng", "Kết thúc ca trực" };
        public HintEntry Current => SmartHintCatalog.Resolve(core.Missions, fuse, core.Workstation.HintCircuit, puzzle.EnteringCode, core.Workstation.ChoosingTrace);
        internal string Content(HintEntry entry,int level)
        {
            if (entry?.ObjectiveId == "scanner") return core.Workstation.ScannerHint;
            if(entry!=null && entry.Mission==MissionStage.Recovery && core.Modules!=null && core.Modules.Phase!=RecoveryPhase.Idle)
                return core.Modules.Status;
            return entry?.Content(level);
        }
        public bool IsOpen => shield != null && shield.gameObject.activeSelf;
        public int Level { get; private set; }
        public int RequestId => generation;

        internal void Initialize(GameProgressionManager owner, UIStateManager state, PuzzlePanel panel, FuseBoxController box)
        {
            core=owner; ui=state; puzzle=panel; fuse=box;
            completion=FindAnyObjectByType<LevelCompletionView>(FindObjectsInactive.Include);
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            launcher=MakeButton(panel.OverlayParent,"OpenSmartHint","Gợi ý   [H]",0,0,160);
            EchoDossierLayout.Anchor((RectTransform)launcher.transform,Vector2.one,Vector2.one,new Vector2(160,60),new Vector2(-24,-20));
            launcher.onClick.AddListener(()=>Open());
            journalLauncher=MakeButton(panel.OverlayParent,"OpenJournal","Nhật ký   [J]",0,0,180);
            EchoDossierLayout.Anchor((RectTransform)journalLauncher.transform,Vector2.one,Vector2.one,new Vector2(180,60),new Vector2(-194,-20));
            journalLauncher.onClick.AddListener(()=>OpenJournal());
            shield=EchoDossierLayout.Rect(panel.OverlayParent,"SmartHints",1,1,0,0);
            shield.anchorMin=Vector2.zero; shield.anchorMax=Vector2.one;
            shield.offsetMin=shield.offsetMax=Vector2.zero;
            var shade=shield.gameObject.AddComponent<Image>(); shade.color=new Color(0,0,0,.76f);
            var card=EchoDossierLayout.Block(shield,"Dossier",EchoDossierLayout.Paper,830,350,0,0).transform;
            compact=card.gameObject;
            title=Label(card,"Mission",30,730,46,110);
            levelLabel=Label(card,"Level",21,730,38,55);
            body=Label(card,"Content",25,730,110,-12);
            previous=MakeButton(card,"Previous","Trước",-240,-120,210);
            next=MakeButton(card,"Next","Gợi ý tiếp",0,-120,210);
            close=MakeButton(card,"Close","Đóng",240,-120,210);
            shield.gameObject.SetActive(false);
            core.Missions.Changed+=OnProgress;
            ui.StateChanged+=OnState;
            ui.CloseHint=Close;
            journal=new ResearchJournal(this,core,shield,font,()=>fuse && fuse.MaintenanceRead);
            unavailable=EchoDossierLayout.Label(panel.OverlayParent,font,"JournalNotice","",24,1000,55,0,-405,EchoUIStyle.Ink,TextAnchor.MiddleCenter);
            unavailable.gameObject.SetActive(false);
            OnState(ui.State);
        }
        private Text Label(Transform parent,string name,int size,int width,int height,int y) =>
            EchoDossierLayout.Label(parent,font,name,"",size,width,height,0,y,EchoUIStyle.Ink);
        private Button MakeButton(Transform parent,string name,string caption,int x,int y,int w)
        {
            var image=EchoDossierLayout.Block(parent,name,EchoDossierLayout.Field,w,50,x,y);
            image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            EchoDossierLayout.Label(image.transform,font,"Text",caption,22,w-12,48,0,0,EchoUIStyle.Ink,TextAnchor.MiddleCenter);
            return button;
        }
        private bool Allowed(UIState state) => state==UIState.Gameplay || (state==UIState.Puzzle && !ui.ModuleInteraction) || state==UIState.Paused ||
            (state==UIState.Completion && completion && !completion.DashboardVisible && completion.Sequence && completion.Sequence.Phase==EndingPhase.Credits);
        private void OnState(UIState state)
        {
            if(IsOpen) Hide(false);
            launcher.gameObject.SetActive(Allowed(state));
            journalLauncher.gameObject.SetActive(Allowed(state) && state!=UIState.Completion);
            if(launcher.gameObject.activeSelf) launcher.transform.SetAsLastSibling();
            if(journalLauncher.gameObject.activeSelf) journalLauncher.transform.SetAsLastSibling();
        }
        private void Update()
        {
            if(ui && (ui.State==UIState.Completion || ui.ModuleInteraction) && !IsOpen && launcher.gameObject.activeSelf!=Allowed(ui.State))
                launcher.gameObject.SetActive(Allowed(ui.State));
            var keyboard=Keyboard.current;
            if(keyboard==null)return;
            if(ui.ModuleInteraction)
            {
                journalLauncher.gameObject.SetActive(false);
                return;
            }
            if(keyboard.jKey.wasPressedThisFrame){if(JournalOpen) Close();else OpenJournal();return;}
            if(!keyboard.hKey.wasPressedThisFrame)return;
            if(JournalOpen){if(!journal.ViewingHints)RequestHint();ShowCompact();return;}
            if(IsOpen) Close(); else Open();
        }
        public bool OpenJournal()
        {
            if(JournalOpen)return false;
            if(!Allowed(ui.State) || (ui.State==UIState.Puzzle && Time.timeScale!=0))
            {
                if(!ui.IsTerminal)
                {
                    if(notice!=null)StopCoroutine(notice);
                    notice=StartCoroutine(ExplainBlocked());
                }
                return false;
            }
            returnToCompact=IsOpen;
            if(!IsOpen && !OpenCompact(false))return false;
            compact.SetActive(false);journal.Show(returnToCompact);
            return true;
        }
        private System.Collections.IEnumerator ExplainBlocked()
        {
            unavailable.text="Đóng giao diện hiện tại để mở nhật ký [J].";
            unavailable.transform.SetAsLastSibling();unavailable.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(2);
            unavailable.gameObject.SetActive(false);notice=null;
        }
        private void ShowCompact()
        {
            journal.Hide();returnToCompact=false;compact.SetActive(true);Render();
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(close.gameObject);
        }
        public bool Open()=>OpenCompact(true);
        internal void RequestHint()
        {
            var entry=Current;
            if(entry!=null && entry.Mission!=MissionStage.FinalReport)core.Reports?.Hint(entry.HintId(Level));
        }
        private bool OpenCompact(bool requested)
        {
            if(IsOpen || !Allowed(ui.State)) return false;
            previousFocus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            openedPause=ui.State==UIState.Gameplay;
            if(openedPause && !ui.TryPause()){openedPause=false;return false;}
            shield.SetAsLastSibling();
            shield.gameObject.SetActive(true); launcher.gameObject.SetActive(false);
            journalLauncher.gameObject.SetActive(false);
            var entry=Current;
            if(displayed!=entry || runId!=core.Missions.RunId)Level=1;
            runId=core.Missions.RunId; displayed=entry;
            BindRequest(); Render();
            if(requested)RequestHint();
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject(close.gameObject);
            return true;
        }
        private void BindRequest()
        {
            int id=generation=++nextRequestId;
            previous.onClick.RemoveAllListeners(); next.onClick.RemoveAllListeners(); close.onClick.RemoveAllListeners();
            previous.onClick.AddListener(()=>Step(id,-1)); next.onClick.AddListener(()=>Step(id,1));
            close.onClick.AddListener(()=>{if(id==generation) Close();});
        }
        private void OnProgress()
        {
            if(!IsOpen) return;
            var fresh=Current;
            if(fresh==displayed && runId==core.Missions.RunId){if(JournalOpen)journal.Refresh();return;}
            runId=core.Missions.RunId; displayed=fresh; Level=1; BindRequest(); Render(); if(JournalOpen)journal.Refresh();
        }
        public bool Step(int id,int direction)
        {
            if(!IsOpen || id!=generation || (direction!=1 && direction!=-1)) return false;
            OnProgress();
            if(id!=generation || displayed==null || displayed.Mission==MissionStage.FinalReport) return false;
            var target=Level+direction;
            if(target<1 || target>3) return false;
            Level=target; RequestHint(); Render();
            if(JournalOpen){journal.Refresh();return true;}
            if(EventSystem.current) EventSystem.current.SetSelectedGameObject((direction>0 && next.interactable ? next : previous.interactable ? previous : next).gameObject);
            return true;
        }
        private void Render()
        {
            title.text=displayed==null ? "Hồ sơ ECHO" : titles[(int)displayed.Mission];
            bool ending=displayed?.Mission==MissionStage.FinalReport;
            levelLabel.text=ending ? "Hoàn thành" : "Gợi ý "+Level+" / 3";
            body.text=ending ? displayed.Content(3) : Content(displayed,Level) ?? "Chưa có gợi ý cho thao tác hiện tại.";
            previous.interactable=!ending && displayed!=null && Level>1;
            next.interactable=!ending && displayed!=null && Level<3;
            Link(previous,close,next.interactable?next:close);
            Link(next,previous.interactable?previous:close,close);
            Link(close,next.interactable?next:previous.interactable?previous:close,previous.interactable?previous:next.interactable?next:close);
        }
        private static void Link(Button b,Button left,Button right)
        {
            b.navigation=new UnityEngine.UI.Navigation { mode=UnityEngine.UI.Navigation.Mode.Explicit, selectOnLeft=left,selectOnUp=left,selectOnRight=right,selectOnDown=right };
        }
        public bool Close()
        {
            if(!IsOpen) return false;
            if(JournalOpen && returnToCompact){ShowCompact();return true;}
            Hide(true); return true;
        }
        private void Hide(bool restore)
        {
            generation=0; journal.Hide();compact.SetActive(true);returnToCompact=false;
            shield.gameObject.SetActive(false);journalLauncher.gameObject.SetActive(Allowed(ui.State) && ui.State!=UIState.Completion);
            bool resume=openedPause; openedPause=false;
            launcher.gameObject.SetActive(Allowed(ui.State));
            if(!restore) return;
            if(resume && ui.State==UIState.Paused) ui.Resume();
            else if(EventSystem.current) EventSystem.current.SetSelectedGameObject(previousFocus && previousFocus.activeInHierarchy ? previousFocus : null);
        }
        private void OnDestroy()
        {
            if(core!=null && core.Missions!=null)core.Missions.Changed-=OnProgress;
            if(ui!=null){ui.StateChanged-=OnState;ui.CloseHint=null;}
            if(shield) Destroy(shield.gameObject);
            if(launcher) Destroy(launcher.gameObject);
            if(journalLauncher)Destroy(journalLauncher.gameObject);
            if(unavailable)Destroy(unavailable.gameObject);
        }
    }
}
