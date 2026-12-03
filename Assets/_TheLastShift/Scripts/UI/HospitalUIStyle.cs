using UnityEngine;
using UnityEngine.UI;
namespace TheLastShift.UI
{
 public static class EchoUIStyle
 {
  public static readonly Color Background=new Color(15/255f,24/255f,23/255f,.94f);
  public static readonly Color Secondary=new Color(34/255f,47/255f,43/255f,.94f);
  public static readonly Color Accent=new Color(175/255f,211/255f,184/255f,1);
  public static readonly Color Ink=new Color(239/255f,235/255f,219/255f,1);
  public static readonly Color Warning=new Color(250/255f,160/255f,142/255f,1);
  public static Image Detail(RectTransform parent,string name,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax,Color color)
  {
   var existing=parent.Find(name);
   if(existing!=null)return existing.GetComponent<Image>();
   var detail=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
   var rect=(RectTransform)detail.transform;
   rect.SetParent(parent,false);
   rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;
   var image=detail.GetComponent<Image>();image.color=color;image.raycastTarget=false;
   return image;
  }
  public static void Frame(RectTransform panel,bool warning=false)
  {
   var accent=warning?Warning:Accent;
   Detail(panel,"D3_FrameTop",new Vector2(0,1),Vector2.one,new Vector2(16,-4),new Vector2(-16,-1),accent);
   Detail(panel,"D3_FrameBottom",Vector2.zero,new Vector2(1,0),new Vector2(16,1),new Vector2(-16,2),new Color(accent.r,accent.g,accent.b,.35f));
  }
  public static void Button(Button b,bool primary=false)
  {
   if(b==null)return;var c=b.colors;c.normalColor=primary?new Color(.22f,.37f,.31f,1):Secondary;c.highlightedColor=new Color(.30f,.45f,.37f,1);c.pressedColor=new Color(.12f,.24f,.19f,1);c.selectedColor=c.highlightedColor;c.disabledColor=new Color(.15f,.2f,.24f,.65f);c.fadeDuration=.12f;b.colors=c;
   var image=b.targetGraphic as Image;if(image!=null)image.color=Color.white;
   foreach(var t in b.GetComponentsInChildren<Text>(true)){t.color=Ink;t.fontStyle=FontStyle.Normal;t.raycastTarget=false;}
  }
 }
 // Styles existing controls once, then styles the dynamically created completion view on its state event.
 [DisallowMultipleComponent,DefaultExecutionOrder(300)]
 public sealed class HospitalUIStyle : MonoBehaviour
 {
  [SerializeField] private UIStateManager ui;
  [SerializeField] private TheLastShift.Player.FlashlightController flashlight;
  [SerializeField] private TheLastShift.Inventory.PlayerInventory inventory;
  private Text flashlightStatus;private bool owned,lastOn;
  private void Start(){Apply();BuildStatus();}
  private void BuildStatus(){Canvas canvas=null;foreach(var c in GetComponentsInChildren<Canvas>(true))if(c.name=="GameplayCanvas")canvas=c;if(canvas==null||inventory==null||flashlight==null)return;var go=new GameObject("FlashlightStatus",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(canvas.transform,false);var r=go.GetComponent<RectTransform>();EchoDossierLayout.Anchor(r,new Vector2(1,0),new Vector2(1,.5f),new Vector2(340,48),new Vector2(-50,44));flashlightStatus=go.GetComponent<Text>();flashlightStatus.font=canvas.GetComponentInChildren<Text>(true).font;flashlightStatus.fontSize=26;flashlightStatus.alignment=TextAnchor.MiddleRight;flashlightStatus.color=EchoUIStyle.Ink;flashlightStatus.raycastTarget=false;EchoHospitalDossier.AddHudTextShadow(flashlightStatus);owned=inventory.HasItem("flashlight");UpdateStatus();}
  private void OnItem(TheLastShift.Inventory.ItemDefinition item){if(item!=null&&item.Id=="flashlight"){owned=true;UpdateStatus();}}
  private void UpdateStatus(){if(flashlightStatus==null)return;flashlightStatus.gameObject.SetActive(owned);lastOn=flashlight!=null&&flashlight.IsOn;flashlightStatus.text=lastOn?"F  /  ĐÈN PIN: BẬT":"F  /  ĐÈN PIN: TẮT";}
  private void LateUpdate(){if(owned&&flashlight!=null&&flashlight.IsOn!=lastOn)UpdateStatus();}
  private void OnEnable(){if(ui!=null)ui.StateChanged+=OnState;if(inventory!=null)inventory.ItemAdded+=OnItem;}
  private void OnDisable(){if(ui!=null)ui.StateChanged-=OnState;if(inventory!=null)inventory.ItemAdded-=OnItem;}
  private void OnState(UIState state){if(state==UIState.Completion)ApplyCompletion();}
  public void Apply()
  {
   foreach(var t in GetComponentsInChildren<Text>(true))
   {
    t.color=t.name.Contains("Warning")||t.name=="GameOverTitle"?EchoUIStyle.Warning:EchoUIStyle.Ink;
    if(t.name.Contains("Rule")||t.name.Contains("Identifier")||t.name=="Subtitle"||t.name=="DetailCategory")t.color=EchoUIStyle.Accent;
    t.raycastTarget=false;t.supportRichText=true;t.horizontalOverflow=HorizontalWrapMode.Wrap;if(t.name!="DocumentContent")t.verticalOverflow=VerticalWrapMode.Truncate;
   }
   foreach(var image in GetComponentsInChildren<Image>(true))
   {
    if(image.GetComponent<Button>()!=null)continue;
    string n=image.name;
    if(n=="InventoryPanel"||n=="DocumentPanel"||n=="PuzzleRoot"||n=="GameOverRoot"){var outline=image.GetComponent<Outline>();if(outline!=null)outline.enabled=false;}
    if(n=="InventoryPanel")image.color=new Color(.055f,.086f,.080f,.87f);
    else if(n=="DocumentPanel"||n=="PuzzleRoot"||n=="GameOverRoot")image.color=EchoUIStyle.Background;
    else if(n=="BackgroundOverlay")image.color=new Color(.02f,.04f,.065f,image.transform.parent.name=="InspectRoot"?.65f:.25f);
    else if(n=="InteractionPrompt"||n=="PickupNotification")image.color=new Color(.035f,.060f,.053f,.94f);
    if(n=="InventoryPanel"||n=="DocumentPanel"||n=="PuzzleRoot"||n=="GameOverRoot")
     EchoUIStyle.Frame(image.rectTransform,n=="GameOverRoot");
    if(n=="InteractionPrompt")
    {
     EchoUIStyle.Detail(image.rectTransform,"D3_PromptRail",Vector2.zero,new Vector2(0,1),new Vector2(0,0),new Vector2(3,0),EchoUIStyle.Accent);
     var label=image.GetComponentInChildren<Text>(true);
     if(label!=null)label.fontSize=Mathf.Max(25,label.fontSize);
    }
    else if(n.Contains("Rule")||n=="Crosshair")image.color=EchoUIStyle.Accent;
   }
   foreach(var b in GetComponentsInChildren<Button>(true))EchoUIStyle.Button(b,b.name=="Confirm"||b.name=="RetryHospital");
   foreach(var warning in GetComponentsInChildren<Text>(true))
   {
    if(warning.name!="ChaseWarningText")continue;
    warning.color=EchoUIStyle.Warning;
    warning.fontStyle=FontStyle.Bold;
    warning.fontSize=26;
    var plate=EchoUIStyle.Detail((RectTransform)warning.transform.parent,"D3_ChasePlate",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-330,-55),new Vector2(330,-10),new Color(.12f,.045f,.039f,.94f));
    plate.transform.SetAsFirstSibling();
   }
   var font=GetComponentInChildren<Text>(true)?.font;
   EchoHospitalDossier.Apply(transform,font);
   var puzzle=GetComponentInChildren<TheLastShift.Progression.PuzzlePanel>(true);
   if(puzzle!=null&&font!=null)puzzle.ApplyDossierAppearance(font);
   ApplyCompletion();
  }
  public void ApplyCompletion()
  {
   var view=GetComponent<LevelCompletionView>();if(view==null||view.Root==null)return;
   view.Root.GetComponent<Image>().color=EchoUIStyle.Background;
   foreach(var t in view.Root.GetComponentsInChildren<Text>(true)){t.color=t.name=="Title"?EchoUIStyle.Ink:EchoUIStyle.Accent;t.raycastTarget=false;if(t.name=="Result"){t.text="CA TRỰC ĐÃ KẾT THÚC";t.fontSize=26;}if(t.name=="ClosingLine"){t.text="AN BÌNH  /  BIÊN BẢN RỜI VIỆN\nBạn đã thoát khỏi bệnh viện.";t.fontSize=19;t.rectTransform.sizeDelta=new Vector2(800,70);}}
   EchoUIStyle.Button(view.MenuButton,true);
  }
 }
}




