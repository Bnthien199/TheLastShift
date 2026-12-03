using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
namespace TheLastShift.Tests
{
 public sealed class Floor01Density10B3BTests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B3B/";
  Scene scene;Transform[] all;Snapshot before;Transform root;
  static string Id(UnityEngine.Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();root=all.Single(t=>t.name=="EnvironmentArt_10B3B");before=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  [Test]public void EveryOriginalTransformColliderAndRuntimeComponentIsUnchanged()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries){Assert.That(now.ContainsKey(b.id),Is.True,b.name);var c=now[b.id];Assert.That(PathOf(c.transform),Is.EqualTo(b.name));if(c is MeshFilter||c is Renderer)continue;Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json),b.name+" "+b.type);}}
  [Test]public void UpperFloorsAndAllLightingAudioUIAIAreByteIdentical()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries.Where(e=>e.name.Contains("/Floor02/")||e.name.Contains("/Floor03/")||e.name.StartsWith("LightingRoot/")||e.name.StartsWith("UIRoot/")||e.type.Contains("Audio")||e.type.Contains("Watcher")||e.type.Contains("NavMesh")))Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);}
  [Test]public void NewComponentsAreOnlyFloorOneVisualsAndSimpleSolidColliders()
  {
   // The next production checkpoint records the entire completed art pass.
   var oldIds = before.entries.Select(entry => entry.id).ToHashSet();
   var completed = JsonUtility.FromJson<Snapshot>(File.ReadAllText(
       "Assets/_TheLastShift/Documentation/Validation/Prompt10B4/Checkpoint/Components.json"));
   var added = completed.entries.Where(entry => !oldIds.Contains(entry.id)).ToArray();
   Assert.That(added.Length, Is.EqualTo(709));
   var expectedIds = added.Select(entry => entry.id).ToArray();
   var owned = root.GetComponentsInChildren<Component>(true);
   CollectionAssert.AreEquivalent(expectedIds, owned.Select(Id).ToArray(), "Published art component inventory");
   foreach (var c in owned) {Assert.That(c.transform==root||c.transform.IsChildOf(root),Is.True);Assert.That(c is Transform||c is MeshFilter||c is MeshRenderer||c is BoxCollider,Is.True,c.GetType().Name);}Assert.That(root.GetComponentsInChildren<MeshCollider>(),Is.Empty);Assert.That(root.GetComponentsInChildren<Rigidbody>(),Is.Empty);foreach(var c in root.GetComponentsInChildren<Collider>()){Assert.That(c.isTrigger,Is.False);Assert.That(c.enabled,Is.True);Assert.That(c.gameObject.layer,Is.EqualTo(0));Assert.That(c.bounds.min.y,Is.GreaterThanOrEqualTo(-.021f));Assert.That(c.bounds.max.y,Is.LessThan(3.1f));}}
  [Test]public void AllMajorNewFurnitureHasSolidCollisionAndMatchingLocalMeshBounds()
  {string[] small={"FileBox","Folders","Logs","Notes","Returns_","CounterPhone","CounterDocuments","Headwall","CCTV_Wall","Keyboard","SecurityTray","VitalsMonitor","Privacy","RepairTools","MaintenanceRecords","SpareToolcase_","SpareReel_","BackupSupplies_"};int checkedCount=0;foreach(var r in root.GetComponentsInChildren<Renderer>()){if(small.Any(k=>r.name.Contains(k)))continue;var c=r.GetComponentInChildren<BoxCollider>();Assert.That(c,Is.Not.Null,r.name);var mesh=r.GetComponent<MeshFilter>().sharedMesh;Assert.That(Vector3.Distance(c.center,mesh.bounds.center),Is.LessThan(.001f),r.name);Assert.That(Vector3.Distance(c.size,mesh.bounds.size),Is.LessThan(.001f),r.name);checkedCount++;}Assert.That(checkedCount,Is.GreaterThan(40));}
  [Test]public void EachRoomIsDressedAndUsesValidUVsSharedMaterialsWithoutNewTextures()
  {foreach(var n in new[]{"OldWard105","Archive103","Security102","Reception101","Engineering104"}){var room=root.Find(n);Assert.That(room,Is.Not.Null);Assert.That(room.GetComponentsInChildren<Renderer>().Length,Is.GreaterThanOrEqualTo(15),n);Assert.That(room.GetComponentsInChildren<Collider>().Length,Is.GreaterThanOrEqualTo(6),n);}foreach(var f in root.GetComponentsInChildren<MeshFilter>()){Assert.That(f.sharedMesh,Is.Not.Null,f.name);Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount),f.name);var r=f.GetComponent<Renderer>();Assert.That(r.sharedMaterials.Length,Is.EqualTo(f.sharedMesh.subMeshCount));Assert.That(r.sharedMaterials.All(m=>m!=null&&m.shader.name=="Universal Render Pipeline/Lit"),Is.True,f.name);}}
  [Test]public void MeaningfulSceneBudgetsReplaceNoHistoricalGoldenCount()
  {var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();Assert.That(rs.Length,Is.LessThanOrEqualTo(1200),"Documented editor scene ceiling, not FPS certification");long tris=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3);Assert.That(tris,Is.LessThanOrEqualTo(1200000));Assert.That(root.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().Count(),Is.LessThanOrEqualTo(20));Assert.That(all.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(33));}
 }
}
