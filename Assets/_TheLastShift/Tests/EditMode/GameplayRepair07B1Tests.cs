using System.Linq;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.UI;
using TheLastShift.Environment;
using TheLastShift.AI;
namespace TheLastShift.Tests
{
 public sealed class GameplayRepair07B1Tests
 {
  Scene scene; Transform[] all; UIStateManager ui;
  [SetUp] public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();ui=all.Select(t=>t.GetComponent<UIStateManager>()).Single(x=>x!=null);}
  [TearDown] public void Close(){EditorSceneManager.ClosePreviewScene(scene);}
  GameObject Root(){var g=new GameObject("CompletionTestRoot");g.transform.SetParent(ui.transform,false);g.SetActive(false);return g;}
  [Test] public void CompletionHasDistinctTerminalStateAndBlocksAllInput(){var g=Root();Assert.That(ui.TryOpenCompletion(g),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Completion));Assert.That(ui.IsTerminal,Is.True);Assert.That(ui.HandleTab()||ui.HandleCancel()||ui.CloseOverlay()||ui.TryOpenInventory(),Is.False);Assert.That(all.Select(t=>t.GetComponent<TheLastShift.Interaction.PlayerInteraction>()).Single(x=>x!=null).enabled,Is.False);Assert.That(all.Select(t=>t.GetComponent<TheLastShift.Player.FlashlightController>()).Single(x=>x!=null).enabled,Is.False);}
  [Test] public void CompletionIsIdempotentAndCannotBecomeGameOver(){var g=Root();Assert.That(ui.TryOpenCompletion(g),Is.True);Assert.That(ui.TryOpenCompletion(g),Is.False);Assert.That(ui.TryOpenGameOver(g),Is.False);Assert.That(ui.State,Is.EqualTo(UIState.Completion));}
  [Test] public void CaughtCannotBecomeSuccessfulCompletion(){var g=Root();Assert.That(ui.TryOpenGameOver(g),Is.True);Assert.That(ui.TryOpenCompletion(g),Is.False);Assert.That(ui.State,Is.EqualTo(UIState.GameOver));}
  [Test] public void InvalidCompletionRootDoesNotSuspendGameplay(){Assert.That(ui.TryOpenCompletion(null),Is.False);Assert.That(ui.TryOpenCompletion(ui.gameObject),Is.False);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));}
  [Test] public void CompletionClosesAnExistingInventoryOverlay(){Assert.That(ui.TryOpenInventory(),Is.True);Assert.That(ui.TryOpenCompletion(Root()),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Completion));}
  [Test] public void AllSevenCorridorCircuitsHaveVisiblePoweredDiffusers(){var lc=all.Select(t=>t.GetComponent<LightingStateController>()).Single(x=>x!=null);var c=new SerializedObject(lc).FindProperty("circuits");for(int i=0;i<7;i++){var a=c.GetArrayElementAtIndex(i);var r=a.FindPropertyRelative("diffuser").objectReferenceValue as Renderer;Assert.That(r,Is.Not.Null);Assert.That(r.sharedMaterial.IsKeywordEnabled("_EMISSION"),Is.True);Assert.That(a.FindPropertyRelative("poweredIntensity").floatValue/a.FindPropertyRelative("emergencyIntensity").floatValue,Is.GreaterThan(50));}Assert.That(c.arraySize,Is.EqualTo(30));}
  [Test] public void CompletionReferencesMenuAndFreshSceneResetAreValid(){var c=all.Select(t=>t.GetComponent<LevelCompletionView>()).Single(x=>x!=null);Assert.That(c.IsCompleted||c.IsLoading,Is.False);Assert.That(c.MenuBuildIndex,Is.GreaterThanOrEqualTo(0));var s=new SerializedObject(c);foreach(string n in new[]{"progression","uiState","overlayParent","font"})Assert.That(s.FindProperty(n).objectReferenceValue,Is.Not.Null,n);Assert.That(all.Select(t=>t.GetComponent<TheLastShift.Progression.GameProgressionManager>()).Single(x=>x!=null).ExitReady,Is.False);}
  [Test] public void ConservativeBalancePreservesEscapeSpeedAndDetectionLimits(){var ai=all.Select(t=>t.GetComponent<WatcherAI>()).Single(x=>x!=null);var a=new SerializedObject(ai);Assert.That(a.FindProperty("searchDuration").floatValue,Is.EqualTo(8));Assert.That(a.FindProperty("chaseSpeed").floatValue,Is.EqualTo(4.3f).Within(.001));Assert.That(a.FindProperty("chaseSpeed").floatValue,Is.LessThan(5f),"player sprint (5 m/s) must still outrun the Watcher");Assert.That(a.FindProperty("alertReactionSeconds").floatValue,Is.EqualTo(.8f).Within(.001));var sight=ai.GetComponent<WatcherPerception>();Assert.That(sight.Range,Is.EqualTo(11));Assert.That(sight.HorizontalFov,Is.EqualTo(95));Assert.That(new SerializedObject(sight).FindProperty("confirmationSeconds").floatValue,Is.EqualTo(.7f).Within(.001));var f=all.Select(t=>t.GetComponent<TheLastShift.Player.FlashlightController>()).Single(x=>x!=null);Assert.That(new SerializedObject(f).FindProperty("intensity").floatValue,Is.EqualTo(7.5f));}
  [Test] public void WatcherLogicAndAnimationRemainAtRecoverable07ABaseline(){foreach(string p in new[]{"Scripts/AI/WatcherAI.cs","Scripts/AI/WatcherPerception.cs","Scripts/AI/WatcherVisualAnimator.cs"}){string a="Assets/_TheLastShift/"+p;string b="Assets/_TheLastShift/Documentation/Validation/Prompt07B1/Backup/"+a.Replace('/','_')+".txt";Assert.That(File.ReadAllBytes(a),Is.EqualTo(File.ReadAllBytes(b)),p);}}
 }
}

