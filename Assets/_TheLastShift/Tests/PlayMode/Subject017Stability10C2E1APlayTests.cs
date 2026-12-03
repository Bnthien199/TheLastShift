#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TheLastShift.AI;
using TheLastShift.Navigation;
using TheLastShift.Interaction;
using TheLastShift.Player;
using TheLastShift.UI;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class Subject017Stability10C2E1APlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2E1A/";
        Subject017Encounter ai;CharacterController player;FirstPersonController fps;PlayerInteraction interaction;UIStateManager ui;Camera camera;RenderTexture target,oldTarget;Mesh mesh;SkinnedMeshRenderer skin;BoxCollider[] boxes;int oldRate;bool oldBackground;float elapsed;int checks;Vector3 previousRoot;bool observedRoot;
        [Serializable]sealed class Cpu{public double[] ms;}readonly List<double> aiCpu=new List<double>();long previousAiTicks;
        readonly List<string> events=new List<string>();
        [UnitySetUp]public IEnumerator Open()
        {
            requestKinds.Clear();requestTimes.Clear();appliedKinds.Clear();seenRequest=0;approaches.Clear();targetLatency.Clear();applied=0;waitingApplied=false;qaTicks=0;commandStates.Clear();latencies.Clear();targetTimes.Clear();frameMs.Clear();measuringCommand=false;oldCommandStage=Subject017Floor3Motor.MotionStage.Idle;previousChaseTargets=0;frameStamp=0;peakSpeed=footTravel=contactRoot=0;contacts=0;previousPhase=previousYaw=0;previousContacts=null;motorCpu.Clear();previousMotorTicks=previousMotorFrames=0;aiCpu.Clear();previousAiTicks=0;events.Clear();checks=0;elapsed=0;skin=null;observedRoot=false;oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);
            yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
            ai=Object.FindAnyObjectByType<Subject017Encounter>();fps=Object.FindAnyObjectByType<FirstPersonController>();player=fps.GetComponent<CharacterController>();interaction=player.GetComponent<PlayerInteraction>();ui=Object.FindAnyObjectByType<UIStateManager>();fps.SetGameplayInputEnabled(false);
            camera=Camera.main;oldTarget=camera.targetTexture;target=new RenderTexture(320,180,24);camera.targetTexture=target;mesh=new Mesh();
            boxes=Object.FindObjectsByType<BoxCollider>().Where(b=>b.enabled&&!b.isTrigger&&b.gameObject.activeInHierarchy&&b.bounds.max.y>8.005f&&b.bounds.min.y<10).ToArray();
            ai.StateChanged+=OnState;Assert.That(ai.State,Is.EqualTo(Subject017State.Dormant));Assert.That(ai.Motor.gameObject.activeSelf,Is.False);
        }
        void OnState(Subject017State state){events.Add(Time.time.ToString("F3")+" "+state+" root="+ai.Motor.transform.position);File.WriteAllLines(E+"StateTransitions.txt",events);}
        [UnityTearDown]public IEnumerator Close()
        {
            if(aiCpu.Count>0)File.WriteAllText(E+TestContext.CurrentContext.Test.Name+"_AI_CPU.json",JsonUtility.ToJson(new Cpu{ms=aiCpu.ToArray()}));if(ai!=null)ai.StateChanged-=OnState;if(camera!=null)camera.targetTexture=oldTarget;if(target!=null){target.Release();Object.Destroy(target);}Object.Destroy(mesh);Time.timeScale=1;Time.captureFramerate=oldRate;Application.runInBackground=oldBackground;yield return null;
        }
        IEnumerator Frame(){yield return null;if(ai!=null){long now=ai.AITicks;if(now>=previousAiTicks)aiCpu.Add(1000.0*(now-previousAiTicks)/Stopwatch.Frequency);previousAiTicks=now;}elapsed+=Time.deltaTime;var qaStart=Stopwatch.GetTimestamp();UnityEngine.Profiling.Profiler.BeginSample("S017.QASkin");try{CheckSkin();}finally{UnityEngine.Profiling.Profiler.EndSample();}qaTicks+=Stopwatch.GetTimestamp()-qaStart;MeasureChase();ObserveAppliedTarget();}
        void CheckSkin()
        {
            if(ai==null||!ai.Motor.gameObject.activeInHierarchy)return;
            Assert.That(ai.NavigationFault,Is.False,ai.LastNavigationIssue);Assert.That(ai.Motor.Stage,Is.Not.EqualTo(Subject017Floor3Motor.MotionStage.Blocked),ai.Motor.Failure);
            if(skin==null){skin=ai.Motor.GetComponentInChildren<SkinnedMeshRenderer>();previousRoot=ai.Motor.transform.position;observedRoot=true;}
            var root=ai.Motor.transform.position;if(observedRoot)Assert.That(Vector3.Distance(root,previousRoot),Is.LessThan(.02f),"Root displacement spike / Warp after activation");previousRoot=root;Assert.That(root.y,Is.InRange(7.95f,8.15f));
            skin.BakeMesh(mesh,true);var vertices=mesh.vertices;var matrix=skin.localToWorldMatrix;Vector3 min=Vector3.one*999,max=Vector3.one*-999;
            for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);min=Vector3.Min(min,vertices[i]);max=Vector3.Max(max,vertices[i]);}var bounds=new Bounds((min+max)*.5f,max-min);
            foreach(var box in boxes)
            {
                if(!bounds.Intersects(box.bounds))continue;var inverse=box.transform.worldToLocalMatrix;var half=box.size*.5f;var scale=box.transform.lossyScale;
                for(int i=0;i<vertices.Length;i++){var v=inverse.MultiplyPoint3x4(vertices[i])-box.center;float depth=Mathf.Min((half.x-Mathf.Abs(v.x))*Mathf.Abs(scale.x),Mathf.Min((half.y-Mathf.Abs(v.y))*Mathf.Abs(scale.y),(half.z-Mathf.Abs(v.z))*Mathf.Abs(scale.z)));if(depth>.00001f){string why="Skin penetration: "+ai.State+" "+box.name+" vertex="+i+" bone="+skin.bones[skin.sharedMesh.boneWeights[i].boneIndex0].name+" depth="+depth+" root="+root;File.WriteAllText(E+"LiveFailure.txt",why);Assert.Fail(why);}}
            }checks++;
        }
        IEnumerator Walk(float x,float y,float z,float speed=5)
        {
            var goal=new Vector3(x,y,z);int frames=0;while(frames++<3600)
            {
                var d=goal-player.transform.position;d.y=0;if(d.magnitude<.09f&&Mathf.Abs(player.transform.position.y-y)<.35f)yield break;
                player.Move(d.normalized*Mathf.Min(speed*Time.deltaTime,d.magnitude)+Vector3.down*2*Time.deltaTime);yield return Frame();
            }Assert.Fail("Physical player route stalled at "+goal+" root="+player.transform.position);
        }
        void Use(string name)
        {
            var item=GameObject.Find(name);Assert.That(item,Is.Not.Null,name);var col=item.GetComponentInChildren<Collider>();camera.transform.rotation=Quaternion.LookRotation(col.bounds.center-camera.transform.position);Physics.SyncTransforms();Assert.That(interaction.TryInteract(),Is.True,"Actual nearest-hit E raycast "+name);
        }
        IEnumerator OpenDoor(string name){Use(name);var door=GameObject.Find(name).GetComponent<DoorController>();int frames=0;while(door.State!=DoorState.Open&&frames++<300)yield return Frame();Assert.That(door.State,Is.EqualTo(DoorState.Open));}
        IEnumerator Reach303()
        {
            yield return Walk(-23,0,-7.7f);yield return Walk(-18,0,-7.7f);Use("Pickup_FlashlightPickup_101");yield return Walk(-23,0,-7.7f);yield return Walk(-23,0,-4);yield return Walk(-23,0,0);yield return Walk(-6,0,0);yield return Walk(-6,0,6.5f);Use("Pickup_SecurityKeycard_102");yield return Walk(-6,0,0);yield return Walk(6,0,0);yield return Walk(6,0,6.8f);Use("Pickup_Fuse01_103");yield return Walk(6,0,0);yield return Walk(18,0,.8f);yield return OpenDoor("EngineeringDoor_104");yield return Walk(18,0,5);yield return Walk(15,0,5);yield return Walk(15,0,6.8f);Use("Pickup_Fuse02_104");yield return Walk(15,0,5);yield return Walk(20.7f,0,5);Use("FuseBox_104_Interaction");
            foreach(string name in new[]{"InstallFuse01","InstallFuse02"})Object.FindObjectsByType<Button>(FindObjectsInactive.Include).Single(b=>b.name==name).onClick.Invoke();Assert.That(ui.CloseOverlay(),Is.True);yield return Walk(19,0,6.7f);Use("Generator_104_Interaction");yield return Walk(18,0,5);yield return Walk(18,0,0);yield return Walk(.6f,0,-.8f);yield return OpenDoor("StairPowerGate_West");yield return OpenDoor("StairPowerGate_East");
            yield return Walk(1,0,-4);yield return Walk(1,2,-13);yield return Walk(5,2,-13);yield return Walk(5,4,-3.2f);yield return Walk(5,4,0);Assert.That(ai.RevealCount,Is.Zero,"Floor2 cannot activate Subject017");
            yield return Walk(5,4,-3.2f);yield return Walk(1,4,-3.2f);yield return Walk(1,4,-4);yield return Walk(1,6,-13);yield return Walk(5,6,-13);yield return Walk(5,8,-3.2f);yield return Walk(5,8,-.5f);yield return Walk(10.5f,8,-.5f);yield return Walk(10.5f,8,2.8f);Assert.That(ai.State,Is.EqualTo(Subject017State.Dormant));yield return Walk(10.5f,8,3.2f,3);
        }
        readonly List<string> commandStates=new List<string>();string commandMode;readonly List<float> latencies=new List<float>(),targetTimes=new List<float>();readonly List<double> frameMs=new List<double>();bool measuringCommand;Vector3 commandOrigin;float commandTime;int previousChaseTargets;long frameStamp;Subject017Floor3Motor.MotionStage oldCommandStage;
        float peakSpeed,footTravel,contactRoot;int contacts;float previousPhase,previousYaw;Vector3[] previousContacts;readonly System.Collections.Generic.List<double> motorCpu=new System.Collections.Generic.List<double>();long previousMotorTicks,previousMotorFrames;
        [Serializable]sealed class ChaseResult{public string status;public int chaseStarts,targets,losses,portals,skinChecks,contacts,cacheHits,cacheMisses,replans,safeStops;public float peakSpeed,slipRatio;public double[] cpuMs,frameMs;public float[] movementLatency,targetTimes;public string[] states,commandStates;}
        void MeasureChase(){
            long stamp=Stopwatch.GetTimestamp();if(frameStamp>0&&Time.timeScale>0)frameMs.Add(1000.0*(stamp-frameStamp)/Stopwatch.Frequency);frameStamp=stamp;
            if(ai==null||!ai.Motor.gameObject.activeInHierarchy)return;var m=ai.Motor;
            if(m.Stage==Subject017Floor3Motor.MotionStage.Preparing&&oldCommandStage!=m.Stage){commandOrigin=m.transform.position;commandTime=Time.time;commandMode=ai.State.ToString();measuringCommand=true;}
            if(measuringCommand&&Vector3.Distance(commandOrigin,m.transform.position)>.001f){latencies.Add(Time.time-commandTime);commandStates.Add(commandMode);measuringCommand=false;}oldCommandStage=m.Stage;
            if(ai.ChaseTargets>previousChaseTargets){targetTimes.Add(Time.time);previousChaseTargets=ai.ChaseTargets;}if(m.MotorFrames>previousMotorFrames)motorCpu.Add(1000.0*(m.MotorTicks-previousMotorTicks)/Stopwatch.Frequency);previousMotorTicks=m.MotorTicks;previousMotorFrames=m.MotorFrames;
            peakSpeed=Mathf.Max(peakSpeed,m.Agent.velocity.magnitude);if(skin==null)return;var phase=m.GetComponent<Animator>().GetFloat("SubjectGaitPhase");var points=new[]{skin.bones.Single(b=>b.name=="Hand.L_90").position,skin.bones.Single(b=>b.name=="Foot.R_96").position};
            float step=m.Agent.velocity.magnitude*Time.deltaTime;if(previousContacts!=null&&ai.State==Subject017State.Chase&&m.SpeedScale>1.9f&&!m.GetComponent<Animator>().IsInTransition(0)&&phase>.12f&&phase<.54f&&previousPhase>.12f&&previousPhase<.54f&&step>.003f&&Mathf.Abs(Mathf.DeltaAngle(m.transform.eulerAngles.y,previousYaw))<.05f&&(m.Stage==Subject017Floor3Motor.MotionStage.Moving||m.Stage==Subject017Floor3Motor.MotionStage.Crossing)){for(int i=0;i<2;i++){footTravel+=Vector3.Distance(points[i],previousContacts[i]);contactRoot+=step;contacts++;}}
            previousContacts=points;previousPhase=phase;previousYaw=m.transform.eulerAngles.y;
            Assert.That(m.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Attack"),Is.False);
        }
        IEnumerator WaitUntil(System.Func<bool> done,int limit,string reason){int frame=0;while(!done()&&frame++<limit){yield return Frame();if(frame%120==0)File.WriteAllText(E+"Progress.txt",reason+" state="+ai.State+" motor="+ai.Motor.Stage+" root="+ai.Motor.transform.position+" player="+player.transform.position+" sight="+ai.CurrentlyVisible+" age="+ai.DetectionAge);}Assert.That(done(),Is.True,reason+" state="+ai.State+" root="+ai.Motor.transform.position+" issue="+ai.LastNavigationIssue);}
        readonly Dictionary<int,string> requestKinds=new Dictionary<int,string>();readonly Dictionary<int,float> requestTimes=new Dictionary<int,float>();readonly List<string> appliedKinds=new List<string>();int seenRequest;string appliedKind;readonly List<ApproachResult> approaches=new List<ApproachResult>();readonly List<float> targetLatency=new List<float>();int applied;bool waitingApplied;float appliedTime;Vector3 appliedRoot;long qaTicks;
        [Serializable]sealed class ApproachResult{public string label,status,reason;public int zone,targets,skinChecks;public float distance,yaw;public bool sight,attackSpace,ready;public Vector3 player,creature;}
        [Serializable]sealed class StabilityResult{public ApproachResult[] positions;public float[] requestToSafeMovement;public string[] appliedRequestStates;public long[] stageTicks,stageFrames,stageMax;public double selectionMeanMs,selectionMaxMs,qaMs;public int selectionCalls,skinChecks,targets,deferred,portals;public string[] states;}
        void ObserveAppliedTarget(){
            if(ai==null||ai.Route==null)return;var r=ai.Route;
            if(r.TargetVersion!=seenRequest){seenRequest=r.TargetVersion;requestKinds[seenRequest]=ai.State.ToString();requestTimes[seenRequest]=r.TargetTime;}
            if(r.AppliedTargetVersion!=applied){applied=r.AppliedTargetVersion;waitingApplied=true;appliedTime=requestTimes.ContainsKey(applied)?requestTimes[applied]:r.TargetTime;appliedKind=requestKinds.ContainsKey(applied)?requestKinds[applied]:"Unknown";appliedRoot=ai.Motor.transform.position;}
            if(waitingApplied&&Vector3.Distance(appliedRoot,ai.Motor.transform.position)>.001f){targetLatency.Add(Time.time-appliedTime);appliedKinds.Add(appliedKind);waitingApplied=false;}
            if(TestContext.CurrentContext.Test.Name=="OccludedDetectionRealChaseDoorRetargetEscapeSearchAndReset"&&Time.frameCount%120==0)SaveApproach();
        }
        IEnumerator Assess(string label,int zone){
            int count=0;float started=Time.time;int rejectedBefore=ai.RejectedChaseTargets;var anchor=player.transform.position;bool candidateSeen=false;while(count++<12000){
                if(ai.State!=Subject017State.Chase){var destination=anchor+Vector3.right*(count%40<20?.5f:-.5f);var direction=destination-player.transform.position;direction.y=0;player.Move(direction.normalized*Mathf.Min(5*Time.deltaTime,direction.magnitude)+Vector3.down*2*Time.deltaTime);}
                yield return Frame();candidateSeen|=ai.LastCloseSelectionPassed;if(ai.CandidateAttackReady)break;if(ai.State==Subject017State.Chase&&ai.Route.Arrived&&!ai.Route.CloseApproach&&Time.time-started>35)break;if(count%120==0)File.WriteAllText(E+"ApproachProgress.txt",label+" state="+ai.State+" motor="+ai.Motor.Stage+" root="+ai.Motor.transform.position+" player="+player.transform.position+" close="+ai.Route.CloseApproach+" why="+ai.AttackReadinessReason);}
            Assert.That(Subject017PosePlanner.Zone(player.transform.position),Is.EqualTo(zone));bool ready=ai.CandidateAttackReady;
            approaches.Add(new ApproachResult{label=label,zone=zone,status=ready?"REACHED_READY":ai.RejectedChaseTargets>rejectedBefore?"BLOCKED_PLANNING_OR_TARGET":candidateSeen?"NOT_REACHED_AFTER_CANDIDATE":"SAFELY_REJECTED_OR_NOT_DETECTED",reason=ai.AttackReadinessReason,ready=ready,distance=Vector3.Distance(ai.Motor.transform.position,player.transform.position),yaw=ai.Motor.transform.eulerAngles.y,sight=ai.CanSeePlayerNow(),attackSpace=Subject017Approach.AttackSpace(ai.Motor.transform.position,ai.Motor.transform.eulerAngles.y,ai.Motor.transform,player.transform),player=player.transform.position,creature=ai.Motor.transform.position,targets=ai.ChaseTargets,skinChecks=checks});
            if(ready){Assert.That(ai.Motor.Done&&ai.Route.Arrived,Is.True);Assert.That(ai.State,Is.EqualTo(Subject017State.Chase));Assert.That(ai.CanSeePlayerNow(),Is.True);Assert.That(approaches.Last().distance,Is.LessThanOrEqualTo(ai.CandidateAttackRange));}
            SaveApproach();
        }
        void SaveApproach(){File.WriteAllText(E+(TestContext.CurrentContext.Test.Name=="OccludedDetectionRealChaseDoorRetargetEscapeSearchAndReset"?"RetargetLatency.json":"Approaches.json"),JsonUtility.ToJson(new StabilityResult{positions=approaches.ToArray(),requestToSafeMovement=targetLatency.ToArray(),appliedRequestStates=appliedKinds.ToArray(),stageTicks=ai.Motor.StageTicks,stageFrames=ai.Motor.StageFrames,stageMax=ai.Motor.StageMaxTicks,selectionCalls=ai.SelectionCalls,selectionMeanMs=ai.SelectionCalls>0?1000.0*ai.SelectionTicks/Stopwatch.Frequency/ai.SelectionCalls:0,selectionMaxMs=1000.0*ai.SelectionMaxTicks/Stopwatch.Frequency,qaMs=1000.0*qaTicks/Stopwatch.Frequency,skinChecks=checks,targets=ai.ChaseTargets,deferred=ai.Route.DeferredTargets,portals=ai.Route.CompletedPortals,states=events.ToArray()},true));}
        [UnityTest,Timeout(300000)]public IEnumerator Final303ReadinessRangeIsNonTerminalAndTooCloseIsRejected(){
            yield return Reach303();yield return WaitUntil(()=>ai.CandidateAttackReady,6000,"Real front approach reaches final readiness gate");float distance=Vector3.Distance(ai.Motor.transform.position,player.transform.position);Assert.That(distance,Is.InRange(2.2f,2.8f));Assert.That(ai.CanSeePlayerNow(),Is.True);Assert.That(ai.Motor.Done,Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            float z=player.transform.position.z;yield return Walk(player.transform.position.x,8,z+.6f,3);yield return Frame();Assert.That(Vector3.Distance(ai.Motor.transform.position,player.transform.position),Is.LessThan(2.2f));Assert.That(ai.CandidateAttackReady,Is.False);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));File.WriteAllText(E+"FinalReadiness.txt","PASS actual CC front303 approach distance="+distance+" current LOS, safe stopped pose, original sampled Attack envelope; player then physically moved too close and readiness rejected. No Attack/GameOver. skinChecks="+checks);
        }
        [UnityTest,Timeout(1800000)]public IEnumerator RealPlayerMultiRoomCloseApproachAndAttackReadiness(){
            yield return Reach303();yield return Assess("303 doorway-side player",303);
            yield return Walk(9,8,3.2f,3);yield return Walk(9,8,6.5f,3);yield return Assess("303 player behind creature",303);
            yield return Walk(9,8,3.2f);yield return Walk(10.5f,8,3.2f);yield return Walk(10.5f,8,-.5f);yield return Walk(2.5f,8,-.5f);yield return Walk(2.5f,8,3.2f);yield return Assess("302 player",302);
            yield return Walk(2.5f,8,-.5f);yield return Walk(-4.5f,8,-.5f);yield return Walk(-4.5f,8,3.2f);yield return Assess("301 player",301);
            yield return Walk(-4.5f,8,-.5f);yield return Walk(-5,8,-.5f);yield return Walk(-5,8,-5.5f);yield return Assess("304 player",304);
            yield return Walk(-5,8,-.5f);yield return Walk(0,8,-.5f);yield return Assess("Corridor03 player",0);
            Assert.That(ai.Motor.MoveWithinZone(new Vector3(5,4,0),true),Is.False);Assert.That(approaches.Any(x=>x.ready),Is.True,"At least one real approach must be achieved; rejections do not count");SaveApproach();
        }
        [UnityTest,Timeout(300000)]public IEnumerator RealWalkingAndSprintNoiseRespectOcclusionAndDifferentRadii(){
            var probe=new GameObject("10C2E1_NoiseOccluder");probe.transform.position=new Vector3(10.5f,8.9f,6.5f);var wall=probe.AddComponent<BoxCollider>();wall.size=new Vector3(6,2,.12f);Physics.SyncTransforms();boxes=boxes.Concat(new[]{wall}).ToArray();
            yield return Reach303();yield return Walk(10.5f,8,5.2f,3);yield return WaitUntil(()=>ai.State!=Subject017State.Reveal,600,"Reveal complete for hearing comparison");
            Assert.That(ai.CanSeePlayerNow(),Is.False);int heard=ai.HeardEvents;var observer=Object.FindAnyObjectByType<Subject017PlayerNoise>();
            for(int i=0;i<60;i++){player.Move(Vector3.right*(i%2==0?1:-1)*3*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();if(i>2)Assert.That(observer.Level,Is.EqualTo(Subject017NoiseLevel.Walking));}
            Assert.That(ai.HeardEvents,Is.EqualTo(heard),"Occluded ~3.8m source outside attenuated walk radius 2.25m");
            int count=0;while(ai.HeardEvents==heard&&count++<60){player.Move(Vector3.right*(count%2==0?1:-1)*5*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();}
            Assert.That(ai.HeardEvents,Is.GreaterThan(heard),"Same actual source audible within occluded sprint radius 4.95m");Assert.That(ai.ChaseStarts,Is.Zero,"Noise alone does not confirm sight");Assert.That(ai.State,Is.EqualTo(Subject017State.Investigate));
            File.WriteAllText(E+"Noise.txt","PASS physical CC walk3/sprint5m/s; actual occlusion, walk5*.45=2.25 vs sprint11*.45=4.95m; noise Investigate only");boxes=boxes.Where(b=>b!=wall).ToArray();Object.Destroy(probe);
        }
        [UnityTest,Timeout(1800000)]public IEnumerator RevealPatrolAndQuietStairEscapeRemainNonTerminal(){
            yield return Reach303();yield return Walk(10.5f,8,-.5f);yield return Walk(5,8,-.5f);yield return Walk(5,8,-3.2f);yield return Walk(5,7.4f,-6);Assert.That(player.transform.position.y,Is.LessThan(7.65f));
            yield return WaitUntil(()=>ai.VisitedRoomMask==15&&ai.PatrolArrivals>=4,65000,"Full patrol while player legitimately leaves wing");Assert.That(ai.RevealCount,Is.EqualTo(1));Assert.That(ai.ChaseStarts,Is.Zero);Assert.That(ai.Motor.SpeedScale,Is.EqualTo(1));Assert.That(Object.FindAnyObjectByType<WatcherAI>().State,Is.EqualTo(WatcherState.Dormant));
            File.WriteAllText(E+"Patrol.txt","PASS actual CC entry/reveal once, physical movement down original stairs to y="+player.transform.position.y+"; native patrol all four rooms, no terminal integration; skinChecks="+checks);
        }
        [UnityTest,Timeout(1800000)]public IEnumerator OccludedDetectionRealChaseDoorRetargetEscapeSearchAndReset(){
            var probe=new GameObject("10C2E1_VisibilityProbe");probe.transform.position=new Vector3(10.5f,8.9f,5.5f);var wall=probe.AddComponent<BoxCollider>();wall.size=new Vector3(6,2,.12f);Physics.SyncTransforms();boxes=boxes.Concat(new[]{wall}).ToArray();
            yield return Reach303();yield return WaitUntil(()=>ai.State!=Subject017State.Reveal,600,"Reveal complete");for(int i=0;i<25;i++)yield return Frame();Assert.That(ai.CanSeePlayerNow(),Is.False);Assert.That(ai.VisionOccluded,Is.True);Assert.That(ai.ChaseStarts,Is.Zero,"No confirmed sight through actual occluder");
            boxes=boxes.Where(b=>b!=wall).ToArray();Object.Destroy(probe);yield return Frame();Physics.SyncTransforms();
            yield return WaitUntil(()=>ai.State==Subject017State.Chase,1200,"Sight confirmation starts Chase");Assert.That(ai.RevealCount,Is.EqualTo(1));Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
            yield return WaitUntil(()=>ai.Motor.SpeedScale>1.9f&&ai.Motor.Agent.velocity.magnitude>.8f,1800,"Actual 2x chase locomotion");
            Assert.That(ui.TryPause(),Is.True);yield return Frame();var stopped=ai.Motor.transform.position;float age=ai.DetectionAge;var bone=skin.bones[29].position;for(int i=0;i<20;i++)yield return Frame();Assert.That(ai.Motor.transform.position,Is.EqualTo(stopped));Assert.That(ai.DetectionAge,Is.EqualTo(age));Assert.That(skin.bones[29].position,Is.EqualTo(bone));Assert.That(ui.Resume(),Is.True);
            yield return Walk(10.5f,8,-.5f,3);yield return WaitUntil(()=>ai.Motor.Stage==Subject017Floor3Motor.MotionStage.Crossing,6000,"303 doorway pursuit");
            yield return Walk(9.5f,8,-.5f,3);for(int i=0;i<45;i++)yield return Frame();yield return Walk(11.4f,8,-.5f,3);for(int i=0;i<90;i++)yield return Frame();yield return Walk(10.5f,8,-.5f,3);
            Assert.That(ai.Route.DeferredTargets,Is.GreaterThan(0));yield return Walk(6.5f,8,-.5f,3);yield return WaitUntil(()=>ai.Motor.transform.position.x<8,6000,"Corridor chase movement");
            yield return Walk(2.5f,8,-.5f,3);for(int i=0;i<90;i++)yield return Frame();yield return Walk(2.5f,8,3.2f,3);
            yield return WaitUntil(()=>Subject017PosePlanner.Zone(ai.Motor.transform.position)==302&&ai.Route.CompletedPortals>=2,12000,"Actual AI chase into Room302");
            Assert.That(ai.ChaseStarts,Is.GreaterThan(0));Assert.That(peakSpeed,Is.GreaterThan(1));Assert.That(peakSpeed,Is.LessThan(1.08f));Assert.That(ai.ChaseTargets,Is.GreaterThanOrEqualTo(2));
            yield return Walk(2.5f,8,-.5f,5);yield return Walk(-5,8,-.5f,5);yield return Walk(-5,8,-5.5f,5);
            yield return WaitUntil(()=>ai.State==Subject017State.Search,12000,"Player breaks contact and chase expires");var last=ai.LastDetectedPosition;for(int i=0;i<30;i++)yield return Frame();Assert.That(ai.LastDetectedPosition,Is.EqualTo(last),"Quiet hidden player is not omnisciently tracked");
            yield return WaitUntil(()=>ai.ReturnedToPatrol>0,30000,"Search Return Patrol");Assert.That(ai.LostChases,Is.GreaterThan(0));Assert.That(ai.Motor.SpeedScale,Is.EqualTo(1));Assert.That(contacts,Is.GreaterThan(100));Assert.That(contactRoot,Is.GreaterThan(0));Assert.That(footTravel/contactRoot,Is.LessThan(.20f),"Severe planted-contact sliding");
            Assert.That(ai.Motor.MoveWithinZone(new Vector3(5,4,0),true),Is.False);Assert.That(ai.Motor.VerifiedRouteMisses,Is.GreaterThan(0));
            File.WriteAllText(E+"ChaseResult.json",JsonUtility.ToJson(new ChaseResult{status="PASS",chaseStarts=ai.ChaseStarts,targets=ai.ChaseTargets,losses=ai.LostChases,portals=ai.Route.CompletedPortals,skinChecks=checks,contacts=contacts,peakSpeed=peakSpeed,slipRatio=footTravel/contactRoot,cacheHits=ai.Motor.VerifiedRouteHits,cacheMisses=ai.Motor.VerifiedRouteMisses,replans=ai.Motor.Replans,safeStops=ai.Motor.SafeStops,cpuMs=motorCpu.ToArray(),frameMs=frameMs.ToArray(),movementLatency=latencies.ToArray(),targetTimes=targetTimes.ToArray(),commandStates=commandStates.ToArray(),states=events.ToArray()},true));
            var previous=ai;ui=Object.FindAnyObjectByType<UIStateManager>();Assert.That(ui.TryPause(),Is.True);var pause=Object.FindAnyObjectByType<PauseSettingsView>();pause.MenuButton.onClick.Invoke();Assert.That(pause.ConfirmationVisible,Is.True);pause.ConfirmMenuButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="MainMenu")yield return null;Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="HospitalLevel")yield return null;yield return null;var fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(ReferenceEquals(previous,fresh),Is.False);Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.Motor.SpeedScale,Is.EqualTo(1));
        }
    }
}
#endif
