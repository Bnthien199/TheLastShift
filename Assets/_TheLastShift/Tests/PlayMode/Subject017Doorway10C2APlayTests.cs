#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Presentation;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class Subject017Doorway10C2APlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2A/";
        const string P="Assets/_TheLastShift/Prefabs/Characters/Subject017_Doorway.prefab";
        readonly List<GameObject> objects=new List<GameObject>();int oldRate;bool oldBackground;
        [Serializable] sealed class Case
        {
            public string door,gait,direction,turn,result;public float phase,minSeparation=999,maxPenetration;public int samples,nativeFrames,vertex=-1;public string collider,bone;public float collisionPhase,collisionProgress;public bool entered,returned,rootMotion;public float finalProgress;
            [NonSerialized] public GameObject root;[NonSerialized] public Animator animator;[NonSerialized] public Subject017DoorwayAnimator selector;[NonSerialized] public SkinnedMeshRenderer renderer;[NonSerialized] public Mesh mesh;[NonSerialized] public Vector3 portal,travel;[NonSerialized] public Bounds[] frames;[NonSerialized] public string[] names;
        }
        [Serializable] sealed class Result{public string method;public int cases,sampleRate;public float captureRate;public Case[] results;}
        [UnitySetUp] public IEnumerator Open()
        {
            oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.timeScale=1;Time.captureFramerate=60;Application.runInBackground=true;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;UnityEngine.Object.FindAnyObjectByType<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);yield return null;
        }
        [UnityTearDown] public IEnumerator Close(){foreach(var o in objects)if(o!=null)UnityEngine.Object.Destroy(o);objects.Clear();Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;Time.timeScale=1;yield return null;}
        [UnityTest,Timeout(360000)] public IEnumerator CrawlAllFourDoorsBothDirectionsPhasesBlendsAndTurns(){yield return Crossings(false);}
        [UnityTest,Timeout(360000)] public IEnumerator FastCrawlAllFourDoorsBothDirectionsPhasesBlendsAndTurns(){yield return Crossings(true);}
        IEnumerator Crossings(bool fast)
        {
            var cases=new List<Case>();float speed=fast?.72f/1.35f:.48f/2.6f;
            foreach(int door in new[]{301,302,303,304})foreach(int dir in new[]{1,-1})foreach(float phase in new[]{0f,.25f,.5f,.75f})foreach(bool turn in new[]{false,true})
            {
                var c=new Case{door=door.ToString(),gait=fast?"FastCrawl":"Crawl",direction=dir==1?"+Z":"-Z",turn=turn?"near-plane +/-5 degrees":"straight",phase=phase};
                c.portal=new Vector3(door==301?-4.5f:door==302?2.5f:door==303?10.5f:-5,8.01f,door==304?-2.5f:1.5f);c.travel=Vector3.forward*dir;
                c.root=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(P));objects.Add(c.root);c.root.name="10C2A_CLEARANCE_PROBE_"+cases.Count;c.root.transform.SetPositionAndRotation(c.portal-c.travel*2.75f,Quaternion.LookRotation(c.travel));
                c.animator=c.root.GetComponent<Animator>();c.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;c.rootMotion=c.animator.applyRootMotion;c.selector=c.root.GetComponent<Subject017DoorwayAnimator>();c.renderer=c.root.GetComponentInChildren<SkinnedMeshRenderer>();c.renderer.updateWhenOffscreen=true;c.mesh=new Mesh();
                var frames=UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&!b.isTrigger&&(b.name.StartsWith("Doorway"+door+"_")||b.name.StartsWith("Wall03_"+door+"_Front")||(door==304&&b.name.StartsWith("Wall03_CorridorSouth")&&b.bounds.min.x<c.portal.x+2.2f&&b.bounds.max.x>c.portal.x-2.2f))).ToArray();Assert.That(frames.Length,Is.GreaterThanOrEqualTo(3),c.door);
                foreach(var box in frames)Assert.That(Quaternion.Angle(box.transform.rotation,Quaternion.identity),Is.LessThan(.01),"Bounds certificate requires original axis-aligned frames");c.frames=frames.Select(b=>b.bounds).ToArray();c.names=frames.Select(b=>b.name).ToArray();
                c.selector.SetLocomotion(fast);c.animator.Play(c.gait,0,phase);c.animator.Update(0);cases.Add(c);
            }
            // Native Animator is evaluated by PlayerLoop, never AnimationClip.SampleAnimation or manual Update in the crossing.
            yield return null;foreach(var c in cases)Assert.That(c.selector.TryPrepareDoorway(c.portal,c.travel),Is.True);
            float distance=0;int frame=0;var rows=new List<string>{"NativeFrame,Progress,ActiveCases"};
            while(distance<4.25f)
            {
                float delta=Mathf.Min(speed*Time.deltaTime,4.25f-distance);distance+=delta;
                foreach(var c in cases){float yaw=c.turn=="straight"?0:5*Mathf.Sin((-2.75f+distance)*3.1f+c.phase*Mathf.PI*2);c.root.transform.SetPositionAndRotation(c.portal+c.travel*(-2.75f+distance),Quaternion.LookRotation(c.travel)*Quaternion.Euler(0,yaw,0));}
                yield return null;frame++;
                foreach(var c in cases){c.entered|=c.selector.DoorwayActive;if(c.entered&&!c.selector.DoorwayActive)c.returned=true;c.nativeFrames++;}
                if(frame%3!=0)continue;
                foreach(var c in cases)Measure(c);
                if(frame%120==0){rows.Add(Time.frameCount+","+(-2.75f+distance)+","+cases.Count);File.WriteAllText(E+(fast?"Fast":"Crawl")+"_Progress.txt",frame+" native frames; "+distance+" m; 64 live animation probes");}
            }
            foreach(var c in cases){c.finalProgress=Vector3.Dot(c.root.transform.position-c.portal,c.travel);c.result=c.maxPenetration>0?"COLLISION":c.minSeparation>0&&c.entered&&c.returned?"PASS":"UNRESOLVED";UnityEngine.Object.Destroy(c.mesh);}
            File.WriteAllText(E+(fast?"FastCrawl":"Crawl")+"_NativeClearance.json",JsonUtility.ToJson(new Result{cases=cases.Count,sampleRate=20,captureRate=60,method="64 simultaneous independent kinematic probes; actual native Animator/blending and root travel through original scene BoxColliders. Exact skinned-vertex world AABB separation is a conservative certificate for ALL skin triangles; overlap falls back to per-vertex penetration. No AI/NavMeshAgent. Not a performance benchmark.",results=cases.ToArray()},true));File.WriteAllLines(E+(fast?"FastCrawl":"Crawl")+"_NativeFrames.csv",rows);
            Assert.That(cases.All(c=>c.entered&&c.returned&&!c.rootMotion&&c.finalProgress>1.4),Is.True,"Transition/root ownership incomplete");
            Assert.That(cases.All(c=>c.maxPenetration==0&&c.minSeparation>.015f),Is.True,string.Join("; ",cases.Where(c=>c.result!="PASS"||c.minSeparation<=.015f).Select(c=>c.door+" "+c.direction+" phase="+c.phase+" "+c.turn+" margin="+c.minSeparation+" depth="+c.maxPenetration).ToArray()));
        }
        static void Measure(Case c)
        {
            c.renderer.BakeMesh(c.mesh,true);var vertices=c.mesh.vertices;var matrix=c.renderer.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
            for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}
            for(int j=0;j<c.frames.Length;j++)
            {
                var b=c.frames[j];float gap=Mathf.Max(Mathf.Max(b.min.x-max.x,min.x-b.max.x),Mathf.Max(Mathf.Max(b.min.y-max.y,min.y-b.max.y),Mathf.Max(b.min.z-max.z,min.z-b.max.z)));
                c.minSeparation=Mathf.Min(c.minSeparation,gap);
                if(gap<=0)for(int i=0;i<vertices.Length;i++){var p=vertices[i];if(!b.Contains(p))continue;float depth=Mathf.Min(Mathf.Min(p.x-b.min.x,b.max.x-p.x),Mathf.Min(Mathf.Min(p.y-b.min.y,b.max.y-p.y),Mathf.Min(p.z-b.min.z,b.max.z-p.z)));if(depth>c.maxPenetration){c.maxPenetration=depth;c.collider=c.names[j];c.vertex=i;c.bone=c.renderer.bones[c.renderer.sharedMesh.boneWeights[i].boneIndex0].name;c.collisionPhase=c.animator.GetCurrentAnimatorStateInfo(0).normalizedTime;c.collisionProgress=c.selector.SignedProgress;}}
            }c.samples++;
        }
        [UnityTest] public IEnumerator SelectorKeepsIdleUntilRequestedAndPauseFreezesNativeBlend()
        {
            var g=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(P));objects.Add(g);g.transform.position=new Vector3(2.5f,8.01f,-1.25f);var a=g.GetComponent<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var s=g.GetComponent<Subject017DoorwayAnimator>();yield return null;yield return null;
            Assert.That(a.GetCurrentAnimatorStateInfo(0).IsName("Idle"),Is.True);Assert.That(s.SelectedState,Is.Null);s.SetLocomotion(false);Assert.That(s.TryPrepareDoorway(new Vector3(2.5f,8.01f,1.5f),Vector3.forward),Is.True);yield return null;Time.timeScale=0;yield return null;float t=a.GetCurrentAnimatorStateInfo(0).normalizedTime;var b=g.GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(x=>x.name=="Elbow.L_23");var p=b.position;for(int i=0;i<6;i++)yield return null;Assert.That(a.GetCurrentAnimatorStateInfo(0).normalizedTime,Is.EqualTo(t).Within(.00001));Assert.That(Vector3.Distance(p,b.position),Is.LessThan(.00001));Time.timeScale=1;for(int i=0;i<25;i++)yield return null;Assert.That(s.PoseReady,Is.True);
            g.transform.position=new Vector3(2.5f,8.01f,1.5f);g.transform.rotation=Quaternion.Euler(0,15,0);Assert.That(s.RequiresMovementHold,Is.True);g.transform.rotation=Quaternion.identity;Assert.That(s.RequiresMovementHold,Is.False);s.ResetPresentation();a.Play("Idle");yield return null;yield return null;Assert.That(a.GetCurrentAnimatorStateInfo(0).IsName("Idle"),Is.True);
        }
    }
}
#endif
