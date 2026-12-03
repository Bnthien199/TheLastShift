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
    public sealed class Subject017Encounter10C2D1RegressionPlayTests
    {
        const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10C2D1/Encounter/";
        Subject017Encounter ai;CharacterController player;FirstPersonController fps;PlayerInteraction interaction;UIStateManager ui;Camera camera;RenderTexture target,oldTarget;Mesh mesh;SkinnedMeshRenderer skin;BoxCollider[] boxes;int oldRate;bool oldBackground;float elapsed;int checks;Vector3 previousRoot;bool observedRoot;
        [Serializable]sealed class Cpu{public double[] ms;}readonly List<double> aiCpu=new List<double>();long previousAiTicks;
        readonly List<string> events=new List<string>();
        [UnitySetUp]public IEnumerator Open()
        {
            aiCpu.Clear();previousAiTicks=0;events.Clear();checks=0;elapsed=0;skin=null;observedRoot=false;oldRate=Time.captureFramerate;oldBackground=Application.runInBackground;Time.captureFramerate=60;Time.timeScale=1;Application.runInBackground=true;Directory.CreateDirectory(E);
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
        IEnumerator Frame(){yield return null;if(ai!=null){long now=ai.AITicks;if(now>=previousAiTicks)aiCpu.Add(1000.0*(now-previousAiTicks)/Stopwatch.Frequency);previousAiTicks=now;}elapsed+=Time.deltaTime;CheckSkin();}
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
        [UnityTest,Timeout(600000)]public IEnumerator MovingNoiseDuringPortalIsDeferredAndInvalidFloorTargetIsRejected()
        {
            yield return Reach303();int frames=0;while(ai.Motor.Stage!=Subject017Floor3Motor.MotionStage.Crossing&&frames++<6000)yield return Frame();Assert.That(ai.Motor.Stage,Is.EqualTo(Subject017Floor3Motor.MotionStage.Crossing));
            for(int i=0;i<90&&ai.HeardEvents==0;i++){player.Move(Vector3.right*(i%2==0?1:-1)*5*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();}Assert.That(ai.HeardEvents,Is.EqualTo(1));Assert.That(ai.State,Is.EqualTo(Subject017State.Investigate));var first=ai.InvestigationGoal;
            for(int i=0;i<180&&ai.HeardEvents<2;i++){var d=i<18?Vector3.left:(i%2==0?Vector3.right:Vector3.left);player.Move(d*5*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();}Assert.That(ai.HeardEvents,Is.GreaterThanOrEqualTo(2));Assert.That(Vector3.Distance(first,ai.InvestigationGoal),Is.GreaterThan(.2f));Assert.That(ai.Route.DeferredTargets,Is.GreaterThanOrEqualTo(2));
            Assert.That(ai.Route.SetGoal(new Vector3(5,4,0)),Is.False);Assert.That(ai.Route.LastRejectedGoal,Is.Not.Empty);Assert.That(ai.Route.Failure,Is.Null,"Rejecting an invalid target must preserve the valid active route");
            frames=0;while(ai.State!=Subject017State.Search&&frames++<12000)yield return Frame();Assert.That(ai.State,Is.EqualTo(Subject017State.Search));Assert.That(ai.Route.CompletedPortals,Is.GreaterThanOrEqualTo(2));Assert.That(ai.RevealCount,Is.EqualTo(1));
            File.WriteAllText(E+"DynamicNoise.txt","PASS actual CC movement after legitimate reveal; noise target moved while crossing, exit/re-entry completed before investigation arrival. heard="+ai.HeardEvents+" deferred="+ai.Route.DeferredTargets+" portals="+ai.Route.CompletedPortals+" skinChecks="+checks+" invalidFloorTargetRejected="+ai.Route.LastRejectedGoal);
        }
        [UnityTest,Timeout(120000)]public IEnumerator CreditsKeepTeamAudioAndCharacterAttributionWithinPanel()
        {
            var inv=Object.FindAnyObjectByType<TheLastShift.Inventory.PlayerInventory>();Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inv),Is.True);
            Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.True);var view=Object.FindAnyObjectByType<LevelCompletionView>();float end=Time.realtimeSinceStartup+8;while(!view.IsCompleted&&Time.realtimeSinceStartup<end)yield return null;Assert.That(view.IsCompleted,Is.True);view.Sequence.SkipToCredits();yield return null;Canvas.ForceUpdateCanvases();
            var body=view.Sequence.GetComponentsInChildren<Text>(true).Single(t=>t.name=="EndingNarrative");Assert.That(body.text,Does.Contain("Cù Đức Khoa").And.Contain("Bùi Ngọc Thiện").And.Contain("Vũ Xuân Trường").And.Contain("Lesser Cyclops Variant Rig — DM-913 — CC BY 4.0").And.Contain("CC0").And.Contain("https://sketchfab.com/3d-models/lesser-cyclops-variant-rig-40d31731af1b46b59addd81ed5750db0").And.Contain("https://creativecommons.org/licenses/by/4.0/"));Assert.That(body.preferredHeight,Is.LessThanOrEqualTo(body.rectTransform.rect.height+.5f),"Credits text clipped");
            File.WriteAllText(E+"CreditsLayout.txt","preferredHeight="+body.preferredHeight+" panelHeight="+body.rectTransform.rect.height+" font="+body.fontSize+" team/audio/character attribution present");
        }
        [UnityTest,Timeout(120000)]public IEnumerator ExistingRetryAndConfirmedMenuCreateFreshDormantEncounter()
        {
            var previous=ai;var root=ui.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="GameOverRoot").gameObject;Assert.That(ui.TryOpenGameOver(root),Is.True);Object.FindAnyObjectByType<WatcherGameOverView>().RetryFromBeginning();float end=Time.realtimeSinceStartup+10;Subject017Encounter fresh=null;
            while(Time.realtimeSinceStartup<end){yield return null;fresh=Object.FindAnyObjectByType<Subject017Encounter>();if(fresh!=null&&!ReferenceEquals(fresh,previous))break;}Assert.That(fresh,Is.Not.Null);Assert.That(ReferenceEquals(fresh,previous),Is.False);Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.RevealCount,Is.Zero);Assert.That(fresh.Motor.gameObject.activeSelf,Is.False);
            ui=Object.FindAnyObjectByType<UIStateManager>();Assert.That(ui.TryPause(),Is.True);var pause=Object.FindAnyObjectByType<PauseSettingsView>();pause.MenuButton.onClick.Invoke();Assert.That(pause.ConfirmationVisible,Is.True);pause.ConfirmMenuButton.onClick.Invoke();end=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<end)yield return null;Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(Time.timeScale,Is.EqualTo(1));
            Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();end=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<end)yield return null;yield return null;fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.RevealCount,Is.Zero);Assert.That(fresh.Motor.gameObject.activeSelf,Is.False);
        }
        [UnityTest,Timeout(1800000)]public IEnumerator PhysicalEntryRevealHearingInvestigationSearchAndRoomPatrol()
        {
            yield return Reach303();for(int i=0;i<300&&ai.State!=Subject017State.Patrol;i++)yield return Frame();Assert.That(ai.RevealCount,Is.EqualTo(1));Assert.That(ai.State,Is.EqualTo(Subject017State.Patrol));
            int before=ai.HeardEvents;var observer=Object.FindAnyObjectByType<Subject017PlayerNoise>();bool walk=false,sprint=false;
            for(int i=0;i<45;i++){player.Move(Vector3.right*(i%2==0?1:-1)*3*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();walk|=observer.Level==Subject017NoiseLevel.Walking;}
            Assert.That(walk,Is.True);Assert.That(ai.HeardEvents,Is.EqualTo(before),"Walking outside hearing radius should not attract");
            for(int i=0;i<60&&ai.HeardEvents==before;i++){player.Move(Vector3.right*(i%2==0?1:-1)*5*Time.deltaTime+Vector3.down*2*Time.deltaTime);yield return Frame();sprint|=observer.Level==Subject017NoiseLevel.Sprinting;}
            Assert.That(sprint,Is.True);Assert.That(ai.HeardEvents,Is.GreaterThan(before),"Actual sprint noise attracts at same position/distance");Assert.That(ai.State,Is.EqualTo(Subject017State.Investigate));
            Assert.That(ui.TryPause(),Is.True);yield return Frame();var root=ai.Motor.transform.position;float age=ai.StateAge;var bone=skin.bones[29].position;for(int i=0;i<20;i++)yield return Frame();Assert.That(ai.Motor.transform.position,Is.EqualTo(root));Assert.That(ai.StateAge,Is.EqualTo(age));Assert.That(skin.bones[29].position,Is.EqualTo(bone));Assert.That(ui.Resume(),Is.True);
            bool searched=false,returned=false;int frames=0;while(frames++<65000&&(ai.VisitedRoomMask!=15||ai.PatrolArrivals<4||!returned))
            {
                yield return Frame();searched|=ai.State==Subject017State.Search;returned|=ai.ReturnedToPatrol>0;
                if(frames%120==0)File.WriteAllText(E+"LiveProgress.txt",ai.State+" roomMask="+ai.VisitedRoomMask+" arrivals="+ai.PatrolArrivals+" root="+ai.Motor.transform.position+" motor="+ai.Motor.Stage+" frame="+frames);
            }
            Assert.That(searched&&returned,Is.True);Assert.That(ai.SearchedLocations,Is.GreaterThan(0));Assert.That(ai.VisitedRoomMask,Is.EqualTo(15));Assert.That(ai.PatrolArrivals,Is.GreaterThanOrEqualTo(4));Assert.That(ai.RevealCount,Is.EqualTo(1));Assert.That(ai.Route.CompletedPortals,Is.GreaterThanOrEqualTo(6));
            Assert.That(Object.FindAnyObjectByType<WatcherAI>().State,Is.EqualTo(WatcherState.Dormant));Assert.That(ai.Motor.MoveWithinZone(new Vector3(5,4,0),true),Is.False);
            File.WriteAllLines(E+"StateTransitions.txt",events);File.WriteAllText(E+"LiveResult.txt","PASS physical player CharacterController route from Reception; real E raycasts/fuses/generator/doors/stairs, no player teleport/inventory injection; reveal once, walking/sprint physical comparison, investigate/search/return and actual room arrivals. skinChecks="+checks+" gameSeconds="+elapsed+" portals="+ai.Route.CompletedPortals+" meanMotorMs="+(1000.0*ai.Motor.MotorTicks/Stopwatch.Frequency/ai.Motor.MotorFrames)+" maxMotorMs="+(1000.0*ai.Motor.MaxMotorTicks/Stopwatch.Frequency)+" meanAIMs="+(1000.0*ai.AITicks/Stopwatch.Frequency/ai.AIFrames)+" maxAIMs="+(1000.0*ai.MaxAITicks/Stopwatch.Frequency));
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;Object.FindAnyObjectByType<MainMenuView>().StartButton.onClick.Invoke();while(SceneManager.GetActiveScene().name!="HospitalLevel")yield return null;yield return null;var fresh=Object.FindAnyObjectByType<Subject017Encounter>();Assert.That(fresh.State,Is.EqualTo(Subject017State.Dormant));Assert.That(fresh.RevealCount,Is.Zero);Assert.That(fresh.Motor.gameObject.activeSelf,Is.False);
        }
    }
}
#endif
