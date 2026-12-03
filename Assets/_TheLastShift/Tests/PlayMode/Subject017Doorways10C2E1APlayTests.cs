#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Navigation;

namespace TheLastShift.Tests
{
    public sealed class Subject017Doorways10C2E1APlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2E1A/Doorways/";
        const string P="Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab";
        readonly List<GameObject> probes=new List<GameObject>();int oldRate;bool oldBackground;static bool blocked;
        [Serializable] sealed class Result{public string gait,result,method;public Case[] cases;}
        [Serializable] sealed class Case
        {
            public int room,direction,samples,holds;public float travelled,minFrameSeparation=999,maxLateral,penetration;public string result,collider,bone,stage;public int vertex=-1;public float phase;public float[] root,point;public bool doorway,regular;
            [NonSerialized]public Subject017Floor3Motor motor;[NonSerialized]public SkinnedMeshRenderer renderer;[NonSerialized]public Mesh skin;[NonSerialized]public BoxCollider[] frames;[NonSerialized]public Vector3 start;
        }
        [UnitySetUp]public IEnumerator Open(){oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;}
        [UnityTearDown]public IEnumerator Close(){foreach(var p in probes)if(p!=null)UnityEngine.Object.Destroy(p);probes.Clear();Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;yield return null;}
        [UnityTest,Timeout(180000)]public IEnumerator CrawlUsesAgentThroughEveryDoorBothDirections(){yield return Cross(false);}
        [UnityTest,Timeout(180000)]public IEnumerator FastCrawlUsesAgentThroughEveryDoorBothDirections(){yield return Cross(true);}
        IEnumerator Cross(bool fast)
        {
            if(blocked)Assert.Ignore("STOP: prior agent-driven mesh clipping, no further traversal claims");var cases=new List<Case>();
            var boxes=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.05f&&b.bounds.min.y<9.6f).ToArray();
            foreach(int room in new[]{301,302,303,304})foreach(bool into in new[]{true,false})
            {
                var g=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(P));probes.Add(g);var motor=g.GetComponent<Subject017Floor3Motor>();var travel=Subject017Floor3Motor.Travel(room,into);var portal=Subject017Floor3Motor.Portal(room);Assert.That(motor.SpawnForQA(portal-travel*Subject017Floor3Motor.ApproachDistance,travel),Is.True,motor.Failure);
                var a=g.GetComponent<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var renderer=g.GetComponentInChildren<SkinnedMeshRenderer>();renderer.updateWhenOffscreen=true;
                var c=new Case{room=room,direction=into?1:-1,motor=motor,renderer=renderer,skin=new Mesh(),start=g.transform.position};c.frames=boxes.Where(b=>b.name.StartsWith("Doorway"+room+"_")||b.name.StartsWith("Wall03_"+room+"_Front")||(room==304&&b.name.StartsWith("Wall03_CorridorSouth")&&b.bounds.min.x< -2.8f&&b.bounds.max.x> -7.2f)).ToArray();Assert.That(c.frames.Length,Is.GreaterThanOrEqualTo(3));Assert.That(motor.TraversePortal(room,into,fast),Is.True,motor.Failure);cases.Add(c);
            }
            int frames=0;bool finished=false;
            while(frames<2400&&!finished)
            {
                yield return null;frames++;finished=cases.All(c=>c.motor.Done);
                foreach(var c in cases)
                {
                    if(c.result=="PASS")continue;var root=c.motor.transform;var travel=Subject017Floor3Motor.Travel(c.room,c.direction==1);var portal=Subject017Floor3Motor.Portal(c.room);c.maxLateral=Mathf.Max(c.maxLateral,Mathf.Abs(Vector3.Dot(root.position-portal,Vector3.Cross(Vector3.up,travel))));
                    c.renderer.BakeMesh(c.skin,true);var v=c.skin.vertices;var m=c.renderer.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;for(int i=0;i<v.Length;i++){v[i]=m.MultiplyPoint3x4(v[i]);min=Vector3.Min(min,v[i]);max=Vector3.Max(max,v[i]);}var bounds=new Bounds((min+max)*.5f,max-min);
                    foreach(var b in c.frames){float gap=Mathf.Max(Mathf.Max(b.bounds.min.x-max.x,min.x-b.bounds.max.x),Mathf.Max(Mathf.Max(b.bounds.min.y-max.y,min.y-b.bounds.max.y),Mathf.Max(b.bounds.min.z-max.z,min.z-b.bounds.max.z)));c.minFrameSeparation=Mathf.Min(c.minFrameSeparation,gap);}
                    foreach(var b in boxes)
                    {
                        if(!b.bounds.Intersects(bounds))continue;var inv=b.transform.worldToLocalMatrix;var half=b.size*.5f;var scale=b.transform.lossyScale;
                        for(int i=0;i<v.Length;i++){var local=inv.MultiplyPoint3x4(v[i])-b.center;float d=Mathf.Min((half.x-Mathf.Abs(local.x))*Mathf.Abs(scale.x),Mathf.Min((half.y-Mathf.Abs(local.y))*Mathf.Abs(scale.y),(half.z-Mathf.Abs(local.z))*Mathf.Abs(scale.z)));if(d>.00001f&&d>c.penetration){c.penetration=d;c.collider=b.name;c.vertex=i;c.bone=c.renderer.bones[c.renderer.sharedMesh.boneWeights[i].boneIndex0].name;c.phase=root.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;c.root=new[]{root.position.x,root.position.y,root.position.z};c.point=new[]{v[i].x,v[i].y,v[i].z};c.stage=c.motor.Stage.ToString();}}
                    }
                    c.samples++;if(c.penetration>0||c.motor.Stage==Subject017Floor3Motor.MotionStage.Blocked){blocked=true;c.result="BLOCKED";c.stage=c.motor.Stage.ToString();Write(cases,fast);Assert.Fail("STOP "+c.room+" "+(fast?"FastCrawl":"Crawl")+" direction="+c.direction+" "+c.collider+" vertex="+c.vertex+" bone="+c.bone+" depth="+c.penetration+" phase="+c.phase+" "+c.motor.Failure);}
                    if(c.motor.Done){c.travelled=Vector3.Distance(c.start,root.position);c.holds=c.motor.MovementHoldFrames;c.doorway=c.motor.SawDoorwayPose;c.regular=c.motor.SawRegularAfterExit;c.result="PASS";}
                    Assert.That(root.position.y,Is.InRange(7.95f,8.15f));
                }
                if(frames%120==0)File.WriteAllText(E+(fast?"Fast":"Crawl")+"Progress.txt",frames+" native frames / "+cases.Count(c=>c.motor.Done)+" of 8 finished");
            }
            Write(cases,fast);foreach(var c in cases)UnityEngine.Object.Destroy(c.skin);
            Assert.That(finished,Is.True,"Agent traversal timeout");foreach(var c in cases){Assert.That(c.travelled,Is.GreaterThan(4.25f));Assert.That(c.minFrameSeparation,Is.GreaterThan(.015f));Assert.That(c.maxLateral,Is.LessThanOrEqualTo(.02f));Assert.That(c.doorway&&c.regular&&c.holds>0,Is.True);Assert.That(c.penetration,Is.Zero);}
        }
        static void Write(List<Case> cases,bool fast){File.WriteAllText(E+(fast?"FastCrawl":"Crawl")+"AgentDoorways.json",JsonUtility.ToJson(new Result{gait=fast?"FastCrawl":"Crawl",result=cases.Any(c=>c.penetration>0)?"BLOCKED":"SEE_CASES",method="Native NavMeshAgent drives all world position; 60 Hz baked actual skin; all scene BoxColliders near Floor3 checked. Positive world skin AABB separation certifies all skin triangles clear of actual frame boxes. Each case has explicit approach, held pose/alignment, agent exit and regular-gait transition. No Transform travel/manual agent.Update/teleport during crossing.",cases=cases.ToArray()},true));}
        [UnityTest]public IEnumerator PortalAlignmentHoldsAgentUntilPoseAndHeadingAreReady()
        {
            if(blocked)Assert.Ignore("Prior clipping STOP");var g=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(P));probes.Add(g);var motor=g.GetComponent<Subject017Floor3Motor>();Assert.That(motor.SpawnForQA(new Vector3(2.5f,8,-1.3f),Quaternion.Euler(0,20,0)*Vector3.forward),Is.True);var start=motor.transform.position;Assert.That(motor.TraversePortal(302,true,true),Is.True);bool aligning=false,moved=false;
            for(int i=0;i<180;i++){yield return null;aligning|=motor.Stage==Subject017Floor3Motor.MotionStage.AligningPortal;float angle=Vector3.Angle(motor.transform.forward,Vector3.forward),distance=Vector3.Distance(start,motor.transform.position);if(angle>5)Assert.That(distance,Is.LessThan(.001f),"Agent advanced before alignment");if(distance>.08f){moved=true;Assert.That(angle,Is.LessThan(.1f));break;}}
            Assert.That(aligning&&moved&&motor.MovementHoldFrames>0,Is.True);Assert.That(motor.Agent.updateRotation,Is.False,"Runtime owns rotation separately; this flag is not serialized in the agent prefab");Assert.That(motor.Agent.updatePosition,Is.True);File.WriteAllText(E+"AlignmentHold.txt","PASS native agent held at Door302 approach while narrow blend/20-degree heading correction completed; movement resumed only after alignment; runtime updatePosition=true/updateRotation=false.");
        }
        [UnityTest]public IEnumerator RevealSpawnWithinRoomMovementPauseAndFloorRestriction()
        {
            if(blocked)Assert.Ignore("STOP traversal implementation after clipping");var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var motor=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(x=>x!=null);Assert.That(motor.gameObject.activeSelf,Is.False);var marker=all.Single(t=>t.name=="Subject017RevealPoint_303");Assert.That(motor.SpawnForQA(marker.position,Vector3.back),Is.True,motor.Failure);Assert.That(motor.Agent.isOnNavMesh,Is.True);Assert.That(motor.MoveWithinZone(new Vector3(10.5f,8,5.2f),true,true),Is.True);for(int i=0;i<120;i++)yield return null;var before=motor.transform.position;Time.timeScale=0;yield return null;var frozen=motor.transform.position;var bone=motor.GetComponentInChildren<SkinnedMeshRenderer>().bones[29];var pose=bone.position;for(int i=0;i<15;i++)yield return null;Assert.That(Vector3.Distance(frozen,motor.transform.position),Is.LessThan(.00001));Assert.That(Vector3.Distance(pose,bone.position),Is.LessThan(.00001));Time.timeScale=1;int steps=0;while(!motor.Done&&steps++<1200){Assert.That(motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),motor.Failure);yield return null;}Assert.That(motor.Done,Is.True);Assert.That(Vector3.Distance(before,motor.transform.position),Is.GreaterThan(.5f));Assert.That(Vector3.Distance(motor.transform.position,new Vector3(10.5f,8.01f,5.2f)),Is.LessThan(.06f));Assert.That(motor.MoveWithinZone(new Vector3(5,4,0),true),Is.False);
            Assert.That(motor.MoveWithinZone(new Vector3(10.5f,8,-3.5f),true),Is.False,"Unknown zone must not be treated as Room304");var filter=new NavMeshQueryFilter{agentTypeID=motor.Agent.agentTypeID,areaMask=NavMesh.AllAreas};NavMeshHit hit;Assert.That(NavMesh.SamplePosition(new Vector3(5,4,-3),out hit,.4f,filter),Is.False);File.WriteAllText(E+"SpawnMovementPause.txt","PASS native reveal-marker spawn on Floor3; agent moved from Room303 marker to (10.5,8,5.2); pause freezes root and skin then resumes; Floor2 and unknown-zone commands rejected; no same-agent-type NavMesh sample on Floor2.");
        }
    }
}
#endif
