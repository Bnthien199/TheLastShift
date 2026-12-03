using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
namespace TheLastShift.Tests
{
 public sealed class PoweredReadability10B2ATests
 {
  [Serializable]class Entry{public string id="",name="",type="",json="";}
  [Serializable]class Snapshot{public Entry[] entries=Array.Empty<Entry>();}
  [Serializable]class Circuits{public string progression="";public string[] rows=Array.Empty<string>();}
  Scene scene;Transform[] all;LightingStateController controller;SerializedProperty circuits;Snapshot baseline;
  const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B2A/";
  static readonly int[] indices={0,1,2,7,8};static readonly float[] gains={8.5f,9,8,10,10};
  [SetUp]public void Open(){scene=EditorSceneManager.OpenPreviewScene("Assets/_TheLastShift/Scenes/HospitalLevel.unity");all=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();controller=all.Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);circuits=new SerializedObject(controller).FindProperty("circuits");baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));}
  [TearDown]public void Close(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}
  static string Id(UnityEngine.Object o)=>o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Without(string json,params string[] keys){foreach(string key in keys)json=System.Text.RegularExpressions.Regex.Replace(json,"\""+key+"\":(\\{[^}]*\\}|[^,}]+)","\""+key+"\":null");return json;}
  Light L(int i)=>(Light)circuits.GetArrayElementAtIndex(i).FindPropertyRelative("light").objectReferenceValue;
  Type Extra()=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalLightData")).First(t=>t!=null);
  [Test]public void NoComponentsAddedRemovedOrAssetsRepositioned()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));Assert.That(now.Count,Is.EqualTo(baseline.entries.Length));foreach(var b in baseline.entries){Assert.That(now.ContainsKey(b.id),Is.True,b.name);var c=now[b.id];Assert.That(PathOf(c.transform),Is.EqualTo(b.name));if(!(c is Transform))continue;string raw=EditorJsonUtility.ToJson(c);if(b.name.EndsWith("/InspectionLighting/Reception")){Assert.That(Without(raw,"m_LocalRotation","m_LocalEulerAnglesHint"),Is.EqualTo(Without(b.json,"m_LocalRotation","m_LocalEulerAnglesHint")));Assert.That(Vector3.Dot(c.transform.forward,Vector3.down),Is.GreaterThan(.999f));}else Assert.That(raw,Is.EqualTo(b.json),b.name);}}
  [Test]public void CollidersMeshesGameplayAudioAndCameraAreByteIdentical()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));foreach(var b in baseline.entries){var c=now[b.id];if(c is Transform||c is Renderer||c is Light||c==controller||c.GetType()==Extra())continue;Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json),b.name+" / "+b.type);}}
  [Test]public void ThirtyReferencesAllEmergencyValuesAndUnrelatedGainsArePreserved()
  {Assert.That(circuits.arraySize,Is.EqualTo(30));var b=JsonUtility.FromJson<Circuits>(File.ReadAllText(E+"Checkpoint/Circuits30.json"));Assert.That(Id(new SerializedObject(controller).FindProperty("progression").objectReferenceValue),Is.EqualTo(b.progression));var approved=ApprovedCircuitExpectations.Read();for(int i=0;i<30;i++){var row=approved[i].Split('|');var c=circuits.GetArrayElementAtIndex(i);Assert.That(Id(c.FindPropertyRelative("light").objectReferenceValue),Is.EqualTo(row[0]));Assert.That(c.FindPropertyRelative("emergencyIntensity").floatValue,Is.EqualTo(float.Parse(row[1],System.Globalization.CultureInfo.InvariantCulture)));float on=float.Parse(row[2],System.Globalization.CultureInfo.InvariantCulture);Assert.That(c.FindPropertyRelative("poweredIntensity").floatValue,Is.EqualTo(on));Assert.That(Id(c.FindPropertyRelative("diffuser").objectReferenceValue),Is.EqualTo(row[3]));Assert.That(JsonUtility.ToJson(c.FindPropertyRelative("emissionColor").colorValue),Is.EqualTo(row[4]));}}
  [Test]public void AllTwelveFloor03SourceComponentsAndTransformsAreUnchanged()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));foreach(var b in baseline.entries.Where(b=>b.name.Contains("/Floor03/PoweredLighting03/")))Assert.That(EditorJsonUtility.ToJson(now[b.id]),Is.EqualTo(b.json),b.name);}
  [Test]public void OnlyFiveExistingLightConfigurationsChanged()
  {var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));var changed=indices.Select(i=>L(i)).ToArray();int lights=0;foreach(var b in baseline.entries){var c=now[b.id];if(c is Light){lights++;if(changed.Contains((Light)c))Assert.That(Without(EditorJsonUtility.ToJson(c),"m_Type","m_Range","m_SpotAngle","m_InnerSpotAngle","m_Intensity","m_RenderingLayerMask"),Is.EqualTo(Without(b.json,"m_Type","m_Range","m_SpotAngle","m_InnerSpotAngle","m_Intensity","m_RenderingLayerMask")));else Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json));}if(c.GetType()==Extra()){if(changed.Any(l=>l.transform==c.transform))Assert.That(Without(EditorJsonUtility.ToJson(c),"m_RenderingLayersMask"),Is.EqualTo(Without(b.json,"m_RenderingLayersMask")));else Assert.That(EditorJsonUtility.ToJson(c),Is.EqualTo(b.json));}}Assert.That(lights,Is.EqualTo(33));}
  [Test]public void RendererChangesOnlyAddLocalLayerBitsAndRetainGeometryAndMaterials()
  {var now=all.SelectMany(t=>t.GetComponents<Renderer>()).ToDictionary(r=>Id(r));foreach(var b in baseline.entries.Where(b=>now.ContainsKey(b.id))){var r=now[b.id];uint original=uint.Parse(System.Text.RegularExpressions.Regex.Match(b.json,"\"m_RenderingLayerMask\":([0-9]+)").Groups[1].Value);Assert.That(r.renderingLayerMask&original,Is.EqualTo(original),b.name);uint added=r.renderingLayerMask&~original;Assert.That(added&~28u,Is.Zero);Assert.That(Without(EditorJsonUtility.ToJson(r),"m_RenderingLayerMask"),Is.EqualTo(Without(b.json,"m_RenderingLayerMask")),b.name);if(added!=0){bool reception=b.name.Contains("Reception")||b.name.Contains("Room101")||b.name.Contains("_101")||b.name.EndsWith("Roof_Reception");bool corridor=b.name.Contains("Floor01/Structure")||b.name.Contains("Floor01/Corridor")||b.name.Contains("CorridorDetails01")||b.name.Contains("Corridor01")||b.name.Contains("CorridorWayfinding")||b.name.Contains("EngineeringDoor_104")||b.name.Contains("StairPowerGate")||b.name.Contains("Floor01_Ceilings/Ceiling_Corridor");bool stairs=b.name.Contains("Stair")||b.name.Contains("Flight03_")||b.name.Contains("Rail03_");Assert.That(reception||corridor||stairs,Is.True,b.name);}}}
  [Test]public void GeneratorEventDrivesAllThirtyWithoutAnotherPowerAuthority()
  {Assert.That(all.SelectMany(t=>t.GetComponents<LightingStateController>()).Count(),Is.EqualTo(1));typeof(LightingStateController).GetMethod("OnEnable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(controller,null);controller.RefreshPowerState();Assert.That(controller.IsPowered,Is.False);for(int i=0;i<30;i++){var c=circuits.GetArrayElementAtIndex(i);float off=c.FindPropertyRelative("emergencyIntensity").floatValue;Assert.That(L(i).intensity,Is.EqualTo(off).Within(.0001f));Assert.That(L(i).enabled,Is.EqualTo(off>0));}var m=all.Select(t=>t.GetComponent<GameProgressionManager>()).Single(p=>p!=null);Assert.That(m.SetFlag(GameProgressionManager.PowerRestored),Is.True);Assert.That(controller.IsPowered,Is.True);for(int i=0;i<30;i++)Assert.That(L(i).intensity,Is.EqualTo(circuits.GetArrayElementAtIndex(i).FindPropertyRelative("poweredIntensity").floatValue).Within(.0001f));Assert.That(m.SetFlag(GameProgressionManager.PowerRestored),Is.False);}
  [Test]public void CorrectCoverageAndNativeUrpLayersAreUsedWithoutShadows()
  {foreach(int i in indices){uint expected=i==7?4u:i==8?16u:8u;var l=L(i);Assert.That((uint)l.renderingLayerMask,Is.EqualTo(expected));Assert.That((uint)(UnityEngine.RenderingLayerMask)Extra().GetProperty("renderingLayers").GetValue(l.GetComponent(Extra()),null),Is.EqualTo(expected));Assert.That(l.shadows,Is.EqualTo(LightShadows.None));if(i!=8){Assert.That(l.type,Is.EqualTo(LightType.Spot));Assert.That(l.spotAngle,Is.EqualTo(156));Assert.That(l.innerSpotAngle,Is.GreaterThanOrEqualTo(132));Assert.That(Vector3.Dot(l.transform.forward,Vector3.down),Is.GreaterThan(.999f));}else {
       // The fixture-mounted spot and its cone were approved in 10D.11B.
       Assert.That(l.type, Is.EqualTo(LightType.Spot));
       Assert.That(l.range, Is.EqualTo(15.5f));
       Assert.That(l.spotAngle, Is.EqualTo(146f));
       Assert.That(l.innerSpotAngle, Is.EqualTo(116f));
       Assert.That(l.transform.parent.name, Is.EqualTo("LandingFixture_Mount10D11"));
   }}}
 }
}
