using UnityEngine;
using UnityEngine.AI;
using TheLastShift.Navigation;
namespace TheLastShift.AI
{
    // Endpoint selection only. The unchanged motor must prove every connection before movement.
    public static class Subject017Approach
    {
        static Subject017ClearanceProfile attack;static Subject017StrikeProfile strike;
        public static bool AttackSpace(Vector3 position,float yaw,Transform actor,Transform player,float extraPadding=0)
        {
            if(attack==null)attack=Resources.Load<Subject017ClearanceProfile>("Subject017AttackEnvelope");
            if(attack==null||attack.normal==null||attack.normal.Length!=1)return false;
            var shape=attack.normal[0];var rotation=Quaternion.Euler(0,yaw,0);
            foreach(var c in Physics.OverlapBox(position+rotation*shape.center,shape.half+Vector3.one*Mathf.Max(0,extraPadding),rotation,Physics.AllLayers,QueryTriggerInteraction.Ignore))
                if(c.bounds.max.y>8.003f&&!c.transform.IsChildOf(actor)&&!c.transform.IsChildOf(player))return false;
            return true;
        }
        public static bool StrikeSpace(Vector3 position,float yaw,Transform actor,Transform player,float padding=0)
        {
            if(!LoadStrikeProfile())return false;var shape=strike.envelope;var rotation=Quaternion.Euler(0,yaw,0);
            foreach(var c in Physics.OverlapBox(position+rotation*shape.center,shape.half+Vector3.one*Mathf.Max(0,padding),rotation,Physics.AllLayers,QueryTriggerInteraction.Ignore))if(c.bounds.max.y>8.003f&&!c.transform.IsChildOf(actor)&&!c.transform.IsChildOf(player))return false;return true;
        }
        static bool LoadStrikeProfile()
        {
            if(strike==null)strike=Resources.Load<Subject017StrikeProfile>("Subject017StrikeProfile");
            return strike!=null;
        }

