using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TheLastShift.Audio;
namespace TheLastShift.UI
{
 public sealed class AudioSettingsPanel
 {
  public GameObject Root {get;private set;}
  public Slider Master {get;private set;} public Slider Ambience {get;private set;} public Slider SFX {get;private set;}
  readonly List<GameObject> audioRows=new List<GameObject>(), displayRows=new List<GameObject>();
  readonly Button[] options=new Button[8];
  Button page,reset;
  Slider sensitivity;
  bool display;
  public Button Back {get;private set;}
  static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos)
  {var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.sizeDelta=size;r.anchoredPosition=pos;return r;}
  public static Text Label(Transform parent,Font font,string name,string value,Vector2 pos,Vector2 size,int fontSize=26)
  {var r=Rect(name,parent,size,pos);var text=r.gameObject.AddComponent<Text>();text.font=font;text.text=value;text.fontSize=fontSize;text.color=EchoUIStyle.Ink;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;}
  public static Button Button(Transform parent,Font font,string name,string value,Vector2 pos,Action action)
  {var r=Rect(name,parent,new Vector2(480,64),pos);var image=r.gameObject.AddComponent<Image>();var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;Label(r,font,"Label",value,Vector2.zero,new Vector2(460,64),24);EchoUIStyle.Button(button);button.onClick.AddListener(()=>action());return button;}
  public static GameObject Panel(Transform parent,string name)
  {var r=Rect(name,parent,new Vector2(1000,820),Vector2.zero);r.gameObject.AddComponent<Image>().color=EchoUIStyle.Background;EchoUIStyle.Frame(r,name=="ConfirmUnsavedProgress");return r.gameObject;}
  public AudioSettingsPanel(Transform parent,Font font,Action back)
  {
   Root=Panel(parent,"AudioSettings");
   var dossier=(RectTransform)Root.transform;
   EchoDossierLayout.Place(dossier,1080,826,0,0);Root.GetComponent<Image>().color=EchoModernUI.Panel;EchoModernUI.HideLegacyFrame(dossier);
   EchoDossierLayout.Block(dossier,"M15_SettingsAccent",EchoModernUI.Accent,48,4,-468,365);
   EchoDossierLayout.Label(dossier,font,"Title","CÀI ĐẶT",49,984,78,0,270,EchoModernUI.Text).fontStyle=FontStyle.Bold;
   EchoDossierLayout.Label(dossier,font,"D9_AudioNote","Âm thanh, chuột và hiển thị",20,984,40,0,209,EchoModernUI.Muted);
   int audioStart=dossier.childCount;
   Master=Row(font,"MasterVolume","ÂM LƯỢNG TỔNG",110);Ambience=Row(font,"AmbienceVolume","ÂM NỀN",-24);SFX=Row(font,"SFXVolume","HIỆU ỨNG",-158);
   Master.onValueChanged.AddListener(v=>AudioPreferences.Set(v,Ambience.value,SFX.value));Ambience.onValueChanged.AddListener(v=>AudioPreferences.Set(Master.value,v,SFX.value));SFX.onValueChanged.AddListener(v=>AudioPreferences.Set(Master.value,Ambience.value,v));
   for(int i=audioStart;i<dossier.childCount;i++)audioRows.Add(dossier.GetChild(i).gameObject);
   DisplayPreferences.Load();
   int start=dossier.childCount;
   sensitivity=Row(font,"MouseSensitivity","ĐỘ NHẠY CHUỘT",110);
   sensitivity.minValue=.25f;sensitivity.maxValue=3;
   sensitivity.onValueChanged.AddListener(DisplayPreferences.SetSensitivity);
   for(int i=0;i<options.Length;i++){
    int row=i;var btn=Button(dossier,font,"DisplayOption"+i,"",Vector2.zero,()=>{DisplayPreferences.Cycle(row);RefreshDisplay();});
    EchoModernUI.Action(btn,458,54,i%2==0?-247:247,21-(i/2)*65);
    options[i]=btn;
   }
   for(int i=start;i<dossier.childCount;i++)displayRows.Add(dossier.GetChild(i).gameObject);
   page=Button(dossier,font,"SettingsPage","CHUỘT / HÌNH ẢNH",Vector2.zero,()=>SetPage(!display));

   reset=Button(dossier,font,"SettingsReset","MẶC ĐỊNH",Vector2.zero,()=>{
    if(display){DisplayPreferences.Reset();RefreshDisplay();}else{AudioPreferences.Set(1,1,1);Show();}
   });

   Back=Button(Root.transform,font,"BackAudioSettings","QUAY LẠI",Vector2.zero,()=>{if(display){SetPage(false);if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(page.gameObject);}else back();});
   ApplyFooterAppearance();
   EchoDossierLayout.LinkVertical(Master,Ambience,SFX,Back);
   Root.SetActive(false);
  }
  internal void ApplyFooterAppearance()
  {
   EchoModernUI.Action(Back,275,64,-346,-321);
   EchoModernUI.Action(page,330,64,0,-321);
   EchoModernUI.Action(reset,270,64,346,-321);
  }
  Slider Row(Font font,string name,string title,float y)
  {
   EchoDossierLayout.Block(Root.transform,name+"Rail",EchoModernUI.Rule,984,1,0,y-47);
   EchoDossierLayout.Label(Root.transform,font,name+"Title",title,25,720,43,-132,y+46,EchoModernUI.Text).fontStyle=FontStyle.Bold;
   var percent=EchoDossierLayout.Label(Root.transform,font,name+"Percent","100%",29,145,58,410,y,EchoModernUI.Text,TextAnchor.MiddleRight);
   var r=Rect(name,Root.transform,new Vector2(720,44),new Vector2(-132,y));var track=r.gameObject.AddComponent<Image>();track.color=EchoModernUI.Surface;
   var fill=Rect("Fill",r,new Vector2(720,16),Vector2.zero);fill.anchorMin=new Vector2(0,.3f);fill.anchorMax=new Vector2(1,.7f);fill.sizeDelta=Vector2.zero;var fi=fill.gameObject.AddComponent<Image>();fi.color=EchoModernUI.Accent;fi.raycastTarget=false;
   var handle=Rect("Handle",r,new Vector2(24,0),Vector2.zero);var hi=handle.gameObject.AddComponent<Image>();hi.color=EchoModernUI.Text;
   var slider=r.gameObject.AddComponent<Slider>();slider.targetGraphic=hi;
   var colors=slider.colors;colors.highlightedColor=EchoModernUI.Focus;colors.selectedColor=EchoModernUI.Focus;slider.colors=colors;slider.fillRect=fill;slider.handleRect=handle;slider.minValue=0;slider.maxValue=1;slider.onValueChanged.AddListener(v=>percent.text=Mathf.RoundToInt(v*100)+"%");return slider;
  }
  void RefreshDisplay(){
   sensitivity.SetValueWithoutNotify(DisplayPreferences.Sensitivity);
   Root.transform.Find("MouseSensitivityPercent").GetComponent<Text>().text=Mathf.RoundToInt(sensitivity.value*100)+"%";
   for(int i=0;i<options.Length;i++)options[i].GetComponentInChildren<Text>().text=DisplayPreferences.Caption(i);
  }
  void SetPage(bool show){
   display=show;
   foreach(var g in audioRows)g.SetActive(!show);
   foreach(var g in displayRows)g.SetActive(show);
   page.GetComponentInChildren<Text>().text=show?"ÂM THANH":"CHUỘT / HÌNH ẢNH";
   if(show){RefreshDisplay();EchoDossierLayout.LinkVertical(new Selectable[]{sensitivity}.Concat(options.Cast<Selectable>()).Concat(new Selectable[]{Back,page,reset}).ToArray());}
   else EchoDossierLayout.LinkVertical(Master,Ambience,SFX,Back,page,reset);
   if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(show?sensitivity.gameObject:Master.gameObject);
  }
  public void Show(){SetPage(false);Master.SetValueWithoutNotify(AudioPreferences.Master);Ambience.SetValueWithoutNotify(AudioPreferences.Ambience);SFX.SetValueWithoutNotify(AudioPreferences.SFX);Root.SetActive(true);foreach(var slider in new[]{Master,Ambience,SFX})Root.transform.Find(slider.name+"Percent").GetComponent<Text>().text=Mathf.RoundToInt(slider.value*100)+"%";if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(Master.gameObject);}
 }
}
