using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
namespace TheLastShift.UI
{
 [DisallowMultipleComponent]
 public sealed class MainMenuView : MonoBehaviour
 {
  [SerializeField] private Font font;
  [SerializeField] private InputActionAsset controls;
  [SerializeField] private string hospitalPath="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  private GameObject menuContent;private GameObject helpRoot;private Text status;private InputAction cancel;private bool loading;
  private Texture2D shadeTexture;
  private LearningDashboard reportDashboard;
  public Button StartButton {get;private set;}
  public Button HelpButton {get;private set;}
  public Button QuitButton {get;private set;}
  public Button CloseHelpButton {get;private set;}
  public bool IsLoading=>loading;
  public bool HelpVisible=>helpRoot!=null&&helpRoot.activeSelf;
  public bool EditorQuitRequested {get;private set;}
  public int HospitalBuildIndex=>SceneUtility.GetBuildIndexByScenePath(hospitalPath);
  public const string Instructions="WASD — Di chuyển\nChuột — Quan sát\nShift — Chạy\nE — Tương tác\nF — Đèn pin\nTab — Túi đồ\nEsc — Đóng giao diện\n\nKhi con trỏ tự do: nhấp chuột để tiếp tục quan sát.";
  private void Awake()
  {
   if(font==null||controls==null){Debug.LogError("MainMenuView requires the approved font and controls.",this);return;}
   Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
   cancel=controls.FindAction("UI/Cancel",true).Clone();Build();
  }
  private void OnEnable(){cancel?.Enable();}
  private void OnDisable(){cancel?.Disable();}
  private void OnDestroy(){cancel?.Dispose();if(shadeTexture!=null)Destroy(shadeTexture);}
  private void Update(){if(HelpVisible&&cancel!=null&&cancel.WasPressedThisFrame())ShowHelp(false);}
  private RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
  {var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.sizeDelta=size;r.anchoredPosition=position;return r;}
  private Text Label(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos,Color color)
  {var r=Rect(name,parent,dimensions,pos);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;}
  private Button Button(string name,Transform parent,string value,Vector2 pos,bool primary=false)
  {var r=Rect(name,parent,new Vector2(430,64),pos);r.gameObject.AddComponent<Image>();var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();var text=Label("Label",r,value,25,new Vector2(390,64),new Vector2(0,0),EchoUIStyle.Ink);text.alignment=TextAnchor.MiddleCenter;EchoUIStyle.Button(b,primary);return b;}
  private void Build()
  {
   var g=new GameObject("MainMenuCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));g.transform.SetParent(transform,false);
   var canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
   var scaler=g.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
   var bg=Rect("MenuBackground",g.transform,new Vector2(1920,1080),Vector2.zero);
   bg.gameObject.AddComponent<Image>().color=EchoModernUI.Background;
   bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.sizeDelta=Vector2.zero;
   var plate=Rect("M15_HospitalBackground",bg,new Vector2(1280,1080),new Vector2(320,0));
   var photo=plate.gameObject.AddComponent<RawImage>();photo.texture=Resources.Load<Texture2D>("DossierMenuPlate");
   photo.uvRect=new Rect(.15f,0,.70f,1);photo.color=photo.texture==null?EchoModernUI.Background:new Color(.82f,.84f,.87f,1);photo.raycastTarget=false;
   var content=Rect("MenuContent",g.transform,new Vector2(1920,1080),Vector2.zero);menuContent=content.gameObject;
   var shade=Rect("M15_MenuShade",bg,new Vector2(1250,1080),new Vector2(-335,0));
   shadeTexture=new Texture2D(128,1,TextureFormat.RGBA32,false);shadeTexture.name="Menu readability fade";shadeTexture.wrapMode=TextureWrapMode.Clamp;
   var pixels=new Color[128];for(int i=0;i<pixels.Length;i++){float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,1,i/127f));pixels[i]=new Color(11/255f,13/255f,17/255f,alpha*.98f);}
   shadeTexture.SetPixels(pixels);shadeTexture.Apply(false,true);
   var shadeImage=shade.gameObject.AddComponent<RawImage>();shadeImage.texture=shadeTexture;shadeImage.raycastTarget=false;
   EchoDossierLayout.Block(content,"M15_BrandAccent",EchoModernUI.Accent,44,4,-818,439);
   Label("M15_Location",content,"AN BÌNH  /  CA ĐÊM",20,new Vector2(600,38),new Vector2(-540,472),EchoModernUI.Muted);
   var title=Label("Title",content,"THE LAST\nSHIFT",112,new Vector2(650,246),new Vector2(-515,260),EchoModernUI.Text);
   title.fontStyle=FontStyle.Bold;title.lineSpacing=.90f;
   Label("Subtitle",content,"CA TRỰC CUỐI CÙNG",26,new Vector2(600,46),new Vector2(-540,91),EchoModernUI.Muted);
   StartButton=Button("StartNewGame",content,"BẮT ĐẦU CA TRỰC",new Vector2(-560,-35),true);
   HelpButton=Button("ShowInstructions",content,"HƯỚNG DẪN",new Vector2(-560,-215));
   QuitButton=Button("QuitGame",content,"THOÁT GAME",new Vector2(-560,-293));
   EchoModernUI.Action(StartButton,560,80,-560,-35,true);
   EchoModernUI.Action(HelpButton,560,64,-560,-215);
   EchoModernUI.Action(QuitButton,560,64,-560,-293);
   status=Label("MenuStatus",content,"Bắt đầu một ca trực mới tại bệnh viện An Bình.",21,new Vector2(600,70),new Vector2(-540,-405),EchoModernUI.Muted);
   Label("M15_Footer",content,"CHUỘT / PHÍM MŨI TÊN ĐỂ CHỌN    •    ENTER ĐỂ XÁC NHẬN",17,new Vector2(700,40),new Vector2(-490,-485),EchoModernUI.Muted);
   Label("M15_HospitalCaption",content,"BỆNH VIỆN AN BÌNH",20,new Vector2(600,42),new Vector2(540,-465),EchoModernUI.Muted).alignment=TextAnchor.MiddleRight;
   var store=TheLastShift.Progression.LearningReportStore.ForPlayer();
   var latest=store.Latest(out var warning);
   if(warning!=null)status.text=warning;
   if(latest!=null)
   {
    var last=Button("LatestLearningReport",content,"BÁO CÁO GẦN NHẤT",new Vector2(505,-340));
    last.onClick.AddListener(()=>{
     menuContent.SetActive(false);
     if(reportDashboard!=null){reportDashboard.Open();return;}
     reportDashboard=new LearningDashboard(g.transform,font,latest,null,()=>{
      reportDashboard.Hide();menuContent.SetActive(true);
      if(EventSystem.current)EventSystem.current.SetSelectedGameObject(last.gameObject);
     },StartNewGame);
    });
   }
   StartButton.onClick.AddListener(StartNewGame);HelpButton.onClick.AddListener(()=>ShowHelp(true));QuitButton.onClick.AddListener(RequestQuit);
   var help=Rect("HelpRoot",g.transform,new Vector2(1100,860),Vector2.zero);
   help.gameObject.AddComponent<Image>().color=EchoModernUI.Panel;helpRoot=help.gameObject;
   EchoDossierLayout.Block(help,"M15_HelpAccent",EchoModernUI.Accent,52,4,-461,366);
   Label("HelpHeader",help,"HƯỚNG DẪN",52,new Vector2(950,80),new Vector2(0,292),EchoModernUI.Text).fontStyle=FontStyle.Bold;
   Label("M15_HelpNote",help,"Mọi ca trực đều bắt đầu bằng việc quan sát.",23,new Vector2(950,46),new Vector2(0,222),EchoModernUI.Muted);
   var guide=Label("Bindings",help,Instructions,29,new Vector2(950,448),new Vector2(0,-40),EchoModernUI.Text);guide.lineSpacing=1.08f;
   CloseHelpButton=Button("CloseInstructions",help,"QUAY LẠI",new Vector2(-292,-350));
   EchoModernUI.Action(CloseHelpButton,366,64,-292,-350);
   Label("M15_HelpEscape",help,"ESC  /  QUAY LẠI",20,new Vector2(400,48),new Vector2(275,-350),EchoModernUI.Muted).alignment=TextAnchor.MiddleRight;
   CloseHelpButton.onClick.AddListener(()=>ShowHelp(false));helpRoot.SetActive(false);
   var eventSystem=Object.FindAnyObjectByType<EventSystem>();if(eventSystem==null){var e=new GameObject("MenuEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));e.transform.SetParent(transform,false);eventSystem=e.GetComponent<EventSystem>();e.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
   eventSystem.SetSelectedGameObject(StartButton.gameObject);
  }
  public void ShowHelp(bool value){if(loading||helpRoot==null)return;helpRoot.SetActive(value);if(menuContent!=null)menuContent.SetActive(!value);StartButton.interactable=HelpButton.interactable=QuitButton.interactable=!value;var es=EventSystem.current;if(es!=null)es.SetSelectedGameObject(value?CloseHelpButton.gameObject:HelpButton.gameObject);}
  public void StartNewGame()
  {
   if(loading||HelpVisible||!Application.isPlaying||HospitalBuildIndex<0)return;loading=true;Time.timeScale=1;StartButton.interactable=HelpButton.interactable=QuitButton.interactable=false;
   if(SceneManager.LoadSceneAsync(HospitalBuildIndex,LoadSceneMode.Single)==null){loading=false;StartButton.interactable=HelpButton.interactable=QuitButton.interactable=true;}
  }
  public void RequestQuit()
  {
   if(loading)return;
#if UNITY_EDITOR
   EditorQuitRequested=true;if(status!=null)status.text="EDITOR / Thoát game hoạt động trong bản Windows. Phiên Editor vẫn được giữ mở.";
#else
   Application.Quit();
#endif
  }
 }
}

