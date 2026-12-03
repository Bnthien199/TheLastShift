using System;
using System.IO;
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
 public sealed class Floor03Power10BTests
 {
  [Serializable] class Entry {public string id="",name="",type="",json="";}
  [Serializable] class Snapshot {public Entry[] entries=Array.Empty<Entry>();}
  [Serializable] class Circuits {public string progression="";public string[] rows=Array.Empty<string>();}
  Scene scene;Transform[] all;Transform wing;LightingStateController controller;SerializedProperty circuits;
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();wing=all.Single(t=>t.name=="Floor03");controller=all.Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);circuits=new SerializedObject(controller).FindProperty("circuits");}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  static string Id(UnityEngine.Object o)=>o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  [Test]public void OneControllerHasOriginal18And12UniqueNewLights(){Assert.That(all.SelectMany(t=>t.GetComponents<LightingStateController>()).Count(),Is.EqualTo(1));Assert.That(circuits.arraySize,Is.EqualTo(30));var lights=Enumerable.Range(0,30).Select(i=>(Light)circuits.GetArrayElementAtIndex(i).FindPropertyRelative("light").objectReferenceValue).ToArray();Assert.That(lights.All(l=>l!=null),Is.True);Assert.That(lights.Distinct().Count(),Is.EqualTo(30));for(int i=18;i<30;i++){if(i==20){Assert.That(lights[i].transform.parent.name,Is.EqualTo("F3_StairSoffitWash_Fixture"));Assert.That(lights[i].transform.parent.parent.name,Is.EqualTo("StairDetails"));}else Assert.That(lights[i].transform.IsChildOf(wing),Is.True,lights[i].name);}}
  [Test]public void First18CircuitReferencesAndValuesAreUnchanged()
  {var baseline=JsonUtility.FromJson<Circuits>(File.ReadAllText("Assets/_TheLastShift/Documentation/Validation/Prompt10B/Checkpoint/OriginalCircuits.json"));var rows=Enumerable.Range(0,18).Select(i=>{var p=circuits.GetArrayElementAtIndex(i);return Id(p.FindPropertyRelative("light").objectReferenceValue)+"|"+p.FindPropertyRelative("emergencyIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+p.FindPropertyRelative("poweredIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+Id(p.FindPropertyRelative("diffuser").objectReferenceValue)+"|"+JsonUtility.ToJson(p.FindPropertyRelative("emissionColor").colorValue);}).ToArray();// 10B.2A intentionally updates only five powered values; keep every reference/OFF/diffuser/emission check.
   baseline.rows=ApprovedCircuitExpectations.Read().Take(18).ToArray();
   CollectionAssert.AreEqual(baseline.rows,rows);Assert.That(Id(new SerializedObject(controller).FindProperty("progression").objectReferenceValue),Is.EqualTo(baseline.progression));}
  [Test]public void GeneratorPowerFlagEventUpdatesEveryNewCircuit()
  {typeof(LightingStateController).GetMethod("OnEnable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(controller,null);var manager=all.Select(t=>t.GetComponent<GameProgressionManager>()).Single(m=>m!=null);Assert.That(manager.SetFlag(GameProgressionManager.PowerRestored),Is.True);Assert.That(controller.IsPowered,Is.True);for(int i=18;i<30;i++){var c=circuits.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;Assert.That(l.intensity,Is.EqualTo(c.FindPropertyRelative("poweredIntensity").floatValue).Within(.0001f));Assert.That(l.enabled,Is.True,l.name);}Assert.That(manager.SetFlag(GameProgressionManager.PowerRestored),Is.False);}
  [Test]public void UnpoweredRoomSourcesAreOffAndEmergencyIsRestrained()
  {controller.RefreshPowerState();Assert.That(controller.IsPowered,Is.False);for(int i=18;i<30;i++){var c=circuits.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;Assert.That(c.FindPropertyRelative("emergencyIntensity").floatValue,Is.InRange(0,.03f));if(l.name.Contains("Room"))Assert.That(l.enabled,Is.False,l.name);}}
  [Test]public void NewLightsAreIsolatedFromEveryLegacyRendererAndHaveNoShadows()
  {foreach(var l in wing.GetComponentsInChildren<Light>()){Assert.That(l.renderingLayerMask,Is.EqualTo(2u));Assert.That(l.type,Is.EqualTo(LightType.Spot));Assert.That(l.shadows,Is.EqualTo(LightShadows.None));}foreach(var r in all.Where(t=>!t.IsChildOf(wing)).SelectMany(t=>t.GetComponents<Renderer>()))Assert.That(r.renderingLayerMask&2u,Is.Zero,r.name);foreach(var r in wing.GetComponentsInChildren<Renderer>())Assert.That(r.renderingLayerMask&2u,Is.EqualTo(2u));}
  [Test]public void OriginalTransformsAndStairCollidersMatchCheckpoint()
  {var baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText("Assets/_TheLastShift/Documentation/Validation/Prompt10B/Checkpoint/Components.json"));var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));foreach(var b in baseline.entries.Where(b=>b.type==typeof(Transform).FullName&&!b.name.EndsWith("/InspectionLighting/Reception")||b.type==typeof(BoxCollider).FullName&&!b.name.EndsWith("/Landmark301_ResearchIsland"))){Assert.That(now.ContainsKey(b.id),Is.True,b.name);Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);}}
  [Test]public void AuthoredFlightsReplaceStepVisualsWithoutRemovingColliders()
  {var steps=wing.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Stair03_")).ToArray();Assert.That(steps.Length,Is.EqualTo(20));foreach(var s in steps){Assert.That(s.GetComponent<Renderer>().enabled,Is.False);Assert.That(s.GetComponent<BoxCollider>().enabled,Is.True);}foreach(var f in wing.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Flight03_")||f.name.StartsWith("Rail03_"))){Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount));Assert.That(f.sharedMesh.vertexCount,Is.GreaterThan(100));Assert.That(f.GetComponent<Collider>(),Is.Null);}}
  [Test]public void ReplacementResearchDeskMatchesItsCollisionBounds()
  {var r=wing.GetComponentsInChildren<Renderer>().Single(r=>r.name=="ResearchDesk_PolyHaven_09B");var c=wing.GetComponentsInChildren<BoxCollider>().Single(c=>c.name=="Landmark301_ResearchIsland");var b=new Bounds(c.transform.TransformPoint(c.center),Vector3.Scale(c.size,c.transform.lossyScale));Assert.That(Vector3.Distance(b.center,r.bounds.center),Is.LessThan(.001));Assert.That(Vector3.Distance(b.size,r.bounds.size),Is.LessThan(.001));}
 }
}
