using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using TheLastShift.UI;
using TheLastShift.AI;
using TheLastShift.Environment;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
namespace TheLastShift.Tests
{
 public sealed class AudioLifecycle08APlayTests
 {
  const string Hospital="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  [UnitySetUp]public IEnumerator Fresh(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital);yield return null;}
  [UnityTearDown]public IEnumerator Reset(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital);}
  [UnityTest]public IEnumerator ValidCompletionStopsGameplayOwnersAcrossSkipReplay()
  {
   var env=Object.FindAnyObjectByType<EnvironmentAudioController>();var movement=Object.FindAnyObjectByType<WatcherAudioController>();var inv=Object.FindAnyObjectByType<PlayerInventory>();var view=Object.FindAnyObjectByType<LevelCompletionView>();
   Assert.That(env.enabled&&movement.enabled,Is.True);Assert.That(env.PlayOptional(null,null),Is.False);
   Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.False);Assert.That(env.enabled&&movement.enabled,Is.True);
   Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inv),Is.True);Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.True);
   float end=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<end)yield return null;Assert.That(view.IsCompleted,Is.True);
   Assert.That(env.enabled||movement.enabled,Is.False);Assert.That(Object.FindObjectsByType<AudioSource>().All(a=>!a.isPlaying),Is.True);int requests=movement.RequestedFootsteps;yield return new WaitForSecondsRealtime(.2f);Assert.That(movement.RequestedFootsteps,Is.EqualTo(requests));
   view.Sequence.SkipToCredits();view.Sequence.Replay();view.Sequence.Advance(50);view.Sequence.SkipToCredits();Assert.That(env.enabled||movement.enabled,Is.False);Assert.That(Time.timeScale,Is.Zero);Assert.That(Object.FindObjectsByType<AudioSource>().Length,Is.EqualTo(17));Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));Assert.That(Object.FindObjectsByType<EnvironmentAudioController>().Length,Is.EqualTo(1));
  }
  [UnityTest]public IEnumerator GameOverKeepsOriginalOwnerAndActualRetryResetsAudio()
  {
   var env=Object.FindAnyObjectByType<EnvironmentAudioController>();var movement=Object.FindAnyObjectByType<WatcherAudioController>();var ui=Object.FindAnyObjectByType<UIStateManager>();var over=ui.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="GameOverRoot").gameObject;Assert.That(ui.TryOpenGameOver(over),Is.True);Assert.That(env.enabled&&movement.enabled,Is.True);
   var view=Object.FindAnyObjectByType<WatcherGameOverView>();view.RetryFromBeginning();float end=Time.realtimeSinceStartup+8;while(Object.FindAnyObjectByType<EnvironmentAudioController>()==env&&Time.realtimeSinceStartup<end)yield return null;yield return null;
   Assert.That(Object.FindAnyObjectByType<EnvironmentAudioController>().enabled,Is.True);var fresh=Object.FindAnyObjectByType<WatcherAudioController>();Assert.That(fresh.enabled,Is.True);Assert.That(fresh.RequestedFootsteps,Is.Zero);Assert.That(Object.FindAnyObjectByType<LevelCompletionView>().IsCompleted,Is.False);Assert.That(Object.FindAnyObjectByType<UIStateManager>().State,Is.EqualTo(UIState.Gameplay));Assert.That(Time.timeScale,Is.EqualTo(1));
  }
 }
}
