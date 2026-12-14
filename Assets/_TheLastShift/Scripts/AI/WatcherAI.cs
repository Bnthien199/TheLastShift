using System;
using UnityEngine;
using UnityEngine.AI;
namespace TheLastShift.AI
{
    public enum WatcherState { Dormant, Patrol, Alert, Chase, Search, Caught }
    [DisallowMultipleComponent,RequireComponent(typeof(NavMeshAgent))]
    public sealed class WatcherAI : MonoBehaviour
    {
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private WatcherPerception perception;
        [SerializeField] private Transform[] waypoints;
        [SerializeField,Min(.05f)] private float arrivalDistance=.25f;
        [SerializeField,Min(0)] private float waypointWait=.8f;
        [SerializeField,Min(.1f)] private float alertLostSeconds=2.5f;
        [SerializeField,Min(.02f)] private float perceptionInterval=.1f;
        [SerializeField,Min(.2f)] private float navigationRetry=1.5f;
        [SerializeField,Min(1)] private float stuckSeconds=8f;
        [SerializeField,Min(.1f)] private float patrolSpeed=1.9f;
        [SerializeField,Min(.1f)] private float chaseSpeed=4.3f;
        [SerializeField,Min(.1f)] private float searchSpeed=2.3f;
        [SerializeField,Min(.1f)] private float alertReactionSeconds=.8f;
        [SerializeField,Min(.1f)] private float chaseRepathInterval=.4f;
        [SerializeField,Min(.05f)] private float destinationMovementThreshold=.5f;
        [SerializeField,Min(.1f)] private float searchDuration=6f;
        [SerializeField,Min(.1f)] private float caughtDistance=1.3f;
        [SerializeField,Min(1f)] private float investigateLingerSeconds=10f;
        [SerializeField,Min(1f)] private float investigateSearchScale=1.8f;
        [SerializeField] private WatcherState currentState=WatcherState.Dormant;
        [SerializeField] private string lastNavigationIssue="";
        private NavMeshPath path;
        private bool legActive,warningLogged;
        private float waitRemaining,sightElapsed,lostElapsed,stuckElapsed;
        private Vector3 lastProgressPosition;
        private Vector3 lastKnownPosition,lastReachablePosition,lastPursuitDestination,searchCenter;
        private bool hasLastKnownPosition,hasReachablePosition;
        [SerializeField, Min(0)] private float searchReacquireDelay=1.25f;
        private float alertElapsed,repathElapsed,searchElapsed,searchStepElapsed,blockedElapsed;
        private int searchPointIndex;
        private bool investigating,investigatedSearch;
        private float investigateStuck;
        public int HeardNoises {get;private set;}
        public bool Investigating=>investigating;
        public Vector3 InvestigationPoint=>searchCenter;
        private static readonly Vector3[] searchOffsets={Vector3.zero,Vector3.left*1.4f,Vector3.forward*1.4f,Vector3.right*1.4f,Vector3.back*1.4f};
        public Vector3 LastKnownPosition=>lastKnownPosition;
        public Vector3 PursuitDestination=>lastPursuitDestination;
        public int PursuitPathRequests {get;private set;}
        public event Action Caught;
        public WatcherState State=>currentState;
        public int WaypointIndex {get;private set;}
        public int ReachedWaypointCount {get;private set;}
        public int DestinationRequests {get;private set;}
        public string LastNavigationIssue=>lastNavigationIssue;
        public event Action<WatcherState> StateChanged;
        private bool AgentReady=>agent!=null&&agent.enabled&&agent.isOnNavMesh;
        private void Awake(){currentState=WatcherState.Dormant;}
        private void Start(){StopAgent();}
        private void OnDisable(){StopAgent();}
        private void StopAgent(){if(AgentReady)agent.isStopped=true;}
        public bool TryActivate()
        {
            if(!isActiveAndEnabled||currentState!=WatcherState.Dormant)return false;
            ChangeState(WatcherState.Patrol);waitRemaining=0;legActive=false;lastProgressPosition=transform.position;return true;
        }
        private void ChangeState(WatcherState next)
        {
            if(currentState==next)return;currentState=next;
            if(agent!=null)agent.speed=next==WatcherState.Chase?chaseSpeed:next==WatcherState.Search?searchSpeed:patrolSpeed;
            if(AgentReady)agent.updateRotation=next!=WatcherState.Alert&&next!=WatcherState.Caught;
            StateChanged?.Invoke(next);
            if(next==WatcherState.Caught)Caught?.Invoke();
        }
        private void Update()=>Tick(Time.deltaTime);
        public void Tick(float deltaTime)
        {
            if(!isActiveAndEnabled||deltaTime<=0||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime))return;
            if(currentState==WatcherState.Dormant||currentState==WatcherState.Caught){StopAgent();return;}
            float dt=Mathf.Min(deltaTime,1f);
            sightElapsed+=dt;
            if(sightElapsed>=perceptionInterval)
            {
                bool confirmed=perception!=null&&perception.Observe(sightElapsed);
                if(perception!=null&&perception.HasLineOfSight)
                {lastKnownPosition=perception.LastSeenGroundPosition;hasLastKnownPosition=true;lostElapsed=0;}
                else lostElapsed+=sightElapsed;
                sightElapsed=0;
                if(currentState==WatcherState.Patrol&&confirmed)
                {ChangeState(WatcherState.Alert);alertElapsed=0;legActive=false;StopAgent();return;}
                if(currentState==WatcherState.Search&&searchElapsed>=searchReacquireDelay&&confirmed&&CanReachObservedPosition()){EnterChase();return;}
            }
            if(currentState==WatcherState.Alert)
            {
                StopAgent();FaceLastKnown(dt);alertElapsed+=dt;
                if(alertElapsed>=alertReactionSeconds)EnterChase();
                return;
            }
            if(currentState==WatcherState.Chase){TickChase(dt);return;}
            if(currentState==WatcherState.Search){TickSearch(dt);return;}
            if(waitRemaining>0){waitRemaining-=dt;return;}
            if(!legActive){BeginLeg();return;}
            if(!AgentReady){FailLeg("Agent chưa nằm trên NavMesh.");return;}
            if(agent.pathPending)return;
            if(agent.pathStatus!=NavMeshPathStatus.PathComplete||agent.isPathStale){FailLeg("Đường tuần tra không hoàn chỉnh.");return;}
            if(agent.remainingDistance<=Mathf.Max(arrivalDistance,agent.stoppingDistance))
            {
                ReachedWaypointCount++;StopAgent();legActive=false;AdvanceIndex();waitRemaining=waypointWait;return;
            }
            var direction=agent.steeringTarget-transform.position;direction.y=0;
            // Agent movement stays authoritative; a short physical sweep also respects dynamic solids.
            bool blocked=false;
            if(direction.sqrMagnitude>.001f)
            {
                RaycastHit hit;float radius=agent.radius;
                blocked=Physics.CapsuleCast(transform.position+Vector3.up*(radius+.05f),transform.position+Vector3.up*(agent.height-radius),
                    radius,direction.normalized,out hit,Mathf.Max(.15f,agent.speed*dt+.12f),Physics.AllLayers,QueryTriggerInteraction.Ignore);
            }
            agent.isStopped=blocked;
            if(Vector3.Distance(lastProgressPosition,transform.position)>.06f){lastProgressPosition=transform.position;stuckElapsed=0;}
            else stuckElapsed+=dt;
            if(stuckElapsed>=stuckSeconds)FailLeg("Tuần tra bị chặn; chuyển điểm và thử lại.");
        }

