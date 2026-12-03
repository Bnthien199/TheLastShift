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
    public sealed class Subject017SafeSteering10C2C1PlayTests
    {
        string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2C1/Routes/"; bool gaitFast=true;float routeStart;
        Subject017Floor3Motor motor;SkinnedMeshRenderer renderer;Mesh mesh;BoxCollider[] boxes;
        Camera qaCamera;RenderTexture qaRender,oldRender;int oldRate;bool oldBackground;long checks,ticks;bool stopped;string leg;
        readonly List<string> rows=new List<string>(),completed=new List<string>();
        readonly List<GameObject> photos=new List<GameObject>();
        [Serializable]sealed class Evidence
        {
            public string status,method,leg,collider,path,bone,clip,stage;public string[] completedLegs;
            public int nativeFrame,vertex,verticesInside;public float phase,depthMetres,rootYaw;public float[] root,point,colliderCenter,colliderSize;public long skinChecks;public double meanSkinCheckMilliseconds,meanMotorMilliseconds,maxMotorMilliseconds;public int plannedNodes,reverseFrames,replans;public float gameSeconds;
        }
        [UnitySetUp]public IEnumerator Open()
        {
            oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Application.runInBackground=true;Time.timeScale=1;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
            // QA rendering only. Physics, NavMesh, animation and 60 Hz skin checks are unchanged; no FPS claim.
            qaCamera=Camera.main;if(qaCamera!=null){oldRender=qaCamera.targetTexture;qaRender=new RenderTexture(320,180,24);qaCamera.targetTexture=qaRender;}
            var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();motor=all.Select(t=>t.GetComponent<Subject017Floor3Motor>()).Single(x=>x!=null);
            var marker=all.Single(t=>t.name=="Subject017RevealPoint_303");Assert.That(!motor.gameObject.activeSelf,Is.True,"Production actor must be inactive before QA");Assert.That(motor.SpawnForQA(TestContext.CurrentContext.Test.Name=="Room304TurnaroundAtRealPortalExit"?new Vector3(-5,8,-4):TestContext.CurrentContext.Test.Name=="CorridorReturn303AvoidsSearchExplosion"?new Vector3(-5,8,-1):marker.position,TestContext.CurrentContext.Test.Name=="CorridorReturn303AvoidsSearchExplosion"?Vector3.forward:Vector3.back),Is.True,motor.Failure);
            motor.GetComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;renderer=motor.GetComponentInChildren<SkinnedMeshRenderer>();renderer.updateWhenOffscreen=true;mesh=new Mesh();
            boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.005f&&b.bounds.min.y<10.0f).ToArray();rows.Add("Frame,Leg,Stage,RootX,RootY,RootZ,Yaw,State,Phase,AgentSpeed");yield return null;
        }
        [UnityTearDown]public IEnumerator Close()
        {
            if(qaCamera!=null)qaCamera.targetTexture=oldRender;if(qaRender!=null){qaRender.Release();Object.Destroy(qaRender);}foreach(var p in photos)if(p!=null)Object.Destroy(p);if(mesh!=null)Object.Destroy(mesh);Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;yield return null;
        }
        [UnityTest,Timeout(360000)]public IEnumerator RegularCrawlRemainsAvailableOutsideDoorways()
        {
            E+="RegularCrawl/";Directory.CreateDirectory(E);gaitFast=false;leg="Regular Crawl within303";
            Assert.That(motor.MoveWithinZone(new Vector3(10.5f,8,5.2f),false,false),Is.True);yield return Wait();Assert.That(motor.GetComponent<TheLastShift.Presentation.Subject017DoorwayAnimator>().DoorwayActive,Is.False);File.WriteAllText(E+"RegularCrawl.txt","PASS actual agent with original regular Crawl state and normal clearance profile; no doorway forced, source clip unchanged.");
        }
        [UnityTest,Timeout(360000)]public IEnumerator CorridorReturn303AvoidsSearchExplosion()
        {
            E+="CorridorReturn303/";Directory.CreateDirectory(E);gaitFast=true;
            yield return Move("304 exit to 303 approach",new Vector3(10.5f,8,-1.3f));
            File.WriteAllText(E+"CorridorReturn.txt","PASS actual agent from one QA spawn at real 304 exit; live skin checks; nodes="+motor.PlannedNodes+" meanMotorMs="+(1000.0*motor.MotorTicks/Stopwatch.Frequency/motor.MotorFrames)+" maxMotorMs="+(1000.0*motor.MaxMotorTicks/Stopwatch.Frequency));File.WriteAllLines(E+"ContinuousRoute.csv",rows);
        }
        [UnityTest,Timeout(360000)]public IEnumerator Room304TurnaroundAtRealPortalExit()
        {
            E+="Room304Turnaround/";Directory.CreateDirectory(E);gaitFast=true;
            yield return Move("304 turnaround to room-side approach",new Vector3(-5,8,-5.3f));yield return Door("304 return through actual doorway",304,false);
            File.WriteAllText(E+"Turnaround.txt","PASS one initial QA spawn at real portal exit, then actual agent movement, full live skin checks, no further Warp/translation. meanMotorMs="+(1000.0*motor.MotorTicks/Stopwatch.Frequency/motor.MotorFrames)+" maxMotorMs="+(1000.0*motor.MaxMotorTicks/Stopwatch.Frequency)+" nodes="+motor.PlannedNodes);File.WriteAllLines(E+"ContinuousRoute.csv",rows);
        }
        [UnityTest,Timeout(600000)]public IEnumerator DestinationChangesFinishPortalAndReplanWithoutUnsafeTurn()
        {
            E+="TargetChanges/";Directory.CreateDirectory(E);gaitFast=true;
            yield return Move("303 approach",new Vector3(10.5f,8,4.3f));leg="303 exit with pending target";Assert.That(motor.TraversePortal(303,false,true),Is.True);
            for(int i=0;motor.Stage!=Subject017Floor3Motor.MotionStage.Crossing&&i<300;i++){yield return null;Check();Assert.That(motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),motor.Failure);}
            Assert.That(motor.Stage,Is.EqualTo(Subject017Floor3Motor.MotionStage.Crossing));Assert.That(motor.RequestDestination(new Vector3(2.5f,8,-1.3f)),Is.True);yield return Wait();Assert.That(Vector3.Distance(motor.transform.position,new Vector3(2.5f,8.005f,-1.3f)),Is.LessThan(.02f));
            leg="Change target while approaching portal";var begin=motor.transform.position;Assert.That(motor.MoveWithinZone(new Vector3(-4.5f,8,-1.3f),true,true),Is.True);
            int frames=0;while(Vector3.Distance(begin,motor.transform.position)<.2f&&frames++<12000){yield return null;Check();Assert.That(motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),motor.Failure);}
            Assert.That(frames,Is.LessThan(12000));Assert.That(motor.RequestDestination(new Vector3(2.5f,8,-1.3f)),Is.True);yield return Wait();Assert.That(Vector3.Distance(motor.transform.position,new Vector3(2.5f,8.005f,-1.3f)),Is.LessThan(.02f));
            File.WriteAllText(E+"TargetChanges.txt","PASS actual agent; crossing completed before pending target; moving target changed before next portal; no extra Warp or translation; full live skin checks. replans="+motor.Replans);File.WriteAllLines(E+"ContinuousRoute.csv",rows);
        }
        [UnityTest,Timeout(1800000)]public IEnumerator ForwardFast(){yield return Route(true,false);}
        [UnityTest,Timeout(1800000)]public IEnumerator ForwardCrawl(){yield return Route(false,false);}
        [UnityTest,Timeout(1800000)]public IEnumerator ReverseFast(){yield return Route(true,true);}
        [UnityTest,Timeout(1800000)]public IEnumerator ReverseCrawl(){yield return Route(false,true);}
        IEnumerator Route(bool fast,bool reverse)
        {
            gaitFast=fast;E+=(reverse?"Reverse":"Forward")+(fast?"Fast/":"Crawl/");Directory.CreateDirectory(E);routeStart=Time.time;
            yield return Move("303 marker to approach",new Vector3(10.5f,8,4.3f));yield return Door("303 exit",303,false);
            foreach(int room in reverse?new[]{304,301,302}:new[]{302,301,304})
            {
                var p=Subject017Floor3Motor.Portal(room);var into=Subject017Floor3Motor.Travel(room,true);
                yield return Move("Corridor to "+room,p-into*Subject017Floor3Motor.ApproachDistance);yield return Door(room+" entry",room,true);
                yield return Move(room+" room-side approach",p+into*Subject017Floor3Motor.ApproachDistance);yield return Door(room+" exit",room,false);
            }
            yield return Move("Return303 approach",new Vector3(10.5f,8,-1.3f));yield return Door("303 return",303,true);yield return Move("Return303 marker",new Vector3(10.5f,8,9));
            File.WriteAllText(E+"ContinuousRoute.json",JsonUtility.ToJson(new Evidence{status="PASS",method="Actual native NavMeshAgent, one initial spawn only, no Warp after spawn or manual translation; unchanged original box colliders and 10 micrometre penetration threshold. Signed distance-driven gait; mesh-derived proxy QA checked periodically.",completedLegs=completed.ToArray(),skinChecks=checks,meanSkinCheckMilliseconds=1000.0*ticks/Stopwatch.Frequency/checks,meanMotorMilliseconds=1000.0*motor.MotorTicks/Stopwatch.Frequency/motor.MotorFrames,maxMotorMilliseconds=1000.0*motor.MaxMotorTicks/Stopwatch.Frequency,gameSeconds=Time.time-routeStart,plannedNodes=motor.PlannedNodes,reverseFrames=motor.ReverseFrames,replans=motor.Replans},true));File.WriteAllLines(E+"ContinuousRoute.csv",rows);
        }
        IEnumerator Move(string name,Vector3 target){leg=name;Assert.That(motor.MoveWithinZone(target,gaitFast,true),Is.True,"Command rejected "+name+": "+motor.Failure);yield return Wait();}
        IEnumerator Door(string name,int room,bool into){leg=name;Assert.That(motor.TraversePortal(room,into,gaitFast),Is.True,"Portal rejected "+name+": "+motor.Failure);yield return Wait();}
        IEnumerator Wait()
        {
            int frames=0;do
            {
                yield return null;frames++;Check();if(stopped)yield break;
                if(motor.Stage==Subject017Floor3Motor.MotionStage.Blocked){File.WriteAllText(E+"MotorBlocked.txt",leg+": "+motor.Failure+" root="+motor.transform.position+" yaw="+motor.transform.eulerAngles.y+" meanMotorMs="+(1000.0*motor.MotorTicks/Stopwatch.Frequency/motor.MotorFrames)+" maxMotorMs="+(1000.0*motor.MaxMotorTicks/Stopwatch.Frequency)+" nodes="+motor.PlannedNodes);File.WriteAllLines(E+"ContinuousRoute.csv",rows);}
                Assert.That(motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),leg+": "+motor.Failure);Assert.That(motor.transform.position.y,Is.InRange(7.95f,8.15f));
                if(frames%60==0)File.WriteAllText(E+"RouteProgress.txt",leg+" / "+frames+" frames / root="+motor.transform.position+" / stage="+motor.Stage);
                Assert.That(frames,Is.LessThan(12000),"Real agent stalled: "+leg);
            }while(!motor.Done);
            completed.Add(leg);
        }
        void Check()
        {
            long start=Stopwatch.GetTimestamp();renderer.BakeMesh(mesh,true);var vertices=mesh.vertices;var matrix=renderer.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
            for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}var bounds=new Bounds((min+max)*.5f,max-min);
            if(checks%60==0){for(int i=0;i<vertices.Length;i++){var local=motor.transform.InverseTransformPoint(vertices[i]);if(motor.ClearanceWorld.Contains(local,false)||motor.ClearanceWorld.Contains(local,true))continue;var a=motor.GetComponent<Animator>();string message="vertex="+i+" local="+local.ToString("F7")+" root="+motor.transform.position+" stage="+motor.Stage+" phase="+a.GetFloat("SubjectGaitPhase")+" bone="+renderer.bones[renderer.sharedMesh.boneWeights[i].boneIndex0].name+" clip="+motor.GetComponent<TheLastShift.Presentation.Subject017DoorwayAnimator>().SelectedState;File.WriteAllText(E+"ProxyEscape.txt",message);File.WriteAllLines(E+"ContinuousRoute.csv",rows);Assert.Fail("Actual blended skin escaped conservative proxy union: "+message);}}

            var animator=motor.GetComponent<Animator>();var state=animator.IsInTransition(0)?animator.GetNextAnimatorStateInfo(0):animator.GetCurrentAnimatorStateInfo(0);var pos=motor.transform.position;var c=CultureInfo.InvariantCulture;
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
