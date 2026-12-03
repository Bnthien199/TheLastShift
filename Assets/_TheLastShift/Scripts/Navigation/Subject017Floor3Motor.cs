using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.AI;
using TheLastShift.Presentation;

namespace TheLastShift.Navigation
{
    /// <summary>Clearance-checked locomotion only. Encounter state and activation remain separate.</summary>
    [DisallowMultipleComponent,RequireComponent(typeof(NavMeshAgent),typeof(Subject017DoorwayAnimator))]
    public sealed class Subject017Floor3Motor:MonoBehaviour
    {
        public const float ApproachDistance=2.8f,ExitDistance=1.5f;
        public enum MotionStage{Idle,Preparing,Moving,AligningPortal,Crossing,Settling,Blocked,Planning,Turning}
        [SerializeField] Subject017ClearanceProfile clearanceProfile;
        [SerializeField,Range(1,2)] float qaSpeedScale=1;
        bool externallyHeld,skipVerifiedRoute,usingVerifiedRoute,stopAtSafePose;Subject017VerifiedRoutes.Validation routeValidation;
        public int VerifiedRouteHits{get;private set;}public int VerifiedRouteMisses{get;private set;}public int VerifiedRouteRejections{get;private set;}
        public float SpeedScale=>qaSpeedScale;
        public int SafeStops{get;private set;}
        int requestedHeading=-1;static readonly Unity.Profiling.ProfilerMarker planningMarker=new Unity.Profiling.ProfilerMarker("S017.Planning"),revalidationMarker=new Unity.Profiling.ProfilerMarker("S017.Revalidation");
        public readonly long[] StageTicks=new long[9],StageMaxTicks=new long[9],StageFrames=new long[9];
        static readonly Unity.Profiling.ProfilerMarker[] stageMarkers={new Unity.Profiling.ProfilerMarker("S017.Idle"),new Unity.Profiling.ProfilerMarker("S017.Preparing"),new Unity.Profiling.ProfilerMarker("S017.Steering"),new Unity.Profiling.ProfilerMarker("S017.Alignment"),new Unity.Profiling.ProfilerMarker("S017.Crossing"),new Unity.Profiling.ProfilerMarker("S017.Settling"),new Unity.Profiling.ProfilerMarker("S017.Blocked"),new Unity.Profiling.ProfilerMarker("S017.PlanningOrRevalidation"),new Unity.Profiling.ProfilerMarker("S017.Turning")};
        public bool MoveToStandoff(Vector3 target,int heading){if(heading<0||heading>=Subject017PosePlanner.HeadingCount)return false;if(!MoveWithinZone(target,true,true))return false;requestedHeading=heading;return true;}
        public bool TrySetEncounterSpeed(float scale){return ConfigureQASpeedScale(scale);}
        public bool RequestStopAtSafePose(){if(Done)return true;if(portalCommand||Stage==MotionStage.Blocked)return false;stopAtSafePose=true;return true;}
        bool CanStopSafely(){return world!=null&&world.Clear(transform.position,transform.eulerAngles.y,false);}
        bool StopSafely(){if(!stopAtSafePose||!CanStopSafely())return false;stopAtSafePose=false;SafeStops++;Settle();return true;}

