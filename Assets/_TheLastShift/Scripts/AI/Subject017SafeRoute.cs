using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TheLastShift.Navigation;

namespace TheLastShift.AI
{
    /// <summary>Inter-room itinerary. Never submits a raw cross-room destination to the agent.</summary>
    public sealed class Subject017SafeRoute
    {
        struct Leg{public Vector3 point;public int room,heading;public bool into;}
        readonly Subject017Floor3Motor motor;readonly Queue<Leg> legs=new Queue<Leg>();
        Vector3 goal;int finalHeading=-1;bool requested,active,pending,cancelRequested;float desiredScale=1;public bool CloseApproach=>finalHeading>=0;public int TargetVersion{get;private set;}public int AppliedTargetVersion{get;private set;}public float TargetTime{get;private set;}
        public bool Arrived{get;private set;}
        public string Failure{get;private set;}
        public string LastRejectedGoal{get;private set;}
        public int CompletedPortals{get;private set;}
        public int DeferredTargets{get;private set;}
        public Subject017SafeRoute(Subject017Floor3Motor value){motor=value;}
        public void SetDesiredSpeed(float scale){scale=Mathf.Clamp(scale,1,2);if(Mathf.Approximately(desiredScale,scale))return;desiredScale=scale;if(requested&&!motor.Done){pending=true;motor.RequestStopAtSafePose();}}
        public void CancelAtSafePose(){cancelRequested=true;if(!motor.Done)motor.RequestStopAtSafePose();}
        public void HoldArrived(){legs.Clear();requested=active=pending=cancelRequested=false;Failure=null;Arrived=true;}
        public bool SetGoal(Vector3 value,bool interruptAtSafePose=false,int heading=-1)
        {
            if(Subject017PosePlanner.Zone(value)<0||Mathf.Abs(value.y-8)>.2f){LastRejectedGoal="Target outside Floor3";return false;}
            if(requested&&(goal-value).sqrMagnitude<.01f&&finalHeading==heading)return true;
            cancelRequested=false;goal=value;finalHeading=heading;TargetVersion++;TargetTime=Time.time;requested=true;Arrived=false;Failure=null;pending=true;if(!motor.Done){DeferredTargets++;if(interruptAtSafePose)motor.RequestStopAtSafePose();}return true;
        }
        void Build()
        {
            legs.Clear();int from=Subject017PosePlanner.Zone(motor.transform.position),to=Subject017PosePlanner.Zone(goal);
            if(from<0||to<0){Failure="Unknown Floor3 navigation zone";return;}
            if(from!=to)
            {
                if(from!=0){var d=Subject017Floor3Motor.Travel(from,false);legs.Enqueue(new Leg{point=Subject017Floor3Motor.Portal(from)-d*Subject017Floor3Motor.ApproachDistance});legs.Enqueue(new Leg{room=from,into=false});}
                if(to!=0){var d=Subject017Floor3Motor.Travel(to,true);legs.Enqueue(new Leg{point=Subject017Floor3Motor.Portal(to)-d*Subject017Floor3Motor.ApproachDistance});legs.Enqueue(new Leg{room=to,into=true});}
            }
            legs.Enqueue(new Leg{point=goal,heading=finalHeading});pending=false;AppliedTargetVersion=TargetVersion;
        }
        Leg current;
        public void Tick()
        {
            if((!requested&&!cancelRequested)||Failure!=null)return;
            if(motor.Stage==Subject017Floor3Motor.MotionStage.Blocked){Failure=motor.Failure;return;}
            if(!motor.Done)return;
            if(active){if(current.room!=0)CompletedPortals++;active=false;}
            if(cancelRequested){HoldArrived();return;}
            if(!motor.TrySetEncounterSpeed(desiredScale)){Failure="Speed change requires a safe idle pose";return;}
            if(pending){Build();if(Failure!=null)return;}
            if(legs.Count==0){Arrived=true;requested=false;return;}
            current=legs.Dequeue();bool ok=current.room!=0?motor.TraversePortal(current.room,current.into,true):(legs.Count==0&&finalHeading>=0?motor.MoveToStandoff(current.point,finalHeading):motor.MoveWithinZone(current.point,true,true));
            if(!ok){Failure="Safe route command rejected: "+motor.Failure;return;}active=true;
        }
        public void ClearAfterFailure(){legs.Clear();requested=active=pending=cancelRequested=false;Failure=null;Arrived=false;}
        // Chase supports a central corridor lane and checked room staging poses, not arbitrary player-space goals.
        // Source position selects a lane point or room staging pose; original planner and swept checks
        // still validate the connection from the actual current pose before agent movement.
        public bool TryChaseGoal(Vector3 source,out Vector3 result)
        {
            result=source;int zone=Subject017PosePlanner.Zone(source);if(zone<0||Mathf.Abs(source.y-8)>.35f)return false;
            int room=zone;bool corridor=zone==0;
            // Pursue on a central 0.1m lattice lane, away from the rejected wall-edge
            // standoffs. Portal checkpoints are still inserted by Build for room travel.
            var anchor=corridor?new Vector3(Mathf.Round(source.x*10)*.1f,8,-.3f):room==303&&source.z>7?new Vector3(10.5f,8,9):Subject017Floor3Motor.Portal(room)+Subject017Floor3Motor.Travel(room,true)*Subject017Floor3Motor.ApproachDistance;
            var filter=new NavMeshQueryFilter{agentTypeID=motor.Agent.agentTypeID,areaMask=NavMesh.AllAreas};NavMeshHit hit;
            if(!NavMesh.SamplePosition(anchor,out hit,.025f,filter)||Subject017PosePlanner.Zone(hit.position)!=zone||Mathf.Abs(hit.position.y-8)>.12f||Vector2.Distance(new Vector2(anchor.x,anchor.z),new Vector2(hit.position.x,hit.position.z))>.012f)return false;
            anchor.y=hit.position.y;bool clear=false;
            if(corridor){for(int h=0;h<Subject017PosePlanner.HeadingCount;h++)if(motor.ClearanceWorld.Clear(anchor,Subject017PosePlanner.Yaw(h),false)){clear=true;break;}}
            else clear=motor.ClearanceWorld.Clear(anchor,Quaternion.LookRotation(Subject017Floor3Motor.Travel(room,false)).eulerAngles.y,false);
            if(!clear)return false;
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(motor.transform.position,anchor,filter,path)||path.status!=NavMeshPathStatus.PathComplete)return false;result=anchor;return true;
        }
        public bool TrySoundGoal(Vector3 source,out Vector3 result,bool standOff=true)
        {
            result=source;var filter=new NavMeshQueryFilter{agentTypeID=motor.Agent.agentTypeID,areaMask=NavMesh.AllAreas};int zone=Subject017PosePlanner.Zone(source);
            var toward=motor.transform.position-source;toward.y=0;toward=toward.sqrMagnitude>.01f?toward.normalized:Vector3.forward;
            var offsets=new[]{standOff?toward*1.5f:Vector3.zero,Vector3.zero,Vector3.left,Vector3.right,Vector3.forward,Vector3.back,Vector3.left*1.8f,Vector3.right*1.8f,Vector3.forward*1.8f,Vector3.back*1.8f};
            foreach(var offset in offsets)
            {
                NavMeshHit hit;var p=source+offset;p.y=8;
                if(!NavMesh.SamplePosition(p,out hit,.25f,filter)||Subject017PosePlanner.Zone(hit.position)!=zone||Mathf.Abs(hit.position.y-8)>.12f)continue;
                // The pose planner uses a 0.1 m lattice. Select a nearby valid stance on that
                // lattice rather than spending the node cap on an off-grid goal it cannot finish.
                var stance=new Vector3(Mathf.Round(hit.position.x*10)*.1f,hit.position.y,Mathf.Round(hit.position.z*10)*.1f);
                NavMeshHit aligned;
                if(Subject017PosePlanner.Zone(stance)!=zone||!NavMesh.SamplePosition(stance,out aligned,.025f,filter)||Mathf.Abs(aligned.position.y-8)>.12f||Vector2.Distance(new Vector2(stance.x,stance.z),new Vector2(aligned.position.x,aligned.position.z))>.012f)continue;
                stance.y=aligned.position.y;
                for(int h=0;h<Subject017PosePlanner.HeadingCount;h++)if(motor.ClearanceWorld.Clear(stance,Subject017PosePlanner.Yaw(h),false))
                {result=stance;return true;}
            }return false;
        }
    }
}
