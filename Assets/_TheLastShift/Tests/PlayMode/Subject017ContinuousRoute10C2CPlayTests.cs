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
    public sealed class Subject017ContinuousRoute10C2CPlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2C/";
        Subject017Floor3Motor motor;SkinnedMeshRenderer renderer;Mesh mesh;BoxCollider[] boxes;
        int oldRate;bool oldBackground;long checks,ticks;bool stopped;string leg;
        readonly List<string> rows=new List<string>(),completed=new List<string>();
        readonly List<GameObject> photos=new List<GameObject>();
        [Serializable]sealed class Evidence
        {
            public string status,method,leg,collider,path,bone,clip,stage;public string[] completedLegs;
            public int nativeFrame,vertex,verticesInside;public float phase,depthMetres,rootYaw;public float[] root,point,colliderCenter,colliderSize;public long skinChecks;public double meanSkinCheckMilliseconds;
        }
        [UnitySetUp]public IEnumerator Open()
        {
            oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Application.runInBackground=true;Time.timeScale=1;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();motor=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(x=>x!=null);
            var marker=all.Single(t=>t.name=="Subject017RevealPoint_303");Assert.That(!motor.gameObject.activeSelf,Is.True,"Production actor must be inactive before QA");Assert.That(motor.SpawnForQA(marker.position,Vector3.back),Is.True,motor.Failure);
            motor.GetComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;renderer=motor.GetComponentInChildren<SkinnedMeshRenderer>();renderer.updateWhenOffscreen=true;mesh=new Mesh();
            boxes=Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.005f&&b.bounds.min.y<10.0f).ToArray();rows.Add("Frame,Leg,Stage,RootX,RootY,RootZ,Yaw,State,Phase,AgentSpeed");yield return null;
        }
        [UnityTearDown]public IEnumerator Close()
        {
            foreach(var p in photos)if(p!=null)Object.Destroy(p);if(mesh!=null)Object.Destroy(mesh);Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;yield return null;
        }
        [UnityTest,Timeout(360000)]public IEnumerator Continuous303To302To301To304To303WithoutWarps()
        {
            Capture("01_Spawn303",null);
            yield return Move("303 marker to real doorway approach",new Vector3(10.5f,8,4.3f));
            yield return Door("303 exit to Corridor03",303,false);Capture("02_Exit303",null);
            yield return Move("Corridor03 to 302 approach",new Vector3(2.5f,8,-1.3f));
            yield return Door("302 entry",302,true);Capture("03_Entry302",null);
            yield return Move("302 to room-side approach",new Vector3(2.5f,8,4.3f));yield return Door("302 exit",302,false);
            yield return Move("Corridor03 to 301 approach",new Vector3(-4.5f,8,-1.3f));yield return Door("301 entry",301,true);
            yield return Move("301 to room-side approach",new Vector3(-4.5f,8,4.3f));yield return Door("301 exit",301,false);
            yield return Move("Corridor03 to 304 approach",new Vector3(-5,8,.3f));yield return Door("304 entry",304,true);Capture("04_Entry304",null);
            yield return Move("304 to room-side approach",new Vector3(-5,8,-5.3f));yield return Door("304 exit",304,false);
            yield return Move("Corridor03 to 303 approach",new Vector3(10.5f,8,-1.3f));yield return Door("303 re-entry",303,true);
            yield return Move("303 return to original marker",new Vector3(10.5f,8,9));Capture("05_Return303",null);
            File.WriteAllText(E+"ContinuousRoute.json",JsonUtility.ToJson(new Evidence{status="PASS",method="One legitimate initial marker spawn; every following root displacement is actual NavMeshAgent movement. No player relocation, inventory injection, root-position assignment or repeated Warp. 60 Hz live skin vs original BoxColliders.",completedLegs=completed.ToArray(),skinChecks=checks,meanSkinCheckMilliseconds=checks==0?0:1000.0*ticks/Stopwatch.Frequency/checks},true));File.WriteAllLines(E+"ContinuousRoute.csv",rows);
        }
        IEnumerator Move(string name,Vector3 target){leg=name;Assert.That(motor.MoveWithinZone(target,true,true),Is.True,"Command rejected "+name+": "+motor.Failure);yield return Wait();}
        IEnumerator Door(string name,int room,bool into){leg=name;Assert.That(motor.TraversePortal(room,into,true),Is.True,"Portal rejected "+name+": "+motor.Failure);yield return Wait();}
        IEnumerator Wait()
        {
            int frames=0;do
            {
                yield return null;frames++;Check();if(stopped)yield break;
                Assert.That(motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),leg+": "+motor.Failure);Assert.That(motor.transform.position.y,Is.InRange(7.95f,8.15f));
                if(frames%60==0)File.WriteAllText(E+"RouteProgress.txt",leg+" / "+frames+" frames / root="+motor.transform.position+" / stage="+motor.Stage);
                Assert.That(frames,Is.LessThan(6000),"Real agent stalled: "+leg);
            }while(!motor.Done);
            completed.Add(leg);
        }
        void Check()
        {
            long start=Stopwatch.GetTimestamp();renderer.BakeMesh(mesh,true);var vertices=mesh.vertices;var matrix=renderer.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
            for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}var bounds=new Bounds((min+max)*.5f,max-min);var animator=motor.GetComponent<Animator>();var state=animator.IsInTransition(0)?animator.GetNextAnimatorStateInfo(0):animator.GetCurrentAnimatorStateInfo(0);var pos=motor.transform.position;var c=CultureInfo.InvariantCulture;
            rows.Add(Time.frameCount+","+leg+","+motor.Stage+","+pos.x.ToString("R",c)+","+pos.y.ToString("R",c)+","+pos.z.ToString("R",c)+","+motor.transform.eulerAngles.y.ToString("R",c)+","+state.shortNameHash+","+state.normalizedTime.ToString("R",c)+","+motor.Agent.velocity.magnitude.ToString("R",c));
            foreach(var box in boxes)
            {
                if(!bounds.Intersects(box.bounds))continue;var inverse=box.transform.worldToLocalMatrix;var half=box.size*.5f;var scale=box.transform.lossyScale;float depth=0;int hit=-1,count=0;
                for(int i=0;i<vertices.Length;i++){var v=inverse.MultiplyPoint3x4(vertices[i])-box.center;float d=Mathf.Min((half.x-Mathf.Abs(v.x))*Mathf.Abs(scale.x),Mathf.Min((half.y-Mathf.Abs(v.y))*Mathf.Abs(scale.y),(half.z-Mathf.Abs(v.z))*Mathf.Abs(scale.z)));if(d>.00001f){count++;if(d>depth){depth=d;hit=i;}}}
                if(hit<0)continue;checks++;ticks+=Stopwatch.GetTimestamp()-start;stopped=true;motor.Agent.isStopped=true;
                string clip=animator.GetCurrentAnimatorClipInfo(0).Length>0?animator.GetCurrentAnimatorClipInfo(0)[0].clip.name:"transition";var point=vertices[hit];var center=box.transform.TransformPoint(box.center);string path=box.name;for(var parent=box.transform.parent;parent!=null;parent=parent.parent)path=parent.name+"/"+path;
                var evidence=new Evidence{status="BLOCKED",method="Actual native PlayerLoop/Animator and NavMeshAgent; first live skin vertex penetration into an unchanged original scene BoxCollider. Stop before AI. Exactly one initial marker spawn; no movement teleport, inventory injection or simulated enemy displacement.",leg=leg,completedLegs=completed.ToArray(),collider=box.name,path=path,bone=renderer.bones[renderer.sharedMesh.boneWeights[hit].boneIndex0].name,clip=clip,stage=motor.Stage.ToString(),nativeFrame=Time.frameCount,vertex=hit,verticesInside=count,phase=state.normalizedTime,depthMetres=depth,rootYaw=motor.transform.eulerAngles.y,root=new[]{pos.x,pos.y,pos.z},point=new[]{point.x,point.y,point.z},colliderCenter=new[]{center.x,center.y,center.z},colliderSize=new[]{box.size.x,box.size.y,box.size.z},skinChecks=checks,meanSkinCheckMilliseconds=1000.0*ticks/Stopwatch.Frequency/checks};File.WriteAllText(E+"ContinuousRoute.json",JsonUtility.ToJson(evidence,true));File.WriteAllLines(E+"ContinuousRoute.csv",rows);Capture("Failure_Context",point);Capture("Failure_Close",point,true);Assert.Fail("NAVIGATION STOP: "+leg+"; "+box.name+"; vertex="+hit+" "+evidence.bone+"; depth="+(depth*1000).ToString("F3",c)+"mm; yaw="+evidence.rootYaw+"; phase="+state.normalizedTime);return;
            }checks++;ticks+=Stopwatch.GetTimestamp()-start;
        }
        void Capture(string filename,Vector3? contact,bool close=false)
        {
            var photo=new GameObject("10C2C_TemporaryDiagnosticCamera");photos.Add(photo);var camera=photo.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.nearClipPlane=.03f;camera.fieldOfView=close?46:60;var root=motor.transform.position;
            camera.transform.position=close?new Vector3(root.x-1.65f,10.3f,.25f):new Vector3(root.x-2.1f,11.1f,-.1f);if(root.z>2)camera.transform.position=new Vector3(root.x-2.4f,10.7f,root.z+2.4f);camera.transform.LookAt(contact.HasValue?Vector3.Lerp(root+Vector3.up*.65f,contact.Value,.45f):root+Vector3.up*.65f);
            var light=photo.AddComponent<Light>();light.type=LightType.Point;light.range=11;light.intensity=2.8f;light.shadows=LightShadows.None;light.color=new Color(.85f,.94f,1);
            if(contact.HasValue){var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);dot.transform.SetParent(photo.transform,true);dot.transform.position=contact.Value;dot.transform.localScale=Vector3.one*.055f;Object.Destroy(dot.GetComponent<Collider>());var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.red);dot.GetComponent<Renderer>().sharedMaterial=material;}
            var previous=RenderTexture.active;var target=RenderTexture.GetTemporary(1920,1080,24);var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(E+filename+".png",image.EncodeToPNG());}finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.Destroy(image);}
        }
    }
}
#endif