        private void FaceLastKnown(float dt)
        {
            if(!hasLastKnownPosition)return;
            var look=lastKnownPosition-transform.position;look.y=0;
            if(look.sqrMagnitude>.001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(look),agent!=null?agent.angularSpeed*dt:240*dt);
        }
        private void EnterChase()
        {
            if(!hasLastKnownPosition){ReturnToPatrol();return;}
            ChangeState(WatcherState.Chase);legActive=false;repathElapsed=chaseRepathInterval;blockedElapsed=0;
        }
        // Nghe thấy tiếng động: đang tuần tra hoặc đang tìm thì đi thẳng tới nguồn tiếng rồi lùng sục quanh đó.
        // Đang đuổi thì cập nhật vị trí mục tiêu.
        public bool HearNoise(Vector3 point)
        {
            if(!isActiveAndEnabled||currentState==WatcherState.Caught||currentState==WatcherState.Dormant)return false;
            if(currentState==WatcherState.Chase||currentState==WatcherState.Alert){lastKnownPosition=point;hasLastKnownPosition=true;lostElapsed=0;HeardNoises++;return true;}
            if(!AgentReady)return false;
            NavMeshHit hit;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(point,out hit,2.5f,filter))return false;
            if(path==null)path=new NavMeshPath();
            if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
            HeardNoises++;
            ChangeState(WatcherState.Search);legActive=false;
            searchCenter=hit.position;lastReachablePosition=hit.position;hasReachablePosition=true;
            investigating=true;investigatedSearch=true;investigateStuck=0;
            searchElapsed=0;searchStepElapsed=1.2f;searchPointIndex=0;blockedElapsed=0;
            return true;
        }
        private void EnterSearch()
        {
            investigating=false;investigatedSearch=false;
            ChangeState(WatcherState.Search);StopAgent();legActive=false;
            searchCenter=hasReachablePosition?lastReachablePosition:transform.position;
            searchElapsed=0;searchStepElapsed=1.2f;searchPointIndex=0;blockedElapsed=0;
        }
        private void ReturnToPatrol()
        {
            investigating=false;investigatedSearch=false;
            ChangeState(WatcherState.Patrol);StopAgent();legActive=false;waitRemaining=.5f;
            perception?.ResetConfirmation();lostElapsed=0;
        }
        public bool TryCatch()
        {
            if(Time.timeScale<=0||currentState!=WatcherState.Chase||perception==null||!perception.CanCatch(caughtDistance))return false;
            StopAgent();if(AgentReady){agent.ResetPath();agent.velocity=Vector3.zero;agent.isStopped=true;}ChangeState(WatcherState.Caught);return true;
        }
        private bool CanReachObservedPosition()
        {
            if(!AgentReady||!hasLastKnownPosition)return false;
            NavMeshHit hit;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(lastKnownPosition,out hit,.6f,filter))return false;
            if(path==null)path=new NavMeshPath();
            return agent.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete;
        }
        private bool SetPursuitPath(Vector3 point)
        {
            if(!AgentReady)return false;
            NavMeshHit hit;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(point,out hit,.6f,filter))return false;
            if(path==null)path=new NavMeshPath();
            if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete||!agent.SetPath(path))return false;
            DestinationRequests++;PursuitPathRequests++;lastPursuitDestination=hit.position;lastReachablePosition=hit.position;hasReachablePosition=true;
            agent.isStopped=false;agent.updateRotation=true;legActive=true;return true;
        }
        private bool PhysicalPathBlocked(float dt)
        {
            if(!AgentReady||!agent.hasPath)return false;
            var direction=agent.steeringTarget-transform.position;direction.y=0;
            if(direction.sqrMagnitude<.001f)return false;
            RaycastHit hit;float radius=agent.radius;
            return Physics.CapsuleCast(transform.position+Vector3.up*(radius+.05f),transform.position+Vector3.up*(agent.height-radius),
                radius,direction.normalized,out hit,Mathf.Max(.15f,agent.speed*dt+.12f),Physics.AllLayers,QueryTriggerInteraction.Ignore);
        }
        private void TickChase(float dt)
        {
            if(TryCatch())return;
            if(!AgentReady){EnterSearch();return;}
            if(lostElapsed>=alertLostSeconds){EnterSearch();return;}
            repathElapsed+=dt;
            bool visible=perception!=null&&perception.HasLineOfSight;
            if(repathElapsed>=chaseRepathInterval&&(!legActive||!agent.hasPath||
                (visible&&Vector3.Distance(lastPursuitDestination,lastKnownPosition)>=destinationMovementThreshold)))
            {
                repathElapsed=0;
                if(!SetPursuitPath(lastKnownPosition)){lastNavigationIssue="Mục tiêu ngoài vùng di chuyển; tìm kiếm ở vị trí an toàn.";EnterSearch();return;}
            }
            if(agent.pathPending)return;
            if(legActive&&agent.pathStatus!=NavMeshPathStatus.PathComplete){EnterSearch();return;}
            bool blocked=PhysicalPathBlocked(dt);agent.isStopped=blocked;
            blockedElapsed=blocked?blockedElapsed+dt:0;
            if(blockedElapsed>=1.2f){EnterSearch();return;}
            if(!visible&&legActive&&agent.remainingDistance<=arrivalDistance+.1f){EnterSearch();return;}
        }
        private void TickSearch(float dt)
        {
            if(investigating)
            {
                // Đi tới nguồn tiếng trước; thời gian lùng sục chỉ bắt đầu khi đã tới nơi.
                if(Vector3.Distance(transform.position,searchCenter)<=1.6f){investigating=false;searchElapsed=0;searchStepElapsed=1.2f;}
                else
                {
                    searchStepElapsed+=dt;
                    if(searchStepElapsed>=1.2f||!legActive){searchStepElapsed=0;if(!SetPursuitPath(searchCenter)){investigating=false;}}
                    if(AgentReady&&legActive){bool stuck=PhysicalPathBlocked(dt);agent.isStopped=stuck;investigateStuck=stuck?investigateStuck+dt:0;}
                    if(investigateStuck>=3f)investigating=false;
                    return;
                }
            }
            searchElapsed+=dt;
            if(searchElapsed>=(investigatedSearch?Mathf.Max(searchDuration,investigateLingerSeconds):searchDuration)){ReturnToPatrol();return;}
            searchStepElapsed+=dt;
            if(searchStepElapsed>=1.2f)
            {
                searchStepElapsed=0;
                Vector3 point=searchCenter+searchOffsets[searchPointIndex++%searchOffsets.Length]*(investigatedSearch?investigateSearchScale:1f);
                if(!SetPursuitPath(point)){legActive=false;StopAgent();}
            }
            if(AgentReady&&legActive)
            {
                bool blocked=PhysicalPathBlocked(dt);
                agent.isStopped=blocked||agent.remainingDistance<=arrivalDistance;
                if(agent.isStopped)transform.Rotate(0,45f*dt,0,Space.World);
            }
            else transform.Rotate(0,45f*dt,0,Space.World);
        }
        private void AdvanceIndex(){WaypointIndex=waypoints!=null&&waypoints.Length>0?(WaypointIndex+1)%waypoints.Length:0;}
        public bool TryGetWaypoint(int index,out Vector3 position)
        {
            position=Vector3.zero;
            if(agent==null||waypoints==null||index<0||index>=waypoints.Length||waypoints[index]==null)return false;
            NavMeshHit hit;var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            if(!NavMesh.SamplePosition(waypoints[index].position,out hit,.6f,filter))return false;
            position=hit.position;return true;
        }
        private void BeginLeg()
        {
            if(!AgentReady){FailLeg("Agent chưa nằm trên NavMesh.");return;}
            Vector3 target;
            if(path==null)path=new NavMeshPath();
            if(!TryGetWaypoint(WaypointIndex,out target)||!agent.CalculatePath(target,path)||path.status!=NavMeshPathStatus.PathComplete)
            {FailLeg("Waypoint ngoài NavMesh hoặc không có đường an toàn.");return;}
            if(!agent.SetPath(path)){FailLeg("Không thể nhận đường tuần tra.");return;}
            DestinationRequests++;agent.updateRotation=true;agent.isStopped=false;legActive=true;stuckElapsed=0;lastProgressPosition=transform.position;
            lastNavigationIssue="";warningLogged=false;
        }
        private void FailLeg(string issue)
        {
            StopAgent();legActive=false;lastNavigationIssue=issue;AdvanceIndex();waitRemaining=navigationRetry;stuckElapsed=0;
            if(!warningLogged){Debug.LogWarning("Watcher: "+issue,this);warningLogged=true;}
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.4f,.7f,.8f);Gizmos.DrawWireSphere(transform.position,.4f);
            if(waypoints!=null)for(int i=0;i<waypoints.Length;i++){var point=waypoints[i];if(point==null)continue;Gizmos.DrawWireSphere(point.position,.2f);var next=waypoints[(i+1)%waypoints.Length];if(next!=null)Gizmos.DrawLine(point.position,next.position);}
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position+Vector3.up*2.4f,"WATCHER / "+currentState);
#endif
        }
    }
}
