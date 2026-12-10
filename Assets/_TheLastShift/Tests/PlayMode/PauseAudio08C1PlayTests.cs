using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheLastShift.UI;
using TheLastShift.Audio;
using TheLastShift.AI;
using TheLastShift.Environment;
using TheLastShift.Player;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
namespace TheLastShift.Tests
{
 public sealed class PauseAudio08C1PlayTests
 {
  float[] saved;bool[] present;
  static readonly string[] keys={"Master","Ambience","SFX"};
  const string Hospital="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
  static T Get<T>(object target,string name)=>(T)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
  [UnitySetUp]public IEnumerator Setup(){saved=keys.Select(k=>PlayerPrefs.GetFloat(AudioPreferences.Prefix+k,1)).ToArray();present=keys.Select(k=>PlayerPrefs.HasKey(AudioPreferences.Prefix+k)).ToArray();AudioPreferences.Set(1,1,1);Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital);yield return null;}
  [UnityTearDown]public IEnumerator Cleanup(){for(int i=0;i<keys.Length;i++){string key=AudioPreferences.Prefix+keys[i];if(present[i])PlayerPrefs.SetFloat(key,saved[i]);else PlayerPrefs.DeleteKey(key);}PlayerPrefs.Save();AudioPreferences.Load();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(Hospital);}
  [UnityTest]public IEnumerator PauseFreezesNativeWatcherAndHorrorThenResumesWithoutReset()
  {
   var ui=Find<UIStateManager>();var ai=Find<WatcherAI>();var fps=Find<FirstPersonController>();var inv=Find<PlayerInventory>();int items=inv.Items.Count;Assert.That(ai.TryActivate(),Is.True);yield return new WaitForSecondsRealtime(.7f);
   Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Paused));Assert.That(Time.timeScale,Is.Zero);Assert.That(fps.GameplayInputEnabled,Is.False);Assert.That(Find<PlayerInteraction>().enabled,Is.False);Assert.That(Cursor.visible,Is.True);Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));
   var pos=ai.transform.position;var state=ai.State;var horror=Find<HospitalHorrorEvents>();var elapsed=Get<float[]>(horror,"elapsed").ToArray();yield return new WaitForSecondsRealtime(.6f);
   Assert.That(Vector3.Distance(pos,ai.transform.position),Is.LessThan(.001f));Assert.That(ai.State,Is.EqualTo(state));Assert.That(Get<float[]>(horror,"elapsed"),Is.EqualTo(elapsed));Assert.That(ui.HandleTab(),Is.False);
   var view=Find<PauseSettingsView>();view.SettingsButton.onClick.Invoke();Assert.That(ui.State,Is.EqualTo(UIState.AudioSettings));Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Paused));Assert.That(Time.timeScale,Is.Zero);
   Assert.That(ui.HandleCancel(),Is.True);Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(fps.GameplayInputEnabled,Is.True);Assert.That(inv.Items.Count,Is.EqualTo(items));yield return new WaitForSecondsRealtime(.7f);Assert.That(Vector3.Distance(pos,ai.transform.position),Is.GreaterThan(.01f));
  }
  [UnityTest]public IEnumerator InventoryInspectPuzzleCloseFirstAndTerminalStatesKeepAuthority()
  {
   var ui=Find<UIStateManager>();Assert.That(ui.TryOpenInventory(),Is.True);Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(Time.timeScale,Is.EqualTo(1));
   var doc=Object.FindObjectsByType<TheLastShift.Inspect.DocumentInteractable>().First();Assert.That(ui.TryOpenInspect(doc.Document),Is.True);Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));
   var puzzle=new GameObject("08C1TestPuzzle",typeof(RectTransform));puzzle.transform.SetParent(ui.transform,false);Assert.That(ui.TryOpenPuzzle(puzzle),Is.True);Assert.That(ui.HandleCancel(),Is.True);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Object.Destroy(puzzle);
   var over=ui.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="GameOverRoot").gameObject;Assert.That(ui.TryOpenGameOver(over),Is.True);Assert.That(ui.HandleCancel(),Is.False);Assert.That(ui.TryPause(),Is.False);Assert.That(ui.State,Is.EqualTo(UIState.GameOver));yield return null;
  }
  [UnityTest]public IEnumerator SlidersScaleRealSourcesPersistAndDoNotAccumulate()
  {
   var ui=Find<UIStateManager>();var view=Find<PauseSettingsView>();var env=Find<EnvironmentAudioController>();var movement=Find<WatcherAudioController>();var global=Get<AudioSource>(env,"ambienceSource");
   ui.TryPause();view.SettingsButton.onClick.Invoke();view.Settings.Master.value=.6f;view.Settings.Ambience.value=.4f;view.Settings.SFX.value=.3f;yield return null;
   Assert.That(AudioListener.volume,Is.EqualTo(.6f).Within(.0001f));Assert.That(global.volume,Is.EqualTo(.145f*.4f).Within(.0001f));Assert.That(Get<AudioSource>(movement,"movementSource").volume,Is.EqualTo(.55f*.3f).Within(.0001f));Assert.That(Get<AudioSource>(env,"generatorSource").volume,Is.EqualTo(.5f*.3f).Within(.0001f));
   AudioPreferences.Set(.6f,.4f,.3f);AudioPreferences.Set(.6f,.4f,.3f);Assert.That(global.volume,Is.EqualTo(.058f).Within(.0001f));
   yield return SceneManager.LoadSceneAsync(Hospital);yield return null;env=Find<EnvironmentAudioController>();Assert.That(AudioPreferences.Ambience,Is.EqualTo(.4f).Within(.0001f));Assert.That(Get<AudioSource>(env,"ambienceSource").volume,Is.EqualTo(.058f).Within(.0001f));
   AudioPreferences.Set(0,0,0);yield return null;Assert.That(AudioListener.volume,Is.Zero);Assert.That(Get<AudioSource>(env,"ambienceSource").volume,Is.Zero);AudioPreferences.Set(1,1,1);
   Assert.That(Object.FindObjectsByType<AudioSource>().Length,Is.EqualTo(17));Assert.That(Object.FindObjectsByType<AudioListener>().Length,Is.EqualTo(1));Assert.That(Object.FindObjectsByType<Canvas>().Length,Is.EqualTo(2));Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));
  }
  [UnityTest]public IEnumerator ReturnMenuRequiresConfirmationAndSettingsAreReachableThere()
  {
   var ui=Find<UIStateManager>();var view=Find<PauseSettingsView>();ui.TryPause();view.MenuButton.onClick.Invoke();Assert.That(view.ConfirmationVisible,Is.True);Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("HospitalLevel"));ui.HandleCancel();Assert.That(view.ConfirmationVisible,Is.False);Assert.That(ui.State,Is.EqualTo(UIState.Paused));
   view.MenuButton.onClick.Invoke();view.ConfirmMenuButton.onClick.Invoke();yield return new WaitForSecondsRealtime(.5f);Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(Time.timeScale,Is.EqualTo(1));view=Find<PauseSettingsView>();view.SettingsButton.onClick.Invoke();Assert.That(view.Settings.Root.activeSelf,Is.True);view.Settings.SFX.value=.25f;view.Settings.Back.onClick.Invoke();Assert.That(view.Settings.Root.activeSelf,Is.False);Assert.That(Find<MainMenuView>().StartButton.gameObject.activeInHierarchy,Is.True);Assert.That(Object.FindObjectsByType<Canvas>().Length,Is.EqualTo(1));
  }
  [UnityTest]public IEnumerator CinematicAmbienceMuteDoesNotMuteSFXAndCreditsStopBoth()
  {
   AudioPreferences.Set(1,0,1);var inv=Find<PlayerInventory>();var view=Find<LevelCompletionView>();GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inv);GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv);
   float end=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<end)yield return null;Assert.That(view.IsCompleted,Is.True);Assert.That(Find<UIStateManager>().HandleCancel(),Is.False);Assert.That(Find<UIStateManager>().TryPause(),Is.False);
   view.Sequence.Advance(40);yield return null;yield return null;var env=Find<EnvironmentAudioController>();Assert.That(Get<AudioSource>(env,"ambienceSource").volume,Is.Zero);var cue=Get<AudioSource>(env,"watcherSource");Assert.That(cue.volume,Is.EqualTo(.12f).Within(.0001f));Assert.That(cue.isPlaying,Is.True);
   view.Sequence.SkipToCredits();yield return null;yield return null;Assert.That(Object.FindObjectsByType<AudioSource>().All(s=>!s.isPlaying),Is.True);view.Sequence.Replay();yield return new WaitForSecondsRealtime(.4f);Assert.That(view.Sequence.IsRunning,Is.True);
  }
 }
}
