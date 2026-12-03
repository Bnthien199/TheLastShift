using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace TheLastShift.Tests
{
 public sealed class VisualOptimization10B6Tests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  [Serializable]class Counts{public long triangles;}
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B6/";
  Scene scene;Transform[] all;Snapshot baseline;HashSet<string> changed;
  static string Id(UnityEngine.Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));changed=File.ReadAllLines(E+"ChangedMeshFilters.txt").Select(s=>s.Split('|')[0]).ToHashSet();}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  [Test]public void OriginalTransformsPhysicsGameplayLightingAndPowerOwnersAreByteIdentical()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in baseline.entries){Assert.That(now.ContainsKey(b.id),Is.True,b.name);var c=now[b.id];Assert.That(PathOf(c.transform),Is.EqualTo(b.name));if(c is MeshFilter&&changed.Contains(b.id))continue;var json=EditorJsonUtility.ToJson(c);Assert.That(json,Is.EqualTo(b.json),b.name+" "+b.type);}}
  [Test]public void HeroesAndEveryWatcherVisualRemainUntouched()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);foreach(var b in baseline.entries.Where(e=>e.name.Contains("/TheWatcher/")||e.name.Contains("EnvironmentArt_10B4/Isolation205/")||e.name.EndsWith("/OperatingTable_Source_CC_BY")||e.name.EndsWith("/Experiment303")))Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);}
  [Test]public void NoSceneObjectsComponentsCollidersOrRuntimeOwnersAreAdded()
  {var ids=baseline.entries.Select(e=>e.id).ToHashSet();var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToArray();Assert.That(now.Length,Is.EqualTo(baseline.entries.Length));foreach(var c in now)Assert.That(ids.Contains(Id(c)),Is.True,c.name);Assert.That(all.Any(t=>t.name=="EnvironmentArt_10B6"),Is.False);}
  static string[] Keys(Mesh m,bool positions=true)
  {var v=m.vertices;var n=m.normals;var t=m.tangents;var uv=m.uv;var colors=m.colors;return Enumerable.Range(0,v.Length).Select(i=>(positions?v[i].ToString("R"):"")+"|"+(n.Length==v.Length?n[i].ToString("R"):"")+"|"+(t.Length==v.Length?t[i].ToString("R"):"")+"|"+(uv.Length==v.Length?uv[i].ToString("R"):"")+"|"+(colors.Length==v.Length?colors[i].ToString("R"):"")).ToArray();}
  static Dictionary<string,int> Triangles(Mesh mesh,Material[] mats=null,bool skipZero=false)
  {var result=new Dictionary<string,int>();var keys=Keys(mesh);var vertices=mesh.vertices;for(int sub=0;sub<mesh.subMeshCount;sub++){var ts=mesh.GetTriangles(sub);string mat=mats==null?sub.ToString():AssetDatabase.GetAssetPath(mats[sub]);for(int i=0;i<ts.Length;i+=3){int a=ts[i],b=ts[i+1],c=ts[i+2];if(skipZero&&Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).sqrMagnitude==0)continue;string[] cycles={keys[a]+";"+keys[b]+";"+keys[c],keys[b]+";"+keys[c]+";"+keys[a],keys[c]+";"+keys[a]+";"+keys[b]};string key=mat+"|"+cycles.OrderBy(x=>x,StringComparer.Ordinal).First();int count;result.TryGetValue(key,out count);result[key]=count+1;}}return result;}
  [Test]public void ZeroAreaRemovalPreservesEveryNonzeroSurfaceAndItsUvNormalsAndTangents()
  {foreach(var row in File.ReadAllLines(E+"MeshChanges.csv").Skip(1)){var c=row.Split(',');if(c[2]!="0")continue;var src=AssetDatabase.LoadAssetAtPath<Mesh>(c[1].Trim('"'));var dst=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10B6/Meshes/"+c[0]+".asset");Assert.That(Triangles(dst),Is.EquivalentTo(Triangles(src,null,true)),c[0]);}}
  [Test]public void MicroOptimizationsKeepOriginalShadingUvsAndSubmillimetrePositions()
  {foreach(var row in File.ReadAllLines(E+"MeshChanges.csv").Skip(1)){var c=row.Split(',');if(c[2]=="0")continue;var src=AssetDatabase.LoadAssetAtPath<Mesh>(c[1].Trim('"'));var dst=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10B6/Meshes/"+c[0]+".asset");var sv=src.vertices;var dv=dst.vertices;var sk=Keys(src,false);var dk=Keys(dst,false);var attributes=Enumerable.Range(0,sv.Length).GroupBy(i=>sk[i]).ToDictionary(g=>g.Key,g=>g.Select(i=>sv[i]).ToArray());for(int i=0;i<dv.Length;i++){string key=dk[i];Assert.That(attributes.ContainsKey(key),Is.True,"Changed UV/normal/tangent "+c[0]);Assert.That(attributes[key].Min(v=>Vector3.Distance(v,dv[i])),Is.LessThanOrEqualTo(.00051f),c[0]);}Assert.That(src.subMeshCount,Is.EqualTo(dst.subMeshCount));}}
  [Test]public void RejectedPartitionDoesNotAddDrawSlotsOrAlterGlobalVisualOwners()
  {Assert.That(all.Any(t=>t.name=="EnvironmentArt_10B6"),Is.False);foreach(string name in new[]{"EnvironmentArt_06B","EnvironmentArt_09A"}){var t=all.Single(x=>x.name==name);Assert.That(t.GetComponent<Renderer>().enabled,Is.True);var b=baseline.entries.Single(x=>x.name==PathOf(t)&&x.type==typeof(MeshFilter).FullName);Assert.That(EditorJsonUtility.ToJson(t.GetComponent<MeshFilter>()),Is.EqualTo(b.json));}}
  [Test]public void OriginalBudgetHasRealHeadroomWithoutChangingRendererPhysicsLightLimits()
  {var before=JsonUtility.FromJson<Counts>(File.ReadAllText(E+"BeforeCounts.json"));var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();long tri=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3);Assert.That(tri,Is.LessThanOrEqualTo(1200000));Assert.That(before.triangles-tri,Is.GreaterThanOrEqualTo(60000),"Measured minimum savings for this optimization pass");Assert.That(rs.Length,Is.LessThanOrEqualTo(1200));Assert.That(all.SelectMany(t=>t.GetComponents<Collider>()).Count(),Is.EqualTo(551));Assert.That(all.SelectMany(t=>t.GetComponents<Light>()).Count(),Is.EqualTo(33));Assert.That(all.SelectMany(t=>t.GetComponents<AudioListener>()).Count(),Is.EqualTo(1));}
  [Test]public void FloorThreeMarkersDoorwaysAndReservedFutureRouteRemainClear()
  {var reveal=all.Single(t=>t.name=="Subject017RevealPoint_303");Assert.That(reveal.position,Is.EqualTo(new Vector3(10.5f,8.3f,9)));Assert.That(reveal.GetComponents<Component>().Length,Is.EqualTo(1));Assert.That(all.Single(t=>t.name=="EchoArchiveKeyItem_304").GetComponents<Component>().Length,Is.EqualTo(1));var solids=all.SelectMany(t=>t.GetComponents<BoxCollider>()).Where(c=>c.enabled&&!c.isTrigger&&c.gameObject.activeInHierarchy).ToArray();foreach(var p in new[]{new Vector3(-4.5f,8.93f,1.5f),new Vector3(2.5f,8.93f,1.5f),new Vector3(10.5f,8.93f,1.5f),new Vector3(-5,8.93f,-2.5f),new Vector3(5,8.93f,-2.5f),new Vector3(10.5f,8.93f,9)})Assert.That(solids.Any(c=>c.bounds.Intersects(new Bounds(p,new Vector3(.6f,1.7f,.6f)))),Is.False,p.ToString());Assert.That(all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)),Is.Zero);}
 }
}
