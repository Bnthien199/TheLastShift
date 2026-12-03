using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.AI;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
    public sealed class WatcherFoundationTests
    {
        private GameObject root,playerRoot,progressRoot;
        private WatcherAI ai;private WatcherPerception perception;private CharacterController player;private GameProgressionManager progress;private WatcherRevealTrigger trigger;
        private static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value){var s=new SerializedObject(obj);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
        private static void Invoke(object obj,string method)=>obj.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
        [SetUp]public void Setup()
        {
            root=new GameObject("WatcherFixture");root.transform.position=new Vector3(2000,4,2000);
            var agent=root.AddComponent<NavMeshAgent>();ai=root.AddComponent<WatcherAI>();perception=root.AddComponent<WatcherPerception>();
            var eye=new GameObject("Eye");eye.transform.SetParent(root.transform,false);eye.transform.localPosition=new Vector3(0,2.02f,.13f);
            Ref(perception,"detectionOrigin",eye.transform);Ref(ai,"agent",agent);Ref(ai,"perception",perception);
            playerRoot=new GameObject("TargetPlayer");playerRoot.transform.position=root.transform.position+Vector3.forward*4;player=playerRoot.AddComponent<CharacterController>();player.height=1.8f;player.radius=.3f;player.center=Vector3.up*.9f;Ref(perception,"player",player);
            progressRoot=new GameObject("ProgressFixture");progress=progressRoot.AddComponent<GameProgressionManager>();
            var reveal=new GameObject("Reveal");reveal.transform.SetParent(root.transform,false);trigger=reveal.AddComponent<WatcherRevealTrigger>();reveal.GetComponent<BoxCollider>().isTrigger=true;
            Ref(trigger,"progression",progress);Ref(trigger,"player",player);Ref(trigger,"watcher",ai);Invoke(trigger,"OnEnable");Physics.SyncTransforms();
        }
        [TearDown]public void TearDown(){Invoke(trigger,"OnDisable");UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(playerRoot);UnityEngine.Object.DestroyImmediate(progressRoot);Physics.SyncTransforms();}
        [Test]public void DormantStartup_DoesNotRequestMovementOrPerception(){Assert.That(ai.State,Is.EqualTo(WatcherState.Dormant));ai.Tick(1);Assert.That(ai.DestinationRequests,Is.Zero);Assert.That(perception.HasLineOfSight,Is.False);}
        [Test]public void Activation_IsOneTime_AndSixApprovedStatesExist(){int n=0;ai.StateChanged+=_=>n++;Assert.That(ai.TryActivate(),Is.True);Assert.That(ai.TryActivate(),Is.False);Assert.That(ai.State,Is.EqualTo(WatcherState.Patrol));Assert.That(n,Is.EqualTo(1));Assert.That(Enum.GetValues(typeof(WatcherState)).Length,Is.EqualTo(6));}
        [Test]public void Reveal_RequiresPowerWhileInside(){Assert.That(trigger.ObserveEntry(player),Is.False);Assert.That(ai.State,Is.EqualTo(WatcherState.Dormant));progress.SetFlag(GameProgressionManager.PowerRestored);Assert.That(ai.State,Is.EqualTo(WatcherState.Patrol));Assert.That(trigger.ObserveEntry(player),Is.False);}
        [Test]public void PowerAlone_DoesNotActivateWithoutRoomEntry(){progress.SetFlag(GameProgressionManager.PowerRestored);Assert.That(ai.State,Is.EqualTo(WatcherState.Dormant));Assert.That(trigger.ObserveEntry(player),Is.True);Assert.That(trigger.HasActivated,Is.True);}
        [Test]public void ExitedUnpoweredRoom_WaitsForNextRealEntry(){trigger.ObserveEntry(player);trigger.ObserveExit(player);progress.SetFlag(GameProgressionManager.PowerRestored);Assert.That(ai.State,Is.EqualTo(WatcherState.Dormant));Assert.That(trigger.ObserveEntry(player),Is.True);}
        [Test]public void Reveal_RejectsNonPlayerCollider(){var box=progressRoot.AddComponent<BoxCollider>();progress.SetFlag(GameProgressionManager.PowerRestored);Assert.That(trigger.ObserveEntry(box),Is.False);Assert.That(ai.State,Is.EqualTo(WatcherState.Dormant));}
        [Test]public void Perception_InRangeForwardRequiresConfirmation(){Vector3 point;Assert.That(perception.CanSeePlayer(out point),Is.True);Assert.That(perception.Observe(.35f),Is.False);Assert.That(perception.Observe(.36f),Is.True);Assert.That(point.y,Is.GreaterThan(player.transform.position.y+1));}
        [TestCase(0,-4)][TestCase(4,1)][TestCase(0,12)]
        public void Perception_RejectsOutsideFovOrRange(float x,float z){playerRoot.transform.position=root.transform.position+new Vector3(x,0,z);Physics.SyncTransforms();Vector3 point;Assert.That(perception.CanSeePlayer(out point),Is.False);Assert.That(perception.Observe(1),Is.False);}
        [Test]public void SolidWallOrClosedDoor_BlocksSight()
        {
            var wall=new GameObject("ClosedDoor");wall.transform.SetParent(progressRoot.transform);wall.transform.position=root.transform.position+new Vector3(0,1.4f,2);wall.AddComponent<BoxCollider>().size=new Vector3(2,3,.15f);Physics.SyncTransforms();Vector3 point;Assert.That(perception.CanSeePlayer(out point),Is.False);
            wall.SetActive(false);Physics.SyncTransforms();Assert.That(perception.CanSeePlayer(out point),Is.True);
        }
        [Test]public void Floor_BlocksCrossFloorDetection()
        {
            playerRoot.transform.position=root.transform.position+new Vector3(0,-4,4);var floor=new GameObject("CeilingFloor");floor.transform.SetParent(progressRoot.transform);floor.transform.position=root.transform.position+new Vector3(0,-.1f,2);floor.AddComponent<BoxCollider>().size=new Vector3(10,.2f,10);Physics.SyncTransforms();Vector3 point;Assert.That(perception.CanSeePlayer(out point),Is.False);
        }
        [Test]public void InterruptedSight_ResetsConfirmation(){Assert.That(perception.Observe(.4f),Is.False);playerRoot.SetActive(false);Assert.That(perception.Observe(.4f),Is.False);playerRoot.SetActive(true);Physics.SyncTransforms();Assert.That(perception.Observe(.4f),Is.False);}
        [Test]public void MissingPlayer_IsSafe(){Ref(perception,"player",null);Vector3 point;Assert.That(perception.CanSeePlayer(out point),Is.False);Assert.That(perception.Observe(1),Is.False);}
        [Test]public void ConfirmedSight_EntersAlert_ThenChaseSearchReturnsToPatrol(){ai.TryActivate();ai.Tick(.8f);Assert.That(ai.State,Is.EqualTo(WatcherState.Alert));Assert.That(ai.DestinationRequests,Is.Zero);playerRoot.SetActive(false);ai.Tick(1);Assert.That(ai.State,Is.EqualTo(WatcherState.Chase));ai.Tick(1);Assert.That(ai.State,Is.EqualTo(WatcherState.Search));for(int i=0;i<6;i++)ai.Tick(1);Assert.That(ai.State,Is.EqualTo(WatcherState.Patrol));}
        [Test]public void InvalidNavigation_RetriesWithoutDestinationSpamOrInfiniteLoop(){Ref(ai,"perception",null);ai.TryActivate();LogAssert.Expect(LogType.Warning,new Regex("Watcher: Agent"));ai.Tick(.1f);for(int i=0;i<20;i++)ai.Tick(.1f);Assert.That(ai.DestinationRequests,Is.Zero);Assert.That(ai.LastNavigationIssue,Is.Not.Empty);Vector3 p;Assert.That(ai.TryGetWaypoint(0,out p),Is.False);}
        [Test]public void SerializedPatrolList_AdvancesCyclicallyWithoutChildOrder(){var a=new GameObject("LastChildFirstWaypoint");a.transform.SetParent(root.transform);var b=new GameObject("FirstChildSecondWaypoint");b.transform.SetParent(root.transform);var s=new SerializedObject(ai);var points=s.FindProperty("waypoints");points.arraySize=2;points.GetArrayElementAtIndex(0).objectReferenceValue=a.transform;points.GetArrayElementAtIndex(1).objectReferenceValue=b.transform;s.ApplyModifiedPropertiesWithoutUndo();Invoke(ai,"AdvanceIndex");Assert.That(ai.WaypointIndex,Is.EqualTo(1));Invoke(ai,"AdvanceIndex");Assert.That(ai.WaypointIndex,Is.Zero);}
        [Test]public void SavedScene_HasOneHarmlessWatcherSixPointsAndBakedFloorTwoData()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Prefabs/Enemies/TheWatcher.prefab");Assert.That(prefab,Is.Not.Null);Assert.That(prefab.GetComponent<WatcherAI>(),Is.Not.Null);Assert.That(prefab.GetComponent<NavMeshAgent>().radius,Is.EqualTo(.32f).Within(.001));Assert.That(prefab.GetComponentsInChildren<Rigidbody>().Length,Is.Zero);Assert.That(prefab.GetComponentsInChildren<Collider>().Length,Is.Zero);
            Assert.That(AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/_TheLastShift/Settings/Navigation/WatcherFloor02.asset"),Is.Not.Null);
            var scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
            try{var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();var watchers=all.Select(t=>t.GetComponent<WatcherAI>()).Where(x=>x!=null).ToArray();Assert.That(watchers.Length,Is.EqualTo(1));Assert.That(watchers[0].gameObject.activeInHierarchy,Is.True);var so=new SerializedObject(watchers[0]);var points=so.FindProperty("waypoints");Assert.That(points.arraySize,Is.EqualTo(6));for(int i=0;i<points.arraySize;i++){var p=(Transform)points.GetArrayElementAtIndex(i).objectReferenceValue;Assert.That(p,Is.Not.Null);Assert.That(p.position.y,Is.InRange(3.95f,4.15f));Assert.That(p.position.x,Is.LessThanOrEqualTo(8));}var reveal=all.Select(t=>t.GetComponent<WatcherRevealTrigger>()).Single(x=>x!=null);Assert.That(reveal.GetComponent<BoxCollider>().isTrigger,Is.True);Assert.That(reveal.transform.position.x,Is.EqualTo(-5.5f));Assert.That(reveal.transform.position.z,Is.EqualTo(4.5f));}
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}