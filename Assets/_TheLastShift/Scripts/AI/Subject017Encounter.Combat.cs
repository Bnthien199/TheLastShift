using System;
using System.Linq;
using UnityEngine;
using TheLastShift.Navigation;
using TheLastShift.Presentation;
using TheLastShift.UI;
namespace TheLastShift.AI
{
 public sealed partial class Subject017Encounter
 {
  [SerializeField]bool attacksEnabled=true;
  [SerializeField,Range(0,15)]int allowedAttackRooms=15;
  [SerializeField,Min(.5f)]float missRecoverySeconds=2;
  [SerializeField,Range(1,30)]float attackFacingLimit=15;
  Subject017StrikeProfile strike;SkinnedMeshRenderer strikeSkin;BoneWeight[] strikeWeights;Vector3[] strikeVertices;Matrix4x4[] strikeBind;WatcherGameOverView terminalView;
  bool attackPreparing,attackConsumed;float attackCooldown;float strikeYaw;Vector3 strikeTarget;
  public int AttackStarts{get;private set;}public int ConfirmedHits{get;private set;}public int AttackMisses{get;private set;}public int AttackCancels{get;private set;}public int HitTests{get;private set;}public int BlockedHits{get;private set;}
  public int LastHitVertex{get;private set;}=-1;public float LastHitClipTime{get;private set;}=-1;public string LastAttackIssue{get;private set;}
  public long InitiationTicks{get;private set;}public long InitiationMaxTicks{get;private set;}public int InitiationCalls{get;private set;}public long HitTicks{get;private set;}public long HitMaxTicks{get;private set;}
  public float AttackClipTime=>animator!=null&&strike!=null&&animator.GetCurrentAnimatorStateInfo(0).IsName("Attack")?animator.GetCurrentAnimatorStateInfo(0).normalizedTime*strike.clipSeconds:0;
  void InitializeStrike(){strike=Resources.Load<Subject017StrikeProfile>("Subject017StrikeProfile");strikeSkin=motor.GetComponentInChildren<SkinnedMeshRenderer>();terminalView=UnityEngine.Object.FindAnyObjectByType<WatcherGameOverView>();terminalAudio=UnityEngine.Object.FindAnyObjectByType<TheLastShift.Environment.EnvironmentAudioController>();if(strike!=null&&strike.sourceMesh==strikeSkin.sharedMesh&&strike.contactVertices!=null&&strike.contactVertices.Length>0&&strike.contactVertices.Length<=32){strikeWeights=strike.sourceMesh.boneWeights;strikeVertices=strike.sourceMesh.vertices;strikeBind=strike.sourceMesh.bindposes;}else{strike=null;LastAttackIssue="Strike profile missing/incompatible; Chase preserved";}}
  public long EnvelopeTicks{get;private set;}public long EnvelopeMaxTicks{get;private set;}public int EnvelopeChecks{get;private set;}public long TerminalTicks{get;private set;}
  TheLastShift.Environment.EnvironmentAudioController terminalAudio;
  bool StrikeEnvelopeClear(float yaw,float padding=0)
  {
   long start=System.Diagnostics.Stopwatch.GetTimestamp();EnvelopeChecks++;try{return Subject017Approach.StrikeSpace(motor.transform.position,yaw,motor.transform,noise.Player.transform,padding);}finally{long spent=System.Diagnostics.Stopwatch.GetTimestamp()-start;EnvelopeTicks+=spent;EnvelopeMaxTicks=Math.Max(EnvelopeMaxTicks,spent);}
  }
  bool AttackEligible()
  {
   if(!attacksEnabled||strike==null||terminalView==null||ui.State!=UIState.Gameplay||Time.timeScale<=0||State!=Subject017State.Chase||!motor.Done||route==null||!route.Arrived||!route.CloseApproach||attackCooldown>0)return false;
   int room=Subject017PosePlanner.Zone(motor.transform.position);if(room<301||room>304||(allowedAttackRooms&(1<<(room-301)))==0||Subject017PosePlanner.Zone(noise.Player.transform.position)!=room||Mathf.Abs(noise.Player.transform.position.y-8)>.35f)return false;
   float distance=Vector3.Distance(motor.transform.position,noise.Player.transform.position);if(distance<2.2f||distance>2.8f||evidenceAge>visualInterval*2||!CanSeePlayerNow())return false;
   var delta=noise.Player.transform.position-motor.transform.position;delta.y=0;if(Vector3.Angle(motor.transform.forward,delta)>attackFacingLimit)return false;
   var selector=motor.GetComponent<Subject017DoorwayAnimator>();if(selector.HasDoorwayContext||selector.RequiresMovementHold||motor.Agent.pathPending||motor.Agent.velocity.sqrMagnitude>.0001f)return false;
   if(!StrikeEnvelopeClear(motor.transform.eulerAngles.y)){LastAttackIssue="Full strike/recovery envelope obstructed";return false;}return true;
  }
  bool SweepAimClear(float targetYaw)
  {
   float from=motor.transform.eulerAngles.y;
   int count=Subject017Approach.StrikeSweep(from,targetYaw,strike.envelope,out float step,out float padding);
   for(int i=0;i<=count;i++)if(!StrikeEnvelopeClear(from+step*i,padding))return false;return true;
  }
  bool TryPrepareAttack()
  {
   long start=System.Diagnostics.Stopwatch.GetTimestamp();try{
    if(!AttackEligible())return false;strikeTarget=noise.Player.transform.position;LastDetectedPosition=strikeTarget;evidenceAge=0;var d=strikeTarget-motor.transform.position;d.y=0;strikeYaw=Quaternion.LookRotation(d).eulerAngles.y+strike.aimYaw;
    if(!SweepAimClear(strikeYaw)){LastAttackIssue="Aim/Attack swept envelope obstructed";attackCooldown=.5f;return false;}
    attackPreparing=true;motor.Agent.isStopped=true;motor.Agent.velocity=Vector3.zero;return true;
   }finally{long spent=System.Diagnostics.Stopwatch.GetTimestamp()-start;InitiationCalls++;InitiationTicks+=spent;InitiationMaxTicks=Math.Max(InitiationMaxTicks,spent);}
  }
  void TickAttackPreparation()
  {
   if(!AttackEligible()||!SweepAimClear(strikeYaw)||!motor.TryFaceForStrike(strikeYaw)){attackPreparing=false;LastAttackIssue="Preparation invalidated safely";attackCooldown=.5f;return;}
   if(Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y,strikeYaw))>.1f)return;
   if(!AttackEligible()){attackPreparing=false;attackCooldown=.5f;LastAttackIssue="Facing/perception changed before attack";return;}
   LastAttackIssue=null;attackPreparing=false;attackConsumed=false;motor.GetComponent<Subject017DoorwayAnimator>().ResetPresentation();animator.speed=1;animator.applyRootMotion=false;animator.CrossFadeInFixedTime("Attack",.12f,0,0);AttackStarts++;Change(Subject017State.Attack);
  }
  void TickAttack()
  {
   if(ui.State!=UIState.Gameplay||!StrikeEnvelopeClear(motor.transform.eulerAngles.y)){AttackCancels++;LastAttackIssue="State/Attack envelope invalidated; no hit";BeginRecovery();return;}
   var state=animator.GetCurrentAnimatorStateInfo(0);if(!state.IsName("Attack")||animator.IsInTransition(0))return;float time=state.normalizedTime*strike.clipSeconds;
   // Contact queries run in LateUpdate, after player movement and native Animator evaluation.
   if(State==Subject017State.Attack&&time>=strike.clipSeconds){AttackMisses++;LastAttackIssue="Physical miss";BeginRecovery();}
  }
  void LateUpdate()
  {
   if(State!=Subject017State.Attack||attackConsumed||ui==null||ui.State!=UIState.Gameplay||Time.timeScale<=0||animator==null||animator.IsInTransition(0))return;
   var state=animator.GetCurrentAnimatorStateInfo(0);if(!state.IsName("Attack"))return;float time=state.normalizedTime*strike.clipSeconds;if(time>=strike.windowOpen&&time<=strike.windowClose&&StrikeEnvelopeClear(motor.transform.eulerAngles.y))CheckStrikeHit(time);
  }
  public Vector3 StrikeSurfacePoint(int id)
  {
   var w=strikeWeights[id];var v=strikeVertices[id];return strikeSkin.bones[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(strikeBind[w.boneIndex0].MultiplyPoint3x4(v))*w.weight0+strikeSkin.bones[w.boneIndex1].localToWorldMatrix.MultiplyPoint3x4(strikeBind[w.boneIndex1].MultiplyPoint3x4(v))*w.weight1+strikeSkin.bones[w.boneIndex2].localToWorldMatrix.MultiplyPoint3x4(strikeBind[w.boneIndex2].MultiplyPoint3x4(v))*w.weight2+strikeSkin.bones[w.boneIndex3].localToWorldMatrix.MultiplyPoint3x4(strikeBind[w.boneIndex3].MultiplyPoint3x4(v))*w.weight3;
  }
  void CheckStrikeHit(float time)
  {
   long start=System.Diagnostics.Stopwatch.GetTimestamp();HitTests++;try{
    if(State!=Subject017State.Attack||ui.State!=UIState.Gameplay||Time.timeScale<=0||Mathf.Abs(noise.Player.transform.position.y-8)>.35f||Subject017PosePlanner.Zone(noise.Player.transform.position)!=Subject017PosePlanner.Zone(motor.transform.position)||!CanSeePlayerNow()){BlockedHits++;return;}
    foreach(int id in strike.contactVertices){var point=StrikeSurfacePoint(id);if(Vector3.SqrMagnitude(point-noise.Player.ClosestPoint(point))>.00001f*.00001f)continue;var weight=strikeWeights[id];var bone=strikeSkin.bones[weight.boneIndex0];if(!Subject017Approach.Sight(bone.position,point,motor.transform,noise.Player.transform)){BlockedHits++;continue;}
     long terminalStart=System.Diagnostics.Stopwatch.GetTimestamp();if(!terminalView.TryPresentCaught(GameOverCause.Subject017,()=>{attackConsumed=true;LastHitVertex=id;LastHitClipTime=time;ConfirmedHits++;Change(Subject017State.Caught);motor.SetExternalHold(true);}))return;if(terminalAudio!=null)terminalAudio.PresentSharedCaughtCue();TerminalTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-terminalStart;return;
    }
   }finally{long spent=System.Diagnostics.Stopwatch.GetTimestamp()-start;HitTicks+=spent;HitMaxTicks=Math.Max(HitMaxTicks,spent);}
  }
  void BeginRecovery(){attackPreparing=false;attackConsumed=true;attackCooldown=missRecoverySeconds;animator.CrossFadeInFixedTime("Idle",.18f);Change(Subject017State.Recovery);}
  void TickRecovery(){if(age<missRecoverySeconds)return;if(CanSeePlayerNow()){LastDetectedPosition=noise.Player.transform.position;evidenceAge=0;visibleAge=visualConfirmation;chaseAge=999;Change(Subject017State.Chase);route.SetDesiredSpeed(chaseSpeedScale);QueueChaseTarget(true);}else StartSearch(false);}
 }
}