        public bool TryFaceForStrike(float yaw)
        {
            if(!Done||externallyHeld||world==null||!GeometryStillCurrent()||!world.TurnClear(transform.position,transform.eulerAngles.y,Mathf.DeltaAngle(transform.eulerAngles.y,yaw),false))return false;
            agent.isStopped=true;agent.velocity=Vector3.zero;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,yaw,0),180*Time.deltaTime);return true;
        }
        public bool ConfigureQASpeedScale(float value){if(!Done||float.IsNaN(value)||value<1||value>2)return false;qaSpeedScale=value;return true;}
        public void SetExternalHold(bool value){externallyHeld=value;if(value&&agent!=null&&agent.enabled&&agent.isOnNavMesh){agent.isStopped=true;agent.velocity=Vector3.zero;}if(animator!=null)animator.speed=value?0:1;}
        public bool RecoverAtCurrentSafePose(){Bind();if(Stage!=MotionStage.Blocked||world==null||!agent.enabled||!agent.isOnNavMesh||!world.Clear(transform.position,transform.eulerAngles.y,false))return false;agent.isStopped=true;agent.velocity=Vector3.zero;agent.ResetPath();pending=null;selector.ResetPresentation();animator.speed=1;animator.CrossFadeInFixedTime("Idle",.15f);Stage=MotionStage.Idle;Failure=null;return true;}
        public bool InitializeForEncounter(Vector3 point,Vector3 facing){if(gameObject.activeSelf)return false;return SpawnForQA(point,facing);}
        public MotionStage Stage{get;private set;}
        public string Failure{get;private set;}
        public bool Done=>Stage==MotionStage.Idle;
        public int MovementHoldFrames{get;private set;}
        public bool SawDoorwayPose{get;private set;}
        public bool SawRegularAfterExit{get;private set;}
        public long MotorTicks{get;private set;}public long MotorFrames{get;private set;}public long MaxMotorTicks{get;private set;}
        public int PlannedNodes{get;private set;}public int ReverseFrames{get;private set;}public int Replans{get;private set;}
        public Subject017ProxyWorld ClearanceWorld=>world;
        public int CurrentPlanExpanded=>planner==null?0:planner.Expanded;
        public int CurrentPlanCacheHits=>planner==null?0:planner.CacheHits;
        public int CurrentPlanCacheMisses=>planner==null?0:planner.CacheMisses;
        public Subject017ClearanceProfile ClearanceProfile=>clearanceProfile;
        NavMeshAgent agent;Animator animator;Subject017DoorwayAnimator selector;Subject017ProxyWorld world;Subject017PosePlanner planner;
        List<Subject017PosePlanner.Waypoint> route;int waypoint;Vector3 goal,portal,direction,lastPosition;
        bool fast,portalCommand,narrow,phaseDriven,turnCertified;Vector3 turnOrigin;float turnTarget;float settle,phase,commandAge;int recovery;Vector3? pending;
        public NavMeshAgent Agent{get{Bind();return agent;}}
        public void SetProfile(Subject017ClearanceProfile value){clearanceProfile=value;}
        public static Vector3 Portal(int room){return new Vector3(room==301?-4.5f:room==302?2.5f:room==303?10.5f:-5,8,room==304?-2.5f:1.5f);}
        public static Vector3 Travel(int room,bool into){return Vector3.forward*((room==304?-1:1)*(into?1:-1));}
        void Bind(){if(agent!=null)return;agent=GetComponent<NavMeshAgent>();animator=GetComponent<Animator>();selector=GetComponent<Subject017DoorwayAnimator>();animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.Normal;}
        public bool SpawnForQA(Vector3 requested,Vector3 facing)
        {
            Bind();NavMeshHit hit;if(!NavMesh.SamplePosition(requested,out hit,.55f,new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask})||Mathf.Abs(hit.position.y-8)>.12f){Failure="No valid Floor3 spawn";return false;}
            // One initial placement only. There are no later position writes or Warps.
            agent.enabled=false;transform.SetPositionAndRotation(hit.position,Quaternion.LookRotation(facing));gameObject.SetActive(true);agent.enabled=true;
            if(!agent.Warp(hit.position)||!agent.isOnNavMesh){Failure="Agent spawn failed";return false;}
            agent.isStopped=true;agent.updatePosition=true;agent.updateRotation=false;agent.autoTraverseOffMeshLink=false;agent.autoRepath=false;agent.obstacleAvoidanceType=ObstacleAvoidanceType.NoObstacleAvoidance;
            selector.ResetPresentation();animator.speed=1;animator.Play("Idle");Stage=MotionStage.Idle;Failure=null;lastPosition=transform.position;phase=0;externallyHeld=false;
            phaseDriven=false;foreach(var p in animator.parameters)if(p.name=="SubjectGaitPhase")phaseDriven=true;
            world=clearanceProfile!=null?new Subject017ProxyWorld(clearanceProfile):null;return true;
        }
        public bool MoveWithinZone(Vector3 destination,bool fastCrawl,bool narrowClearance=false)
        {
            Bind();if(!Ready()||Subject017PosePlanner.Zone(destination)<0||Subject017PosePlanner.Zone(transform.position)!=Subject017PosePlanner.Zone(destination))return false;
            NavMeshHit hit;if(!FloorHit(destination,out hit))return false;requestedHeading=-1;goal=hit.position;portalCommand=false;fast=fastCrawl;narrow=narrowClearance;Begin();return true;
        }
        // A target change during a crossing is deferred until its registered exit has completed.
        public bool RequestDestination(Vector3 destination)
        {
            if(Stage==MotionStage.Idle)return MoveWithinZone(destination,fast,true);
            if(Subject017PosePlanner.Zone(destination)<0)return false;
            if(portalCommand){pending=destination;return true;}
            if(Subject017PosePlanner.Zone(transform.position)!=Subject017PosePlanner.Zone(destination))return false;
            NavMeshHit hit;if(!FloorHit(destination,out hit))return false;goal=hit.position;agent.isStopped=true;agent.ResetPath();StartPlan();return true;
        }
        public bool TraversePortal(int room,bool intoRoom,bool fastCrawl)
        {
            Bind();if(!Ready()||room<301||room>304)return false;requestedHeading=-1;portal=Portal(room);direction=Travel(room,intoRoom);
            if(Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(portal.x-direction.x*ApproachDistance,portal.z-direction.z*ApproachDistance))>.04f){Failure="Explicit portal approach waypoint required";return false;}
            NavMeshHit hit;if(!FloorHit(portal+direction*ExitDistance,out hit))return false;
            goal=hit.position;portalCommand=true;fast=fastCrawl;narrow=true;SawDoorwayPose=false;SawRegularAfterExit=false;MovementHoldFrames=0;Begin();return true;
        }
        bool Ready(){return agent.enabled&&agent.isOnNavMesh&&Stage==MotionStage.Idle;}
        bool FloorHit(Vector3 requested,out NavMeshHit hit)
        {
            if(Mathf.Abs(requested.y-8)>.6f){hit=new NavMeshHit();Failure="Destination outside Floor3";return false;}
            bool ok=NavMesh.SamplePosition(requested,out hit,.10f,new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask})&&Mathf.Abs(hit.position.y-8)<.12f;if(!ok)Failure="Floor3 destination unavailable";return ok;
        }
        void Begin()
        {
            Failure=null;recovery=0;commandAge=0;stopAtSafePose=false;skipVerifiedRoute=false;usingVerifiedRoute=false;routeValidation=null;turnCertified=false;agent.isStopped=true;agent.ResetPath();agent.speed=(fast?.72f/1.35f:.48f/2.6f)*qaSpeedScale;agent.acceleration=2;agent.stoppingDistance=.001f;
            selector.SetLocomotion(fast,1);selector.PrepareNarrowApproach(narrow);Stage=MotionStage.Preparing;
        }
        int GoalHeading()
        {
            if(requestedHeading>=0)return requestedHeading;
            foreach(int r in new[]{301,302,303,304})foreach(bool into in new[]{true,false}){var d=Travel(r,into);var a=Portal(r)-d*ApproachDistance;if(Vector2.Distance(new Vector2(goal.x,goal.z),new Vector2(a.x,a.z))<.06f)return d.z>0?0:Subject017PosePlanner.HeadingCount/2;}return -1;
        }
        void StartPlan()
        {
            if(world==null||!phaseDriven){Block("Missing mesh-derived clearance profile / signed gait controller");return;}
            turnCertified=false;routeValidation=null;planner=null;usingVerifiedRoute=false;var geometry=Subject017VerifiedRoutes.CaptureGeometry();
            if(!world.MatchesGeometry(geometry)){world=new Subject017ProxyWorld(clearanceProfile);VerifiedRouteRejections++;}
            int requiredHeading=GoalHeading();if(requiredHeading>=0&&!world.Clear(goal,Subject017PosePlanner.Yaw(requiredHeading),false)){Block("Destination pose blocked by current geometry");return;}
            if(!skipVerifiedRoute&&narrow&&qaSpeedScale>=1&&qaSpeedScale<=2)
            {
                bool rejected;var entry=Subject017VerifiedRoutes.Find(clearanceProfile,agent.agentTypeID,geometry,transform.position,transform.eulerAngles.y,goal,GoalHeading(),Subject017PosePlanner.Zone(transform.position),out rejected);
                if(entry!=null)routeValidation=new Subject017VerifiedRoutes.Validation(world,agent.agentTypeID,entry,transform.position,transform.eulerAngles.y,narrow);
                else{VerifiedRouteMisses++;if(rejected)VerifiedRouteRejections++;}
            }
            if(routeValidation==null)planner=new Subject017PosePlanner(world,agent.agentTypeID,transform.position,transform.eulerAngles.y,goal,GoalHeading(),Subject017PosePlanner.Zone(transform.position),narrow);Stage=MotionStage.Planning;
        }
        void Update()
        {
            Bind();var now=transform.position;var travelled=now-lastPosition;lastPosition=now;
            if(phaseDriven&&Time.timeScale>0){float signed=Vector3.Dot(travelled,transform.forward);phase=Mathf.Repeat(phase+signed/(fast?.72f:.48f),1);animator.SetFloat("SubjectGaitPhase",phase);if(signed<-.00001f)ReverseFrames++;}
            if(!agent.enabled||!agent.isOnNavMesh||Stage==MotionStage.Idle||Stage==MotionStage.Blocked)return;
            int stage=(int)Stage;var marker=stage==7?(routeValidation!=null?revalidationMarker:planningMarker):stageMarkers[stage];long ticks=Stopwatch.GetTimestamp();marker.Begin();try{Tick();}finally{marker.End();long elapsed=Stopwatch.GetTimestamp()-ticks;StageTicks[stage]+=elapsed;StageFrames[stage]++;StageMaxTicks[stage]=Math.Max(StageMaxTicks[stage],elapsed);MotorTicks+=elapsed;MotorFrames++;MaxMotorTicks=Math.Max(MaxMotorTicks,elapsed);}
        }
        void Tick()
        {
            if(Time.timeScale<=0||externallyHeld){agent.isStopped=true;agent.velocity=Vector3.zero;return;}commandAge+=Time.deltaTime;if(commandAge>180){Block("Bounded command timeout (180 game seconds)");return;}
            if(Mathf.Abs(transform.position.y-8)>.15f){Block("Agent left Floor3 height band");return;}
            animator.speed=1;
            if(Stage==MotionStage.Preparing)
            {
                Hold();if(animator.IsInTransition(0)||!selector.PoseReady)return;
                if(!portalCommand&&StopSafely())return;
                if(portalCommand){if(!selector.TryPrepareDoorway(portal,direction)){Block("Portal registration late or invalid");return;}Stage=MotionStage.AligningPortal;}else StartPlan();return;
            }
            if(Stage==MotionStage.Planning)
            {
                Hold();if(StopSafely())return;long slice=Stopwatch.GetTimestamp();int units=0;
                if(routeValidation!=null)
                {
                    do{routeValidation.Step();units++;}while(!routeValidation.Finished&&units<64&&(Stopwatch.GetTimestamp()-slice)<Stopwatch.Frequency*.002);
                    if(!routeValidation.Finished)return;
                    if(routeValidation.Failed||!world.MatchesGeometry(Subject017VerifiedRoutes.CaptureGeometry())){VerifiedRouteRejections++;skipVerifiedRoute=true;StartPlan();return;}
                    route=routeValidation.Route;routeValidation=null;waypoint=0;usingVerifiedRoute=true;VerifiedRouteHits++;Stage=MotionStage.Moving;return;
                }
                // Bounded time slice after measured baseline; never more than 64 work units.
                do{planner.Step(1);units++;}while(!planner.Finished&&units<64&&(Stopwatch.GetTimestamp()-slice)<Stopwatch.Frequency*.002);
                if(!planner.Finished)return;if(!world.MatchesGeometry(Subject017VerifiedRoutes.CaptureGeometry())){Recover("Geometry changed during planning");return;}PlannedNodes+=planner.Expanded;
                if(planner.Failure!=null){Block(planner.Failure+"; zone="+Subject017PosePlanner.Zone(transform.position)+" root="+transform.position+" goal="+goal+" nodes="+planner.Expanded);return;}
                route=planner.Route;waypoint=0;Stage=MotionStage.Moving;return;
            }
            if(Stage==MotionStage.AligningPortal)
            {
                Hold();float yaw=Quaternion.LookRotation(direction).eulerAngles.y;
                if(!SafeTurn(yaw)){Block("Unsafe portal alignment; caller must reach approach with safe heading");return;}
                if(Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y,yaw))<.1f&&selector.PoseReady&&!animator.IsInTransition(0))
                {if(world!=null&&!world.LineClear(transform.position,goal,yaw,narrow)){Block("Portal swept proxy blocked");return;}if(!SetVerifiedPath(goal)){Block("Portal exit path incomplete or proxy-unsafe");return;}Stage=MotionStage.Crossing;}return;
            }
            if(Stage==MotionStage.Crossing)
            {
                SawDoorwayPose|=selector.DoorwayActive;float lateral=Mathf.Abs(Vector3.Dot(transform.position-portal,Vector3.Cross(Vector3.up,direction)));if(lateral>.02f){Block("Portal centerline deviation "+lateral);return;}
                if(selector.RequiresMovementHold||!selector.PoseReady||Vector3.Angle(transform.forward,direction)>5){Hold();return;}
                if(!MotionClear(goal)){Block("Portal runtime swept proxy became unsafe");return;}agent.isStopped=false;if(Arrived(goal))Settle();return;
            }
            if(Stage==MotionStage.Moving||Stage==MotionStage.Turning)
            {
                if(waypoint>=route.Count){Settle();return;}var w=route[waypoint];
                if(Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y,w.yaw))>.05f)
                {Hold();Stage=MotionStage.Turning;if(!SafeTurn(w.yaw)){Recover("Unsafe rotation after planning");}return;}
                Stage=MotionStage.Moving;
                if(!portalCommand&&Subject017PosePlanner.Zone(transform.position)>=301&&StopSafely())return;
                if(Arrived(w.position)){Hold();agent.ResetPath();if(StopSafely())return;waypoint++;return;}
                if(!agent.hasPath){if(!SetVerifiedPath(w.position)){Recover("Unsafe/incomplete actual agent path: "+Failure);return;}}
                if(!MotionClear(w.position)){Recover("Predicted translation unsafe");return;}agent.isStopped=false;return;
            }
            if(Stage==MotionStage.Settling)
            {
                Hold();settle+=Time.deltaTime;SawRegularAfterExit|=!selector.DoorwayActive;
                if(settle>.4f&&!animator.IsInTransition(0)){selector.ResetPresentation();animator.CrossFadeInFixedTime("Idle",.15f);Stage=MotionStage.Idle;if(pending.HasValue){var p=pending.Value;pending=null;if(!MoveWithinZone(p,fast,true))Failure="Deferred destination requires a new explicit portal command";}}return;
            }
        }
        bool Arrived(Vector3 p){return !agent.pathPending&&Vector3.Distance(transform.position,p)<.008f&&agent.velocity.magnitude<.012f;}
        void Hold(){agent.isStopped=true;agent.velocity=Vector3.zero;MovementHoldFrames++;}
        bool SafeTurn(float yaw)
        {
            float delta=Mathf.DeltaAngle(transform.eulerAngles.y,yaw);
            // Keep the already-proved complete angular sweep while its exact root position is held.
            // Re-sampling a shrinking remainder with different interval padding can falsely reject the same safe sweep.
            if(!turnCertified||!transform.position.Equals(turnOrigin)||Mathf.Abs(Mathf.DeltaAngle(turnTarget,yaw))>.001f)
            {if(!GeometryStillCurrent())return false;if(world!=null&&!world.TurnClear(transform.position,transform.eulerAngles.y,delta,narrow))return false;turnCertified=true;turnOrigin=transform.position;turnTarget=yaw;}
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,yaw,0),180*Time.deltaTime);return true;
        }
        bool GeometryStillCurrent(){if(world==null)return false;var current=Subject017VerifiedRoutes.CaptureGeometry();if(world.MatchesGeometry(current))return true;world=new Subject017ProxyWorld(clearanceProfile);VerifiedRouteRejections++;skipVerifiedRoute=true;usingVerifiedRoute=false;return false;}
        bool SetVerifiedPath(Vector3 destination)
        {
            if(!GeometryStillCurrent()){Failure="Geometry changed before cached movement; replan required";return false;}
            var path=new NavMeshPath();if(!agent.CalculatePath(destination,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
            var previous=transform.position;
            foreach(var corner in path.corners){var next=new Vector3(corner.x,transform.position.y,corner.z);if(world!=null&&!world.LineClear(previous,next,transform.eulerAngles.y,narrow)){Failure="Unsafe actual NavMesh path segment "+previous+" -> "+next;return false;}previous=next;}
            return agent.SetPath(path);
        }
        bool MotionClear(Vector3 destination)
        {
            if(world==null)return false;float braking=agent.velocity.sqrMagnitude/(2*agent.acceleration);var next=Vector3.MoveTowards(transform.position,destination,Mathf.Max(.08f,agent.speed*.18f+braking));return world.LineClear(transform.position,next,transform.eulerAngles.y,narrow);
        }
        void Recover(string why){Hold();agent.ResetPath();skipVerifiedRoute=true;usingVerifiedRoute=false;if(++recovery>2){Block(why+"; two bounded replans exhausted");return;}Replans++;StartPlan();}
        void Settle(){Hold();agent.ResetPath();if(world!=null&&!world.Clear(transform.position,transform.eulerAngles.y,false)){Block("Regular/Idle blend envelope unsafe at destination");return;}selector.PrepareNarrowApproach(false);selector.SetLocomotion(fast,1);settle=0;Stage=MotionStage.Settling;}
        void Block(string why){Failure=why;Stage=MotionStage.Blocked;if(agent.enabled&&agent.isOnNavMesh){agent.isStopped=true;agent.ResetPath();}animator.speed=0;}
    }
}
