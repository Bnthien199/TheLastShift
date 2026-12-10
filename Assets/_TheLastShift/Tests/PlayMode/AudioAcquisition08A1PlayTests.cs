using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Environment;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
using TheLastShift.Progression;
using TheLastShift.AI;
using TheLastShift.UI;
namespace TheLastShift.Tests
{
 public sealed class AudioAcquisition08A1PlayTests
 {
  [UnitySetUp]public IEnumerator Fresh(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;}
  [UnityTearDown]public IEnumerator Reset(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");}
  static T Find<T>() where T:UnityEngine.Object=>Object.FindAnyObjectByType<T>();
  static void Pickup(string name,PlayerInventory inv){Assert.That(GameObject.Find(name).GetComponent<PickupItem>().TryInteract(inv),Is.True);}
  [UnityTest]public IEnumerator NativePatrolContactsPlayFootstepsAndStationaryWatcherStopsSteps()
  {
   var ai=Find<WatcherAI>();var contact=Find<WatcherContactAnimator>();var movement=Find<WatcherAudioController>();int observed=0;
   System.Action<int,float> onContact=(foot,speed)=>{if(speed>.05f)observed++;};contact.Footfall+=onContact;
   Assert.That(ai.TryActivate(),Is.True);yield return new WaitForSecondsRealtime(5);
   contact.Footfall-=onContact;Assert.That(observed,Is.GreaterThan(0));Assert.That(movement.RequestedFootsteps,Is.EqualTo(observed));Assert.That(movement.PlayedFootsteps,Is.GreaterThan(0));Assert.That(movement.PlayedFootsteps,Is.LessThanOrEqualTo(observed));
   ai.enabled=false;yield return new WaitForSecondsRealtime(.6f);int stopped=movement.RequestedFootsteps;yield return new WaitForSecondsRealtime(.8f);Assert.That(movement.RequestedFootsteps,Is.EqualTo(stopped));
  }
  [UnityTest]public IEnumerator RealInteractionsEmitAuthorizedCuesAndKeepSpatialOwners()
  {
   var env=Find<EnvironmentAudioController>();var inv=Find<PlayerInventory>();var sources=Object.FindObjectsByType<AudioSource>();
   Assert.That(sources.Length,Is.EqualTo(17));Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));Assert.That(sources.Any(s=>s.isPlaying&&s.clip!=null&&s.spatialBlend==0),Is.True);
   Pickup("Pickup_SecurityKeycard_102",inv);Pickup("Pickup_Fuse01_103",inv);Pickup("Pickup_Fuse02_104",inv);
   var fuse=Find<FuseBoxController>();int count=env.PlayedOneShots;Assert.That(fuse.TryInstall("fuse_01",inv),Is.True);Assert.That(fuse.TryInstall("fuse_02",inv),Is.True);Assert.That(env.PlayedOneShots,Is.EqualTo(count+2));
   count=env.PlayedOneShots;Assert.That(Find<GeneratorController>().TryInteract(inv),Is.True);Assert.That(env.PlayedOneShots,Is.EqualTo(count+1));
   var door=GameObject.Find("EngineeringDoor_104").GetComponent<DoorController>();count=env.PlayedOneShots;Assert.That(door.TryInteract(inv),Is.True);Assert.That(env.PlayedOneShots,Is.EqualTo(count+1));for(int i=0;i<120;i++)door.TickMotion(1f/60);Assert.That(door.TryInteract(inv),Is.True);Assert.That(env.PlayedOneShots,Is.EqualTo(count+2));
   Assert.That(Find<KeypadController>().TryInteract(inv),Is.True);var confirm=Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include).Single(b=>b.name=="Confirm");count=env.PlayedOneShots;confirm.onClick.Invoke();Assert.That(env.PlayedOneShots,Is.EqualTo(count+1));
   count=env.PlayedOneShots;Assert.That(Find<KeypadController>().TrySubmit("1408"),Is.True);Assert.That(env.PlayedOneShots,Is.EqualTo(count+1));
   Assert.That(sources.Where(s=>s.spatialBlend>0).All(s=>s.dopplerLevel==0),Is.True);yield return null;
  }
  [UnityTest]public IEnumerator CinematicUsesUnscaledClockAndSkipReplayMenuReleaseAudio()
  {
   var env=Find<EnvironmentAudioController>();var view=Find<LevelCompletionView>();var inv=Find<PlayerInventory>();
   Pickup("Pickup_EscapeKey_205",inv);Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.True);
   float deadline=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<deadline)yield return null;
   Assert.That(view.IsCompleted,Is.True);Assert.That(env.enabled,Is.False);Assert.That(Find<WatcherAudioController>().enabled,Is.False);yield return new WaitForSecondsRealtime(.5f);
   Assert.That(Time.timeScale,Is.Zero);Assert.That(Object.FindObjectsByType<AudioSource>().Count(s=>s.isPlaying),Is.EqualTo(1));
   view.Sequence.Advance(40);yield return null;Assert.That(view.Sequence.Phase,Is.EqualTo(EndingPhase.MemoryLoop));
   view.Sequence.SkipToCredits();yield return null;Assert.That(Object.FindObjectsByType<AudioSource>().All(s=>!s.isPlaying),Is.True);
   Assert.That(view.Sequence.DisplayedBody,Does.Contain("CC0"));Assert.That(view.Sequence.DisplayedBody,Does.Not.Contain("Chưa tích hợp"));
   view.Sequence.Replay();yield return new WaitForSecondsRealtime(.5f);Assert.That(Object.FindObjectsByType<AudioSource>().Count(s=>s.isPlaying),Is.EqualTo(1));Assert.That(Object.FindObjectsByType<AudioSource>().Length,Is.EqualTo(17));
   view.Sequence.SkipToCredits();yield return null;view.ReturnToMenu();deadline=Time.realtimeSinceStartup+8;while(SceneManager.GetActiveScene().name!="MainMenu"&&Time.realtimeSinceStartup<deadline)yield return null;yield return null;
   Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(Object.FindObjectsByType<AudioSource>().All(s=>!s.isPlaying),Is.True);Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));
  }
 }
}
