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
 public sealed class Floor03Research10B5Tests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B5/";
  Scene scene;Transform[] all;Transform art,wing;Snapshot before;
  static string Id(UnityEngine.Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Without(string json,params string[] keys){foreach(string key in keys)json=System.Text.RegularExpressions.Regex.Replace(json,"\""+key+"\":(\\{[^}]*\\}|[^,}]+)","\""+key+"\":null");return json;}
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();wing=all.Single(t=>t.name=="Floor03");art=wing.Find("Presentation10B5");before=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  [Test]public void EveryOriginalComponentAndEveryProtectedSystemIsPreserved()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries){Assert.That(now.ContainsKey(b.id),Is.True,b.name);var c=now[b.id];Assert.That(PathOf(c.transform),Is.EqualTo(b.name));if(c is Transform&&c.name=="Floor03")continue;bool proxy=new[]{"Landmark303_EmptyContainmentPlinth","Landmark302_ControlLedge","Landmark304_FileStorage_-7.25","Landmark304_FileStorage_-2.75"}.Contains(c.name);if(proxy&&c is MeshRenderer){Assert.That(Without(EditorJsonUtility.ToJson(c),"m_Enabled"),Is.EqualTo(Without(b.json,"m_Enabled")));continue;}if(proxy&&c is BoxCollider){Assert.That(Without(EditorJsonUtility.ToJson(c),"m_Center","m_Size"),Is.EqualTo(Without(b.json,"m_Center","m_Size")));continue;}if(c is MeshFilter&&c.name=="ResearchDesk_PolyHaven_09B")continue;Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json),b.name+" "+b.type);}}
  [Test]public void NewComponentsAreOnlyRoomLocalVisualsAndSimpleSolids()
  {
   // The next production checkpoint records the entire completed art pass.
   var oldIds = before.entries.Select(entry => entry.id).ToHashSet();
   var completed = JsonUtility.FromJson<Snapshot>(File.ReadAllText(
       "Assets/_TheLastShift/Documentation/Validation/Prompt10B6/Checkpoint/Components.json"));
   var added = completed.entries.Where(entry => !oldIds.Contains(entry.id)).ToArray();
   Assert.That(added.Length, Is.EqualTo(24));
   var expectedIds = added.Select(entry => entry.id).ToArray();
   var owned = art.GetComponentsInChildren<Component>(true);
   CollectionAssert.AreEquivalent(expectedIds, owned.Select(Id).ToArray(), "Published art component inventory");
   foreach (var c in owned) {Assert.That(c.transform==art||c.transform.IsChildOf(art),Is.True,c.name);Assert.That(c is Transform||c is MeshFilter||c is MeshRenderer||c is BoxCollider,Is.True,c.GetType().Name);}Assert.That(art.GetComponentsInChildren<BoxCollider>().Length,Is.EqualTo(5));foreach(var c in art.GetComponentsInChildren<BoxCollider>()){Assert.That(c.enabled&&!c.isTrigger,Is.True);Assert.That(c.gameObject.layer,Is.EqualTo(0));}Assert.That(art.GetComponentsInChildren<MeshCollider>(),Is.Empty);Assert.That(art.GetComponentsInChildren<Rigidbody>(),Is.Empty);Assert.That(art.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(),Is.Empty);}
  [Test]public void GlobalAndOriginalWingBudgetsRemainUnchanged()
  {var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();long tri=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3);Assert.That(tri,Is.LessThanOrEqualTo(1200000));Assert.That(rs.Length,Is.LessThanOrEqualTo(1200));Assert.That(wing.GetComponentsInChildren<Transform>(true).Length,Is.LessThanOrEqualTo(180));Assert.That(wing.GetComponentsInChildren<Renderer>(true).Length,Is.LessThanOrEqualTo(140));Assert.That(all.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(33));Assert.That(all.SelectMany(t=>t.GetComponents<AudioListener>()).Count(),Is.EqualTo(1));}
  [Test]public void DoorwaysCentralCorridorRevealAndArchiveMarkerStayClear()
  {var solids=art.GetComponentsInChildren<BoxCollider>().Concat(wing.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("Landmark"))).ToArray();foreach(var p in new[]{new Vector3(-4.5f,8.93f,1.5f),new Vector3(2.5f,8.93f,1.5f),new Vector3(10.5f,8.93f,1.5f),new Vector3(-5,8.93f,-2.5f),new Vector3(5,8.93f,-2.5f),new Vector3(-5,8.93f,-6),new Vector3(10.5f,8.93f,9)})Assert.That(solids.Any(c=>c.enabled&&c.bounds.Intersects(new Bounds(p,new Vector3(.9f,1.8f,.9f)))),Is.False,p.ToString());for(float x=-8;x<=14;x+=.5f)Assert.That(solids.Any(c=>c.bounds.Intersects(new Bounds(new Vector3(x,8.9f,-.5f),new Vector3(.7f,1.7f,1.6f)))),Is.False,"central pursuit corridor "+x);for(float z=2;z<=10.5f;z+=.5f)Assert.That(solids.Any(c=>c.bounds.Intersects(new Bounds(new Vector3(10.5f,8.8f,z),new Vector3(1.2f,1.4f,.7f)))),Is.False,"future reveal-exit route "+z);foreach(string n in new[]{"Subject017RevealPoint_303","EchoArchiveKeyItem_304","EchoResearchDesk_301","ObservationConsole_302"})Assert.That(all.Single(t=>t.name==n).GetComponents<Component>().Length,Is.EqualTo(1));}
  [Test]public void ObservationPaneAndStairCollidersRemainByteIdentical()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in before.entries.Where(e=>e.name.Contains("Stair")||e.name.Contains("ObservationPane")||e.name.Contains("ObservationPartition")))Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);Assert.That(art.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Observation302").Single().bounds.max.x,Is.LessThan(5.9f));}
  [Test]public void ReusedMeshesHaveUvLitMaterialsAndCorrectLightLayers()
  {foreach(var f in art.GetComponentsInChildren<MeshFilter>()){Assert.That(f.sharedMesh,Is.Not.Null);Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount),f.name);var r=f.GetComponent<Renderer>();Assert.That(r.renderingLayerMask,Is.EqualTo(3u));Assert.That(r.sharedMaterials.Length,Is.EqualTo(f.sharedMesh.subMeshCount),f.name);foreach(var m in r.sharedMaterials){Assert.That(m,Is.Not.Null);Assert.That(m.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));Assert.That(m.IsKeywordEnabled("_EMISSION"),Is.False);}}Assert.That(File.ReadAllText(E+"MeshOptimization.csv"),Does.Contain("HospitalBed_Floor03").And.Contain("OperatorChair_Floor03"));}
  [Test]public void NoMissingScriptsPrefabsOrUnintendedUiOwners()
  {Assert.That(all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)),Is.Zero);Assert.That(all.Any(t=>PrefabUtility.GetPrefabInstanceStatus(t.gameObject)==PrefabInstanceStatus.MissingAsset),Is.False);Assert.That(art.GetComponentsInChildren<MonoBehaviour>(),Is.Empty);Assert.That(art.GetComponentsInChildren<Canvas>(),Is.Empty);}
 }
}