        internal static int StrikeSweep(float from,float to,Subject017ProxyBox bounds,out float step,out float padding)
        {
            float delta=Mathf.DeltaAngle(from,to);
            int count=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(delta)));
            step=delta/count;
            float radius=new Vector2(Mathf.Abs(bounds.center.x)+bounds.half.x,Mathf.Abs(bounds.center.z)+bounds.half.z).magnitude;
            padding=radius*Mathf.Sin(Mathf.Abs(step)*Mathf.Deg2Rad*.5f);
            return count;
        }

        public static bool Sight(Vector3 origin,Vector3 target,Transform actor,Transform player)
        {
            var d=target-origin;foreach(var h in Physics.RaycastAll(origin,d.normalized,d.magnitude,Physics.AllLayers,QueryTriggerInteraction.Ignore))
                if(!h.transform.IsChildOf(actor)&&!h.transform.IsChildOf(player))return false;return true;
        }
        public static bool Select(Subject017Floor3Motor motor,CharacterController player,Vector3 source,out Vector3 point,out int heading,bool preferStrikeDistance=false, Vector3? rejectedStance=null)
        {
            point=source;heading=-1;int zone=Subject017PosePlanner.Zone(source);
            if(zone<=0||zone!=Subject017PosePlanner.Zone(motor.transform.position)||Mathf.Abs(source.y-8)>.35f||Vector3.Distance(source,motor.transform.position)>5.5f)return false;
            var filter=new NavMeshQueryFilter{agentTypeID=motor.Agent.agentTypeID,areaMask=NavMesh.AllAreas};
            var toward=motor.transform.position-source;toward.y=0;toward=toward.sqrMagnitude>.01f?toward.normalized:Vector3.back;float best=float.PositiveInfinity;
            for(int i=0;i<16;i++)
            {
                float angle=(i/2)*45;var candidate=source+Quaternion.Euler(0,angle,0)*toward*(i%2==0?2.4f:2.6f);candidate.x=Mathf.Round(candidate.x*10)*.1f;candidate.z=Mathf.Round(candidate.z*10)*.1f;candidate.y=8;
                if(!TryPose(motor,source,zone,filter,ref candidate,out int h,out _))continue;
                if(rejectedStance.HasValue && (candidate-rejectedStance.Value).sqrMagnitude<.25f)continue;
                float yaw=Subject017PosePlanner.Yaw(h);
                var path=new NavMeshPath();if(!NavMesh.CalculatePath(motor.transform.position,candidate,filter,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                bool visible=Sight(candidate+Vector3.up*.9f+Quaternion.Euler(0,yaw,0)*Vector3.forward*.8f,player.transform.TransformPoint(player.center),motor.transform,player.transform);
                if(preferStrikeDistance&&(!StrikeSpace(candidate,yaw,motor.transform,player.transform)||!StrikeSpace(candidate,yaw-9,motor.transform,player.transform)))continue;
                float cost=(preferStrikeDistance&&i%2==1?.35f:0)+Vector3.Distance(candidate,motor.transform.position)+(visible?0:8)+(AttackSpace(candidate,yaw,motor.transform,player.transform)?0:4);
                if(cost>=best)continue;best=cost;point=candidate;heading=h;
            }
            // A clear 2.6 m stance can still put the player beyond the claw's tested reach.
            // Keep it as a fallback when no nearer, equally safe Archive stance is available.
            if(zone==304&&preferStrikeDistance&&(heading<0||Vector3.Distance(point,source)>ArchivePreferredStrikeReach))
                SelectArchiveApproach(motor,player,source,filter,ref point,ref heading,rejectedStance);
            return heading>=0;
        }

        static bool TryPose(Subject017Floor3Motor motor,Vector3 source,int zone,NavMeshQueryFilter filter,ref Vector3 candidate,out int heading,out float bearing)
        {
            heading=0;
            bearing=0;
            if(Subject017PosePlanner.Zone(candidate)!=zone||
                !NavMesh.SamplePosition(candidate,out var hit,.025f,filter)||
                Mathf.Abs(hit.position.y-8)>.12f||
                Vector2.Distance(new Vector2(candidate.x,candidate.z),new Vector2(hit.position.x,hit.position.z))>.012f)return false;
            candidate.y=hit.position.y;
            var facing=source-candidate;
            facing.y=0;
            bearing=Quaternion.LookRotation(facing).eulerAngles.y;
            float closest=float.PositiveInfinity;
            for(int k=0;k<Subject017PosePlanner.HeadingCount;k++)
            {
                float angle=Mathf.Abs(Mathf.DeltaAngle(bearing,Subject017PosePlanner.Yaw(k)));
                if(angle>=closest)continue;
                closest=angle;
                heading=k;
            }
            return motor.ClearanceWorld.Clear(candidate,Subject017PosePlanner.Yaw(heading),false);
        }

        const float ArchivePreferredStrikeReach=2.45f;

        static void SelectArchiveApproach(Subject017Floor3Motor motor,CharacterController player,Vector3 source,NavMeshQueryFilter filter,ref Vector3 point,ref int heading,Vector3? rejectedStance)
        {
            if(!LoadStrikeProfile())return;
            var actor=motor.transform;
            var path=new NavMeshPath();
            var roomExitDirection=Subject017Floor3Motor.Travel(304,false);
            var target=source+(player.transform.TransformPoint(player.center)-player.transform.position);
            float best=float.PositiveInfinity;

            // The cabinets leave a narrow diagonal lane toward the door. Sample it at a
            // fixed angular spacing so a small change in the creature's position cannot skip it.
            for(int angle=-40;angle<=40;angle+=5)
            {
                var offset=Quaternion.Euler(0,angle,0)*roomExitDirection;
                for(int range=23;range<=25;range++)
                {
                    var candidate=source+offset*(range*.1f);
                    candidate=new Vector3(Mathf.Round(candidate.x*10)*.1f,8,Mathf.Round(candidate.z*10)*.1f);
                    if(!TryPose(motor,source,304,filter,ref candidate,out int h,out float bearing))continue;
                    if(rejectedStance.HasValue && (candidate-rejectedStance.Value).sqrMagnitude<.25f)continue;
                    float distance=Vector3.Distance(candidate,source);
                    if(distance<2.2f||distance>ArchivePreferredStrikeReach)continue;
                    float cost=Vector3.Distance(candidate,actor.position)+4*Mathf.Abs(distance-2.38f);
                    if(cost>=best)continue;
                    float yaw=Subject017PosePlanner.Yaw(h);
                    float aim=bearing+strike.aimYaw;
                    var eye=candidate+Vector3.up*.9f+Quaternion.Euler(0,yaw,0)*Vector3.forward*.8f;
                    if(!Sight(eye,target,actor,player.transform)||
                        !ArchiveSweepClear(motor,player,candidate,yaw,aim)||
                        !NavMesh.CalculatePath(actor.position,candidate,filter,path)||
                        path.status!=NavMeshPathStatus.PathComplete)continue;
                    best=cost;
                    point=candidate;
                    heading=h;
                }
            }
        }

        static bool ArchiveSweepClear(Subject017Floor3Motor motor,CharacterController player,Vector3 candidate,float yaw,float aim)
        {
            if(!motor.ClearanceWorld.TurnClear(candidate,yaw,Mathf.DeltaAngle(yaw,aim),false))return false;
            int count=StrikeSweep(yaw,aim,strike.envelope,out float step,out float padding);
            for(int i=0;i<=count;i++)
                if(!StrikeSpace(candidate,yaw+step*i,motor.transform,player.transform,padding))return false;
            return true;
        }
    }
}
