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
    // Four independent QA actors share the unchanged static collision world, as in the 10C2B doorway matrix.
    // This is not a crowd/AI test. Each actor has exactly one initial spawn and uses the real agent thereafter.
    public sealed class Subject017RouteMatrix10C2C1PlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2C1/RouteMatrix/";
        struct Command{public string name;public Vector3 goal;public int room;public bool into;}
        [Serializable]sealed class Case
        {
            public string name,status,failure,leg;public int completedLegs,skinChecks,frame,vertex=-1;public string collider,bone;public float depthMetres,gameSeconds,maxNativeStep;
            public double meanMotorMs,maxMotorMs,meanQaSkinMs;public int plannedNodes,reverseFrames,replans;
            [NonSerialized]public Subject017Floor3Motor motor;[NonSerialized]public SkinnedMeshRenderer skin;[NonSerialized]public Mesh mesh;
            [NonSerialized]public List<Command> commands;[NonSerialized]public List<string> trace=new List<string>();[NonSerialized]public bool fast,started;[NonSerialized]public int legStart;
            [NonSerialized]public Vector3 previous;[NonSerialized]public long qaTicks;
        }
        [Serializable]sealed class Summary{public string method;public Case[] cases;}
        readonly List<Case> cases=new List<Case>();BoxCollider[] boxes;int oldRate;bool oldBackground;Camera camera;RenderTexture oldTarget,target;
        [UnitySetUp]public IEnumerator Open()
        {
            oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
            camera=Camera.main;if(camera!=null){oldTarget=camera.targetTexture;target=new RenderTexture(320,180,24);camera.targetTexture=target;}
            boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.005f&&b.bounds.min.y<10).ToArray();
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var original=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(m=>m!=null);Assert.That(original.gameObject.activeSelf,Is.False);
            foreach(bool fast in new[]{true,false})foreach(bool reverse in new[]{false,true})
            {
                var g=cases.Count==0?original.gameObject:Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Characters/Subject017_Floor3_QA.prefab"));
                var c=new Case{name=(reverse?"Reverse":"Forward")+(fast?"Fast":"Crawl"),fast=fast,motor=g.GetComponent<Subject017Floor3Motor>(),mesh=new Mesh(),commands=Commands(reverse)};
                Assert.That(c.motor.SpawnForQA(new Vector3(10.5f,8.3f,9),Vector3.back),Is.True,c.motor.Failure);g.GetComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;c.skin=g.GetComponentInChildren<SkinnedMeshRenderer>();c.skin.updateWhenOffscreen=true;c.previous=g.transform.position;c.trace.Add("Frame,Leg,Stage,X,Y,Z,Yaw,Phase,AgentSpeed");cases.Add(c);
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
        [UnityTest,Timeout(1800000)]public IEnumerator AllFourContinuousRouteVariantsHaveNoWarpsOrVerifiedSkinPenetration()
        {
            int frame=0;while(cases.Any(c=>c.status!="PASS")&&frame<65000)
            {
                foreach(var c in cases)
                {
                    if(c.status=="PASS"||c.started)continue;var command=c.commands[c.completedLegs];c.leg=command.name;c.legStart=frame;
                    bool accepted=command.room==0?c.motor.MoveWithinZone(command.goal,c.fast,true):c.motor.TraversePortal(command.room,command.into,c.fast);if(!accepted)Fail(c,"Command rejected: "+c.motor.Failure,frame);c.started=true;
                }
                yield return null;frame++;
                foreach(var c in cases)
                {
                    if(c.status=="PASS")continue;c.frame=frame;Check(c,frame);
                    if(c.motor.Stage==Subject017Floor3Motor.MotionStage.Blocked)Fail(c,c.motor.Failure,frame);
                    if(frame-c.legStart>=12000)Fail(c,"200 game second leg timeout",frame);
                    if(c.motor.Done){c.completedLegs++;c.started=false;if(c.completedLegs==c.commands.Count){c.status="PASS";c.gameSeconds=frame/60f;Measure(c);File.WriteAllLines(E+c.name+".csv",c.trace);}}
                }
                if(frame%120==0)File.WriteAllLines(E+"Progress.txt",cases.Select(c=>c.name+" "+c.status+" "+c.completedLegs+"/"+c.commands.Count+" "+c.leg+" root="+c.motor.transform.position+" stage="+c.motor.Stage+" frames="+frame));
            }
            Write();Assert.That(cases.All(c=>c.status=="PASS"),Is.True,"Bounded route matrix timeout");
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
        void Measure(Case c){c.meanMotorMs=c.motor.MotorFrames==0?0:1000.0*c.motor.MotorTicks/Stopwatch.Frequency/c.motor.MotorFrames;c.maxMotorMs=1000.0*c.motor.MaxMotorTicks/Stopwatch.Frequency;c.plannedNodes=c.motor.PlannedNodes;c.reverseFrames=c.motor.ReverseFrames;c.replans=c.motor.Replans;c.meanQaSkinMs=c.skinChecks==0?0:1000.0*c.qaTicks/Stopwatch.Frequency/c.skinChecks;}
        void Fail(Case c,string why,int frame){c.status="BLOCKED";c.failure=why;c.frame=frame;foreach(var item in cases){if(item.motor!=null){item.motor.enabled=false;item.motor.Agent.isStopped=true;}Measure(item);File.WriteAllLines(E+item.name+".csv",item.trace);}Write();Assert.Fail(c.name+" / "+c.leg+" / "+why+" / "+c.collider+" vertex="+c.vertex+" bone="+c.bone+" depth="+c.depthMetres+" root="+c.motor.transform.position);}
        void Write(){File.WriteAllText(E+"Results.json",JsonUtility.ToJson(new Summary{method="4 independent QA actors, one initial Room303 marker spawn each; actual NavMeshAgent movement, same original static scene colliders, 60 Hz actual 9964-vertex baked skin checks, unchanged 10 micrometre threshold; no player relocation or inventory injection. Rendering only uses a temporary 320x180 QA target; not an FPS certification or crowd test. CSV sampled at 10Hz; collision checks and displacement spike checks remain 60Hz.",cases=cases.ToArray()},true));}
    }
}
#endif
