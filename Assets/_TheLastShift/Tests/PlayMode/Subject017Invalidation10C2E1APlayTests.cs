#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Navigation;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    // Two independent QA actors share the unchanged static collision world, as in the 10C2B doorway matrix.
    // This is not a crowd/AI test. Each actor has exactly one initial spawn and uses the real agent thereafter.
    public sealed class Subject017Invalidation10C2E1APlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2E1A/Invalidation/";
        struct Command{public string name;public Vector3 goal;public int room;public bool into;}
        [Serializable]public sealed class Metric{public string leg;public float commandToMovement=-1,planningSeconds;public int nodes,cacheHits,cacheMisses;public double maxUpdateCpuMs;public float prepareBeforeMove,turnBeforeMove,alignmentBeforeMove,locomotionSeconds;}
        [Serializable]sealed class Case
        {
            public List<Metric> requests=new List<Metric>();public List<double> updateCpuMs=new List<double>();
            public string name,status,failure,leg;public int completedLegs,skinChecks,frame,vertex=-1;public string collider,bone;public float depthMetres,gameSeconds,maxNativeStep;
            public double meanMotorMs,maxMotorMs,meanQaSkinMs;public int plannedNodes,reverseFrames,replans;public long sharedCacheHits,sharedCacheMisses;public int routeCacheHits,routeCacheMisses,routeCacheRejections;
            [NonSerialized]public Subject017Floor3Motor motor;[NonSerialized]public SkinnedMeshRenderer skin;[NonSerialized]public Mesh mesh;
            [NonSerialized]public List<Command> commands;[NonSerialized]public List<string> trace=new List<string>();[NonSerialized]public bool fast,started;[NonSerialized]public int legStart;
            [NonSerialized]public Vector3 commandOrigin;[NonSerialized]public float commandTime;[NonSerialized]public long previousTicks;[NonSerialized]public long previousFrames;
            [NonSerialized]public Vector3 previous;[NonSerialized]public long qaTicks;
        }
        [Serializable]sealed class Summary{public string method;public Case[] cases;}
        readonly List<Case> cases=new List<Case>();BoxCollider[] boxes;int oldRate;bool oldBackground;Camera camera;RenderTexture oldTarget,target;
        [UnitySetUp]public IEnumerator Open()
        {
            cases.Clear();oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
            camera=Camera.main;if(camera!=null){oldTarget=camera.targetTexture;target=new RenderTexture(320,180,24);camera.targetTexture=target;}
            boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.005f&&b.bounds.min.y<10).ToArray();
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var original=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(m=>m!=null);Assert.That(original.gameObject.activeSelf,Is.False);
            bool slow=(TestContext.CurrentContext.Test.Name=="PreviouslySlowApproaches"||TestContext.CurrentContext.Test.Name=="ChangedGeometryRejectsCacheAndRecovers"||TestContext.CurrentContext.Test.Name=="TargetInvalidatedDuringPlanningIsHeldAndRecovered");
            for(int index=0;index<(slow?3:2);index++)
            {
                bool fast=true,reverse=index==1;int room=slow?new[]{301,302,304}[index]:303;var g=cases.Count==0?original.gameObject:Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab"));
                var c=new Case{name=slow?(room+"_Approach"):(reverse?"Reverse":"Forward")+"Fast",fast=fast,motor=g.GetComponent<Subject017Floor3Motor>(),mesh=new Mesh(),commands=slow?new List<Command>{new Command{name=room+" room-side approach",goal=Subject017Floor3Motor.Portal(room)+Subject017Floor3Motor.Travel(room,true)*Subject017Floor3Motor.ApproachDistance}}:Commands(reverse)};
                Assert.That(c.motor.SpawnForQA(slow?Subject017Floor3Motor.Portal(room)+Subject017Floor3Motor.Travel(room,true)*Subject017Floor3Motor.ExitDistance:new Vector3(10.5f,8.3f,9),slow?Subject017Floor3Motor.Travel(room,true):Vector3.back),Is.True,c.motor.Failure);g.GetComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;c.skin=g.GetComponentInChildren<SkinnedMeshRenderer>();c.skin.updateWhenOffscreen=true;c.previous=g.transform.position;c.trace.Add("Frame,Leg,Stage,X,Y,Z,Yaw,Phase,AgentSpeed");cases.Add(c);
            }
        }
        static List<Command> Commands(bool reverse)
        {
            var r=new List<Command>{new Command{name="303 approach",goal=new Vector3(10.5f,8,4.3f)},new Command{name="303 exit",room=303,into=false}};
            foreach(int room in reverse?new[]{304,301,302}:new[]{302,301,304})
            {
                var p=Subject017Floor3Motor.Portal(room);var d=Subject017Floor3Motor.Travel(room,true);
                r.Add(new Command{name="Corridor to "+room,goal=p-d*Subject017Floor3Motor.ApproachDistance});r.Add(new Command{name=room+" entry",room=room,into=true});
                r.Add(new Command{name=room+" room-side approach",goal=p+d*Subject017Floor3Motor.ApproachDistance});r.Add(new Command{name=room+" exit",room=room,into=false});
            }
            r.Add(new Command{name="303 return approach",goal=new Vector3(10.5f,8,-1.3f)});r.Add(new Command{name="303 return entry",room=303,into=true});r.Add(new Command{name="303 return marker",goal=new Vector3(10.5f,8,9)});return r;
        }
        [UnityTearDown]public IEnumerator Close()
        {
            if(camera!=null)camera.targetTexture=oldTarget;if(target!=null){target.Release();Object.Destroy(target);}foreach(var c in cases){if(c.mesh!=null)Object.Destroy(c.mesh);if(c.motor!=null)Object.Destroy(c.motor.gameObject);}Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;yield return null;
        }
        [UnityTest,Timeout(1800000)]public IEnumerator ForwardAndReversePlanningWithOriginalSkinAssertions(){yield return RunCases();}
        [UnityTest,Timeout(360000)]public IEnumerator PreviouslySlowApproaches(){yield return RunCases();}
        IEnumerator RunCases()
        {
            int frame=0;while(cases.Any(c=>c.status!="PASS")&&frame<65000)
            {
                foreach(var c in cases)
                {
                    if(c.status=="PASS"||c.started)continue;var command=c.commands[c.completedLegs];c.leg=command.name;c.legStart=frame;c.commandOrigin=c.motor.transform.position;c.commandTime=Time.time;c.requests.Add(new Metric{leg=command.name});
                    bool accepted=command.room==0?c.motor.MoveWithinZone(command.goal,c.fast,true):c.motor.TraversePortal(command.room,command.into,c.fast);if(!accepted)Fail(c,"Command rejected: "+c.motor.Failure,frame);c.started=true;
                }
                yield return null;frame++;
                foreach(var c in cases)
                {
                    if(c.status=="PASS")continue;var m=c.requests[c.requests.Count-1];if(c.motor.Stage==Subject017Floor3Motor.MotionStage.Planning)m.planningSeconds+=Time.deltaTime;if(m.commandToMovement<0){if(c.motor.Stage==Subject017Floor3Motor.MotionStage.Preparing)m.prepareBeforeMove+=Time.deltaTime;if(c.motor.Stage==Subject017Floor3Motor.MotionStage.Turning)m.turnBeforeMove+=Time.deltaTime;if(c.motor.Stage==Subject017Floor3Motor.MotionStage.AligningPortal)m.alignmentBeforeMove+=Time.deltaTime;}if(Vector3.Distance(c.previous,c.motor.transform.position)>.00001f)m.locomotionSeconds+=Time.deltaTime;if(m.commandToMovement<0&&Vector3.Distance(c.commandOrigin,c.motor.transform.position)>.001f)m.commandToMovement=Time.time-c.commandTime;
                    if(c.motor.MotorFrames>c.previousFrames){double cpu=1000.0*(c.motor.MotorTicks-c.previousTicks)/Stopwatch.Frequency;c.updateCpuMs.Add(cpu);m.maxUpdateCpuMs=Math.Max(m.maxUpdateCpuMs,cpu);}c.previousTicks=c.motor.MotorTicks;c.previousFrames=c.motor.MotorFrames;
                    if(c.commands[c.completedLegs].room==0){m.nodes=c.motor.CurrentPlanExpanded;m.cacheHits=c.motor.CurrentPlanCacheHits;m.cacheMisses=c.motor.CurrentPlanCacheMisses;}c.frame=frame;Check(c,frame);
                    if(c.motor.Stage==Subject017Floor3Motor.MotionStage.Blocked)Fail(c,c.motor.Failure,frame);
                    if(frame-c.legStart>=12000)Fail(c,"200 game second leg timeout",frame);
                    if(c.motor.Done){c.completedLegs++;c.started=false;if(c.completedLegs==c.commands.Count){c.status="PASS";c.gameSeconds=frame/60f;Measure(c);}}
                }
                if(frame%120==0)File.WriteAllLines(E+"Progress.txt",cases.Select(c=>c.name+" "+c.status+" "+c.completedLegs+"/"+c.commands.Count+" "+c.leg+" root="+c.motor.transform.position+" stage="+c.motor.Stage+" frames="+frame));
            }
            Write();Assert.That(cases.All(c=>c.status=="PASS"),Is.True,"Bounded route matrix timeout");
        }
        [UnityTest]public IEnumerator UnreachableTargetAndPauseDoNotCorruptThePlanner()
        {
            var c=cases[0];var wall=boxes.First(b=>b.name=="Wall03_CorridorSouth_1");var bad=wall.bounds.center;bad.y=8;
            var before=c.motor.transform.position;Assert.That(c.motor.MoveWithinZone(bad,true,true),Is.False);Assert.That(c.motor.Done,Is.True);Assert.That(c.motor.transform.position,Is.EqualTo(before));
            Assert.That(c.motor.MoveWithinZone(new Vector3(10.5f,8,4.3f),true,true),Is.True);
            Time.timeScale=0;var root=c.motor.transform.position;int nodes=c.motor.CurrentPlanExpanded;
            for(int i=0;i<30;i++)yield return null;
            Assert.That(c.motor.transform.position,Is.EqualTo(root));Assert.That(c.motor.CurrentPlanExpanded,Is.EqualTo(nodes));Time.timeScale=1;
            int frames=0;while(!c.motor.Done&&frames++<12000){yield return null;Check(c,frames);Assert.That(c.motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),c.motor.Failure);}
            Assert.That(c.motor.Done,Is.True);Assert.That(c.motor.transform.position.y,Is.InRange(7.95f,8.15f));
            File.WriteAllText(E+"UnreachableAndPause.txt","PASS original wall target rejected without motion; paused command preserves root/nodes; resume arrives by real agent with original skin assertions.");
        }
        [UnityTest]public IEnumerator ReportedOffGridSoundSelectsReachableLatticeStance()
        {
            var c=cases[0];c.leg="Reported off-grid noise";
            var safe=new TheLastShift.AI.Subject017SafeRoute(c.motor);Vector3 goal;
            Assert.That(safe.TrySoundGoal(new Vector3(10.64f,8.005f,3.45f),out goal,false),Is.True);
            Assert.That(Mathf.Abs(goal.x*10-Mathf.Round(goal.x*10)),Is.LessThan(.0001f));Assert.That(Mathf.Abs(goal.z*10-Mathf.Round(goal.z*10)),Is.LessThan(.0001f));
            Assert.That(c.motor.MoveWithinZone(goal,true,true),Is.True);int frames=0;
            while(!c.motor.Done&&frames++<12000){yield return null;Check(c,frames);Assert.That(c.motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),c.motor.Failure);}
            Assert.That(c.motor.Done,Is.True);Assert.That(Vector3.Distance(c.motor.transform.position,goal),Is.LessThan(.02f));
            File.WriteAllText(E+"OffGridSound.txt","PASS actual agent from original 303 marker to certified lattice stance="+goal+" for source (10.64,8.005,3.45); nodes="+c.motor.CurrentPlanExpanded+" skinChecks="+c.skinChecks);
        }
        [UnityTest,Timeout(180000)]public IEnumerator TargetInvalidatedDuringPlanningIsHeldAndRecovered()
        {
            var c=cases[0];var goal=new Vector3(-4.5f,8.005f,4.3f);c.leg="Target invalidated after planning starts";Assert.That(c.motor.MoveWithinZone(goal,true,true),Is.True);
            int frame=0;while(c.motor.Stage!=Subject017Floor3Motor.MotionStage.Planning&&frame++<120){yield return null;Check(c,frame);}Assert.That(c.motor.Stage,Is.EqualTo(Subject017Floor3Motor.MotionStage.Planning));var root=c.motor.transform.position;
            var probe=new GameObject("10C2E1A_InvalidatedTarget");var obstacle=probe.AddComponent<BoxCollider>();obstacle.size=Vector3.one*.06f;
            bool found=false;foreach(var shape in c.motor.ClearanceProfile.normal.OrderBy(b=>b.center.z).Take(80)){probe.transform.position=goal+Quaternion.Euler(0,180,0)*shape.center;Physics.SyncTransforms();var world=new Subject017ProxyWorld(c.motor.ClearanceProfile);if(world.Clear(root,c.motor.transform.eulerAngles.y,false)&&!world.Clear(goal,180,false)){found=true;break;}}
            Assert.That(found,Is.True);var original=boxes;boxes=boxes.Concat(new[]{obstacle}).ToArray();frame=0;while(c.motor.Stage!=Subject017Floor3Motor.MotionStage.Blocked&&frame++<1800){yield return null;Check(c,frame);}Assert.That(c.motor.Stage,Is.EqualTo(Subject017Floor3Motor.MotionStage.Blocked));Assert.That(Vector3.Distance(root,c.motor.transform.position),Is.LessThan(.00001f));
            boxes=original;Object.Destroy(probe);yield return null;Physics.SyncTransforms();Assert.That(c.motor.RecoverAtCurrentSafePose(),Is.True);Assert.That(c.motor.MoveWithinZone(goal,true,true),Is.True);frame=0;while(!c.motor.Done&&frame++<12000){yield return null;Check(c,frame);Assert.That(c.motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),c.motor.Failure);}Assert.That(c.motor.Done,Is.True);File.WriteAllText(E+"TargetDuringPlanning.txt","PASS real target collider invalidated during Planning: root held with original skin assertions; removed probe and native agent recovered/reached target. checks="+c.skinChecks);
        }
        [UnityTest,Timeout(180000)]public IEnumerator ChangedGeometryRejectsCacheAndRecovers()
        {
            var c=cases[0];c.leg="Controlled blocked destination / recovery";var goal=new Vector3(-4.5f,8.005f,4.3f);GameObject probe=null;BoxCollider obstacle=null;
            foreach(var shape in c.motor.ClearanceProfile.normal.OrderBy(b=>b.center.z).Take(80))
            {
                if(probe==null){probe=new GameObject("10C2D2_TemporaryBlocker");obstacle=probe.AddComponent<BoxCollider>();obstacle.size=Vector3.one*.06f;}
                probe.transform.position=goal+Quaternion.Euler(0,180,0)*shape.center;Physics.SyncTransforms();var w=new Subject017ProxyWorld(c.motor.ClearanceProfile);
                if(w.Clear(c.motor.transform.position,c.motor.transform.eulerAngles.y,false)&&!w.Clear(goal,180,false))break;
            }
            Assert.That(probe,Is.Not.Null);var blockedWorld=new Subject017ProxyWorld(c.motor.ClearanceProfile);Assert.That(blockedWorld.Clear(c.motor.transform.position,c.motor.transform.eulerAngles.y,false),Is.True);Assert.That(blockedWorld.Clear(goal,180,false),Is.False);
            var original=boxes;boxes=boxes.Concat(new[]{obstacle}).ToArray();var root=c.motor.transform.position;Assert.That(c.motor.MoveWithinZone(goal,true,true),Is.True);
            int frame=0;while(c.motor.Stage!=Subject017Floor3Motor.MotionStage.Blocked&&frame++<300){yield return null;Check(c,frame);}
            Assert.That(c.motor.Stage,Is.EqualTo(Subject017Floor3Motor.MotionStage.Blocked));Assert.That(c.motor.VerifiedRouteRejections,Is.GreaterThan(0));Assert.That(c.motor.VerifiedRouteHits,Is.Zero);Assert.That(c.motor.transform.position,Is.EqualTo(root));
            boxes=original;Object.Destroy(probe);yield return null;Physics.SyncTransforms();Assert.That(c.motor.RecoverAtCurrentSafePose(),Is.True);Assert.That(c.motor.MoveWithinZone(goal,true,true),Is.True);
            frame=0;while(!c.motor.Done&&frame++<12000){yield return null;Check(c,frame);Assert.That(c.motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),c.motor.Failure);}
            Assert.That(c.motor.Done,Is.True);Assert.That(c.motor.VerifiedRouteHits,Is.EqualTo(1));File.WriteAllText(E+"GeometryInvalidation.txt","PASS changed original-snapshot assumptions reject cached motion; blocked pose holds root; temporary probe removed, native agent safely recovers and completes original cached route. Rejections="+c.motor.VerifiedRouteRejections+" skinChecks="+c.skinChecks);
        }
        void Check(Case c,int frame)
        {
            long start=Stopwatch.GetTimestamp();var root=c.motor.transform;float step=Vector3.Distance(root.position,c.previous);c.previous=root.position;c.maxNativeStep=Mathf.Max(c.maxNativeStep,step);if(step>.02f)Fail(c,"Non-native displacement spike "+step,frame);
            c.skin.BakeMesh(c.mesh,true);var vertices=c.mesh.vertices;var matrix=c.skin.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
            for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}var bounds=new Bounds((min+max)*.5f,max-min);
            foreach(var box in boxes)
            {
                if(!bounds.Intersects(box.bounds))continue;var inverse=box.transform.worldToLocalMatrix;var half=box.size*.5f;var scale=box.transform.lossyScale;
                for(int i=0;i<vertices.Length;i++){var v=inverse.MultiplyPoint3x4(vertices[i])-box.center;float d=Mathf.Min((half.x-Mathf.Abs(v.x))*Mathf.Abs(scale.x),Mathf.Min((half.y-Mathf.Abs(v.y))*Mathf.Abs(scale.y),(half.z-Mathf.Abs(v.z))*Mathf.Abs(scale.z)));if(d>.00001f){c.collider=box.name;c.vertex=i;c.bone=c.skin.bones[c.skin.sharedMesh.boneWeights[i].boneIndex0].name;c.depthMetres=d;Fail(c,"Verified skin penetration",frame);}}
            }
            if(frame%60==0){bool narrow=c.motor.GetComponent<TheLastShift.Presentation.Subject017DoorwayAnimator>().DoorwayActive&&!c.motor.GetComponent<Animator>().IsInTransition(0);foreach(var v in vertices){var local=root.InverseTransformPoint(v);if(!c.motor.ClearanceWorld.Contains(local,narrow))Fail(c,"Actual skin outside active conservative proxy at "+local+" narrow="+narrow,frame);}}
            c.skinChecks++;c.qaTicks+=Stopwatch.GetTimestamp()-start;
            if(frame%6==0){var ci=CultureInfo.InvariantCulture;var p=root.position;c.trace.Add(frame+","+c.leg+","+c.motor.Stage+","+p.x.ToString("R",ci)+","+p.y.ToString("R",ci)+","+p.z.ToString("R",ci)+","+root.eulerAngles.y.ToString("R",ci)+","+root.GetComponent<Animator>().GetFloat("SubjectGaitPhase").ToString("R",ci)+","+c.motor.Agent.velocity.magnitude.ToString("R",ci));}
        }
        void Measure(Case c){c.routeCacheHits=c.motor.VerifiedRouteHits;c.routeCacheMisses=c.motor.VerifiedRouteMisses;c.routeCacheRejections=c.motor.VerifiedRouteRejections;c.sharedCacheHits=c.motor.ClearanceWorld.SharedCacheHits;c.sharedCacheMisses=c.motor.ClearanceWorld.SharedCacheMisses;c.meanMotorMs=c.motor.MotorFrames==0?0:1000.0*c.motor.MotorTicks/Stopwatch.Frequency/c.motor.MotorFrames;c.maxMotorMs=1000.0*c.motor.MaxMotorTicks/Stopwatch.Frequency;c.plannedNodes=c.motor.PlannedNodes;c.reverseFrames=c.motor.ReverseFrames;c.replans=c.motor.Replans;c.meanQaSkinMs=c.skinChecks==0?0:1000.0*c.qaTicks/Stopwatch.Frequency/c.skinChecks;}
        void Fail(Case c,string why,int frame){c.status="BLOCKED";c.failure=why;c.frame=frame;foreach(var item in cases){if(item.motor!=null){item.motor.enabled=false;item.motor.Agent.isStopped=true;}Measure(item);}Write();Assert.Fail(c.name+" / "+c.leg+" / "+why+" / "+c.collider+" vertex="+c.vertex+" bone="+c.bone+" depth="+c.depthMetres+" root="+c.motor.transform.position);}
        void Write(){File.WriteAllText(E+TestContext.CurrentContext.Test.Name+"_Results.json",JsonUtility.ToJson(new Summary{method="2 independent QA actors, one initial Room303 marker spawn each; actual NavMeshAgent movement, same original static scene colliders, 60 Hz actual 9964-vertex baked skin checks, unchanged 10 micrometre threshold; no player relocation or inventory injection. Rendering only uses a temporary 320x180 QA target; not an FPS certification or crowd test. CPU samples are per motor tick; collision and displacement checks remain 60Hz; summary JSON only.",cases=cases.ToArray()},true));}
    }
}
#endif
