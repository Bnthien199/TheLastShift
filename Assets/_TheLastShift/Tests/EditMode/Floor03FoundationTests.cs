using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace TheLastShift.Tests
{
 public sealed class Floor03FoundationTests
 {
  [Serializable] class Entry {public string id,name,type,json;}
  [Serializable] class Snapshot {public Entry[] entries;}
  Scene scene; Transform[] all; Transform floor;
  [SetUp] public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();floor=all.Single(t=>t.name=="Floor03");}
  [TearDown] public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  static Bounds BoundsOf(BoxCollider c)=>new Bounds(c.transform.TransformPoint(c.center),Vector3.Scale(c.size,c.transform.lossyScale));
  static string Canonical(Component c)=>System.Text.RegularExpressions.Regex.Replace(EditorJsonUtility.ToJson(c),"\\\"instanceID\\\":(-?[0-9]+)",m=>{int id=int.Parse(m.Groups[1].Value);var o=id==0?null:EditorUtility.EntityIdToObject(id);return "\"stableObject\":\""+(o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString())+"\"";});
  [TestCase("Room301_EchoResearchLab")][TestCase("Room302_Observation")][TestCase("Room303_ExperimentChamber")][TestCase("Room304_RestrictedArchive")]
  public void RequiredRoomHasFloorCeilingAndClearIdentity(string n){var r=floor.Find(n);Assert.That(r,Is.Not.Null);Assert.That(r.Cast<Transform>().Any(t=>t.name.StartsWith("Floor03_")),Is.True);Assert.That(r.Cast<Transform>().Any(t=>t.name.StartsWith("Ceiling03_")),Is.True);Assert.That(r.GetComponentsInChildren<TextMesh>().Any(),Is.True);}
  [Test] public void NewWingHasOnlyGeometryAndHarmlessMarkers()
  {Assert.That(floor.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalLightData"),Is.True);Assert.That(floor.GetComponentsInChildren<Rigidbody>(true),Is.Empty);var wingLights = floor.GetComponentsInChildren<Light>(true);
            Assert.That(wingLights.Length, Is.EqualTo(11));
            var relocated = all.Single(t => t.name == "F3_StairSoffitWash_Light");
            Assert.That(relocated.parent.name, Is.EqualTo("F3_StairSoffitWash_Fixture"));
            Assert.That(relocated.parent.parent.name, Is.EqualTo("StairDetails"));
            var power = all.SelectMany(t => t.GetComponents<TheLastShift.Environment.LightingStateController>()).Single();
            var circuits = new SerializedObject(power).FindProperty("circuits");
            Assert.That(circuits.GetArrayElementAtIndex(20).FindPropertyRelative("light").objectReferenceValue, Is.EqualTo(relocated.GetComponent<Light>()));Assert.That(floor.GetComponentsInChildren<Camera>(true),Is.Empty);Assert.That(floor.GetComponentsInChildren<AudioSource>(true),Is.Empty);foreach(string n in new[]{"Subject017RevealPoint_303","ObservationConsole_302","EchoArchiveKeyItem_304","EchoResearchDesk_301"})Assert.That(floor.GetComponentsInChildren<Transform>().Single(t=>t.name==n).GetComponents<Component>().Length,Is.EqualTo(1));}
  [Test] public void BlockoutHasControlledBudget()
  {Assert.That(floor.GetComponentsInChildren<Transform>(true).Length,Is.LessThanOrEqualTo(180));Assert.That(floor.GetComponentsInChildren<Renderer>(true).Length,Is.LessThanOrEqualTo(140));Assert.That(floor.GetComponentsInChildren<Collider>(true).All(c=>!c.isTrigger),Is.True);}
  [Test] public void ExistingSceneComponentsPreservedExceptNamedStairCapsAndParentChildList()
  {
   // 10B appends only Floor03 light data; compare the original controller prefix in this disposable preview scene.
   var lighting=all.Select(t=>t.GetComponent<TheLastShift.Environment.LightingStateController>()).Single(c=>c!=null);var lightingSO=new SerializedObject(lighting);lightingSO.FindProperty("circuits").arraySize=18;int[] changed={0,1,2,7,8};float[] oldOn={1.8f,2.1f,1.65f,1.65f,2};for(int i=0;i<changed.Length;i++)lightingSO.FindProperty("circuits").GetArrayElementAtIndex(changed[i]).FindPropertyRelative("poweredIntensity").floatValue=oldOn[i];lightingSO.ApplyModifiedPropertiesWithoutUndo();
   var baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText("Assets/_TheLastShift/Documentation/Validation/Prompt10A/Checkpoint/ComponentsCanonical.json"));var current=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>GlobalObjectId.GetGlobalObjectIdSlow(c).ToString());
   int allowed=0;foreach(var b in baseline.entries.Where(b=>b.type!=typeof(MeshFilter).FullName&&b.type!=typeof(MeshRenderer).FullName&&b.type!=typeof(Light).FullName&&b.type!="UnityEngine.Rendering.Universal.UniversalAdditionalLightData")){Assert.That(current.ContainsKey(b.id),Is.True,b.name);var c=current[b.id];if(Canonical(c)==b.json)continue;Assert.That(c,Is.InstanceOf<Transform>(),b.name);Assert.That(new[]{"EnvironmentRoot/Hospital/Floor02_Ceilings/Ceiling_Stairwell","EnvironmentRoot/Hospital/Roof/Roof_Stairwell","EnvironmentRoot/Hospital/ArchitectureRefinement/InspectionLighting/Reception"}.Contains(b.name),Is.True,b.name);allowed++;}Assert.That(allowed,Is.EqualTo(3));
  }
  [Test] public void AllNewStairStepsHaveStandingClearance()
  {var colliders=all.SelectMany(t=>t.GetComponents<BoxCollider>()).Where(c=>c.enabled&&c.gameObject.activeInHierarchy).ToArray();foreach(var c in floor.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("Stair03_"))){var step=BoundsOf(c);var body=new Bounds(new Vector3(step.center.x,step.max.y+.93f,step.center.z),new Vector3(.6f,1.8f,.6f));Assert.That(colliders.Where(o=>BoundsOf(o).Intersects(body)).Select(o=>o.name).ToArray(),Is.Empty,c.name);} }
  [TestCase(-4.5f,1.5f)][TestCase(2.5f,1.5f)][TestCase(10.5f,1.5f)][TestCase(-5f,-2.5f)][TestCase(5f,-2.5f)]
  public void DoorwaysHaveCharacterBodyClearance(float x,float z)
  {var body=new Bounds(new Vector3(x,8.93f,z),new Vector3(.6f,1.8f,.6f));Assert.That(all.SelectMany(t=>t.GetComponents<BoxCollider>()).Where(c=>c.enabled&&c.gameObject.activeInHierarchy&&BoundsOf(c).Intersects(body)).Select(c=>c.name).ToArray(),Is.Empty);}
  [Test] public void SceneHasNoMissingScriptsOrBrokenPrefabs(){foreach(var t in all){Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject),Is.Zero,t.name);Assert.That(PrefabUtility.GetPrefabInstanceStatus(t.gameObject),Is.Not.EqualTo(PrefabInstanceStatus.MissingAsset),t.name);}}
 }
}
