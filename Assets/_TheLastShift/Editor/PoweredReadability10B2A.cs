using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
using Object=UnityEngine.Object;
namespace TheLastShift.Editor
{
 // Explicit editor-only lighting authoring. Reuses the existing 30-circuit power authority.
 public static class PoweredReadability10B2A
 {
  public const string ScenePath="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B2A/";
  public static readonly int[] ChangedCircuits={0,1,2,7,8};
  static Transform[] All()=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Id(Object o)=>o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static LightingStateController Controller()=>All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);
  public static uint TargetBit(string p)
  {
   if(p.Contains("/CentralStaircase/")||p.Contains("/StairDetails/")||p.Contains("/Stairwell01to02/")||p.Contains("/StairContinuation_02_to_03/")||p.EndsWith("/Ceiling_Stairwell")||p.EndsWith("/Roof_Stairwell")||p.Contains("/Floor03/Presentation10B/Flight03_")||p.Contains("/Floor03/Presentation10B/Rail03_")||p.EndsWith("/FrozenSigns/Stair01")||p.EndsWith("/FrozenSigns/Stair02"))return 16;
   if(p.EndsWith("/FrozenSigns/CorridorWayfinding10B2")||p.Contains("/Floor01/Structure/")||p.Contains("/Floor01/Corridor/")||p.Contains("/CorridorDetails01/")||p.Contains("/EnvironmentArt_10B2/Corridor01/")||p.StartsWith("EnvironmentArt_10B2/Corridor01/")||p.EndsWith("/Ceiling_Corridor")&&p.Contains("Floor01_Ceilings")||p.Contains("/EngineeringDoor_104/"))return 8;
   if(p.Contains("/Room101_Reception/")||p.Contains("/ReceptionDetails/")||p.StartsWith("EnvironmentArt_10B2/Reception101/")||p.Contains("/Pickup_FlashlightPickup_101/")||p.Contains("/Document_security_shift_101/")||p.Contains("/MainExitDoor_101/")||p.EndsWith("/Ceiling_Room101")||p.EndsWith("/Roof_Reception"))return 4;
   if(p.Contains("/StairPowerGate_West/")||p.Contains("/StairPowerGate_East/"))return 8|16;
   return 0;
  }
  static Type Extra()=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalLightData")).First(t=>t!=null);
  public static void Apply()
  {
   var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!=ScenePath||scene.isDirty)throw new Exception("Clean saved HospitalLevel required");if(!File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint first");
   var all=All();foreach(var r in all.SelectMany(t=>t.GetComponents<Renderer>()))r.renderingLayerMask|=TargetBit(PathOf(r.transform));
   var so=new SerializedObject(Controller());var cs=so.FindProperty("circuits");if(cs.arraySize!=30)throw new Exception("30 circuits required");
   foreach(int i in ChangedCircuits)
   {
    var c=cs.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;uint mask=i==7?4u:i==8?16u:8u;
    if(i<3){l.range=12;l.spotAngle=156;l.innerSpotAngle=134;c.FindPropertyRelative("poweredIntensity").floatValue=i==0?8.5f:i==1?9:8;}
    else if(i==7){l.type=LightType.Spot;l.transform.rotation=Quaternion.LookRotation(Vector3.down);l.range=14;l.spotAngle=156;l.innerSpotAngle=132;c.FindPropertyRelative("poweredIntensity").floatValue=10;}
    else{c.FindPropertyRelative("poweredIntensity").floatValue=10;}
    l.renderingLayerMask=(int)mask;var data=l.GetComponent(Extra());if(data==null)throw new Exception("Missing existing URP data "+l.name);Extra().GetProperty("renderingLayers").SetValue(data,(UnityEngine.RenderingLayerMask)mask,null);EditorUtility.SetDirty(data);
   }
   so.ApplyModifiedPropertiesWithoutUndo();Controller().RefreshPowerState();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Audit("After");Validate();
  }
  public static void Audit(string phase)
  {
   var all=All();var cs=new SerializedObject(Controller()).FindProperty("circuits");var rows=new List<string>{"Index,Name,Type,Range,Outer,Inner,Emergency,Powered,UnityMask,URPMask,Position,Forward"};
   for(int i=0;i<cs.arraySize;i++){var c=cs.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;var data=l.GetComponent(Extra());var mask=(UnityEngine.RenderingLayerMask)Extra().GetProperty("renderingLayers").GetValue(data,null);rows.Add(i+","+l.name+","+l.type+","+l.range+","+l.spotAngle+","+l.innerSpotAngle+","+c.FindPropertyRelative("emergencyIntensity").floatValue+","+c.FindPropertyRelative("poweredIntensity").floatValue+","+l.renderingLayerMask+","+(uint)mask+",\""+l.transform.position.ToString("F3")+"\",\""+l.transform.forward.ToString("F3")+"\"");}
   File.WriteAllLines(E+phase+"Circuits.csv",rows);File.WriteAllLines(E+phase+"RendererLayers.csv",all.SelectMany(t=>t.GetComponents<Renderer>()).Select(r=>Id(r)+",\""+PathOf(r.transform)+"\","+r.renderingLayerMask));
   File.WriteAllText(E+phase+"Counts.txt","Objects="+all.Length+"\nComponents="+all.Sum(t=>t.GetComponents<Component>().Length)+"\nRenderers="+all.SelectMany(t=>t.GetComponents<Renderer>()).Count()+"\nLights="+all.SelectMany(t=>t.GetComponents<Light>()).Count()+"\nShadowLights="+all.SelectMany(t=>t.GetComponents<Light>()).Count(l=>l.shadows!=LightShadows.None)+"\nCircuits="+cs.arraySize+"\n");
  }
  static string Without(string json,params string[] names)
  {var j=Newtonsoft.Json.Linq.JObject.Parse(json);foreach(var p in j.Descendants().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p=>names.Contains(p.Name)).ToArray())p.Remove();return j.ToString(Newtonsoft.Json.Formatting.None);}
  public static void Validate()
  {
   var baseline=JsonUtility.FromJson<Floor03Polish10B.Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var all=All();var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));if(now.Count!=baseline.entries.Length)throw new Exception("Component count changed");var cs=new SerializedObject(Controller()).FindProperty("circuits");var lights=ChangedCircuits.Select(i=>(Light)cs.GetArrayElementAtIndex(i).FindPropertyRelative("light").objectReferenceValue).ToArray();var changes=new List<string>();
   foreach(var b in baseline.entries)
   {
    Component c;if(!now.TryGetValue(b.id,out c)||PathOf(c.transform)!=b.name)throw new Exception("Removed/moved original "+b.name);string json=EditorJsonUtility.ToJson(c);if(json==b.json)continue;bool okay=false;
    if(c is Renderer&&TargetBit(b.name)!=0)okay=Without(json,"m_RenderingLayerMask")==Without(b.json,"m_RenderingLayerMask");
    if(c is Light&&lights.Contains((Light)c))okay=Without(json,"m_Type","m_Range","m_SpotAngle","m_InnerSpotAngle","m_Intensity","m_RenderingLayerMask")==Without(b.json,"m_Type","m_Range","m_SpotAngle","m_InnerSpotAngle","m_Intensity","m_RenderingLayerMask");
    if(c.GetType()==Extra()&&lights.Any(l=>l.transform==c.transform))okay=Without(json,"m_RenderingLayersMask")==Without(b.json,"m_RenderingLayersMask");
    if(c is Transform&&b.name.EndsWith("/InspectionLighting/Reception"))okay=Without(json,"m_LocalRotation","m_LocalEulerAnglesHint")==Without(b.json,"m_LocalRotation","m_LocalEulerAnglesHint");
    if(c==Controller())okay=true;
    if(!okay)throw new Exception("Unexpected component change "+b.name+" / "+b.type);changes.Add(b.type+" "+b.name);
   }
   var before=JsonUtility.FromJson<Floor03Polish10B.Circuits>(File.ReadAllText(E+"Checkpoint/Circuits30.json"));var after=Floor03Polish10B.CircuitSnapshot(Controller(),30);if(before.progression!=after.progression)throw new Exception("Power owner changed");for(int i=0;i<30;i++){var b=before.rows[i].Split('|');var a=after.rows[i].Split('|');for(int j=0;j<b.Length;j++)if(!(ChangedCircuits.Contains(i)&&j==2)&&a[j]!=b[j])throw new Exception("Unexpected circuit field "+i+" / "+j);}
   changes.Add("Original components="+baseline.entries.Length+"; unexpected=0; all positions, colliders, meshes, materials, gameplay scripts and camera unchanged; 30 references/OFF values preserved; Floor03 circuits 18..29 identical.");File.WriteAllLines(E+"SceneIntegrity.txt",changes);Debug.Log(changes.Last());
  }
  public static void Capture(string phase)
  {
   string[] names={"Reception","StaffWorkstation","Corridor","DoorWallDetail","StairFloor01","StairFloor02","StairFloor03"};
   Vector3[] pos={new Vector3(-23,1.65f,-3),new Vector3(-21.2f,1.65f,-12.8f),new Vector3(-10,1.65f,.2f),new Vector3(-9.8f,1.65f,.8f),new Vector3(1,1.65f,-3.8f),new Vector3(5,5.65f,-3.2f),new Vector3(5,9.65f,-3.2f)};
   Vector3[] aim={new Vector3(-18,1.1f,-9.1f),new Vector3(-19.1f,1.05f,-11.2f),new Vector3(12,1.5f,0),new Vector3(-7,1,-2.5f),new Vector3(1,2,-11),new Vector3(1,5.3f,-10),new Vector3(1,8.7f,-10)};
   var oldRT=RenderTexture.active;var temp=new List<GameObject>();var stats=new List<string>{"File,MeanCenterSrgbLuma,MedianCenterSrgbLuma,CenterPercentAbove0p1"};
   try
   {
    for(int state=0;state<2;state++)
    {
     if(state==1)All().Select(t=>t.GetComponent<GameProgressionManager>()).Single(m=>m!=null).SetFlag(GameProgressionManager.PowerRestored);Controller().RefreshPowerState();
     for(int i=0;i<names.Length;i++)
     {
      var go=new GameObject("10B2A_EvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};temp.Add(go);var cam=go.AddComponent<Camera>();var source=Camera.main;cam.CopyFrom(source);foreach(var sc in source.GetComponents<Component>().Where(c=>c!=null&&c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")){var copy=go.AddComponent(sc.GetType());EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(sc),copy);}
      cam.transform.position=pos[i];cam.transform.LookAt(aim[i]);cam.fieldOfView=65;cam.aspect=1920f/1080;cam.nearClipPlane=.05f;cam.farClipPlane=120;cam.targetTexture=null;
      var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
      try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();string file=phase+"_"+names[i]+"_Power"+(state==0?"Off":"On")+".png";File.WriteAllBytes(E+file,tex.EncodeToPNG());var values=new List<float>();for(int y=108;y<972;y+=12)for(int x=192;x<1728;x+=12){var c=tex.GetPixel(x,y);values.Add(c.r*.2126f+c.g*.7152f+c.b*.0722f);}values.Sort();stats.Add(file+","+values.Average()+","+values[values.Count/2]+","+100f*values.Count(v=>v>.1f)/values.Count);}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(go);temp.Remove(go);}
     }
    }
   }
   finally{RenderTexture.active=oldRT;foreach(var g in temp)if(g!=null)Object.DestroyImmediate(g);EditorSceneManager.OpenScene(ScenePath);}
   File.WriteAllLines(E+phase+"ImageMetrics.csv",stats);AssetDatabase.Refresh();
  }
 }
}

