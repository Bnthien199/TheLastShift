using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using TheLastShift.UI;
using TheLastShift.Inventory;
using TheLastShift.Progression;
using TheLastShift.Interaction;
namespace TheLastShift.Tests
{
 public sealed class Ending07CPlayTests
 {
  LevelCompletionView view; PlayerInventory inventory;
  [UnitySetUp]public IEnumerator Fresh(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;view=Object.FindAnyObjectByType<LevelCompletionView>();inventory=Object.FindAnyObjectByType<PlayerInventory>();}
  [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");}
  IEnumerator Exit()
  {
   // Isolated fixture: pickup API, then real door motor and authoritative ExitReady event.
   Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inventory),Is.True);
   Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inventory),Is.True);
   float end=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<end)yield return null;Assert.That(view.IsCompleted,Is.True);
  }
  [UnityTest]public IEnumerator LockedExitCannotStartOrReplayEnding()
  {Assert.That(view.Sequence,Is.Not.Null);Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inventory),Is.False);yield return null;Assert.That(view.Sequence.Begin(),Is.False);view.Sequence.Replay();view.Sequence.SkipToCredits();Assert.That(view.Sequence.Phase,Is.EqualTo(EndingPhase.Dormant));Assert.That(view.Sequence.StartCount,Is.Zero);Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().ExitReady,Is.False);}
  [UnityTest]public IEnumerator ValidExitOwnsOneSequenceAndUnscaledClockAdvances()
  {yield return Exit();var s=view.Sequence;Assert.That(Object.FindObjectsByType<EchoEndingSequence>(FindObjectsInactive.Include).Length,Is.EqualTo(1));Assert.That(s.Phase,Is.EqualTo(EndingPhase.Exit));Assert.That(Time.timeScale,Is.Zero);float before=s.Elapsed;yield return new WaitForSecondsRealtime(.3f);Assert.That(s.Elapsed,Is.GreaterThan(before+.15f));Assert.That(s.Begin(),Is.False);Assert.That(s.StartCount,Is.EqualTo(1));Assert.That(Object.FindAnyObjectByType<UIStateManager>().HandleCancel(),Is.False);Assert.That(inventory.HasItem("escape_key"),Is.True);}
  [UnityTest]public IEnumerator AllPhasesCreditsSkipReplayAndCameraOwnershipAreSafe()
  {
   yield return Exit();var s=view.Sequence;var cam=Camera.main;var player=inventory.transform;Vector3 root=player.position,original=cam.transform.position;Quaternion rot=cam.transform.rotation;int items=inventory.Items.Count;
   s.Advance(13-s.Elapsed);Assert.That(s.Phase,Is.EqualTo(EndingPhase.Revelation));Assert.That(s.DisplayedBody,Does.Contain("14/08/2014"));s.Advance(20);Assert.That(s.DisplayedBody,Does.Contain("MINH").And.Contain("KHÔNG XÁC NHẬN"));
   s.Advance(6);Assert.That(s.Phase,Is.EqualTo(EndingPhase.MemoryLoop));Assert.That(s.DisplayedBody,Does.Contain("128").And.Contain("ECHO-017"));s.Advance(9);yield return null;Assert.That(s.CameraOverridden,Is.True);Assert.That(player.position,Is.EqualTo(root));
   s.SkipButton.onClick.Invoke();Assert.That(s.Phase,Is.EqualTo(EndingPhase.Credits));Assert.That(s.CameraOverridden,Is.False);Assert.That(Vector3.Distance(cam.transform.position,original),Is.LessThan(.001));Assert.That(Quaternion.Angle(cam.transform.rotation,rot),Is.LessThan(.01));Assert.That(view.MenuButton.gameObject.activeInHierarchy,Is.True);Assert.That(s.DisplayedBody,Does.Contain("Cù Đức Khoa"));
   for(int i=0;i<3;i++){s.ReplayButton.onClick.Invoke();Assert.That(s.Phase,Is.EqualTo(EndingPhase.Exit));s.Advance(57);Assert.That(s.Phase,Is.EqualTo(EndingPhase.FinalTitle));s.Advance(15);Assert.That(s.Phase,Is.EqualTo(EndingPhase.Credits));}
   Assert.That(s.ReplayCount,Is.EqualTo(3));Assert.That(s.StartCount,Is.EqualTo(1));Assert.That(inventory.Items.Count,Is.EqualTo(items));Assert.That(Time.timeScale,Is.Zero);var ui=Object.FindAnyObjectByType<UIStateManager>();Assert.That(ui.TryOpenGameOver(view.Root)||ui.TryOpenInventory()||ui.CloseOverlay(),Is.False);Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));
  }
  [UnityTest]public IEnumerator GameOverCannotStartCinematicAndCannotBeReplaced()
  {var ui=Object.FindAnyObjectByType<UIStateManager>();var g=ui.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="GameOverRoot").gameObject;Assert.That(ui.TryOpenGameOver(g),Is.True);Assert.That(view.Sequence.Begin(),Is.False);view.Sequence.Advance(90);yield return null;Assert.That(view.IsCompleted,Is.False);Assert.That(view.Sequence.Phase,Is.EqualTo(EndingPhase.Dormant));Assert.That(ui.State,Is.EqualTo(UIState.GameOver));}
  [UnityTest]public IEnumerator EscapeInputSkipsToCreditsWithoutResumingGameplay()
  {yield return Exit();view.Sequence.Advance(24);var oldBackground=UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior;UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();try{yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));yield return null;yield return null;Assert.That(view.Sequence.Phase,Is.EqualTo(EndingPhase.Credits));Assert.That(Time.timeScale,Is.Zero);Assert.That(Object.FindAnyObjectByType<UIStateManager>().State,Is.EqualTo(UIState.Completion));}finally{UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior=oldBackground;}}
  [UnityTest]public IEnumerator CreditsMenuLoadsOnceAndActualStartCreatesFreshWorld()
  {
   yield return Exit();view.Sequence.SkipToCredits();int count=0;UnityEngine.Events.UnityAction<Scene,LoadSceneMode> loaded=(s,m)=>{if(s.name=="MainMenu")count++;};SceneManager.sceneLoaded+=loaded;
   try{view.MenuButton.onClick.Invoke();view.MenuButton.onClick.Invoke();float end=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<end)yield return null;yield return null;Assert.That(count,Is.EqualTo(1));Assert.That(Time.timeScale,Is.EqualTo(1));var m=Object.FindAnyObjectByType<MainMenuView>();Assert.That(m,Is.Not.Null);m.StartButton.onClick.Invoke();end=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!="HospitalLevel"&&Time.realtimeSinceStartup<end)yield return null;yield return null;Assert.That(Object.FindAnyObjectByType<PlayerInventory>().Items,Is.Empty);Assert.That(Object.FindAnyObjectByType<GameProgressionManager>().ExitReady,Is.False);Assert.That(Object.FindAnyObjectByType<LevelCompletionView>().Sequence.Phase,Is.EqualTo(EndingPhase.Dormant));Assert.That(Time.timeScale,Is.EqualTo(1));}finally{SceneManager.sceneLoaded-=loaded;}
  }
 }
}

