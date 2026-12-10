using System;
using UnityEngine;
using UnityEngine.AI;
using TheLastShift.Navigation;
using TheLastShift.Presentation;
using TheLastShift.UI;

namespace TheLastShift.AI
{
    public enum Subject017State { Dormant, Reveal, Patrol, Investigate, Search, Return, Chase, Attack, Recovery, Caught }
    [DefaultExecutionOrder(-50),DisallowMultipleComponent]
    public sealed partial class Subject017Encounter:MonoBehaviour
    {
        [SerializeField] Subject017Floor3Motor motor;
        [SerializeField] Subject017PlayerNoise noise;
        [SerializeField] BoxCollider revealArea;
        [SerializeField] Transform spawnMarker;
        [SerializeField] UIStateManager ui;
        [SerializeField,Min(.05f)] float hearingInterval=.25f;
        [SerializeField,Min(0)] float walkingRadius=5,sprintingRadius=11;
        [SerializeField,Range(0,1)] float occludedGain=.45f;
        [SerializeField,Min(1)] float searchSeconds=8;
        [SerializeField,Min(.5f)] float evidenceRetargetSeconds=1.5f;
        [SerializeField] float revealSeconds=2.8f;
        [SerializeField,Min(.05f)] float visualInterval=.15f;
        [SerializeField,Min(0)] float visualRange=5.5f;
        [SerializeField,Range(1,360)] float visualFieldOfView=140;
        [SerializeField,Min(.1f)] float visualConfirmation=.3f,lossSeconds=6,chaseTargetInterval=2,chasePlanningLimit=5;
        [SerializeField,Range(1,2)] float chaseSpeedScale=2;
        [SerializeField,Min(.5f)] float candidateAttackRange=2.8f;
        [SerializeField,Min(.5f)] float candidateAttackMinimum=2.2f;
        public bool CandidateAttackReady{get;private set;}public string AttackReadinessReason{get;private set;}
        public float CandidateAttackRange=>candidateAttackRange;public long SelectionTicks{get;private set;}public long SelectionMaxTicks{get;private set;}public int SelectionCalls{get;private set;}public bool LastCloseSelectionPassed{get;private set;}
        static readonly Unity.Profiling.ProfilerMarker selectionMarker=new Unity.Profiling.ProfilerMarker("S017.TargetSelection");
        public int ChaseStarts{get;private set;}public int ChaseTargets{get;private set;}public int LostChases{get;private set;}public int RejectedChaseTargets{get;private set;}
        public bool VisionOccluded{get;private set;}public bool CurrentlyVisible{get;private set;}
        public Vector3 LastDetectedPosition{get;private set;}public float DetectionAge=>evidenceAge;
        public float ConfiguredChaseSpeed=>chaseSpeedScale;
        Transform head;float lookAge,visibleAge,evidenceAge=999,chaseAge=999,planningAge;
        Vector3? rejectedStance;
        bool awaitSearchArrival,localSearchAfterStop,searchAfterChase,blockedEvidence;Vector3 rejectedPosition,lastIssued;

