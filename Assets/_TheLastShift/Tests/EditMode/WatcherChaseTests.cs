using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.AI;
using TheLastShift.UI;
using TheLastShift.Player;
namespace TheLastShift.Tests
{
    public sealed class WatcherChaseTests
    {
        private GameObject root,playerRoot,props;private WatcherAI ai;private WatcherPerception sight;private CharacterController player;private NavMeshAgent agent;
        private static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value){var so=new SerializedObject(obj);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
        [SetUp]public void Setup()
        {
            root=new GameObject("PursuitFixture");root.transform.position=new Vector3(3000,4,3000);agent=root.AddComponent<NavMeshAgent>();ai=root.AddComponent<WatcherAI>();sight=root.AddComponent<WatcherPerception>();var eye=new GameObject("Eyes");eye.transform.SetParent(root.transform,false);eye.transform.localPosition=Vector3.up*2.02f;
            playerRoot=new GameObject("PlayerTarget");playerRoot.transform.position=root.transform.position+Vector3.forward*4;player=playerRoot.AddComponent<CharacterController>();player.height=1.8f;player.radius=.3f;player.center=Vector3.up*.9f;props=new GameObject("Props");
            Ref(sight,"detectionOrigin",eye.transform);Ref(sight,"player",player);Ref(ai,"agent",agent);Ref(ai,"perception",sight);Physics.SyncTransforms();
        }
        [TearDown]public void Cleanup(){UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(playerRoot);UnityEngine.Object.DestroyImmediate(props);Physics.SyncTransforms();}
        private void Chase(){ai.TryActivate();ai.Tick(.8f);Assert.That(ai.State,Is.EqualTo(WatcherState.Alert));ai.Tick(.81f);Assert.That(ai.State,Is.EqualTo(WatcherState.Chase));}
        private void Wall(){var w=new GameObject("BlockingClosedDoor");w.transform.SetParent(props.transform);w.transform.position=root.transform.position+new Vector3(0,1.2f,.45f);w.AddComponent<BoxCollider>().size=new Vector3(2,3,.12f);Physics.SyncTransforms();}
        [Test]public void AlertToChase_IsExplicitAndBelowPlayerSprintSpeed(){Chase();Assert.That(agent.speed,Is.EqualTo(4.3f).Within(.001));Assert.That(agent.speed,Is.LessThan(5));}
        [Test]public void ObservedPosition_IsPlayerGroundPosition(){Chase();Assert.That(Vector3.Distance(ai.LastKnownPosition,player.transform.position),Is.LessThan(.001));Assert.That(ai.LastKnownPosition.y,Is.EqualTo(4));}
        [Test]public void HiddenMovement_DoesNotUpdateLastKnownOrSearchCenter(){Chase();var last=ai.LastKnownPosition;playerRoot.transform.position+=Vector3.right*30;Physics.SyncTransforms();ai.Tick(.1f);Assert.That(ai.State,Is.EqualTo(WatcherState.Search));for(int i=0;i<3;i++)ai.Tick(.3f);Assert.That(ai.LastKnownPosition,Is.EqualTo(last));}
        [Test]public void VisibleMovement_UpdatesLastKnownBeforeNavigationDecision(){Chase();playerRoot.transform.position+=Vector3.forward;Physics.SyncTransforms();ai.Tick(.11f);Assert.That(ai.LastKnownPosition,Is.EqualTo(player.transform.position));}
        [Test]public void UnreachablePursuit_EntersBoundedSearchThenReturnsToPatrol(){Chase();playerRoot.SetActive(false);ai.Tick(.1f);Assert.That(ai.State,Is.EqualTo(WatcherState.Search));for(int i=0;i<6;i++)ai.Tick(1);Assert.That(ai.State,Is.EqualTo(WatcherState.Patrol));Assert.That(agent.speed,Is.EqualTo(1.9f).Within(.001));}
        [Test]public void VisibleButUnreachableTarget_DoesNotCauseSearchChaseOscillation(){Chase();ai.Tick(.1f);Assert.That(ai.State,Is.EqualTo(WatcherState.Search));for(int i=0;i<5;i++){ai.Tick(.2f);Assert.That(ai.State,Is.EqualTo(WatcherState.Search));}}
        [Test]public void Caught_RequiresActiveChase(){playerRoot.transform.position=root.transform.position+Vector3.forward*.9f;Physics.SyncTransforms();Assert.That(ai.TryCatch(),Is.False);ai.TryActivate();Assert.That(ai.TryCatch(),Is.False);ai.Tick(.8f);Assert.That(ai.State,Is.EqualTo(WatcherState.Alert));Assert.That(ai.TryCatch(),Is.False);ai.Tick(.81f);Assert.That(ai.TryCatch(),Is.True);Assert.That(ai.State,Is.EqualTo(WatcherState.Caught));}
        [Test]public void Caught_RejectsDistanceOutsideConfiguredRadius(){Chase();playerRoot.transform.position=root.transform.position+Vector3.forward*1.5f;Physics.SyncTransforms();Assert.That(ai.TryCatch(),Is.False);Assert.That(ai.State,Is.EqualTo(WatcherState.Chase));}
        [Test]public void ClosedDoor_BlocksCaughtEvenInsideRadius(){Chase();playerRoot.transform.position=root.transform.position+Vector3.forward*.9f;Wall();Assert.That(sight.CanCatch(1.3f),Is.False);Assert.That(ai.TryCatch(),Is.False);}
        [Test]public void SeparateFloor_BlocksCaughtDespiteSameXZ(){Chase();playerRoot.transform.position=root.transform.position+Vector3.up*4;Physics.SyncTransforms();Assert.That(ai.TryCatch(),Is.False);}
        [Test]public void Caught_IsTerminalAndPublishesOnlyOnce(){Chase();playerRoot.transform.position=root.transform.position+Vector3.forward*.9f;Physics.SyncTransforms();int events=0;ai.Caught+=()=>events++;Assert.That(ai.TryCatch(),Is.True);Assert.That(ai.TryCatch(),Is.False);for(int i=0;i<12;i++)ai.Tick(1);Assert.That(ai.State,Is.EqualTo(WatcherState.Caught));Assert.That(ai.TryActivate(),Is.False);Assert.That(events,Is.EqualTo(1));}
        [Test]public void MissingTarget_CannotCatch(){Chase();Ref(sight,"player",null);Assert.That(ai.TryCatch(),Is.False);}
        [TestCase(UIState.Gameplay)][TestCase(UIState.Inventory)][TestCase(UIState.Inspect)][TestCase(UIState.Puzzle)]
        public void GameOver_TakesOverAnyOverlayAndCannotBeDismissed(UIState previous)
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
            try{var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();var ui=all.Select(t=>t.GetComponent<UIStateManager>()).Single(c=>c!=null);var fps=all.Select(t=>t.GetComponent<FirstPersonController>()).Single(c=>c!=null);
                if(previous==UIState.Inventory)Assert.That(ui.TryOpenInventory(),Is.True);
                if(previous==UIState.Inspect)Assert.That(ui.TryOpenInspect(AssetDatabase.LoadAssetAtPath<TheLastShift.Inspect.DocumentDefinition>("Assets/_TheLastShift/Settings/Documents/patient_echo_017.asset")),Is.True);
                if(previous==UIState.Puzzle)Assert.That(ui.TryOpenPuzzle(all.Single(t=>t.name=="PuzzleRoot").gameObject),Is.True);
                var over=all.Single(t=>t.name=="GameOverRoot").gameObject;Assert.That(ui.TryOpenGameOver(over),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.GameOver));Assert.That(over.activeSelf,Is.True);
                Assert.That(fps.GameplayInputEnabled,Is.False);Assert.That(fps.GetComponent<TheLastShift.Interaction.PlayerInteraction>().enabled,Is.False);Assert.That(fps.GetComponent<FlashlightController>().enabled,Is.False);
                Assert.That(ui.HandleCancel(),Is.False);Assert.That(ui.HandleTab(),Is.False);Assert.That(ui.CloseOverlay(),Is.False);Assert.That(ui.TryOpenInventory(),Is.False);Assert.That(ui.TryOpenGameOver(over),Is.False);
                var view=ui.GetComponent<WatcherGameOverView>();Assert.That(view.RetryBuildIndex,Is.EqualTo(1));Assert.That(view.MenuBuildIndex,Is.EqualTo(0));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}