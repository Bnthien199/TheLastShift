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
    public sealed partial class Subject017Attack10C2E2PlayTests
    {
        static string E
        {
            get
            {
                string name=TestContext.CurrentContext.Test.Name;
                if(name.StartsWith("D1",StringComparison.Ordinal))return D1Evidence;
                if(name.StartsWith("Room304",StringComparison.Ordinal))return "Assets/_TheLastShift/Documentation/Validation/Prompt10C2E3/";
                return "Assets/_TheLastShift/Documentation/Validation/Prompt10C2E2/";
            }
        }
        Subject017Encounter ai;CharacterController player;FirstPersonController fps;PlayerInteraction interaction;UIStateManager ui;Camera camera;RenderTexture target,oldTarget;Mesh mesh;SkinnedMeshRenderer skin;BoxCollider[] boxes;int oldRate;bool oldBackground;float elapsed;int checks;Vector3 previousRoot;bool observedRoot;
        [Serializable]sealed class Cpu{public double[] ms;}readonly List<double> aiCpu=new List<double>();long previousAiTicks;
        readonly List<string> events=new List<string>();
        [UnitySetUp]public IEnumerator Open()
        {
            room304FrameObserver=null;room304FrameSample=null;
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
        IEnumerator Frame(){yield return null;if(ai!=null){long now=ai.AITicks;if(now>=previousAiTicks)aiCpu.Add(1000.0*(now-previousAiTicks)/Stopwatch.Frequency);previousAiTicks=now;}elapsed+=Time.deltaTime;var qaStart=Stopwatch.GetTimestamp();UnityEngine.Profiling.Profiler.BeginSample("S017.QASkin");try{CheckSkin();}finally{UnityEngine.Profiling.Profiler.EndSample();}long sample=Stopwatch.GetTimestamp()-qaStart;qaTicks+=sample;MeasureChase();ObserveAppliedTarget();room304FrameSample?.Invoke(sample);room304FrameObserver?.Invoke();}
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
            foreach(string caption in new[]{"Đọc phiếu bảo trì","Kiểm tra và ngắt tủ","Cầm cầu chì 01","Khe đèn","Cầm cầu chì 02","Khe điều khiển","Kiểm tra và đóng nắp"})
            {
                yield return null;
                GameObject.Find("FieldWorkstation").GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text==caption).onClick.Invoke();
            }Assert.That(ui.CloseOverlay(),Is.True);yield return Walk(19,0,6.7f);Use("Generator_104_Interaction");yield return Walk(18,0,5);yield return Walk(18,0,0);yield return Walk(.6f,0,-.8f);yield return OpenDoor("StairPowerGate_West");yield return OpenDoor("StairPowerGate_East");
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
            // Attack playback is allowed here; all original environment-skin assertions remain.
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
        [Serializable]sealed class CombatResult{public string test,state,issue;public int starts,hits,misses,cancels,hitTests,blocked,vertex,skinChecks,uiPresentations;public float clipTime,peakSpeed;public Vector3 playerPosition,creaturePosition;public int playerRoom,creatureRoom;public double initiationMeanMs,initiationMaxMs,hitMeanMs,hitMaxMs,envelopeMeanMs,envelopeMaxMs,motorMaxMs,aiMaxMs,terminalMs;public double[] frameMs;public string[] events;}
        void RecordCombat(){var view=Object.FindAnyObjectByType<WatcherGameOverView>();File.WriteAllText(E+TestContext.CurrentContext.Test.Name+".json",JsonUtility.ToJson(new CombatResult{test=TestContext.CurrentContext.Test.Name,state=ai.State.ToString(),issue=ai.LastAttackIssue,starts=ai.AttackStarts,hits=ai.ConfirmedHits,misses=ai.AttackMisses,cancels=ai.AttackCancels,hitTests=ai.HitTests,blocked=ai.BlockedHits,vertex=ai.LastHitVertex,clipTime=ai.LastHitClipTime,playerPosition=player.transform.position,creaturePosition=ai.Motor.transform.position,playerRoom=Subject017PosePlanner.Zone(player.transform.position),creatureRoom=Subject017PosePlanner.Zone(ai.Motor.transform.position),skinChecks=checks,uiPresentations=view.PresentedCatchCount,peakSpeed=peakSpeed,initiationMeanMs=ai.InitiationCalls>0?1000.0*ai.InitiationTicks/Stopwatch.Frequency/ai.InitiationCalls:0,initiationMaxMs=1000.0*ai.InitiationMaxTicks/Stopwatch.Frequency,hitMeanMs=ai.HitTests>0?1000.0*ai.HitTicks/Stopwatch.Frequency/ai.HitTests:0,hitMaxMs=1000.0*ai.HitMaxTicks/Stopwatch.Frequency,envelopeMeanMs=ai.EnvelopeChecks>0?1000.0*ai.EnvelopeTicks/Stopwatch.Frequency/ai.EnvelopeChecks:0,envelopeMaxMs=1000.0*ai.EnvelopeMaxTicks/Stopwatch.Frequency,motorMaxMs=1000.0*ai.Motor.MaxMotorTicks/Stopwatch.Frequency,aiMaxMs=1000.0*ai.MaxAITicks/Stopwatch.Frequency,terminalMs=1000.0*ai.TerminalTicks/Stopwatch.Frequency,frameMs=frameMs.ToArray(),events=events.ToArray()},true));}
        [UnityTest,Timeout(600000)]public IEnumerator RealFullRoute303ContactOwnsGameOverExactlyOnce(){
            yield return Reach303();yield return WaitUntil(()=>ai.State==Subject017State.Attack,9000,"Legitimate Chase reaches safe Attack");Assert.That(ai.Motor.Done,Is.True);yield return WaitUntil(()=>ai.State==Subject017State.Caught,600,"Actual surface contact catches player");Assert.That(ui.State,Is.EqualTo(UIState.GameOver));Assert.That(ai.ConfirmedHits,Is.EqualTo(1));Assert.That(ai.LastHitClipTime,Is.InRange(.52f,.86f));Assert.That(ai.LastHitVertex,Is.GreaterThanOrEqualTo(0));var point=ai.StrikeSurfacePoint(ai.LastHitVertex);Assert.That(Vector3.Distance(point,player.ClosestPoint(point)),Is.LessThanOrEqualTo(.00001f));
            for(int i=0;i<45;i++)yield return Frame();Assert.That(ai.ConfirmedHits,Is.EqualTo(1));Assert.That(ai.AttackStarts,Is.EqualTo(1));Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.EqualTo(1));Assert.That(ui.TryPause(),Is.False);RecordCombat();Object.FindAnyObjectByType<WatcherGameOverView>().ReturnToMenu();float end=Time.realtimeSinceStartup+15;while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<end)yield return null;Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<end)yield return null;yield return null;var fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.AttackStarts,Is.Zero);Assert.That(Time.timeScale,Is.EqualTo(1));
        }
        [UnityTest,Timeout(600000)]public IEnumerator RealWindupEscapeMissesAndRecoversWithoutGameOver(){
            yield return Reach303();yield return WaitUntil(()=>ai.State==Subject017State.Attack,9000,"Attack windup visible");yield return Walk(10.5f,8,-.5f,5);yield return Walk(5,8,-.5f,5);yield return Walk(5,8,-3.2f,5);yield return Walk(5,7.4f,-6,5);yield return WaitUntil(()=>ai.AttackMisses==1&&ai.State!=Subject017State.Attack,1200,"Miss recovery");Assert.That(ai.ConfirmedHits,Is.Zero);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));yield return WaitUntil(()=>ai.State==Subject017State.Search||ai.State==Subject017State.Return||ai.State==Subject017State.Patrol,1800,"Recovery resumes Search without evidence");Assert.That(ai.AttackStarts,Is.EqualTo(1));Assert.That(ai.ConfirmedHits,Is.Zero);RecordCombat();
        }
        [UnityTest,Timeout(600000)]public IEnumerator PauseFreezesAttackThenResumeAllowsOneContact(){
            yield return Reach303();yield return WaitUntil(()=>ai.State==Subject017State.Attack&&ai.AttackClipTime>.2f,9000,"Attack before hit window");Assert.That(ui.TryPause(),Is.True);yield return Frame();var root=ai.Motor.transform.position;float phase=ai.AttackClipTime;var hand=skin.bones.Single(b=>b.name=="Hand.R_69").position;for(int i=0;i<30;i++)yield return Frame();Assert.That(ai.AttackClipTime,Is.EqualTo(phase));Assert.That(ai.Motor.transform.position,Is.EqualTo(root));Assert.That(skin.bones.Single(b=>b.name=="Hand.R_69").position,Is.EqualTo(hand));Assert.That(ai.ConfirmedHits,Is.Zero);Assert.That(ui.Resume(),Is.True);yield return WaitUntil(()=>ai.State==Subject017State.Caught,600,"Resumed physical contact");Assert.That(ai.ConfirmedHits,Is.EqualTo(1));RecordCombat();
        }
        void PermitOnly(int room){var serialized=new UnityEditor.SerializedObject(ai);serialized.FindProperty("allowedAttackRooms").intValue=1<<(room-301);serialized.ApplyModifiedPropertiesWithoutUndo();}
        IEnumerator NoiseWait(Func<bool> condition,int limit,string label){var anchor=player.transform.position;int frame=0;while(!condition()&&frame++<limit){if(ai.State!=Subject017State.Chase){var target=anchor+Vector3.right*(frame%40<20?.5f:-.5f);var d=target-player.transform.position;d.y=0;player.Move(d.normalized*Mathf.Min(5*Time.deltaTime,d.magnitude)+Vector3.down*2*Time.deltaTime);}yield return Frame();if(frame%120==0)File.WriteAllText(E+"CombatProgress.txt",label+" state="+ai.State+" stage="+ai.Motor.Stage+" root="+ai.Motor.transform.position+" player="+player.transform.position+" reason="+ai.LastAttackIssue);}Assert.That(condition(),Is.True,label+" issue="+ai.LastAttackIssue);}
        IEnumerator EligibleRoom(int room){
            PermitOnly(room);yield return Reach303();yield return Walk(10.5f,8,-.5f,5);
            if(room==302){yield return Walk(2.5f,8,-.5f,5);yield return Walk(2.5f,8,3.2f,5);yield return Walk(2.5f,8,4.8f,5);}
            else if(room==301){yield return Walk(-4.5f,8,-.5f,5);yield return Walk(-4.5f,8,3.2f,5);}
            else{yield return Walk(-5,8,-.5f,5);yield return Walk(-5,8,-5.5f,5);}
            yield return NoiseWait(()=>ai.AttackStarts>0||(!string.IsNullOrEmpty(ai.LastAttackIssue)&&(ai.LastAttackIssue.Contains("obstructed")||ai.LastAttackIssue.Contains("strike-compatible"))),12000,"Real Chase permits Attack in "+room);if(room==302)Assert.That(ai.AttackStarts,Is.EqualTo(1),"Room 302 must reach one legitimate strike at this position");if(ai.AttackStarts==0){RecordCombat();Assert.Ignore("SAFE REJECTION, not an Attack PASS: "+ai.LastAttackIssue);}Assert.That(Subject017PosePlanner.Zone(ai.Motor.transform.position),Is.EqualTo(room));Assert.That(ai.State,Is.EqualTo(Subject017State.Attack));var root=ai.Motor.transform.position;
            yield return WaitUntil(()=>ai.State==Subject017State.Caught||ai.AttackMisses>0||ai.AttackCancels>0,600,"Attack resolves without scene penetration");Assert.That(Vector3.Distance(root,ai.Motor.transform.position),Is.LessThan(.00001f));RecordCombat();
        }
        [UnityTest,Timeout(1200000)]public IEnumerator Actual301AttackEligibilityAndEnvironmentClearance(){yield return EligibleRoom(301);}
        [UnityTest,Timeout(1200000)]public IEnumerator Actual302AttackEligibilityAndEnvironmentClearance(){yield return EligibleRoom(302);}
        [UnityTest,Timeout(1200000)]public IEnumerator Actual304AttackEligibilityAndEnvironmentClearance(){yield return EligibleRoom(304);}
        [UnityTest,Timeout(600000)]public IEnumerator CaughtRetryAndMenuResetWithoutCompetingTerminalOwner(){
            yield return Reach303();yield return WaitUntil(()=>ai.State==Subject017State.Caught,12000,"Genuine contact before Retry");RecordCombat();var previous=ai;Object.FindAnyObjectByType<WatcherGameOverView>().RetryFromBeginning();float deadline=Time.realtimeSinceStartup+15;while((Object.FindAnyObjectByType<Subject017Encounter>()==null||ReferenceEquals(Object.FindAnyObjectByType<Subject017Encounter>(),previous))&&Time.realtimeSinceStartup<deadline)yield return null;yield return null;var fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(fresh,Is.Not.Null);Assert.That(ReferenceEquals(previous,fresh),Is.False);Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.AttackStarts,Is.Zero);Assert.That(fresh.Motor.gameObject.activeSelf,Is.False);Assert.That(Time.timeScale,Is.EqualTo(1));
            ui=Object.FindAnyObjectByType<UIStateManager>();Assert.That(ui.TryPause(),Is.True);var pause=Object.FindAnyObjectByType<PauseSettingsView>();pause.MenuButton.onClick.Invoke();Assert.That(pause.ConfirmationVisible,Is.True);pause.ConfirmMenuButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="MainMenu")yield return null;Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="HospitalLevel")yield return null;yield return null;fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.ConfirmedHits,Is.Zero);Assert.That(Time.timeScale,Is.EqualTo(1));
        }
        IEnumerator Controlled303(Vector3 markerPosition){
            // Controlled combat: one initial player staging, custom spawn marker; activation/perception remain real.
            player.enabled=false;player.transform.position=new Vector3(10.5f,8.03f,2.8f);player.enabled=true;yield return Frame();var marker=new GameObject("10C2E2_ControlledSpawnMarker");marker.transform.position=markerPosition;ai.Configure(ai.Motor,Object.FindAnyObjectByType<Subject017PlayerNoise>(),ai.GetComponent<BoxCollider>(),marker.transform,ui);yield return Walk(10.5f,8,3.2f,3);
        }
        [UnityTest,Timeout(300000)]public IEnumerator ControlledWindupPlayerHidesBehindOriginalWallNoHit(){
            yield return Controlled303(new Vector3(10.5f,8.005f,4.3f));yield return Walk(10.5f,8,1.9f,5);yield return WaitUntil(()=>ai.State==Subject017State.Attack,9000,"Controlled original-wall attack windup");yield return Walk(10.5f,8,.9f,5);yield return Walk(12.2f,8,.9f,5);Assert.That(ai.CanSeePlayerNow(),Is.False);Assert.That(ai.VisionOccluded,Is.True);yield return WaitUntil(()=>ai.AttackMisses>0||ai.AttackCancels>0,600,"Wall hiding rejects hit");Assert.That(ai.ConfirmedHits,Is.Zero);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));RecordCombat();
        }
        [UnityTest,Timeout(300000)]public IEnumerator ControlledBehindAndCorridorCannotInitiateAttack(){
            yield return Controlled303(new Vector3(10.5f,8.005f,5.6f));yield return Walk(9,8,3.2f,5);yield return Walk(9,8,8,5);yield return Walk(10.5f,8,8,5);yield return WaitUntil(()=>ai.State!=Subject017State.Reveal,600,"Reveal complete behind creature");for(int i=0;i<45;i++)yield return Frame();Assert.That(ai.CanSeePlayerNow(),Is.False);Assert.That(ai.AttackStarts,Is.Zero,"Behind-creature case unapproved");
            yield return Walk(9,8,8,5);yield return Walk(9,8,3.2f,5);yield return Walk(10.5f,8,3.2f,5);yield return Walk(10.5f,8,-.5f,5);int beforeCorridor=ai.AttackStarts;yield return WaitUntil(()=>Subject017PosePlanner.Zone(ai.Motor.transform.position)==0&&Vector3.Distance(ai.Motor.transform.position,player.transform.position)<2.2f,6000,"Actual close-overlap corridor rejection");for(int i=0;i<60;i++)yield return Frame();Assert.That(Subject017PosePlanner.Zone(player.transform.position),Is.Zero);Assert.That(ai.AttackStarts,Is.EqualTo(beforeCorridor),"No new Attack in unapproved Corridor");Assert.That(ai.ConfirmedHits,Is.Zero);RecordCombat();
        }
        [UnityTest,Timeout(120000)]public IEnumerator ControlledWatcherOriginalCatchStillOwnsSharedGameOver(){
            // Controlled legacy Watcher validation: one initialization placement; subsequent pursuit/catch are native.
            player.enabled=false;player.transform.position=new Vector3(-3,4.03f,0);player.enabled=true;var watcher=Object.FindAnyObjectByType<WatcherAI>();var agent=watcher.GetComponent<UnityEngine.AI.NavMeshAgent>();Assert.That(agent.Warp(new Vector3(-9,4.013f,0)),Is.True);watcher.transform.rotation=Quaternion.Euler(0,90,0);Assert.That(watcher.TryActivate(),Is.True);
            int frames=0;while(watcher.State!=WatcherState.Caught&&frames++<1800)yield return Frame();Assert.That(watcher.State,Is.EqualTo(WatcherState.Caught));Assert.That(ui.State,Is.EqualTo(UIState.GameOver));Assert.That(Object.FindAnyObjectByType<WatcherGameOverView>().PresentedCatchCount,Is.EqualTo(1));Assert.That(ai.State,Is.EqualTo(Subject017State.Dormant));Assert.That(ai.AttackStarts,Is.Zero);File.WriteAllText(E+"WatcherOriginalCatch.txt","PASS controlled initial placement, native Watcher Chase->Caught and original shared GameOver owner once; Subject017 remains Dormant");
        }
    }
}
#endif
