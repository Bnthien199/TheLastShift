using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TheLastShift.UI;
using TheLastShift.Inventory;
using TheLastShift.Interaction;
namespace TheLastShift.Tests
{
 public sealed class EndingEsc10B6PlayTests
 {
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B6/";
  static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>();
  [UnityTest]public IEnumerator ExplicitEditorKeyboardRoutingSkipsEndingAndRetainsCompletionAuthority()
  {
   Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;
   var view=Find<LevelCompletionView>();var inv=Find<PlayerInventory>();Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(inv),Is.True);Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(inv),Is.True);
   float end=Time.realtimeSinceStartup+5;while(!view.IsCompleted&&Time.realtimeSinceStartup<end)yield return null;Assert.That(view.IsCompleted,Is.True);view.Sequence.Advance(24);
   var settings=InputSystem.settings;var background=settings.backgroundBehavior;var routingProperty=typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");object previous=routingProperty==null?null:routingProperty.GetValue(settings,null);var keyboard=InputSystem.AddDevice<Keyboard>();var action=(InputAction)typeof(EchoEndingSequence).GetField("cancel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Sequence);int performed=0;Action<InputAction.CallbackContext> record=ctx=>performed++;action.performed+=record;
   try
   {
    settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
    if(routingProperty!=null)routingProperty.SetValue(settings,Enum.Parse(routingProperty.PropertyType,"AllDeviceInputAlwaysGoesToGameView"),null);
    yield return null;Assert.That(action.enabled,Is.True);Assert.That(action.controls.Count,Is.GreaterThan(0));InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;
    File.WriteAllText(E+"EndingEsc_ExplicitRouting.txt","Editor routing before="+previous+"; during="+(routingProperty==null?"standalone":routingProperty.GetValue(settings,null))+"; focused="+Application.isFocused+"; actionEnabled="+action.enabled+"; performed="+performed+"; phase="+view.Sequence.Phase+"; UI="+Find<UIStateManager>().State+"; timeScale="+Time.timeScale);
    Assert.That(performed,Is.EqualTo(1),"A real InputAction callback must receive the queued key; no direct SkipToCredits call");Assert.That(view.Sequence.Phase,Is.EqualTo(EndingPhase.Credits));Assert.That(Time.timeScale,Is.Zero);Assert.That(Find<UIStateManager>().State,Is.EqualTo(UIState.Completion));
   }
   finally{action.performed-=record;InputSystem.RemoveDevice(keyboard);settings.backgroundBehavior=background;if(routingProperty!=null)routingProperty.SetValue(settings,previous,null);Time.timeScale=1;}
   yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
  }
  static IEnumerator Escape(Keyboard keyboard){InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;}
  [UnityTest]public IEnumerator QueuedEscapePreservesPauseSettingsAndOverlayPriority()
  {
   Time.timeScale=1;yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");yield return null;var settings=InputSystem.settings;var background=settings.backgroundBehavior;var prop=typeof(InputSettings).GetProperty("editorInputBehaviorInPlayMode");var previous=prop==null?null:prop.GetValue(settings,null);var keyboard=InputSystem.AddDevice<Keyboard>();
   try{settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;if(prop!=null)prop.SetValue(settings,Enum.Parse(prop.PropertyType,"AllDeviceInputAlwaysGoesToGameView"),null);yield return null;var ui=Find<UIStateManager>();yield return Escape(keyboard);Assert.That(ui.State,Is.EqualTo(UIState.Paused));Assert.That(Time.timeScale,Is.Zero);Find<PauseSettingsView>().SettingsButton.onClick.Invoke();Assert.That(ui.State,Is.EqualTo(UIState.AudioSettings));yield return Escape(keyboard);Assert.That(ui.State,Is.EqualTo(UIState.Paused));yield return Escape(keyboard);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(ui.TryOpenInventory(),Is.True);yield return Escape(keyboard);Assert.That(ui.State,Is.EqualTo(UIState.Gameplay));File.WriteAllText(E+"PauseEsc_ExplicitRouting.txt","Queued actual InputSystem keys: Gameplay->Pause->Settings->Esc Pause->Esc Gameplay; Inventory->Esc Gameplay PASS; timescale=1");}
   finally{InputSystem.RemoveDevice(keyboard);settings.backgroundBehavior=background;if(prop!=null)prop.SetValue(settings,previous,null);Time.timeScale=1;}
   yield return SceneManager.LoadSceneAsync("Assets/_TheLastShift/Scenes/HospitalLevel.unity");
  }
 }
}
