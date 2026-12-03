using System;
using UnityEngine;
using UnityEngine.AI;
namespace TheLastShift.AI
{
 // Presentation only: fixed groups verified against WatcherSculpt06B's 12,097 vertex layout.
 [DisallowMultipleComponent,DefaultExecutionOrder(100)]
 public sealed class WatcherVisualAnimator : MonoBehaviour
 {
  [SerializeField] private WatcherAI actor;
  [SerializeField] private NavMeshAgent agent;
  [SerializeField] private MeshFilter body;
  private Mesh bindMesh,runtimeMesh;
  private Vector3[] bind,bindNormals,output,normals;
  private Vector4[] bindTangents,tangents;
  private byte[] groups;private float[] neckWeights;
  private readonly Matrix4x4[] poses=new Matrix4x4[9];
  private Bounds leftLegBounds,rightLegBounds;
  private bool subscribed;
  private float clock,phase,gait,lean,headYaw,stateAge,speed,poseAccumulator,armSwing,legSwing;
  public WatcherState CurrentState {get;private set;}=WatcherState.Dormant;
  public bool IsInitialized=>runtimeMesh!=null;
  public float CyclePhase=>phase;
  public float GaitBlend=>gait;
  public float ActualVisualSpeed=>speed;
  public int FootfallCount {get;private set;}
  public int PoseFrames {get;private set;}
  public double LastCpuMilliseconds {get;private set;}
  public event Action<int,float> Footfall;
  private void Awake(){if(Application.isPlaying)Initialize();}
  private void OnEnable(){if(Application.isPlaying){Initialize();Subscribe();}}
  private void Subscribe(){if(!subscribed&&actor!=null){actor.StateChanged+=ApplyState;subscribed=true;}}
  public bool Initialize()
  {
   if(IsInitialized)return true;
   if(body==null||body.sharedMesh==null||body.sharedMesh.name!="WatcherPresentation"||body.sharedMesh.vertexCount!=12097)return false;
   bindMesh=body.sharedMesh;bind=bindMesh.vertices;bindNormals=bindMesh.normals;bindTangents=bindMesh.tangents;
   output=new Vector3[bind.Length];normals=new Vector3[bind.Length];tangents=new Vector4[bind.Length];groups=new byte[bind.Length];neckWeights=new float[bind.Length];
   for(int i=0;i<bind.Length;i++)
   {
    groups[i]=(byte)(i<2586?0:i<3116?1:i<4637?2:i<5497?3:i<7435?4:i<8295?5:i<10233?6:i<11165?7:8);
    if(groups[i]==1)neckWeights[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.72f,1.96f,bind[i].y));
   }
   leftLegBounds=new Bounds(bind[10233],Vector3.zero);rightLegBounds=new Bounds(bind[11165],Vector3.zero);
   for(int i=10233;i<11165;i++)leftLegBounds.Encapsulate(bind[i]);for(int i=11165;i<12097;i++)rightLegBounds.Encapsulate(bind[i]);
   runtimeMesh=Instantiate(bindMesh);runtimeMesh.name="WatcherPresentation (07A runtime pose)";runtimeMesh.MarkDynamic();body.sharedMesh=runtimeMesh;
   ResetMotion();if(actor!=null)CurrentState=actor.State;Subscribe();return true;
  }
  public void ApplyState(WatcherState state){if(CurrentState==state)return;CurrentState=state;stateAge=0;}
  public void ResetMotion()
  {
   clock=phase=gait=lean=headYaw=stateAge=speed=poseAccumulator=0;armSwing=15;legSwing=22;FootfallCount=PoseFrames=0;
   CurrentState=WatcherState.Dormant;
   if(runtimeMesh!=null){runtimeMesh.vertices=bind;runtimeMesh.normals=bindNormals;if(bindTangents.Length==bind.Length)runtimeMesh.tangents=bindTangents;runtimeMesh.bounds=bindMesh.bounds;}
  }
  private static Matrix4x4 Around(Vector3 pivot,Quaternion rotation)
  {return Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(rotation)*Matrix4x4.Translate(-pivot);}
  private static Matrix4x4 KeepAboveFloor(Matrix4x4 pose,Bounds bindBounds)
  {
   float lowest=float.PositiveInfinity;Vector3 c=bindBounds.center,e=bindBounds.extents;
   for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
    lowest=Mathf.Min(lowest,pose.MultiplyPoint3x4(c+Vector3.Scale(e,new Vector3(x,y,z))).y);
   return lowest<.015f?Matrix4x4.Translate(Vector3.up*(.015f-lowest))*pose:pose;
  }
  public void TickPresentation(float deltaTime,WatcherState state,float actualSpeed,float threatYaw=0)
  {
   if(!IsInitialized||deltaTime<=0||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime))return;
   long begin=System.Diagnostics.Stopwatch.GetTimestamp();float dt=Mathf.Min(deltaTime,.1f);ApplyState(state);clock+=dt;stateAge+=dt;
   actualSpeed=float.IsNaN(actualSpeed)||float.IsInfinity(actualSpeed)?0:Mathf.Clamp(actualSpeed,0,6);
   bool locomotion=state==WatcherState.Patrol||state==WatcherState.Chase||state==WatcherState.Search;
   bool moving=locomotion&&actualSpeed>.05f;
   float blend=1-Mathf.Exp(-dt*8);speed=Mathf.Lerp(speed,moving?actualSpeed:0,blend);
   gait=Mathf.Lerp(gait,moving?(state==WatcherState.Search?.65f:1):0,blend);
   if(moving)
   {
    int priorHalf=phase<Mathf.PI?0:1;
    phase+=actualSpeed/(1.45f+actualSpeed*.18f)*Mathf.PI*2*dt;
    if(phase>=Mathf.PI*2)phase-=Mathf.PI*2;
    int half=phase<Mathf.PI?0:1;
    if(half!=priorHalf){FootfallCount++;Footfall?.Invoke(half,actualSpeed);}
   }
   float desiredLean=state==WatcherState.Chase?10:state==WatcherState.Alert?6:state==WatcherState.Caught?13:state==WatcherState.Patrol?3:1;
   lean=Mathf.Lerp(lean,desiredLean,blend);
   float yaw=state==WatcherState.Search?Mathf.Sin(clock*.72f)*23:state==WatcherState.Alert||state==WatcherState.Chase?Mathf.Clamp(threatYaw,-28,28):Mathf.Sin(clock*.43f)*4;
   headYaw=Mathf.LerpAngle(headYaw,yaw,1-Mathf.Exp(-dt*5));
   float wave=Mathf.Sin(phase),breath=Mathf.Sin(clock*1.25f),bob=Mathf.Abs(Mathf.Sin(phase*2))*.016f*gait;
   float recoil=state==WatcherState.Alert?Mathf.Exp(-stateAge*5)*-7:0;
   poses[0]=Matrix4x4.Translate(Vector3.up*bob)*Around(new Vector3(0,1.05f,.1f),Quaternion.Euler(lean+recoil,0,Mathf.Sin(clock*.77f)*.7f+wave*.7f*gait))*Matrix4x4.TRS(new Vector3(0,1.3f,0),Quaternion.identity,new Vector3(1+breath*.007f,1,1+breath*.012f))*Matrix4x4.Translate(new Vector3(0,-1.3f,0));
   poses[2]=poses[0]*Around(new Vector3(-.06f,1.79f,.23f),Quaternion.Euler(state==WatcherState.Alert?-5:Mathf.Sin(clock*.63f)*2,headYaw,Mathf.Sin(clock*.37f)*2.5f));
   armSwing=Mathf.Lerp(armSwing,state==WatcherState.Chase?27:15,blend);float armAmplitude=armSwing*gait;
   float reach=state==WatcherState.Caught?Mathf.SmoothStep(0,1,stateAge/.3f):0;
   poses[3]=poses[0]*Around(new Vector3(-.27f,1.62f,.165f),Quaternion.Euler(wave*armAmplitude-68*reach,0,-1-4*reach));
   poses[4]=poses[3]*Around(new Vector3(-.35f,1.03f,.15f),Quaternion.Euler(-Mathf.Max(0,-wave)*8*gait-18*reach,0,0));
   poses[5]=poses[0]*Around(new Vector3(.27f,1.70f,.165f),Quaternion.Euler(-wave*armAmplitude*.86f-61*reach,0,1+3*reach));
   poses[6]=poses[5]*Around(new Vector3(.35f,1.13f,.15f),Quaternion.Euler(-Mathf.Max(0,wave)*7*gait-14*reach,0,0));
   legSwing=Mathf.Lerp(legSwing,state==WatcherState.Chase?35:22,blend);float legAmplitude=legSwing*gait;
   poses[7]=KeepAboveFloor(Matrix4x4.Translate(new Vector3(0,bob,wave*.075f*gait))*Around(new Vector3(-.10f,.62f,.06f),Quaternion.Euler(-wave*legAmplitude,0,0)),leftLegBounds);
   poses[8]=KeepAboveFloor(Matrix4x4.Translate(new Vector3(0,bob,-wave*.075f*gait))*Around(new Vector3(.10f,.62f,.06f),Quaternion.Euler(wave*legAmplitude,0,0)),rightLegBounds);
   bool hasTangents=bindTangents.Length==bind.Length;
   for(int i=0;i<bind.Length;i++)
   {
    int group=groups[i];Vector3 p,n,t=Vector3.zero;
    if(group==1)
    {float w=neckWeights[i];p=Vector3.LerpUnclamped(poses[0].MultiplyPoint3x4(bind[i]),poses[2].MultiplyPoint3x4(bind[i]),w);n=Vector3.LerpUnclamped(poses[0].MultiplyVector(bindNormals[i]),poses[2].MultiplyVector(bindNormals[i]),w);if(hasTangents)t=Vector3.LerpUnclamped(poses[0].MultiplyVector((Vector3)bindTangents[i]),poses[2].MultiplyVector((Vector3)bindTangents[i]),w);}
    else{p=poses[group].MultiplyPoint3x4(bind[i]);n=poses[group].MultiplyVector(bindNormals[i]);if(hasTangents)t=poses[group].MultiplyVector((Vector3)bindTangents[i]);}
    output[i]=p;normals[i]=n.normalized;if(hasTangents){t.Normalize();tangents[i]=new Vector4(t.x,t.y,t.z,bindTangents[i].w);}
   }
   runtimeMesh.SetVertices(output);runtimeMesh.SetNormals(normals);if(hasTangents)runtimeMesh.SetTangents(tangents);
   runtimeMesh.bounds=new Bounds(new Vector3(0,1.15f,.25f),new Vector3(1.8f,2.5f,2.4f));PoseFrames++;
   LastCpuMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-begin)*1000.0/System.Diagnostics.Stopwatch.Frequency;
  }
  private void LateUpdate()
  {
   if(!IsInitialized||actor==null)return;
   float actualSpeed=agent!=null&&agent.enabled&&agent.isOnNavMesh?agent.velocity.magnitude:0;
   float yaw=0;if(actor.State==WatcherState.Alert||actor.State==WatcherState.Chase){var local=actor.transform.InverseTransformDirection(actor.LastKnownPosition-actor.transform.position);yaw=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;}
   poseAccumulator+=actor.State==WatcherState.Caught?Time.unscaledDeltaTime:Time.deltaTime; if(poseAccumulator<1f/30f)return; TickPresentation(poseAccumulator,actor.State,actualSpeed,yaw);poseAccumulator=0;
  }
  private void OnDisable(){if(subscribed&&actor!=null)actor.StateChanged-=ApplyState;subscribed=false;ResetMotion();}
  private void OnDestroy(){if(body!=null&&body.sharedMesh==runtimeMesh)body.sharedMesh=bindMesh;if(runtimeMesh!=null){if(Application.isPlaying)Destroy(runtimeMesh);else DestroyImmediate(runtimeMesh);}}
 }
}
