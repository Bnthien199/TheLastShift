using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastShift.Environment;
namespace TheLastShift.Tests
{
 public sealed class HorrorPolish06CRTests
 {
  static CorridorLightInstability Fixture(out GameObject go,out Light light)
  {go=new GameObject("Flicker fixture");light=go.AddComponent<Light>();light.intensity=2;var fx=go.AddComponent<CorridorLightInstability>();typeof(CorridorLightInstability).GetField("fixtures",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(fx,new[]{light});return fx;}
  [Test]public void InstabilityIsBoundedSlowAndUnsynchronised()
  {bool varies=false,different=false;float previous=CorridorLightInstability.SampleMultiplier(0,0);for(int i=1;i<6000;i++){float t=i/30f,v=CorridorLightInstability.SampleMultiplier(t,0);Assert.That(v,Is.InRange(.78f,1f));Assert.That(Mathf.Abs(v-previous),Is.LessThan(.025f));if(Mathf.Abs(v-.95f)>.015f)varies=true;if(Mathf.Abs(v-CorridorLightInstability.SampleMultiplier(t,1))>.03f)different=true;previous=v;}Assert.That(varies&&different,Is.True);}
  [Test]public void RepeatedTicksNeverAccumulateDimming()
  {GameObject go;Light l;var fx=Fixture(out go,out l);try{for(int i=0;i<10000;i++)fx.TickAt(i*.016f);Assert.That(l.intensity,Is.InRange(1.56f,2));fx.RestoreSteadyState();Assert.That(l.intensity,Is.EqualTo(2));}finally{Object.DestroyImmediate(go);}}
  [Test]public void AuthoritativePowerAndEventRefreshReplaceTheBaseline()
  {GameObject go;Light l;var fx=Fixture(out go,out l);try{fx.TickAt(4);l.intensity=4;fx.TickAt(40);Assert.That(l.intensity,Is.InRange(3.12f,4));l.intensity=.5f;fx.TickAt(90);Assert.That(l.intensity,Is.InRange(.39f,.5f));typeof(CorridorLightInstability).GetMethod("OnDisable",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(fx,null);Assert.That(l.intensity,Is.EqualTo(.5f));}finally{Object.DestroyImmediate(go);}}
  [Test]public void InstabilityTargetsOnlyFourApprovedCorridorSources()
  {var s=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");try{var fx=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CorridorLightInstability>(true)).Single();var p=new SerializedObject(fx).FindProperty("fixtures");var names=Enumerable.Range(0,p.arraySize).Select(i=>p.GetArrayElementAtIndex(i).objectReferenceValue.name).ToArray();Assert.That(names,Is.EquivalentTo(new[]{"Corridor1_2","Corridor2_0","Corridor2_1","Corridor2_3"}));}finally{EditorSceneManager.ClosePreviewScene(s);}}
  [TestCase("Pickup_FlashlightPickup_101",.25f,.32f)]
  [TestCase("Pickup_SecurityKeycard_102",.085f,.09f)]
  [TestCase("Pickup_Fuse01_103",.11f,.13f)]
  [TestCase("Pickup_Fuse02_104",.11f,.13f)]
  public void CorrectedVisualStaysInsideItsInteractionVolume(string name,float min,float max)
  {var s=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");try{var t=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name);var renderers=t.GetComponentsInChildren<Renderer>(true);Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);Assert.That(Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z)),Is.InRange(min,max));var hit=t.GetComponent<Collider>().bounds;hit.Expand(.001f);Assert.That(hit.Contains(b.min)&&hit.Contains(b.max),Is.True); }finally{EditorSceneManager.ClosePreviewScene(s);}}
 }
}
