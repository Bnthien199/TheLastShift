using System;
using UnityEngine;
using TheLastShift.AI;
using TheLastShift.Progression;
using TheLastShift.UI;
namespace TheLastShift.Environment
{
 [DisallowMultipleComponent]
 public sealed class HospitalHorrorEvents : MonoBehaviour
 {
  [SerializeField] private GameProgressionManager progression;
  [SerializeField] private WatcherAI watcher;
  [SerializeField] private Transform player;
  [SerializeField] private LightingStateController lighting;
  [SerializeField] private UIStateManager ui;
  [SerializeField] private GameplayHUD hud;
  [SerializeField] private Light operatingLight,laboratoryLight,isolationLight;
  [SerializeField] private Bounds laboratoryArea=new Bounds(new Vector3(4.5f,5.2f,5),new Vector3(6,2.5f,3));
  [SerializeField] private Bounds isolationArea=new Bounds(new Vector3(25.5f,5.2f,5.5f),new Vector3(4,2.5f,3));
  private readonly bool[] fired=new bool[3];
  private readonly int[] counts=new int[3];
  private readonly float[] elapsed={-1,-1,-1}, baseline=new float[3];
  private readonly Color[] colors=new Color[3];
  private bool revealed, heardIntake, heardRelay;
  private float intakeAge;
  private EnvironmentAudioController audioEnvironment;
  private void Start(){audioEnvironment=FindFirstObjectByType<EnvironmentAudioController>();}
  private void TickMissionAtmosphere(float dt)
  {
   var run=progression!=null?progression.Missions:null;
   if(run==null)return;
   if(!heardIntake && !run.Done(MissionStage.NightShift))
   {
    intakeAge+=dt;
    if(intakeAge>=7){heardIntake=true;audioEnvironment?.PlayDistantWardSound(false);}
   }
   if(!heardRelay && run.Done(MissionStage.NightShift) && !run.Done(MissionStage.PowerFailure)
      && (run.Has("fuse_01") || run.Has("fuse_02")))
   {heardRelay=true;audioEnvironment?.PlayDistantWardSound(true);}
  }
  private float poll;
  private string pending="";
  public event Action<int> CueStarted;
  public string LastWarning {get;private set;}="";
  public bool HasFired(int index)=>index>=0&&index<3&&fired[index];
  public int FireCount(int index)=>index>=0&&index<3?counts[index]:0;
  public bool IsCueActive(int index)=>index>=0&&index<3&&elapsed[index]>=0;
  private Light Target(int index)=>index==0?operatingLight:index==1?laboratoryLight:isolationLight;
  private void OnEnable()
  {
   if(progression!=null)progression.FlagChanged+=OnFlag;
   if(watcher!=null){watcher.StateChanged+=OnWatcher;OnWatcher(watcher.State);}
  }
  private void OnDisable()
  {
   if(progression!=null)progression.FlagChanged-=OnFlag;
   if(watcher!=null)watcher.StateChanged-=OnWatcher;
   for(int i=0;i<3;i++)if(elapsed[i]>=0){var target=Target(i);if(target!=null)target.color=colors[i];elapsed[i]=-1;}
   if(lighting!=null)lighting.RefreshPowerState();
  }
  private void OnWatcher(WatcherState state)
  {
   if(state==WatcherState.Dormant)return;
   revealed=true;
   if(progression!=null&&progression.IsFlagSet(GameProgressionManager.PowerRestored))StartCue(0);
  }
  private void OnFlag(string id)
  {
   if(id==GameProgressionManager.PowerRestored)
   {
    if(lighting!=null)lighting.RefreshPowerState();
    for(int i=0;i<3;i++)if(elapsed[i]>=0&&Target(i)!=null)baseline[i]=Target(i).intensity;
    if(revealed)StartCue(0);
   }
  }
  public void EvaluatePosition(Vector3 position)
  {
   if(progression==null)return;
   if(revealed && progression.Missions!=null && !progression.Missions.Done(MissionStage.Investigation) && laboratoryArea.Contains(position))StartCue(1);
   if(progression.IsFlagSet(GameProgressionManager.IsolationUnlocked)&&isolationArea.Contains(position))StartCue(2);
  }
  private void StartCue(int index)
  {
   if(fired[index])return;fired[index]=true;counts[index]++;elapsed[index]=0;
   var target=Target(index);if(target!=null){baseline[index]=target.intensity;colors[index]=target.color;}
   pending=index==0?"ECHO / TÍN HIỆU HIỆN DIỆN — PHÒNG MỔ 202":index==1?"ECHO 203 / MẤT ĐỒNG BỘ TÍN HIỆU KÝ ỨC":"ECHO-017 / CẢNH BÁO KHU CÁCH LY";
   LastWarning=pending;FlushWarning();CueStarted?.Invoke(index);
  }
  private void FlushWarning()
  {
   if(pending.Length==0||hud==null||ui==null||ui.State!=UIState.Gameplay)return;
   hud.ShowNotification(pending);pending="";
  }
  public void TickPresentation(float deltaTime)
  {
   FlushWarning();
   for(int i=0;i<3;i++)
   {
    if(elapsed[i]<0)continue;elapsed[i]+=Mathf.Max(0,deltaTime);
    var target=Target(i);float duration=i==2?2.4f:1.8f;
    if(elapsed[i]>=duration)
    {
     if(target!=null)target.color=colors[i];elapsed[i]=-1;
     if(lighting!=null)lighting.RefreshPowerState();continue;
    }
    float wave=Mathf.Sin(Mathf.PI*elapsed[i]/duration);
    // One gentle dip, not a strobe. Never disables safety/navigation light.
    if(target!=null){target.intensity=baseline[i]*(1-(i==0?.18f:.13f)*wave*wave);if(i==2)target.color=Color.Lerp(colors[i],new Color(.85f,.25f,.2f),wave*.35f);}
   }
  }
  private void Update()
  {
   if(Time.deltaTime<=0 || (ui!=null && (ui.IsPaused || ui.IsTerminal)))return;
   if(ui==null || ui.State==UIState.Gameplay) TickMissionAtmosphere(Time.deltaTime);
   poll-=Time.deltaTime;
   if(poll<=0){poll=.1f;if(player!=null)EvaluatePosition(player.position);}
   TickPresentation(Time.deltaTime);
  }
 }
}