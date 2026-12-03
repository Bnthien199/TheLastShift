using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
 public sealed class EnvironmentFoundationTests
 {
  Scene scene; Transform[] all;
  [SetUp] public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();}
  [TearDown] public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  T[] Find<T>() where T:Component=>all.SelectMany(t=>t.GetComponents<T>()).ToArray();
  [Test] public void OneLightingControllerAndEighteenUniqueCircuits()
  {
   var controller=Find<LightingStateController>().Single();var property=new SerializedObject(controller).FindProperty("circuits");
   Assert.That(property.arraySize,Is.EqualTo(30));var lights=Enumerable.Range(0,18).Select(i=>property.GetArrayElementAtIndex(i).FindPropertyRelative("light").objectReferenceValue).ToArray();
   Assert.That(lights.All(l=>l!=null),Is.True);Assert.That(lights.Distinct().Count(),Is.EqualTo(18));
  }
  [Test] public void LightingStartsInEmergencyState(){var c=Find<LightingStateController>().Single();c.RefreshPowerState();Assert.That(c.IsPowered,Is.False);}
  [Test] public void PowerEventChangesEverySwitchedCircuit()
  {
   var c=Find<LightingStateController>().Single();var manager=Find<GameProgressionManager>().Single();
   // Preview scenes do not run MonoBehaviour lifecycle; explicitly invoke the actual subscription.
   var enabled=typeof(LightingStateController).GetMethod("OnEnable",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   enabled.Invoke(c,null);Assert.That(manager.SetFlag(GameProgressionManager.PowerRestored),Is.True);Assert.That(c.IsPowered,Is.True);
   var circuits=new SerializedObject(c).FindProperty("circuits");int brighter=0;
   for(int i=0;i<circuits.arraySize;i++){var e=circuits.GetArrayElementAtIndex(i);var l=(Light)e.FindPropertyRelative("light").objectReferenceValue;float b=e.FindPropertyRelative("poweredIntensity").floatValue;Assert.That(l.intensity,Is.EqualTo(b).Within(.001f));if(i<18&&b>e.FindPropertyRelative("emergencyIntensity").floatValue)brighter++;}
   Assert.That(brighter,Is.EqualTo(18));
  }
  [Test] public void AlreadyPoweredManagerIsHandledOnInitialization()
  {
   var c=Find<LightingStateController>().Single();Find<GameProgressionManager>().Single().SetFlag(GameProgressionManager.PowerRestored);c.RefreshPowerState();Assert.That(c.IsPowered,Is.True);
  }
  [Test] public void DuplicatePowerFlagDoesNotChangeLighting(){var m=Find<GameProgressionManager>().Single();var c=Find<LightingStateController>().Single();m.SetFlag(GameProgressionManager.PowerRestored);c.RefreshPowerState();Assert.That(m.SetFlag(GameProgressionManager.PowerRestored),Is.False);Assert.That(c.IsPowered,Is.True);}
  [Test] public void EmergencyLightsRemainPositiveAndStairwellKeepsSafeFill()
  {
   var a=new SerializedObject(Find<LightingStateController>().Single()).FindProperty("circuits");
   for(int i=0;i<18;i++)Assert.That(a.GetArrayElementAtIndex(i).FindPropertyRelative("emergencyIntensity").floatValue,Is.GreaterThan(0));
   var stairs=Find<Light>().Single(l=>l.name=="Stairwell");Assert.That(stairs.intensity,Is.GreaterThanOrEqualTo(2));
  }
  [Test] public void OneAudioFoundationWithFourReferencedZones(){var a=Find<EnvironmentAudioController>().Single();Assert.That(a.ZoneCount,Is.EqualTo(4));var z=new SerializedObject(a).FindProperty("zones");for(int i=0;i<4;i++)Assert.That(z.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue,Is.Not.Null);}
  [Test] public void MissingOptionalClipsDoNotThrowOrPlay()
  {
   var a=Find<EnvironmentAudioController>().Single();Assert.DoesNotThrow(()=>a.InitializeAudio());Assert.That(a.PlayOptional(null,null),Is.False);Assert.That(a.PlayOptional(Find<AudioSource>().First(),null),Is.False);Assert.That(a.PlayedOneShots,Is.Zero);
  }
  [TestCase(0,1.7f,0,0)][TestCase(0,5.7f,0,1)][TestCase(18,1.7f,7,2)][TestCase(-5.5f,5.7f,8,3)]
  public void ZoneSelectionUsesFloorAndSpecificRoomPriority(float x,float y,float z,int expected)
  {var a=Find<EnvironmentAudioController>().Single();a.InitializeAudio();a.TickAudio(new Vector3(x,y,z),1);Assert.That(a.SelectedZone,Is.EqualTo(expected));}
  [Test] public void OutsideHospitalHasNoZone(){var a=Find<EnvironmentAudioController>().Single();a.TickAudio(new Vector3(100,100,100),1);Assert.That(a.SelectedZone,Is.EqualTo(-1));}
  [Test] public void ExactlyOneListenerCameraAndEventSystem(){Assert.That(Find<AudioListener>().Length,Is.EqualTo(1));Assert.That(Find<Camera>().Length,Is.EqualTo(1));Assert.That(Find<UnityEngine.EventSystems.EventSystem>().Length,Is.EqualTo(1));}
  [Test] public void ShadowAndObjectBudgetsArePreserved(){var wing=all.SingleOrDefault(t=>t.name=="Floor03");var art=all.SingleOrDefault(t=>t.name=="EnvironmentArt_10B2");var density=all.SingleOrDefault(t=>t.name=="EnvironmentArt_10B3B");var medical=all.SingleOrDefault(t=>t.name=="EnvironmentArt_10B4");var legacy=all.Where(t=>(wing==null||!t.IsChildOf(wing))&&(art==null||!t.IsChildOf(art))&&(density==null||!t.IsChildOf(density))&&(medical==null||!t.IsChildOf(medical))).ToArray();Assert.That(legacy.Length,Is.LessThan(1000));Assert.That(legacy.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(21));Assert.That(Find<Light>().Count(l=>l.shadows!=LightShadows.None),Is.Zero);// Retain the pre-art lower-floor budget. Floor03, 10B2 and 10B3B art groups have independent bounded budgets; 10B3B has whole-scene renderer/triangle and collider protections in Floor01Density10B3BTests.
   Assert.That(legacy.SelectMany(t=>t.GetComponents<Renderer>()).Count(),Is.LessThanOrEqualTo(720));}
  [Test] public void AllSerializedSceneReferencesAreValid()
  {
   foreach(var component in Find<MonoBehaviour>().Where(c=>c is LightingStateController || c is EnvironmentAudioController))
   {var iterator=new SerializedObject(component).GetIterator();while(iterator.Next(true))if(iterator.propertyType==SerializedPropertyType.ObjectReference && iterator.objectReferenceValue==null)Assert.That(iterator.objectReferenceEntityIdValue.IsValid(),Is.False,component.name+"/"+iterator.propertyPath);}
  }
  [Test] public void EveryAudioSourceHasSafeStartupAndBoundedDistance()
  {foreach(var a in Find<AudioSource>()){Assert.That(a.playOnAwake,Is.False,a.name);Assert.That(a.dopplerLevel,Is.Zero,a.name);if(a.spatialBlend>0)Assert.That(a.maxDistance,Is.LessThanOrEqualTo(15),a.name);}}
 }
}