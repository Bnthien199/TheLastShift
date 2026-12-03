using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Environment;
namespace TheLastShift.Tests
{
 public sealed class ReceptionArt10B2Tests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  Scene scene;Transform[] all;Transform art;
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B2/";
  const string A="Assets/_TheLastShift/Art/Prompt10B2/";
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();art=all.Single(t=>t.name=="EnvironmentArt_10B2");}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  static string WithoutLayer(string json)=>System.Text.RegularExpressions.Regex.Replace(json,"\"m_RenderingLayerMask\":[0-9]+","\"m_RenderingLayerMask\":0");
  static string Id(UnityEngine.Object c)=>c==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(c).ToString();
  [Test]public void EveryOriginalComponentAndGameplayPropertyRemains()
  {
   var b=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));int lightMoves=0;
   foreach(var row in b.entries){Assert.That(now.ContainsKey(row.id),Is.True,row.name);var c=now[row.id];if(c is Renderer||c is MeshFilter||c is Light||c is LightingStateController||c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalLightData")continue; /* Lighting details are strictly protected by PoweredReadability10B2ATests. */if(c is Transform&&row.name.EndsWith("/InspectionLighting/Reception")){Assert.That(Vector3.Distance(c.transform.position,new Vector3(-19.4f,2.9f,-7.25f)),Is.LessThan(.001));lightMoves++;continue;}Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(row.json),row.name+" "+row.type);}Assert.That(lightMoves,Is.EqualTo(1));
  }
  [Test]public void Floor03VisualsAreUnchangedFrom10B2Checkpoint()
  {var b=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));foreach(var row in b.entries.Where(e=>e.name.Contains("/Floor03/")))Assert.That(WithoutLayer(EditorJsonUtility.ToJson(now[row.id])),Is.EqualTo(WithoutLayer(row.json)),row.name);}
  [Test]public void ThirtyCircuitGainsReferencesAndOrderingAreIdentical()
  {
   var c=all.Select(t=>t.GetComponent<LightingStateController>()).Single(t=>t!=null);var so=new SerializedObject(c);var cs=so.FindProperty("circuits");Assert.That(cs.arraySize,Is.EqualTo(30));var original=JsonUtility.FromJson<Circuits>(File.ReadAllText(E+"Checkpoint/Circuits30.json"));var rows=Enumerable.Range(0,30).Select(i=>{var p=cs.GetArrayElementAtIndex(i);return Id(p.FindPropertyRelative("light").objectReferenceValue)+"|"+p.FindPropertyRelative("emergencyIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+p.FindPropertyRelative("poweredIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+Id(p.FindPropertyRelative("diffuser").objectReferenceValue)+"|"+JsonUtility.ToJson(p.FindPropertyRelative("emissionColor").colorValue);}).ToArray();// 10B.2A intentionally updates only five powered values; keep every reference/OFF/diffuser/emission check.
   original.rows=ApprovedCircuitExpectations.Read();
   CollectionAssert.AreEqual(original.rows,rows);Assert.That(Id(so.FindProperty("progression").objectReferenceValue),Is.EqualTo(original.progression));
  }
  [Serializable]class Circuits{public string progression="";public string[] rows=Array.Empty<string>();}
  [Test]public void NewArtCannotBlockRaycastsOrCreateGameplayOrLighting()
  {Assert.That(art.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<Rigidbody>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<Light>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<AudioSource>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<Camera>(true),Is.Empty);Assert.That(art.GetComponentsInChildren<Canvas>(true),Is.Empty);foreach(var r in art.GetComponentsInChildren<Renderer>())Assert.That(r.gameObject.layer,Is.EqualTo(2));}
  [Test]public void ReceptionHasOneDeskRealComputingAndSixDetailedWaitingSeats()
  {var r=art.Find("Reception101");Assert.That(r.GetComponentsInChildren<MeshFilter>().Count(f=>f.name=="StaffDesk_PolyHaven09B"),Is.EqualTo(1));Assert.That(r.Find("StaffComputer_ClassicLaptop").GetComponent<MeshFilter>().sharedMesh.triangles.Length/3,Is.GreaterThan(1000));Assert.That(r.GetComponentsInChildren<MeshFilter>().Count(f=>f.name.StartsWith("WaitingChair_")),Is.EqualTo(6));foreach(string n in new[]{"StaffWorkSurface","StaffStorage_-20","StaffStorage_-16","DeskMonitor","WaitingTable"})Assert.That(all.Single(t=>t.name==n).GetComponent<Renderer>().enabled,Is.False,n);}
  [Test]public void ImportedModelsHaveAuthoredUVAndPlausibleSize()
  {foreach(var f in art.Find("Reception101").GetComponentsInChildren<MeshFilter>().Where(f=>f.name.Contains("Chair")||f.name.Contains("Wheelchair")||f.name=="ArchiveCabinet")){Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount));Assert.That(f.sharedMesh.triangles.Length/3,Is.GreaterThan(1000));Assert.That(f.GetComponent<Renderer>().bounds.size.y,Is.InRange(.7f,2f),f.name);}}
  [Test]public void ReusedLowerStairSkinsRetainAllTwentyOriginalStepColliders()
  {var steps=all.Where(t=>t.parent!=null&&t.parent.name=="CentralStaircase"&&(t.name.StartsWith("StairWest_")||t.name.StartsWith("StairEast_"))).ToArray();Assert.That(steps.Length,Is.EqualTo(20));foreach(var t in steps){Assert.That(t.GetComponent<BoxCollider>().enabled,Is.True);Assert.That(t.GetComponent<Renderer>().enabled,Is.False);}Assert.That(art.Find("Stairwell01to02").GetComponentsInChildren<MeshFilter>().Length,Is.EqualTo(4));}
  [Test]public void AddedArtHasDocumentedBoundedBudget()
  {Assert.That(art.GetComponentsInChildren<Transform>(true).Length,Is.LessThanOrEqualTo(60));Assert.That(art.GetComponentsInChildren<Renderer>(true).Length,Is.LessThanOrEqualTo(45));Assert.That(art.GetComponentsInChildren<MeshFilter>().Sum(f=>(long)f.sharedMesh.triangles.Length/3),Is.LessThanOrEqualTo(180000));Assert.That(art.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Distinct().Count(),Is.LessThanOrEqualTo(16));}
  [Test]public void NewMaterialsUseCorrectColorSpaceAndLinearPackedMaps()
  {foreach(string key in new[]{"classic_laptop","SchoolChair_01","wheelchair_01","drawer_cabinet","worn_tile_floor","painted_plaster_wall"}){var m=AssetDatabase.LoadAssetAtPath<Material>(A+"Materials/"+key+".mat");Assert.That(m.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));var baseMap=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")));var normal=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.GetTexture("_BumpMap")));var packed=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.GetTexture("_MetallicGlossMap")));Assert.That(baseMap.sRGBTexture,Is.True);Assert.That(normal.textureType,Is.EqualTo(TextureImporterType.NormalMap));Assert.That(normal.sRGBTexture,Is.False);Assert.That(packed.sRGBTexture,Is.False);Assert.That(baseMap.maxTextureSize,Is.LessThanOrEqualTo(1024));}}
 }
}
