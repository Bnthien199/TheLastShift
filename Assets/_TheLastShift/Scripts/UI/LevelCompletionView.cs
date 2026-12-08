using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TheLastShift.Progression;
namespace TheLastShift.UI
{
    // Owns successful completion only; UIStateManager retains all input/overlay authority.
    [DisallowMultipleComponent]
    public sealed class LevelCompletionView : MonoBehaviour
    {
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private UIStateManager uiState;
        [SerializeField] private Transform overlayParent;
        [SerializeField] private Font font;
        [SerializeField] private string menuScenePath="Assets/_TheLastShift/Scenes/MainMenu.unity";
        private GameObject root;
        private Button menuButton;
        private bool loading;
        private float previousTimeScale=1;
        public EchoEndingSequence Sequence { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool IsLoading => loading;
        private LearningDashboard dashboard;
        public bool DashboardVisible=>dashboard!=null && dashboard.Visible;
        private float creditsAge;
        private bool shownForCredits;
        private void Update()
        {
            if(!IsCompleted || loading || DashboardVisible)return;
            if(Sequence.Phase!=EndingPhase.Credits){creditsAge=0;shownForCredits=false;return;}
            if(shownForCredits || (progression.Hints && progression.Hints.IsOpen))return;
            creditsAge+=Time.unscaledDeltaTime;
            if(creditsAge>=15f)OpenDashboard();
        }
        public void OpenDashboard()
        {
            if(!IsCompleted || loading || Sequence.Phase!=EndingPhase.Credits || progression.Reports?.Snapshot==null)return;
            shownForCredits=true;root.SetActive(false);
            if(dashboard!=null){dashboard.Open();return;}
            var timer=System.Diagnostics.Stopwatch.StartNew();
            dashboard=new LearningDashboard(overlayParent,font,progression.Reports.Snapshot,progression.Reports,ReturnToMenu,PlayAgain,()=>{
                dashboard.Hide();root.SetActive(true);
                if(UnityEngine.EventSystems.EventSystem.current)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(menuButton.gameObject);
            });
            Debug.Log(System.FormattableString.Invariant($"REPORT016 dashboardMs={timer.Elapsed.TotalMilliseconds:F2}"));
        }
        private void PlayAgain()
        {
            if(loading || !DashboardVisible)return;
            loading=true;Time.timeScale=1;
            if(SceneManager.LoadSceneAsync(gameObject.scene.buildIndex)==null){loading=false;Time.timeScale=0;}
        }
        public GameObject Root => root;
        public Button MenuButton => menuButton;
        public int MenuBuildIndex => SceneUtility.GetBuildIndexByScenePath(menuScenePath);
        private void Awake() { if(Application.isPlaying) BuildView(); }
        private void OnEnable() { if(progression!=null) progression.ExitReadyChanged+=OnExitReady; }
        private void Start() { OnExitReady(); }
        private void OnDisable() { if(progression!=null) progression.ExitReadyChanged-=OnExitReady; }
        private void OnDestroy()
        {
            if(menuButton!=null) menuButton.onClick.RemoveListener(OpenDashboard);
            if(IsCompleted) Time.timeScale=previousTimeScale;
        }
        private void OnExitReady()
        {
            if(IsCompleted || !Application.isPlaying || progression==null || !progression.ExitReady || uiState==null) return;
            if(root==null) BuildView();
            if(root==null || !uiState.TryOpenCompletion(root,menuButton.gameObject)) return;
            IsCompleted=true;
            previousTimeScale=Time.timeScale; Time.timeScale=0;
            progression.Missions.Observe("ending_started");
            if (progression.Reports.Saved)
            {
                Sequence.Begin();
                return;
            }

            root.transform.Find("ClosingLine").GetComponent<Text>().text = progression.Reports.SaveError;
            menuButton.GetComponentInChildren<Text>().text = "THỬ LƯU LẠI";
            menuButton.onClick.AddListener(RetryReportSave);
        }

        private void RetryReportSave()
        {
            progression.Reports.Save();
            if (!progression.Reports.Saved) return;
            menuButton.onClick.RemoveListener(RetryReportSave);
            menuButton.GetComponentInChildren<Text>().text = "BÁO CÁO HỌC TẬP";
            Sequence.Begin();
        }
        private void BuildView()
        {
            if(root!=null || overlayParent==null || font==null) return;
            root=new GameObject("CompletionRoot",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            root.transform.SetParent(overlayParent,false);
            var rect=root.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            root.GetComponent<Image>().color=new Color(.018f,.028f,.034f,.98f);
            AddText("Title","THE LAST SHIFT",42,new Vector2(0,110),new Vector2(700,80),new Color(.83f,.9f,.9f));
            AddText("Result","BẠN ĐÃ THOÁT KHỎI BỆNH VIỆN",24,new Vector2(0,25),new Vector2(850,70),new Color(.6f,.76f,.74f));
            AddText("ClosingLine","Ca trực đã kết thúc.",18,new Vector2(0,-40),new Vector2(700,45),new Color(.55f,.6f,.63f));
            var button=new GameObject("CompletionReturnMainMenu",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            button.transform.SetParent(root.transform,false);var br=button.GetComponent<RectTransform>();br.sizeDelta=new Vector2(360,58);br.anchoredPosition=new Vector2(0,-140);
            button.GetComponent<Image>().color=new Color(.12f,.2f,.21f,1);menuButton=button.GetComponent<Button>();menuButton.targetGraphic=button.GetComponent<Image>();
            var label=AddText("MenuLabel","BÁO CÁO HỌC TẬP",20,Vector2.zero,new Vector2(360,58),Color.white);label.transform.SetParent(button.transform,false);
            menuButton.onClick.AddListener(OpenDashboard);
            Sequence=root.AddComponent<EchoEndingSequence>();Sequence.Initialize(this,font,Camera.main,menuButton);root.SetActive(false);
        }
        private Text AddText(string name,string value,int size,Vector2 pos,Vector2 dimensions,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(root.transform,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=dimensions;rect.anchoredPosition=pos;
            var text=go.GetComponent<Text>();text.font=font;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.text=value;text.color=color;text.raycastTarget=false;return text;
        }
        public void ReturnToMenu()
        {
            if(loading || !IsCompleted || uiState==null || uiState.State!=UIState.Completion || MenuBuildIndex<0 || !Application.isPlaying) return;
            loading=true;if(Sequence!=null)Sequence.RestoreCamera();menuButton.interactable=false;Time.timeScale=1;
            if(SceneManager.LoadSceneAsync(MenuBuildIndex,LoadSceneMode.Single)==null){loading=false;menuButton.interactable=true;Time.timeScale=0;}
        }
    }
}
