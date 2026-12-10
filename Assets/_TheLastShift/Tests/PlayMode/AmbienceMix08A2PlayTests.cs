using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TheLastShift.Environment;
using TheLastShift.AI;
using TheLastShift.Player;
namespace TheLastShift.Tests
{
 public sealed class AmbienceMix08A2PlayTests
 {
  const string Hospital="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  UnityEngine.Object library;FieldInfo gainField;float savedGain;
  readonly List<string> evidence=new List<string>();
  static T Get<T>(object obj,string field)=>(T)obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
  [UnitySetUp]public IEnumerator Setup(){library=Resources.Load("HospitalAudioLibrary");gainField=library.GetType().GetField("ambienceGain");savedGain=(float)gainField.GetValue(library);Time.timeScale=1;yield return null;}
  [UnityTearDown]public IEnumerator Cleanup(){gainField.SetValue(library,savedGain);Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital);}
  static void Place(Vector3 position){var player=GameObject.Find("Player");player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=position;cc.enabled=true;Physics.SyncTransforms();}
  [UnityTest]public IEnumerator CompareBaselineAndAdjustedPlaybackAtFiveLocations()
  {
   float listenerVolume=AudioListener.volume;
   var locations=new[]{new Vector3(-23,.03f,-7.7f),new Vector3(6,.03f,0),new Vector3(18,.03f,7.25f),new Vector3(5,4.03f,0),new Vector3(-5.5f,4.03f,8.25f)};
   var labels=new[]{"Reception101 before power","Floor1 corridor","Engineering104","Floor2 corridor","Operating202"};
   var indices=new[]{0,0,2,1,3};
   foreach(float gain in new[]{1f,1.45f})
   {
    gainField.SetValue(library,gain);yield return SceneManager.LoadSceneAsync(Hospital);yield return null;
    var env=UnityEngine.Object.FindAnyObjectByType<EnvironmentAudioController>();var global=Get<AudioSource>(env,"ambienceSource");var zones=Get<EnvironmentAudioController.Zone[]>(env,"zones");
    for(int location=0;location<locations.Length;location++)
    {
     Place(locations[location]);float previous=zones[indices[location]].source.volume;yield return null;
     Assert.That(Mathf.Abs(zones[indices[location]].source.volume-previous),Is.LessThanOrEqualTo(.25f*gain*Time.unscaledDeltaTime+.002f),"smooth fade");
     yield return new WaitForSecondsRealtime(1.1f);
     Assert.That(env.SelectedZone,Is.EqualTo(indices[location]),labels[location]);Assert.That(global.volume,Is.EqualTo(.10f*gain).Within(.00001f));Assert.That(global.isPlaying,Is.True);
     for(int i=0;i<zones.Length;i++){Assert.That(zones[i].source.volume,Is.EqualTo(i==indices[location]?zones[i].volume:0).Within(.001f));Assert.That(zones[i].source.spatialBlend,Is.EqualTo(1));Assert.That(zones[i].source.minDistance,Is.EqualTo(2));Assert.That(zones[i].source.maxDistance,Is.EqualTo(15));}
     Assert.That(zones[indices[location]].source.isPlaying,Is.True);Assert.That(UnityEngine.Object.FindObjectsByType<AudioSource>().Count(s=>s.isPlaying&&s.loop),Is.EqualTo(2));
     var samples=new float[1024];AudioListener.GetOutputData(samples,0);float peak=samples.Max(s=>Mathf.Abs(s));Assert.That(peak,Is.LessThan(.98f));Assert.That(samples.All(s=>!float.IsNaN(s)&&!float.IsInfinity(s)),Is.True);
     evidence.Add(labels[location]+" gain="+gain+" global="+global.volume+" local="+zones[indices[location]].source.volume+" listenerDistance="+Vector3.Distance(Camera.main.transform.position,zones[indices[location]].source.transform.position)+" outputPeak="+peak);
    }
    Assert.That(AudioListener.volume,Is.EqualTo(listenerVolume));Assert.That(UnityEngine.Object.FindObjectsByType<AudioSource>().Length,Is.EqualTo(17));Assert.That(UnityEngine.Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));
   }
   Debug.Log(string.Join("\n",evidence));
  }
  [UnityTest]public IEnumerator NativeChaseAndCaughtPreserveThreatAndSharedStingGain()
  {
   gainField.SetValue(library,1.45f);yield return SceneManager.LoadSceneAsync(Hospital);yield return null;
   var env=UnityEngine.Object.FindAnyObjectByType<EnvironmentAudioController>();var movement=UnityEngine.Object.FindAnyObjectByType<WatcherAudioController>();var ai=UnityEngine.Object.FindAnyObjectByType<WatcherAI>();
   var threat=Get<AudioSource>(env,"watcherSource");var foot=Get<AudioSource>(movement,"movementSource");var shared=Get<AudioSource>(env,"ambienceSource");
   Assert.That(threat.volume,Is.EqualTo(.5f));Assert.That(foot.volume,Is.EqualTo(WatcherAudioController.SourceVolume));Assert.That(Get<AudioSource>(env,"generatorSource").volume,Is.EqualTo(.5f));
   var agent=ai.GetComponent<UnityEngine.AI.NavMeshAgent>();Assert.That(agent.Warp(new Vector3(-9,4.013f,0)),Is.True);ai.transform.rotation=Quaternion.Euler(0,90,0);Place(new Vector3(-3,4.03f,0));Assert.That(ai.TryActivate(),Is.True);
   float deadline=Time.realtimeSinceStartup+6;while(ai.State!=WatcherState.Chase&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That(ai.State,Is.EqualTo(WatcherState.Chase));Assert.That(env.PlayedOneShots,Is.GreaterThanOrEqualTo(2));Assert.That(threat.isPlaying,Is.True);Assert.That(shared.volume,Is.EqualTo(.145f).Within(.00001f));
   // Exercise the real catch event and its existing one-shot owner, without changing AI parameters.
   Place(ai.transform.position+Vector3.right*.75f+Vector3.up*.02f);Physics.SyncTransforms();deadline=Time.realtimeSinceStartup+3;while(ai.State!=WatcherState.Caught&&Time.realtimeSinceStartup<deadline)yield return null;
   Assert.That(ai.State,Is.EqualTo(WatcherState.Caught));Assert.That(shared.volume,Is.EqualTo(.10f).Within(.00001f));Assert.That(shared.isPlaying,Is.True);
   // Contact presentation publishes Caught in LateUpdate; its audio owner consumes it next Update.
   yield return null;yield return null;Assert.That(foot.isPlaying,Is.False);
   Debug.Log("Native Chase/Caught PASS: threat .5, movement .9; shared GameOver source restored .10 (accepted sting gain .05). ");
  }
  [UnityTest]public IEnumerator CompletionGainStaysAtAcceptedLevelAndCreditsAreSilent()
  {
   gainField.SetValue(library,1.45f);yield return SceneManager.LoadSceneAsync(Hospital);yield return null;
   var env=UnityEngine.Object.FindAnyObjectByType<EnvironmentAudioController>();var shared=Get<AudioSource>(env,"ambienceSource");var inv=UnityEngine.Object.FindAnyObjectByType<TheLastShift.Inventory.PlayerInventory>();var view=UnityEngine.Object.FindAnyObjectByType<TheLastShift.UI.LevelCompletionView>();
   Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<TheLastShift.Interaction.PickupItem>().TryInteract(inv),Is.True);Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<TheLastShift.Interaction.DoorController>().TryInteract(inv),Is.True);
   float deadline=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That(view.IsCompleted,Is.True);view.Sequence.Advance(5);yield return null;yield return null;
   Assert.That(Time.timeScale,Is.Zero);Assert.That(shared.isPlaying,Is.True);Assert.That(shared.volume,Is.EqualTo(.12f).Within(.00001f));Assert.That(env.enabled,Is.False);
   view.Sequence.Advance(40);yield return null;Assert.That(shared.volume,Is.EqualTo(.12f).Within(.00001f));view.Sequence.SkipToCredits();yield return null;yield return null;Assert.That(UnityEngine.Object.FindObjectsByType<AudioSource>().All(s=>!s.isPlaying),Is.True);
   Debug.Log("Completion/Memory gain .12 unchanged; cinematic one-shot scale .65 unchanged; Credits silent.");
  }
 }
}
