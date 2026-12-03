using System;
using UnityEngine;
using UnityEngine.AI;
namespace TheLastShift.AI
{
 // Optional presentation successor. Legacy 07A remains intact as a recoverable fallback and mesh owner.
 [DisallowMultipleComponent, DefaultExecutionOrder(120)]
 public sealed class WatcherContactAnimator : MonoBehaviour
 {
  [SerializeField] private WatcherAI actor;
  [SerializeField] private NavMeshAgent agent;
  [SerializeField] private WatcherVisualAnimator legacy;
  [SerializeField] private MeshFilter body;
  [SerializeField] private Mesh sourceMesh;
  private sealed class Leg
  {
   public Vector3 anchor,start,landing,goal,foot,knee,rendered;
   public Quaternion yaw;
   public bool stance=true,early;
   public float phase,floor,groundError,settle,swingPhase,reachResidual,hipRecovery,replan;
  }
  private readonly Leg[] legs={new Leg(),new Leg()};
  private readonly Matrix4x4[] poses=new Matrix4x4[11];
  private Vector3[] bind,bindNormals,vertices,normals;
  private Vector4[] bindTangents,tangents;
  private byte[] group;private float[] weights;
  private Mesh mesh;private bool ready,legacyWasEnabled,wasMoving;
  private Vector3 lastRoot;private Quaternion heading;
  private float cycle,clock,blend,pelvis,lean,armAmplitude=12,stateAge;
  public bool IsInitialized=>ready;
  public WatcherState CurrentState {get;private set;}
  public float CyclePhase=>cycle*Mathf.PI*2;
  public float StrideLength {get;private set;}=1.05f;
  public float ActualSpeed {get;private set;}
  public int FootfallCount {get;private set;}
  public int PoseFrames {get;private set;}
  public int GroundSamples {get;private set;}
  public double LastCpuMilliseconds {get;private set;}
  public event Action<int,float> Footfall;
  public bool IsStance(int foot)=>foot>=0&&foot<2&&legs[foot].stance;
  public Vector3 FootWorld(int foot)=>legs[foot].rendered;
  public Vector3 KneeWorld(int foot)=>legs[foot].knee;
  public float GroundError(int foot)=>legs[foot].groundError;
  public float ReachResidual(int foot)=>legs[foot].reachResidual;
  public float HipRecovery(int foot)=>legs[foot].hipRecovery;
  private void OnEnable(){if(Application.isPlaying)Initialize();}
  public bool Initialize()
  {
   if(ready)return true;
   if(actor==null||agent==null||legacy==null||body==null||sourceMesh==null||sourceMesh.vertexCount!=12097)return false;
   if(!legacy.Initialize())return false;
   legacyWasEnabled=legacy.enabled;legacy.enabled=false;
   mesh=body.sharedMesh;bind=sourceMesh.vertices;bindNormals=sourceMesh.normals;bindTangents=sourceMesh.tangents;
   vertices=new Vector3[bind.Length];normals=new Vector3[bind.Length];tangents=new Vector4[bind.Length];group=new byte[bind.Length];weights=new float[bind.Length];
   for(int i=0;i<bind.Length;i++)
   {
    int g=i<2586?0:i<3116?1:i<4637?2:i<5497?3:i<7435?4:i<8295?5:i<10233?6:i<10786?7:i<11165?8:i<11718?9:10;
    group[i]=(byte)g;
    if(g==1)weights[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.72f,1.96f,bind[i].y));
    else if(g==7||g==9)weights[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.49f,.63f,bind[i].y));
   }
   ready=true;ResetContacts();return true;
  }
  private float FloorAt(Vector3 point)
  {
   GroundSamples++;
   RaycastHit hit;
   float level=actor.transform.position.y-agent.baseOffset-.013f;
   if(Physics.Raycast(point+Vector3.up*.65f,Vector3.down,out hit,1.5f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y>.7f&&Mathf.Abs(hit.point.y-level)<.25f&&!hit.transform.IsChildOf(actor.transform))return hit.point.y;
   return actor.transform.position.y-agent.baseOffset-.013f;
  }
  public void ResetContacts(bool resetCounters=true)
  {
   if(!ready)return;
   lastRoot=actor.transform.position;heading=actor.transform.rotation;clock=blend=stateAge=0;cycle=.28f;pelvis=-.04f;lean=0;armAmplitude=12;if(resetCounters)FootfallCount=PoseFrames=0;ActualSpeed=0;wasMoving=false;CurrentState=actor.State;
   for(int i=0;i<2;i++){var l=legs[i];l.foot=actor.transform.TransformPoint(new Vector3(i==0?-.115f:.115f,.025f,.075f));l.floor=FloorAt(l.foot);l.foot.y=l.floor;l.anchor=l.start=l.landing=l.foot;l.yaw=heading;l.stance=true;l.phase=i*.5f;l.rendered=l.foot;}
  }
  public void TickPresentation(float dt,WatcherState state,Vector3 velocity)
  {
   if(!ready||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
   long stamp=System.Diagnostics.Stopwatch.GetTimestamp();dt=Mathf.Min(dt,.1f);
   if(CurrentState!=state){CurrentState=state;stateAge=0;}stateAge+=dt;clock+=dt;
   Vector3 displacement=actor.transform.position-lastRoot;lastRoot=actor.transform.position;displacement.y=0;
   if(displacement.sqrMagnitude>1){ResetContacts(false);displacement=Vector3.zero;}
   float speed=new Vector2(velocity.x,velocity.z).magnitude;
   if(float.IsNaN(speed)||float.IsInfinity(speed))speed=0;
   bool locomotion=state==WatcherState.Patrol||state==WatcherState.Chase||state==WatcherState.Search;
   bool moving=locomotion&&speed>.05f;
   ActualSpeed=moving?speed:0;
   float ease=1-Mathf.Exp(-dt*10);
   heading=Quaternion.Slerp(heading,actor.transform.rotation,1-Mathf.Exp(-dt*12));
   blend=Mathf.Lerp(blend,moving?1:0,ease);
   float desiredStride=Mathf.Lerp(1.05f,1.45f,Mathf.InverseLerp(1.4f,3.8f,speed));
   StrideLength=Mathf.Lerp(StrideLength,desiredStride,ease);
   if(moving){cycle=Mathf.Repeat(cycle+displacement.magnitude/StrideLength,1);}
   float drop=moving?Mathf.Lerp(-.12f,-.17f,Mathf.InverseLerp(1.4f,3.8f,speed)):-.04f;
   // A near straight stop would overextend a foot left behind. Retain a shallow crouch while settling.
   if(!moving&&wasMoving)drop=-.12f;
   pelvis=Mathf.Lerp(pelvis,drop,ease);
   float desiredLean=state==WatcherState.Chase?7:state==WatcherState.Alert?4:state==WatcherState.Caught?11:state==WatcherState.Patrol?2:1;
   lean=Mathf.Lerp(lean,desiredLean,ease);armAmplitude=Mathf.Lerp(armAmplitude,state==WatcherState.Chase?22:12,ease);
   var inverse=actor.transform.worldToLocalMatrix;var yawLocal=Quaternion.Inverse(actor.transform.rotation)*heading;
   float wave=Mathf.Sin(cycle*Mathf.PI*2),bob=.006f*Mathf.Cos(cycle*Mathf.PI*4)*blend;
   var pelvisPose=Matrix4x4.TRS(new Vector3(wave*.012f*blend,pelvis+bob,0),yawLocal,Vector3.one);
   poses[0]=pelvisPose*Around(new Vector3(0,1,.025f),Quaternion.Euler(lean+(state==WatcherState.Alert?-5*Mathf.Exp(-stateAge*5):0),0,-wave*.8f*blend));
   float headYaw=state==WatcherState.Search?Mathf.Sin(clock*.7f)*22:state==WatcherState.Alert||state==WatcherState.Chase?ThreatYaw():Mathf.Sin(clock*.4f)*3;
   poses[2]=poses[0]*Around(new Vector3(-.06f,1.79f,.23f),Quaternion.Euler(Mathf.Sin(clock*.6f)*1.5f,headYaw,0));
   float reach=state==WatcherState.Caught?Mathf.SmoothStep(0,1,stateAge/.3f):0;
   poses[3]=poses[0]*Around(new Vector3(-.27f,1.62f,.165f),Quaternion.Euler(wave*armAmplitude*blend-65*reach,0,-1));
   poses[4]=poses[3]*Around(new Vector3(-.35f,1.03f,.15f),Quaternion.Euler(-6*Mathf.Max(0,-wave)*blend-16*reach,0,0));
   poses[5]=poses[0]*Around(new Vector3(.27f,1.70f,.165f),Quaternion.Euler(-wave*armAmplitude*.88f*blend-59*reach,0,1));
   poses[6]=poses[5]*Around(new Vector3(.35f,1.13f,.15f),Quaternion.Euler(-5*Mathf.Max(0,wave)*blend-13*reach,0,0));
   for(int i=0;i<2;i++)SolveLeg(i,dt,moving,velocity,pelvis+bob,wave*.012f*blend,inverse);
   bool hasTangents=bindTangents.Length==bind.Length;
   float breathingOffset=Mathf.Sin(clock*1.25f)*.0018f;
   for(int i=0;i<bind.Length;i++)
   {
    int g=group[i];Matrix4x4 a=poses[g];Vector3 v=a.MultiplyPoint3x4(bind[i]),n=a.MultiplyVector(bindNormals[i]),t=hasTangents?a.MultiplyVector((Vector3)bindTangents[i]):Vector3.zero;
    if(g==1){float w=weights[i];v=Vector3.LerpUnclamped(poses[0].MultiplyPoint3x4(bind[i]),poses[2].MultiplyPoint3x4(bind[i]),w);n=Vector3.LerpUnclamped(poses[0].MultiplyVector(bindNormals[i]),poses[2].MultiplyVector(bindNormals[i]),w);if(hasTangents)t=Vector3.LerpUnclamped(poses[0].MultiplyVector((Vector3)bindTangents[i]),poses[2].MultiplyVector((Vector3)bindTangents[i]),w);}
    else if(g==7||g==9){float w=weights[i];var upper=g==7?upperLeft:upperRight;v=Vector3.LerpUnclamped(v,upper.MultiplyPoint3x4(bind[i]),w);n=Vector3.LerpUnclamped(n,upper.MultiplyVector(bindNormals[i]),w);if(hasTangents)t=Vector3.LerpUnclamped(t,upper.MultiplyVector((Vector3)bindTangents[i]),w);}
    if(g==0||g==1||g==2)v.y+=breathingOffset;
    vertices[i]=v;normals[i]=n.normalized;if(hasTangents){t.Normalize();tangents[i]=new Vector4(t.x,t.y,t.z,bindTangents[i].w);}
   }
   mesh.SetVertices(vertices);mesh.SetNormals(normals);if(hasTangents)mesh.SetTangents(tangents);mesh.bounds=new Bounds(new Vector3(0,1.1f,.15f),new Vector3(1.8f,2.7f,2.6f));
   PoseFrames++;wasMoving=moving;LastCpuMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-stamp)*1000.0/System.Diagnostics.Stopwatch.Frequency;
  }
  private Matrix4x4 upperLeft,upperRight;
  private float ThreatYaw(){var d=actor.transform.InverseTransformDirection(actor.LastKnownPosition-actor.transform.position);return Mathf.Clamp(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,-25,25);}
  private static Matrix4x4 Around(Vector3 pivot,Quaternion rotation)=>Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(rotation)*Matrix4x4.Translate(-pivot);
  private Vector3 PlanLanding(float side,float phase,Vector3 velocity)
  {
   float remaining=(1-phase)*StrideLength/Mathf.Max(.1f,ActualSpeed);Vector3 direction=Vector3.ProjectOnPlane(velocity,Vector3.up).normalized;
   var origin=actor.transform.position;var future=origin+velocity*remaining;
   if(agent.enabled&&agent.isOnNavMesh){var corner=agent.steeringTarget-origin;corner.y=0;if(corner.magnitude>.03f){direction=corner.normalized;future=origin+direction*Mathf.Min(ActualSpeed*remaining,corner.magnitude);}}
   var target=future+direction*(StrideLength*.28f)+heading*new Vector3(side,0,.075f);
   if(agent.enabled&&agent.isOnNavMesh){NavMeshHit hit;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};if(NavMesh.SamplePosition(target,out hit,.2f,filter))return hit.position;if(NavMesh.SamplePosition(future,out hit,.2f,filter))return hit.position;return origin+heading*new Vector3(side,0,.075f);}
   return target;
  }
  private void SolveLeg(int index,float dt,bool moving,Vector3 velocity,float drop,float sway,Matrix4x4 inverse)
  {
   const float duty=.56f;var l=legs[index];float side=index==0?-.115f:.115f;
   float p=Mathf.Repeat(cycle+index*.5f,1);bool stance=p<duty;
   Vector3 forward=velocity.sqrMagnitude>.0025f?Vector3.ProjectOnPlane(velocity,Vector3.up).normalized:heading*Vector3.forward;
   if(moving)
   {
    bool overReach=Vector3.ProjectOnPlane(l.foot-(actor.transform.position+heading*new Vector3(side,0,.025f)),Vector3.up).magnitude>.42f;
    if((!stance||overReach)&&l.stance)
    {
     l.start=l.foot;l.swingPhase=p;l.early=stance;
     l.landing=PlanLanding(side,p,velocity);l.floor=FloorAt(l.landing);l.landing.y=l.floor;l.goal=l.landing;l.replan=.06f;l.stance=false;
    }
    if(!stance)l.early=false;
    if(stance&&!l.stance&&!l.early){l.foot=l.landing;l.anchor=l.landing;l.stance=true;FootfallCount++;Footfall?.Invoke(index,ActualSpeed);}
    if(l.stance)l.foot=l.anchor;
    else{l.replan-=dt;if(l.replan<=0){l.goal=PlanLanding(side,p,velocity);l.goal.y=l.floor;l.replan=.06f;}l.landing=Vector3.Lerp(l.landing,l.goal,1-Mathf.Exp(-dt*20));float t=Mathf.Clamp01((p-l.swingPhase)/Mathf.Max(.01f,1-l.swingPhase));l.foot=Vector3.Lerp(l.start,l.landing,Mathf.SmoothStep(0,1,t))+Vector3.up*Mathf.Sin(t*Mathf.PI)*Mathf.Lerp(.07f,.11f,Mathf.InverseLerp(1.4f,3.8f,ActualSpeed));l.yaw=Quaternion.Slerp(l.yaw,heading,1-Mathf.Exp(-dt*10));}
   }
   else
   {
    // Settle feet locally without advancing distance phase or publishing idle footfalls.
    var rest=actor.transform.position+heading*new Vector3(side,0,.075f);rest.y=l.floor;
    if(wasMoving||l.stance&&Vector3.ProjectOnPlane(l.foot-rest,Vector3.up).magnitude>.18f){l.start=l.foot;l.swingPhase=p;l.early=stance;l.early=false;l.landing=rest;l.settle=0;l.stance=false;}
    if(!l.stance){l.settle=Mathf.Min(1,l.settle+dt/.24f);l.foot=Vector3.Lerp(l.start,l.landing,Mathf.SmoothStep(0,1,l.settle))+Vector3.up*Mathf.Sin(l.settle*Mathf.PI)*.025f;if(l.settle>=1){l.stance=true;l.anchor=l.foot;}}
    else l.foot=l.anchor;
   }
   l.phase=p;
   float roll=moving&&l.stance?(p<.08f?Mathf.Lerp(-4,0,p/.08f):p>.46f?Mathf.Lerp(0,7,(p-.46f)/.1f):0):0;
   Vector3 bindFoot=new Vector3(side,.025f,.075f),bindAnkle=new Vector3(side,.12f,.022f),bindKnee=new Vector3(side,.55f,.025f),bindHip=new Vector3(side,1,.025f);
   var footWorld=Matrix4x4.TRS(l.foot,l.yaw,Vector3.one)*Around(new Vector3(0,0,roll>=0?.145f:-.13f),Quaternion.Euler(roll,0,0))*Matrix4x4.Translate(-bindFoot);
   // Exact shoe-vertex minimum, cached bind buffers; no bounding-box floor lift and no new ray per frame.
   float min=float.PositiveInfinity;int begin=index==0?10786:11718,end=index==0?11165:12097;
   for(int j=begin;j<end;j++)min=Mathf.Min(min,footWorld.MultiplyPoint3x4(bind[j]).y);
   float lift=l.stance?l.floor-min:0;footWorld=Matrix4x4.Translate(Vector3.up*lift)*footWorld;
   Vector3 ankle=footWorld.MultiplyPoint3x4(bindAnkle);
   Vector3 hip=actor.transform.position+heading*new Vector3(side+sway,1+drop,.025f);
   float horizontal=Vector3.ProjectOnPlane(ankle-hip,Vector3.up).magnitude;float permittedHeight=Mathf.Sqrt(Mathf.Max(.001f,.876f*.876f-horizontal*horizontal));float hipY=Mathf.Max(hip.y-.10f,Mathf.Min(hip.y,ankle.y+permittedHeight));l.hipRecovery=hip.y-hipY;hip.y=hipY;
   Vector3 d=ankle-hip;l.reachResidual=Mathf.Max(0,d.magnitude-.879f);float distance=Mathf.Clamp(d.magnitude,.05f,.879f);Vector3 axis=d.normalized;
   float along=(.45f*.45f-.43f*.43f+distance*distance)/(2*distance);
   float height=Mathf.Sqrt(Mathf.Max(0,.45f*.45f-along*along));Vector3 bend=Vector3.ProjectOnPlane(heading*Vector3.forward,axis).normalized;
   Vector3 knee=hip+axis*along+bend*height;l.knee=knee;
   var hipLocal=inverse.MultiplyPoint3x4(hip);var kneeLocal=inverse.MultiplyPoint3x4(knee);var ankleLocal=inverse.MultiplyPoint3x4(ankle);
   var upper=Matrix4x4.TRS(hipLocal,Quaternion.FromToRotation(bindKnee-bindHip,kneeLocal-hipLocal),Vector3.one)*Matrix4x4.Translate(-bindHip);
   var lower=Matrix4x4.TRS(kneeLocal,Quaternion.FromToRotation(bindAnkle-bindKnee,ankleLocal-kneeLocal),Vector3.one)*Matrix4x4.Translate(-bindKnee);
   // Preserve segment lengths. The contact target can become unreachable on very sharp turns; report that residual.
   poses[index==0?7:9]=lower;poses[index==0?8:10]=inverse*footWorld;if(index==0)upperLeft=upper;else upperRight=upper;
   l.rendered=footWorld.MultiplyPoint3x4(bindFoot);l.groundError=min+lift-l.floor;
  }
  private void LateUpdate(){if(!ready)return;float dt=actor.State==WatcherState.Caught?Time.unscaledDeltaTime:Time.deltaTime;var v=agent.enabled&&agent.isOnNavMesh?agent.velocity:Vector3.zero;TickPresentation(dt,actor.State,v);}
  private void OnDisable(){if(legacy!=null&&ready){legacy.enabled=legacyWasEnabled;legacy.ApplyState(actor!=null?actor.State:WatcherState.Dormant);}ready=false;}
 }
}









