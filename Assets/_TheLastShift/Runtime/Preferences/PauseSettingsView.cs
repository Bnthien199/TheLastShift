using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TheLastShift.Audio;
namespace TheLastShift.UI
{
 [DefaultExecutionOrder(400)]
 public sealed class PauseSettingsView : MonoBehaviour
 {
  public GameObject PauseRoot {get;private set;}
  public AudioSettingsPanel Settings {get;private set;}
  public Button ResumeButton {get;private set;} public Button SettingsButton {get;private set;} public Button MenuButton {get;private set;}
  public Button ConfirmMenuButton {get;private set;}
  public bool ConfirmationVisible=>confirmation!=null&&confirmation.activeSelf;
  UIStateManager manager;GameObject choices,confirmation,menuContent;InputAction cancel;bool loading;
  public void Initialize(UIStateManager ui,Transform parent,Font font,MainMenuView menu=null)
  {
   manager=ui;
   if(manager!=null)
   {
    PauseRoot=AudioSettingsPanel.Panel(parent,"PauseMenu");choices=new GameObject("PauseChoices",typeof(RectTransform));choices.transform.SetParent(PauseRoot.transform,false);
    var veil=(RectTransform)PauseRoot.transform;
    veil.anchorMin=Vector2.zero;veil.anchorMax=Vector2.one;veil.offsetMin=Vector2.zero;veil.offsetMax=Vector2.zero;
    veil.GetComponent<Image>().color=new Color32(6,10,10,175);
    veil.Find("D3_FrameTop").gameObject.SetActive(false);veil.Find("D3_FrameBottom").gameObject.SetActive(false);
    var card=EchoDossierLayout.Block(choices.transform,"D9_PauseDossier",EchoModernUI.Panel,1150,714,0,0,true).rectTransform;
    EchoDossierLayout.Block(card,"M15_PauseAccent",EchoModernUI.Accent,48,4,-503,299);
    EchoDossierLayout.Block(choices.transform,"D9_PauseSplit",EchoModernUI.Rule,1,406,-40,-8);
    EchoDossierLayout.Label(choices.transform,font,"D9_PauseLabel","CA TRỰC CUỐI CÙNG",20,390,40,-312,131,EchoModernUI.Muted);
    var title=EchoDossierLayout.Label(choices.transform,font,"Title","TẠM DỪNG",62,426,97,-304,57,EchoModernUI.Text);title.fontStyle=FontStyle.Bold;
    EchoDossierLayout.Label(choices.transform,font,"D9_PauseHint","Esc để tiếp tục ca trực.",25,394,60,-310,-34,EchoModernUI.Muted);
    EchoDossierLayout.Label(choices.transform,font,"D9_PauseFooter","ESC  /  QUAY LẠI TRÒ CHƠI",20,1054,32,0,-306,EchoModernUI.Muted);
    ResumeButton=AudioSettingsPanel.Button(choices.transform,font,"ResumeGameplay","TIẾP TỤC",new Vector2(0,65),()=>manager.Resume());
    SettingsButton=AudioSettingsPanel.Button(choices.transform,font,"PauseSettings","CÀI ĐẶT",new Vector2(0,-35),()=>manager.OpenPauseSettings());
    MenuButton=AudioSettingsPanel.Button(choices.transform,font,"RequestMenu","VỀ MENU CHÍNH",new Vector2(0,-135),()=>{confirmation.SetActive(true);choices.SetActive(false);Select(ConfirmMenuButton);});
    EchoModernUI.Action(ResumeButton,484,76,253,113,true);
    EchoModernUI.Action(SettingsButton,484,76,253,15);
    EchoModernUI.Action(MenuButton,484,76,253,-83);
    EchoDossierLayout.LinkVertical(ResumeButton,SettingsButton,MenuButton);
    confirmation=AudioSettingsPanel.Panel(PauseRoot.transform,"ConfirmUnsavedProgress");AudioSettingsPanel.Label(confirmation.transform,font,"Warning","VỀ MENU CHÍNH?\nTiến trình ca trực chưa lưu sẽ bị mất.",new Vector2(0,110),new Vector2(880,160),29);
    ConfirmMenuButton=AudioSettingsPanel.Button(confirmation.transform,font,"ConfirmReturnMenu","ĐỒNG Ý — VỀ MENU",new Vector2(0,-45),ReturnMenu);
    var cancelMenu=AudioSettingsPanel.Button(confirmation.transform,font,"CancelReturnMenu","Ở LẠI",new Vector2(0,-145),DismissConfirmation);
    confirmation.GetComponent<Image>().color=EchoModernUI.Panel;EchoModernUI.HideLegacyFrame(confirmation.transform);
    EchoModernUI.Action(ConfirmMenuButton,680,68,0,-45,true);EchoModernUI.Action(cancelMenu,680,68,0,-145);
    EchoDossierLayout.LinkVertical(ConfirmMenuButton,cancelMenu);confirmation.SetActive(false);
    Settings=new AudioSettingsPanel(PauseRoot.transform,font,()=>manager.ClosePauseSettings());manager.ConfigurePause(PauseRoot);manager.DismissPauseDialog=DismissIfVisible;manager.StateChanged+=Refresh;PauseRoot.SetActive(false);
   }
   else
   {
    menuContent=menu.StartButton.transform.parent.gameObject;Settings=new AudioSettingsPanel(parent,font,CloseMenuSettings);
    SettingsButton=AudioSettingsPanel.Button(menuContent.transform,font,"MainMenuAudioSettings","CÀI ĐẶT",new Vector2(215,-60),()=>{if(menu.IsLoading||menu.HelpVisible)return;menuContent.SetActive(false);Settings.Show();});
    EchoModernUI.Action(SettingsButton,560,64,-560,-137);
    EchoDossierLayout.LinkVertical(menu.StartButton,SettingsButton,menu.HelpButton,menu.QuitButton);
    cancel=new InputAction("SettingsBack",InputActionType.Button,"<Keyboard>/escape");cancel.Enable();
   }
  }
  void Start(){ApplyAppearance();}
  void ApplyAppearance()
  {
   if(manager==null||PauseRoot==null)return;
   EchoModernUI.Action(ResumeButton,484,76,253,113,true);
   EchoModernUI.Action(SettingsButton,484,76,253,15);
   EchoModernUI.Action(MenuButton,484,76,253,-83);
   EchoModernUI.Action(ConfirmMenuButton,680,68,0,-45,true);
   EchoModernUI.Action(confirmation.transform.Find("CancelReturnMenu").GetComponent<Button>(),680,68,0,-145);
   EchoModernUI.Action(Settings.Back,380,68,-304,-321);
   foreach(var label in PauseRoot.GetComponentsInChildren<Text>(true))
    label.color=label.name=="Warning"?EchoModernUI.Focus:label.name=="D9_PauseLabel"||label.name=="D9_PauseHint"||label.name=="D9_PauseFooter"||label.name=="D9_AudioNote"?EchoModernUI.Muted:EchoModernUI.Text;
  }
  void Update(){if(manager==null&&Settings!=null&&Settings.Root.activeSelf&&cancel!=null&&cancel.WasPressedThisFrame())CloseMenuSettings();}
  void CloseMenuSettings(){Settings.Root.SetActive(false);menuContent.SetActive(true);Select(SettingsButton);}
  void Refresh(UIState state)
  {if(state==UIState.Paused){ApplyAppearance();Settings.Root.SetActive(false);confirmation.SetActive(false);choices.SetActive(true);Select(ResumeButton);}else if(state==UIState.AudioSettings){choices.SetActive(false);confirmation.SetActive(false);Settings.Show();}}
  static void Select(Button button){if(EventSystem.current!=null&&button!=null)EventSystem.current.SetSelectedGameObject(button.gameObject);}
  bool DismissIfVisible(){if(!ConfirmationVisible)return false;DismissConfirmation();return true;}
  void DismissConfirmation(){confirmation.SetActive(false);choices.SetActive(true);Select(MenuButton);}
  public void ReturnMenu()
  {
   if(loading||!ConfirmationVisible||manager==null||!manager.IsPaused)return;
   const string path="Assets/_TheLastShift/Scenes/MainMenu.unity";if(SceneUtility.GetBuildIndexByScenePath(path)<0)return;loading=true;Time.timeScale=1;
   var operation=SceneManager.LoadSceneAsync(path);if(operation==null){loading=false;Time.timeScale=0;}
  }
  void OnDestroy(){cancel?.Dispose();if(manager!=null){manager.StateChanged-=Refresh;manager.DismissPauseDialog=null;}}
 }
 public static class PauseSettingsInstaller
 {
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){SceneManager.sceneLoaded-=Install;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
  static void Install(Scene scene,LoadSceneMode mode)
  {
   AudioPreferences.Prune();var ui=Object.FindAnyObjectByType<UIStateManager>();
   if(ui!=null&&ui.gameObject.scene==scene){var parent=ui.GetComponentsInChildren<Canvas>(true);var canvas=System.Array.Find(parent,c=>c.name=="OverlayCanvas");if(canvas==null)return;var font=ui.GetComponentInChildren<Text>(true).font;ui.gameObject.AddComponent<PauseSettingsView>().Initialize(ui,canvas.transform,font);return;}
   var menu=Object.FindAnyObjectByType<MainMenuView>();if(menu!=null&&menu.gameObject.scene==scene){var canvas=menu.GetComponentInChildren<Canvas>();menu.gameObject.AddComponent<PauseSettingsView>().Initialize(null,canvas.transform,menu.GetComponentInChildren<Text>(true).font,menu);}
  }
 }
}
