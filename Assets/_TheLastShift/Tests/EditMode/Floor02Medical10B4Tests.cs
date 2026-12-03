using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
namespace TheLastShift.Tests
{
 public sealed class Floor02Medical10B4Tests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B4/";
  Scene scene;Transform[] all;Transform root;Snapshot before;
  static string Id(UnityEngine.Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Without(string json,params string[] keys){foreach(string key in keys)json=System.Text.RegularExpressions.Regex.Replace(json,"\""+key+"\":(\\{[^}]*\\}|[^,}]+)","\""+key+"\":null");return json;}
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();root=all.Single(t=>t.name=="EnvironmentArt_10B4");before=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  [Test]public void AllOriginalTransformsAndGameplayOwnersAreByteIdentical()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries){Assert.That(now.ContainsKey(b.id),Is.True,b.name);var c=now[b.id];Assert.That(PathOf(c.transform),Is.EqualTo(b.name));if(c is Transform||c is MonoBehaviour||c is Light||c is Camera||c is AudioSource||c is AudioListener||c is NavMeshAgent)Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json),b.name+" "+b.type);}}
  [Test]public void FloorOneFloorThreeAndAllAcceptedArtRemainUnchanged()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries.Where(b=>b.name.Contains("/Floor01/")||b.name.Contains("/Floor03/")||b.name.StartsWith("EnvironmentArt_10B2/")||b.name.StartsWith("EnvironmentArt_10B3B/")||b.name.Contains("/Stair")))Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);}
  [Test]public void OriginalCollidersAreRetainedAndOnlyApprovedFurnitureBoundsAreRefined()
  {var now=all.SelectMany(t=>t.GetComponents<Collider>()).ToDictionary(Id);foreach(var b in before.entries.Where(b=>b.type.Contains("Collider"))){var c=now[b.id];string raw=EditorJsonUtility.ToJson(c);if(raw==b.json)continue;Assert.That(c is BoxCollider&&b.name.Contains("/Floor02/"),Is.True,b.name);Assert.That(new[]{"OperatingTable","SurgicalCart","EscapeKeyCabinet","MedicalMonitor","LaboratoryBench_W","LaboratoryBench_E","ControlConsole","Monitor","LabEquipment","UnlockPanel"},Does.Contain(c.name));Assert.That(Without(raw,"m_Center","m_Size"),Is.EqualTo(Without(b.json,"m_Center","m_Size")),b.name);}}
  [Test]public void NewComponentsAreVisualsSimpleCollisionAndJustifiedLocalCarvingOnly()
  {
   // The next production checkpoint records the entire completed art pass.
   var oldIds = before.entries.Select(entry => entry.id).ToHashSet();
   var completed = JsonUtility.FromJson<Snapshot>(File.ReadAllText(
       "Assets/_TheLastShift/Documentation/Validation/Prompt10B5/Checkpoint/Components.json"));
   var added = completed.entries.Where(entry => !oldIds.Contains(entry.id)).ToArray();
   Assert.That(added.Length, Is.EqualTo(204));
   var expectedIds = added.Select(entry => entry.id).ToArray();
   var owned = root.GetComponentsInChildren<Component>(true);
   CollectionAssert.AreEquivalent(expectedIds, owned.Select(Id).ToArray(), "Published art component inventory");
   foreach (var c in owned) {Assert.That(c.transform==root||c.transform.IsChildOf(root),Is.True);Assert.That(c is Transform||c is MeshFilter||c is MeshRenderer||c is BoxCollider||c is NavMeshObstacle,Is.True,c.GetType().Name);}foreach(var c in root.GetComponentsInChildren<Collider>()){Assert.That(c.isTrigger,Is.False);Assert.That(c.gameObject.layer,Is.EqualTo(0));Assert.That(c.enabled,Is.True);Assert.That(c.bounds.min.y,Is.GreaterThanOrEqualTo(3.97f));}Assert.That(root.GetComponentsInChildren<MeshCollider>(),Is.Empty);Assert.That(root.GetComponentsInChildren<Rigidbody>(),Is.Empty);foreach(var o in root.GetComponentsInChildren<NavMeshObstacle>()){Assert.That(o.carving&&o.carveOnlyStationary,Is.True);Assert.That(o.shape,Is.EqualTo(NavMeshObstacleShape.Box));Assert.That(File.ReadAllText(E+"NavMeshNeed.csv"),Does.Contain(o.name.Replace("Navigation_","")+","));}}
  [Test]public void GenuineImportedHeroHasUvPbrMaterialsAndBoundedCost()
  {var hero=root.Find("Operating202/OperatingTable_Source_CC_BY");Assert.That(hero.position,Is.EqualTo(new Vector3(-5.5f,4,9)));var m=hero.GetComponent<MeshFilter>().sharedMesh;Assert.That(m.triangles.Length/3,Is.EqualTo(45868));Assert.That(m.uv.Length,Is.EqualTo(m.vertexCount));Assert.That(m.subMeshCount,Is.EqualTo(3));foreach(var mat in hero.GetComponent<Renderer>().sharedMaterials){Assert.That(mat.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));foreach(var prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"}){var t=mat.GetTexture(prop);Assert.That(t,Is.Not.Null);Assert.That(Math.Max(t.width,t.height),Is.LessThanOrEqualTo(1024));}Assert.That(mat.IsKeywordEnabled("_EMISSION"),Is.False);}Assert.That(File.ReadAllText("Assets/_TheLastShift/Art/Prompt10B4/Imported/OperatingTable/CREDITS.txt"),Does.Contain("shashkinv1ad").And.Contain("CC BY 4.0"));}
  [Test]public void GlobalBudgetsAreNotIncreasedAndNoLightsOrListenersAreAdded()
  {var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();long tris=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3);Assert.That(tris,Is.LessThanOrEqualTo(1200000));Assert.That(rs.Length,Is.LessThanOrEqualTo(1200));Assert.That(all.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(33));Assert.That(root.GetComponentsInChildren<Light>(),Is.Empty);Assert.That(all.SelectMany(t=>t.GetComponents<AudioListener>()).Count(),Is.EqualTo(1));}
  [Test]public void DoorAndStoryApproachesHaveNoNewSolidObstructions()
  {var solids=root.GetComponentsInChildren<Collider>();foreach(float x in new[]{-15.5f,-5.5f,5.5f,15.5f,25.5f})Assert.That(solids.Any(c=>c.bounds.Intersects(new Bounds(new Vector3(x,4.9f,2.63f),new Vector3(1.25f,1.8f,1.0f)))),Is.False,"Door "+x);foreach(var p in new[]{new Vector3(-15.5f,4.9f,10.5f),new Vector3(3,4.9f,4.5f),new Vector3(15.5f,4.9f,10.3f),new Vector3(23,4.9f,10.4f),new Vector3(28,4.9f,13.8f)})Assert.That(solids.Any(c=>c.bounds.Intersects(new Bounds(p,new Vector3(.55f,1.7f,.55f)))),Is.False,p.ToString());}
  [Test]public void AllNewMeshesHaveUvsAndOriginalNarrativeRemainsSeparate()
  {foreach(var f in root.GetComponentsInChildren<MeshFilter>()){Assert.That(f.sharedMesh,Is.Not.Null);Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount),f.name);Assert.That(f.GetComponent<Renderer>().sharedMaterials.All(m=>m!=null),Is.True);}foreach(var n in new[]{"Document_patient_echo_017","Document_photograph_017","Pickup_EscapeKey_205","Keypad_203_Interaction","IsolationConsole_204_Interaction","Subject017RevealPoint_303"}){var t=all.Single(t=>t.name==n);Assert.That(t.IsChildOf(root),Is.False,n);}}
 }
}