        public Subject017State State{get;private set;}
        public int RevealCount{get;private set;}
        public int HeardEvents{get;private set;}
        public int PatrolArrivals{get;private set;}
        public int SearchedLocations{get;private set;}
        public int ReturnedToPatrol{get;private set;}
        public int VisitedRoomMask{get;private set;}
        public string LastNavigationIssue{get;private set;}
        public bool NavigationFault{get;private set;}
        public Vector3 LastHeardPosition{get;private set;}
        public Vector3 InvestigationGoal{get;private set;}
        public long AITicks{get;private set;}public long AIFrames{get;private set;}public long MaxAITicks{get;private set;}
        public float StateAge=>age;
        public Subject017Floor3Motor Motor=>motor;
        public Subject017SafeRoute Route=>route;
        public event Action<Subject017State> StateChanged;
        Subject017SafeRoute route;Animator animator;bool wasInside,revealExit,spawned,searchMoving;float age,hearAge,retargetAge,wait;int patrolIndex,searchIndex,searchVisits,recoveries;
        static readonly Vector3[] patrol={new Vector3(2.5f,8.005f,4.3f),new Vector3(-4.5f,8.005f,4.3f),new Vector3(-5,8.005f,-5.3f),new Vector3(10.5f,8.005f,9)};
        static readonly Vector3[] searchOffsets={Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
        public void Configure(Subject017Floor3Motor actor,Subject017PlayerNoise observer,BoxCollider area,Transform marker,UIStateManager manager){motor=actor;noise=observer;revealArea=area;spawnMarker=marker;ui=manager;}
        void Start(){State=Subject017State.Dormant;wasInside=noise!=null && noise.Player!=null && Inside(noise.Player.transform.position);}
        bool Inside(Vector3 position) => revealArea!=null && Mathf.Abs(position.y-8)<.35f && revealArea.bounds.Contains(position+Vector3.up*.9f);
        void Change(Subject017State next){if(State==next)return;State=next;age=0;StateChanged?.Invoke(next);}
        void Update(){long start=System.Diagnostics.Stopwatch.GetTimestamp();try{Tick();}finally{long ticks=System.Diagnostics.Stopwatch.GetTimestamp()-start;AITicks+=ticks;AIFrames++;MaxAITicks=Math.Max(MaxAITicks,ticks);}}
        void Tick()
        {
            CandidateAttackReady=false;if(motor==null||noise==null||spawnMarker==null||ui==null)return;
            bool hold=ui.IsPaused||ui.IsTerminal||Time.timeScale<=0||NavigationFault;if(spawned)motor.SetExternalHold(hold);if(hold)return;
            if(State==Subject017State.Dormant)
            {
                // Use the position belonging to the validated displacement sample from LateUpdate.
                bool inside=Inside(noise.Position);if(inside&&!wasInside&&noise.ValidPhysicalSample&&ui.State==UIState.Gameplay)Activate();wasInside=inside;return;
            }
            if(NavigationFault)return;float dt=Time.deltaTime;age+=dt;hearAge+=dt;retargetAge+=dt;attackCooldown=Mathf.Max(0,attackCooldown-dt);
            if(State==Subject017State.Caught){motor.SetExternalHold(true);return;}
            if(State==Subject017State.Attack){TickAttack();return;}
            if(State==Subject017State.Recovery){TickRecovery();return;}
            if(attackPreparing){TickAttackPreparation();return;}
            if(State==Subject017State.Reveal)
            {
                if(!revealExit&&age>=revealSeconds+.32f){revealExit=true;animator.CrossFadeInFixedTime("Idle",.32f);}
                if(age>=revealSeconds+.70f&&!animator.IsInTransition(0)){Change(Subject017State.Patrol);route.SetGoal(patrol[patrolIndex]);}return;
            }
            evidenceAge+=dt;chaseAge+=dt;lookAge+=dt;
            if(lookAge>=visualInterval){float elapsed=lookAge;lookAge=0;See(elapsed);}
            if(hearAge>=hearingInterval){hearAge=0;Hear();}
            if(State==Subject017State.Chase)
            {
                planningAge=motor.Stage==Subject017Floor3Motor.MotionStage.Planning?planningAge+dt:0;
                if(planningAge>chasePlanningLimit)
                {
                    if (route.CloseApproach && !rejectedStance.HasValue && CanSeePlayerNow())
                    {
                        rejectedStance = InvestigationGoal;
                        planningAge = 0;
                        chaseAge = 999;
                        QueueChaseTarget(true);
                    }
                    else
                    {
                        BlockCurrentEvidence();
                        StartSearch(true);
                    }
                }
                else if(evidenceAge>lossSeconds){LostChases++;StartSearch(false);}
            }
            route.Tick();CheckReadiness();if(CandidateAttackReady&&TryPrepareAttack())return;if(route.Failure!=null){HandleFailure(route.Failure);return;}
            if(State==Subject017State.Patrol||State==Subject017State.Return)
            {
                if(!route.Arrived)return;wait+=dt;if(wait<1)return;wait=0;
                if(State==Subject017State.Return){ReturnedToPatrol++;Change(Subject017State.Patrol);}
                PatrolArrivals++;int z=Subject017PosePlanner.Zone(motor.transform.position);if(z>=301)VisitedRoomMask|=1<<(z-301);patrolIndex=(patrolIndex+1)%patrol.Length;route.SetGoal(patrol[patrolIndex]);
            }
            else if(State==Subject017State.Investigate&&route.Arrived){searchAfterChase=ChaseStarts>0;searchIndex=searchAfterChase?searchOffsets.Length:0;searchVisits=0;searchMoving=false;Change(Subject017State.Search);}
            else if(State==Subject017State.Search)
            {
                if(awaitSearchArrival){if(!route.Arrived)return;awaitSearchArrival=false;if(searchAfterChase)searchIndex=searchOffsets.Length;if(localSearchAfterStop){InvestigationGoal=motor.transform.position;searchIndex=searchOffsets.Length;}localSearchAfterStop=false;age=0;}
                if(searchMoving&&!route.Arrived)return;
                if(searchMoving){SearchedLocations++;searchVisits++;searchMoving=false;}
                if(age>=searchSeconds&&(searchVisits>0||searchIndex>=searchOffsets.Length)){Change(Subject017State.Return);route.SetGoal(patrol[patrolIndex]);return;}
                if(searchIndex<searchOffsets.Length)
                {
                    Vector3 goal;var source=InvestigationGoal+searchOffsets[searchIndex++];
                    if(Subject017PosePlanner.Zone(source)==Subject017PosePlanner.Zone(InvestigationGoal)&&route.TrySoundGoal(source,out goal,false)&&(goal-InvestigationGoal).sqrMagnitude>.36f)searchMoving=route.SetGoal(goal);
                }
            }
        }
        void Activate()
        {
            if(RevealCount!=0||!motor.InitializeForEncounter(spawnMarker.position,Vector3.back)){LastNavigationIssue="Encounter initial placement rejected";return;}
            spawned=true;animator=motor.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;motor.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen=true;
            route=new Subject017SafeRoute(motor);foreach(var bone in motor.GetComponentInChildren<SkinnedMeshRenderer>().bones)if(bone.name=="Head_30")head=bone;motor.GetComponent<Subject017DoorwayAnimator>().ResetPresentation();animator.CrossFadeInFixedTime("Reveal",.32f);InitializeStrike();RevealCount++;VisitedRoomMask=1<<2;Change(Subject017State.Reveal);
        }
        void Hear()
        {
            if(noise.Level==Subject017NoiseLevel.Stationary||!noise.ValidPhysicalSample||Mathf.Abs(noise.Position.y-8)>.35f||retargetAge<evidenceRetargetSeconds)return;
            HearAt(noise.Position,noise.Level==Subject017NoiseLevel.Sprinting?sprintingRadius:walkingRadius);
        }
        // Tiếng thao tác của người chơi (mở cửa, lật hồ sơ, nhặt đồ...) trên tầng 3.
        public bool HearNoise(Vector3 position,float radius)
        {
            if(!spawned||NavigationFault||attackPreparing||Mathf.Abs(position.y-8)>.35f||retargetAge<evidenceRetargetSeconds)return false;
            if(State==Subject017State.Dormant||State==Subject017State.Reveal||State==Subject017State.Caught||State==Subject017State.Attack||State==Subject017State.Recovery)return false;
            if(ui==null||ui.IsPaused||ui.IsTerminal||Time.timeScale<=0)return false;
            return HearAt(position,radius);
        }
        bool HearAt(Vector3 position,float radius)
        {
            if(blockedEvidence){if(Vector3.Distance(position,rejectedPosition)<1.5f)return false;blockedEvidence=false;}
            var ear=motor.transform.position+Vector3.up*.7f;var source=position+Vector3.up*.8f;var delta=source-ear;
            foreach(var hit in Physics.RaycastAll(ear,delta.normalized,delta.magnitude,Physics.AllLayers,QueryTriggerInteraction.Ignore))if(!hit.transform.IsChildOf(noise.Player.transform)&&!hit.transform.IsChildOf(motor.transform)){radius*=occludedGain;break;}
            var p=position;p.y=8;NavMeshHit sampled;var filter=new NavMeshQueryFilter{agentTypeID=motor.Agent.agentTypeID,areaMask=NavMesh.AllAreas};if(!NavMesh.SamplePosition(p,out sampled,.45f,filter)||Mathf.Abs(sampled.position.y-8)>.12f)return false;
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(motor.transform.position,sampled.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)return false;float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);if(length>radius)return false;
            if(HeardEvents>0&&(LastHeardPosition-position).sqrMagnitude<1.5625f&&(State==Subject017State.Investigate||State==Subject017State.Search))return false;
            LastHeardPosition=position;retargetAge=0;HeardEvents++;
            if(State==Subject017State.Chase){LastDetectedPosition=position;evidenceAge=0;QueueChaseTarget();return true;}
            Vector3 goal;bool safeGoal=ChaseStarts>0?route.TryChaseGoal(sampled.position,out goal):route.TrySoundGoal(sampled.position,out goal);if(!safeGoal){LastNavigationIssue="Sound heard but no safe investigation stance";return false;}
            InvestigationGoal=goal;route.SetGoal(goal,ChaseStarts>0);Change(Subject017State.Investigate);return true;
        }
        // Người chơi ngồi: Subject 017 chỉ thấy trong 60% tầm nhìn bình thường.
        public const float CrouchVisualScale=.6f;
        TheLastShift.Player.FirstPersonController stance;
        bool Crouching{get{if(noise==null||noise.Player==null)return false;if(stance==null||stance.gameObject!=noise.Player.gameObject)stance=noise.Player.GetComponent<TheLastShift.Player.FirstPersonController>();return stance!=null&&stance.IsCrouching;}}
        public bool CanSeePlayerNow()
        {
            VisionOccluded=false;if(!spawned||noise.Player==null||Mathf.Abs(noise.Player.transform.position.y-8)>.35f||Subject017PosePlanner.Zone(noise.Player.transform.position)<0)return false;
            var eye=head!=null?head.position+Vector3.up*.05f:motor.transform.position+Vector3.up*.9f;var target=noise.Player.transform.TransformPoint(noise.Player.center);var delta=target-eye;
            if(delta.magnitude>visualRange*(Crouching?CrouchVisualScale:1f))return false;var horizontal=Vector3.ProjectOnPlane(noise.Player.transform.position-motor.transform.position,Vector3.up);
            if(horizontal.sqrMagnitude>.001f&&Vector3.Angle(motor.transform.forward,horizontal)>visualFieldOfView*.5f)return false;
            foreach(var hit in Physics.RaycastAll(eye,delta.normalized,delta.magnitude,Physics.AllLayers,QueryTriggerInteraction.Ignore))if(!hit.transform.IsChildOf(noise.Player.transform)&&!hit.transform.IsChildOf(motor.transform)){VisionOccluded=true;return false;}return true;
        }
        void See(float elapsed)
        {
            CurrentlyVisible=CanSeePlayerNow();if(!CurrentlyVisible){visibleAge=0;return;}
            var source=noise.Player.transform.position;LastDetectedPosition=source;evidenceAge=0;visibleAge+=elapsed;
            if(blockedEvidence){if(Vector3.Distance(source,rejectedPosition)<1.5f){visibleAge=0;return;}blockedEvidence=false;}
            if(State==Subject017State.Chase){QueueChaseTarget();return;}
            if(State!=Subject017State.Investigate){Vector3 point;if(!route.TryChaseGoal(source,out point))return;InvestigationGoal=point;route.SetGoal(point);Change(Subject017State.Investigate);}
            if(visibleAge<visualConfirmation)return;
            ChaseStarts++;rejectedStance=null;recoveries=0;planningAge=0;chaseAge=999;searchAfterChase=false;route.SetDesiredSpeed(chaseSpeedScale);Change(Subject017State.Chase);QueueChaseTarget(true);
        }
        void QueueChaseTarget(bool force=false)
        {
            if(chaseAge<chaseTargetInterval)return;
            if(!force&&ChaseTargets>0&&Vector3.Distance(lastIssued,LastDetectedPosition)<(route.CloseApproach?.35f:1.25f)&&!(!route.CloseApproach&&Vector3.Distance(motor.transform.position,LastDetectedPosition)<=5.5f))return;
            Vector3 target;int heading=-1;long ticks=System.Diagnostics.Stopwatch.GetTimestamp();selectionMarker.Begin();bool close;
            try{close=Subject017Approach.Select(motor,noise.Player,LastDetectedPosition,out target,out heading,attacksEnabled,rejectedStance);if(!close&&!route.TryChaseGoal(LastDetectedPosition,out target)){BlockCurrentEvidence();StartSearch(true);return;}}
            finally{selectionMarker.End();long spent=System.Diagnostics.Stopwatch.GetTimestamp()-ticks;SelectionTicks+=spent;SelectionCalls++;SelectionMaxTicks=Math.Max(SelectionMaxTicks,spent);}
            LastCloseSelectionPassed=close;if(attacksEnabled&&!close&&Vector3.Distance(motor.transform.position,LastDetectedPosition)<=5.5f&&Subject017PosePlanner.Zone(LastDetectedPosition)>=301&&Subject017PosePlanner.Zone(LastDetectedPosition)==Subject017PosePlanner.Zone(motor.transform.position))LastAttackIssue="No strike-compatible close candidate; safe fallback";if(!route.SetGoal(target,true,close?heading:-1)){BlockCurrentEvidence();StartSearch(true);return;}
            InvestigationGoal=target;lastIssued=LastDetectedPosition;chaseAge=0;ChaseTargets++;
        }
        void CheckReadiness()
        {
            CandidateAttackReady=false;AttackReadinessReason="Not a stopped Chase approach";
            if(State!=Subject017State.Chase||!motor.Done||!route.Arrived||!route.CloseApproach)return;
            if(Mathf.Abs(noise.Player.transform.position.y-8)>.35f||(Vector3.Distance(motor.transform.position,noise.Player.transform.position)>candidateAttackRange||Vector3.Distance(motor.transform.position,noise.Player.transform.position)<candidateAttackMinimum)){AttackReadinessReason="Outside candidate range";return;}
            if(!CanSeePlayerNow()||evidenceAge>visualInterval*2){AttackReadinessReason="No current confirmed line of sight";return;}
            if(!Subject017Approach.AttackSpace(motor.transform.position,motor.transform.eulerAngles.y,motor.transform,noise.Player.transform)){AttackReadinessReason="Conservative Attack envelope obstructed";return;}
            CandidateAttackReady=true;AttackReadinessReason="Candidate only: range, sight, stopped validated pose and Attack envelope clear";
        }
        void BlockCurrentEvidence(){blockedEvidence=true;rejectedPosition=LastDetectedPosition;RejectedChaseTargets++;}
        void StartSearch(bool local)
        {
            searchAfterChase=true;searchIndex=searchVisits=0;searchMoving=false;planningAge=0;visibleAge=0;localSearchAfterStop=local;
            route.SetDesiredSpeed(1);if(local)route.CancelAtSafePose();else{Vector3 target;if(route.TryChaseGoal(LastDetectedPosition,out target)){InvestigationGoal=target;route.SetGoal(target,true);}else{localSearchAfterStop=true;route.CancelAtSafePose();}}
            awaitSearchArrival=true;Change(Subject017State.Search);
        }
        void HandleFailure(string reason)
        {
            LastNavigationIssue=reason;
            if(State==Subject017State.Chase||(State==Subject017State.Search&&searchAfterChase))
            {
                BlockCurrentEvidence();if(++recoveries<=2&&(motor.Done||motor.RecoverAtCurrentSafePose())){route.HoldArrived();InvestigationGoal=motor.transform.position;route.SetDesiredSpeed(1);searchAfterChase=true;awaitSearchArrival=false;searchMoving=false;searchIndex=searchOffsets.Length;searchVisits=0;Change(Subject017State.Search);return;}
            }
            Debug.LogWarning("Subject017 navigation stopped: "+reason,this);
            if(++recoveries<=2&&motor.Done){route.ClearAfterFailure();patrolIndex=(patrolIndex+1)%patrol.Length;Change(Subject017State.Return);route.SetGoal(patrol[patrolIndex]);return;}
            if(recoveries<=2&&motor.RecoverAtCurrentSafePose()){route.ClearAfterFailure();Change(Subject017State.Return);route.SetGoal(patrol[patrolIndex]);return;}
            NavigationFault=true;motor.SetExternalHold(true);
        }
        void OnDisable(){if(spawned&&motor!=null)motor.SetExternalHold(true);}
    }
}
