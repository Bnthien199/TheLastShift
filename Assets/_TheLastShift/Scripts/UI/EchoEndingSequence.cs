using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
namespace TheLastShift.UI
{
 public enum EndingPhase { Dormant, Exit, Revelation, MemoryLoop, FinalTitle, Credits }
 [Serializable] public sealed class EndingCreditsData
 {
  public string team="";
  public string[] members={"[THÀNH VIÊN 1 — ĐIỀN TÊN / VAI TRÒ]","[THÀNH VIÊN 2 — ĐIỀN TÊN / VAI TRÒ]","[THÀNH VIÊN 3 — ĐIỀN TÊN / VAI TRÒ]"};
  public string acknowledgement="Đồ án học tập — Unity / C#";
  public string BuildText()
  {
   string group = team?.Trim();
   string teamLine = string.IsNullOrEmpty(group) || group == "[ĐIỀN TÊN NHÓM]" ? "" : group + "\n";
   string contributors = members == null || members.Length == 0 ? "[ĐIỀN THÀNH VIÊN / VAI TRÒ]" : string.Join("\n", members);
   return "<size=28><b>THÀNH VIÊN NHÓM</b></size>\n"+teamLine+
    "GAME DEVELOPMENT  /  UNITY · C#\nENVIRONMENT · UI  /  TESTING\n"+contributors+
    "\n\n<size=28><b>TÀI NGUYÊN BÊN NGOÀI</b></size>\n<b>ÂM THANH</b>\n"+
    "Chưa tích hợp nội dung âm thanh được xác minh.\n\n"+acknowledgement;
  }
 }
 // Presentation owned exclusively by LevelCompletionView. No progression subscriptions or world resets.
 [DisallowMultipleComponent, DefaultExecutionOrder(500)]
 public sealed class EchoEndingSequence : MonoBehaviour
 {
  public const float Duration=70;
  public EndingPhase Phase {get;private set;}
  public float Elapsed {get;private set;}
  public int StartCount {get;private set;}
  public int ReplayCount {get;private set;}
  public bool IsRunning=>Phase!=EndingPhase.Dormant&&Phase!=EndingPhase.Credits;
  public Button SkipButton {get;private set;}
  public Button ReplayButton {get;private set;}
  public string DisplayedBody=>body!=null?body.text:"";
  public bool CameraOverridden=>shot;
  LevelCompletionView owner;Camera cameraRef;Vector3 receptionPosition,exitPosition;Quaternion receptionRotation,exitRotation;
  float exitFov;bool initialized,shot;InputAction cancel;Image background;RectTransform panel;CanvasGroup textGroup;
  Text header,tag,body,footer;RectTransform creditsRail;Button menu;int rendered=-1;string creditsText;
  public void Initialize(LevelCompletionView view,Font font,Camera camera,Button menuButton)
  {
   if(initialized||view==null||font==null)return;initialized=true;owner=view;cameraRef=camera;menu=menuButton;
   if(cameraRef!=null){receptionPosition=cameraRef.transform.position;receptionRotation=cameraRef.transform.rotation;}
   background=GetComponent<Image>();
   panel=Rect("EchoEndingPresentation",transform,new Vector2(1500,820),Vector2.zero);textGroup=panel.gameObject.AddComponent<CanvasGroup>();
   var paper=panel.gameObject.AddComponent<Image>();paper.color=new Color(23/255f,38/255f,50/255f,.68f);paper.raycastTarget=false;panel.gameObject.AddComponent<EchoPanelGradient>();
   header=Text("EndingTitle",panel,"THE LAST SHIFT",42,new Vector2(1400,70),new Vector2(0,340),EchoUIStyle.Ink);
   tag=Text("EndingRecordHeader",panel,"",23,new Vector2(1400,90),new Vector2(0,245),EchoUIStyle.Accent);
   body=Text("EndingNarrative",panel,"",29,new Vector2(1320,440),new Vector2(0,-15),EchoUIStyle.Ink);
   footer=Text("EndingStatus",panel,"",21,new Vector2(1400,65),new Vector2(0,-285),EchoUIStyle.Accent);
   creditsRail=EchoDossierLayout.Rect(panel,"D9_CreditsRail",1,1,0,0);
   EchoDossierLayout.Block(creditsRail,"D9_CreditsDivider",EchoDossierLayout.Rule,2,660,-333,7);
   EchoDossierLayout.Label(creditsRail,font,"D9_CreditsDossier","AN BÌNH / HỒ SƠ KHÉP LẠI",19,360,46,-555,331,EchoUIStyle.Accent);
   EchoDossierLayout.Label(creditsRail,font,"D9_CreditsIndex","017",124,368,156,-551,19,EchoUIStyle.Accent).fontStyle=FontStyle.Bold;
   EchoDossierLayout.Label(creditsRail,font,"D9_CreditsDate","14.08.2014   /   DỰ ÁN ECHO",18,360,48,-555,-88,EchoDossierLayout.Muted);
   creditsRail.gameObject.SetActive(false);
   SkipButton=Button("SkipEnding","BỎ QUA / ESC",new Vector2(540,-455),font);SkipButton.onClick.AddListener(SkipToCredits);
   ReplayButton=Button("ReplayEnding","XEM LẠI KẾT THÚC",new Vector2(290,-455),font);ReplayButton.onClick.AddListener(Replay);
   menu.GetComponent<RectTransform>().anchoredPosition=new Vector2(-290,-455);menu.GetComponent<RectTransform>().sizeDelta=new Vector2(480,62);EchoUIStyle.Button(menu,true);
   var menuLabel=menu.GetComponentInChildren<Text>(true);if(menuLabel!=null){menuLabel.fontSize=23;menuLabel.rectTransform.sizeDelta=new Vector2(460,62);}
   var data=new EndingCreditsData();var json=Resources.Load<TextAsset>("EndingCredits");if(json!=null){try{JsonUtility.FromJsonOverwrite(json.text,data);}catch(Exception){Debug.LogWarning("EndingCredits JSON invalid; editable placeholders used.");}}
   creditsText=data.BuildText();cancel=new InputAction("EndingSkip",InputActionType.Button,"<Keyboard>/escape");cancel.AddBinding("<Gamepad>/buttonEast");cancel.Enable();panel.gameObject.SetActive(false);SkipButton.gameObject.SetActive(false);ReplayButton.gameObject.SetActive(false);
  }
  RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.sizeDelta=size;r.anchoredPosition=pos;return r;}
  Text Text(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos,Color color){var r=Rect(name,parent,dimensions,pos);var t=r.gameObject.AddComponent<Text>();t.font=owner.Root.GetComponentInChildren<Text>(true).font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;return t;}
  Button Button(string name,string value,Vector2 pos,Font font){var r=Rect(name,transform,new Vector2(480,62),pos);r.gameObject.AddComponent<Image>();var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();var t=Text("Label",r,value,23,new Vector2(460,62),Vector2.zero,EchoUIStyle.Ink);t.font=font;EchoUIStyle.Button(b);return b;}
  public bool Begin()
  {
   if(!initialized||owner==null||!owner.IsCompleted||StartCount!=0)return false;
   StartCount=1;StopGameplayAudio();if(cameraRef!=null){exitPosition=cameraRef.transform.position;exitRotation=cameraRef.transform.rotation;exitFov=cameraRef.fieldOfView;}
   foreach(Transform child in transform)if(child!=panel&&child!=SkipButton.transform&&child!=ReplayButton.transform&&child!=menu.transform)child.gameObject.SetActive(false);
   ResetPresentation();return true;
  }
  void ResetPresentation(){RestoreCamera();Elapsed=0;rendered=-1;Phase=EndingPhase.Exit;panel.gameObject.SetActive(true);Apply();Select(SkipButton);}
  public void Advance(float unscaledDelta)
  {
   if(!IsRunning||owner==null||!owner.IsCompleted||float.IsNaN(unscaledDelta)||float.IsInfinity(unscaledDelta)||unscaledDelta<0)return;
   Elapsed=Mathf.Min(Duration,Elapsed+unscaledDelta);Apply();
  }
  void Update(){if(cancel!=null&&cancel.WasPressedThisFrame()&&IsRunning)SkipToCredits();Advance(Time.unscaledDeltaTime);}
  void LateUpdate()
  {
   if(Phase==EndingPhase.MemoryLoop&&Elapsed>=46&&Elapsed<54&&cameraRef!=null)
   {shot=true;cameraRef.transform.SetPositionAndRotation(receptionPosition,receptionRotation*Quaternion.Euler(0,Mathf.Lerp(-2,2,(Elapsed-46)/8),0));cameraRef.fieldOfView=exitFov;}
   else if(shot)RestoreCamera();
  }
  void Apply()
  {
   Phase=Elapsed<12?EndingPhase.Exit:Elapsed<38?EndingPhase.Revelation:Elapsed<56?EndingPhase.MemoryLoop:Elapsed<70?EndingPhase.FinalTitle:EndingPhase.Credits;
   bool credits=Phase==EndingPhase.Credits;
   float alpha=1;if(Elapsed<5)alpha=Mathf.SmoothStep(0,1,Elapsed/5);if(Elapsed>=46&&Elapsed<54)alpha=1-Mathf.SmoothStep(0,1,Mathf.Min((Elapsed-46)/2,(54-Elapsed)/2));
   background.color=new Color(.052f,.083f,.075f,alpha);textGroup.alpha=Elapsed>=45&&Elapsed<55?1-Mathf.SmoothStep(0,1,Mathf.Min(Elapsed-45,55-Elapsed)):1;
   int cue=Elapsed<6?0:Elapsed<12?1:Elapsed<20?2:Elapsed<27?3:Elapsed<32?4:Elapsed<38?5:Elapsed<46?6:Elapsed<54?7:Elapsed<56?8:Elapsed<62?9:Elapsed<70?10:11;
   if(cue==rendered)return;rendered=cue;LayoutCredits(credits);menu.gameObject.SetActive(credits);ReplayButton.gameObject.SetActive(credits);SkipButton.gameObject.SetActive(!credits);header.text="THE LAST SHIFT";header.color=EchoUIStyle.Ink;body.color=EchoUIStyle.Ink;footer.color=EchoUIStyle.Accent;tag.color=EchoUIStyle.Accent;body.fontSize=29;
   if(Phase==EndingPhase.Exit){tag.text="CA TRỰC CUỐI CÙNG";body.text=cue==0?"Cuối cùng... mình đã ra được.":"Nhưng có điều gì đó không đúng.";footer.text="AN BÌNH / 2026";}
   else if(Phase==EndingPhase.Revelation){tag.text="BỆNH VIỆN AN BÌNH / DỰ ÁN ECHO\nHỒ SƠ MẬT — ECHO-017";body.text="THỜI ĐIỂM SỰ CỐ: 14/08/2014\nTRẠNG THÁI: TÁI DỰNG KÝ ỨC\n\nĐối tượng ECHO-017."+(cue>=3?"\nDanh tính liên kết: MINH.":"")+(cue>=4?"\nKý ức được tái dựng: CA TRỰC CUỐI CÙNG.":"")+(cue>=5?"\nKết quả thoát khỏi mô phỏng: KHÔNG XÁC NHẬN.":"");footer.text="HẠN CHẾ TRUY CẬP / BẢN GHI QUAN SÁT";}
   else if(Phase==EndingPhase.MemoryLoop){tag.text="ECHO RECONSTRUCTION SYSTEM";body.text="RECONSTRUCTION CYCLE: 128\n\nSUBJECT: ECHO-017\nSTATUS: INCOMPLETE\n\nKhởi tạo lại ký ức...";footer.text="BẢN GHI KÝ ỨC / RECEPTION 101";}
   else if(Phase==EndingPhase.FinalTitle){tag.text="CA TRỰC CUỐI CÙNG";body.text="CA TRỰC KẾT THÚC."+(cue>=10?"\n\nNHƯNG KÝ ỨC VẪN TIẾP DIỄN.":"");footer.text="ECHO-017 / END OF RECONSTRUCTION";}
   else {tag.text="CA TRỰC CUỐI CÙNG / CREDITS";body.fontSize=23;body.text=creditsText;footer.text="BẢN TÁI DỰNG ĐÃ KẾT THÚC. CẢM ƠN BẠN ĐÃ CHƠI.";RestoreCamera();Select(menu);}
  }
  void LayoutCredits(bool credits)
  {
   creditsRail.gameObject.SetActive(credits);
   if(credits)
   {
    panel.sizeDelta=new Vector2(1570,846);
    EchoDossierLayout.Place(header.rectTransform,380,96,-548,242);
    EchoDossierLayout.Place(tag.rectTransform,380,95,-548,148);
    EchoDossierLayout.Place(body.rectTransform,1060,606,218,25);
    EchoDossierLayout.Place(footer.rectTransform,1060,64,218,-338);
    header.fontSize=38;header.fontStyle=FontStyle.Bold;tag.fontSize=22;body.lineSpacing=1.13f;
    body.supportRichText=true;
    header.alignment=tag.alignment=footer.alignment=TextAnchor.MiddleLeft;
    body.alignment=TextAnchor.UpperLeft;
   }
   else
   {
    panel.sizeDelta=new Vector2(1500,820);
    EchoDossierLayout.Place(header.rectTransform,1400,70,0,340);
    EchoDossierLayout.Place(tag.rectTransform,1400,90,0,245);
    EchoDossierLayout.Place(body.rectTransform,1320,440,0,-15);
    EchoDossierLayout.Place(footer.rectTransform,1400,65,0,-285);
    header.fontSize=42;header.fontStyle=FontStyle.Normal;tag.fontSize=23;body.lineSpacing=1;
    header.alignment=tag.alignment=body.alignment=footer.alignment=TextAnchor.MiddleCenter;
   }
  }
  // Completion owns the boundary; existing controllers keep cue and footfall ownership.
  void StopGameplayAudio()
  {
   foreach(var environment in UnityEngine.Object.FindObjectsByType<TheLastShift.Environment.EnvironmentAudioController>())if(environment.gameObject.scene==gameObject.scene)environment.enabled=false;
   foreach(var movement in UnityEngine.Object.FindObjectsByType<TheLastShift.AI.WatcherAudioController>())if(movement.gameObject.scene==gameObject.scene)movement.enabled=false;
   foreach(var source in UnityEngine.Object.FindObjectsByType<AudioSource>())if(source.gameObject.scene==gameObject.scene)source.Stop();
  }
  public void SkipToCredits(){if(!IsRunning)return;Elapsed=Duration;Apply();}
  public void Replay(){if(Phase!=EndingPhase.Credits||owner==null||owner.IsLoading)return;ReplayCount++;ResetPresentation();}
  static void Select(Button b){if(EventSystem.current!=null&&b!=null)EventSystem.current.SetSelectedGameObject(b.gameObject);}
  public void RestoreCamera(){if(!shot||cameraRef==null)return;cameraRef.transform.SetPositionAndRotation(exitPosition,exitRotation);cameraRef.fieldOfView=exitFov;shot=false;}
  void OnDisable(){RestoreCamera();cancel?.Disable();}
  void OnEnable(){cancel?.Enable();}
  void OnDestroy(){RestoreCamera();cancel?.Dispose();}
 }
}
