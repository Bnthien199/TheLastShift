using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
using Object=UnityEngine.Object;
namespace TheLastShift.Editor
{
 // Explicit scene authoring only. No startup hook or new runtime power system.
 public static class Floor03Polish10B
 {
  public const string ScenePath=Floor03Blockout10A.ScenePath;
  public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B/";
  const string Art="Assets/_TheLastShift/Art/Prompt10B/";
  [Serializable] public class Entry {public string id,name,type,json;}
  [Serializable] public class Snapshot {public Entry[] entries;}
  [Serializable] public class Circuits {public string progression;public string[] rows;}
  static Transform[] All()=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Id(Object o)=>o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static string Canonical(Component c)=>EditorJsonUtility.ToJson(c);
  static Transform Root()=>All().Single(t=>t.name=="Floor03");
  static LightingStateController Controller()=>All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);
  public static Circuits CircuitSnapshot(LightingStateController c,int count)
  {
   var so=new SerializedObject(c);var cs=so.FindProperty("circuits");var rows=new List<string>();
   for(int i=0;i<count;i++){var p=cs.GetArrayElementAtIndex(i);rows.Add(Id(p.FindPropertyRelative("light").objectReferenceValue)+"|"+p.FindPropertyRelative("emergencyIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+p.FindPropertyRelative("poweredIntensity").floatValue.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+Id(p.FindPropertyRelative("diffuser").objectReferenceValue)+"|"+JsonUtility.ToJson(p.FindPropertyRelative("emissionColor").colorValue));}
   return new Circuits{progression=Id(so.FindProperty("progression").objectReferenceValue),rows=rows.ToArray()};
  }
  public static void CheckpointAndBefore()
  {
   var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath||scene.isDirty||EditorApplication.isPlaying)throw new Exception("Need clean saved HospitalLevel in EditMode");
   if(File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint already exists");
   File.WriteAllText(E+"Checkpoint/Components.json",JsonUtility.ToJson(new Snapshot{entries=All().SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).Select(c=>new Entry{id=Id(c),name=PathOf(c.transform),type=c.GetType().FullName,json=Canonical(c)}).ToArray()}));
   File.WriteAllText(E+"Checkpoint/OriginalCircuits.json",JsonUtility.ToJson(CircuitSnapshot(Controller(),18)));WriteCounts("Before");Capture("Before");
  }
  sealed class Geometry
  {
   public readonly List<Vector3> v=new List<Vector3>(),normal=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int>[] triangles={new List<int>(),new List<int>()};
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat=0)
   {var n=Vector3.Cross(b-a,c-a).normalized;int start=v.Count;v.AddRange(new[]{a,b,c,d});normal.AddRange(new[]{n,n,n,n});uv.AddRange(new[]{new Vector2(0,0),new Vector2(Vector3.Distance(a,b)/3,0),new Vector2(Vector3.Distance(a,b)/3,Vector3.Distance(b,c)/3),new Vector2(0,Vector3.Distance(a,d)/3)});triangles[mat].AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}
   public void Tube(Vector3 a,Vector3 b,float radius,int mat=0,int sides=12)
   {
    var dir=(b-a).normalized;var u=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Vector3.forward:Vector3.up).normalized;var w=Vector3.Cross(dir,u).normalized;
    for(int i=0;i<sides;i++){float t=i*Mathf.PI*2/sides,s=(i+1)*Mathf.PI*2/sides;var n=u*Mathf.Cos(t)+w*Mathf.Sin(t);var m=u*Mathf.Cos(s)+w*Mathf.Sin(s);Quad(a+n*radius,a+m*radius,b+m*radius,b+n*radius,mat);Quad(a,a+m*radius,a+n*radius,a,mat);Quad(b,b+n*radius,b+m*radius,b,mat);}
   }
   public void Cuboid(Vector3 c,Vector3 size,int mat=0)
   {var p=new[]{c+Vector3.Scale(size,new Vector3(-.5f,-.5f,-.5f)),c+Vector3.Scale(size,new Vector3(.5f,-.5f,-.5f)),c+Vector3.Scale(size,new Vector3(.5f,.5f,-.5f)),c+Vector3.Scale(size,new Vector3(-.5f,.5f,-.5f)),c+Vector3.Scale(size,new Vector3(-.5f,-.5f,.5f)),c+Vector3.Scale(size,new Vector3(.5f,-.5f,.5f)),c+Vector3.Scale(size,new Vector3(.5f,.5f,.5f)),c+Vector3.Scale(size,new Vector3(-.5f,.5f,.5f))};foreach(var f in new[]{new[]{0,3,2,1},new[]{5,6,7,4},new[]{4,7,3,0},new[]{1,2,6,5},new[]{3,7,6,2},new[]{0,1,5,4}})Quad(p[f[0]],p[f[1]],p[f[2]],p[f[3]],mat);}
   public Mesh Mesh(string n,bool two=false){var mesh=new Mesh{name=n};mesh.SetVertices(v);mesh.SetNormals(normal);mesh.SetUVs(0,uv);mesh.subMeshCount=two?2:1;mesh.SetTriangles(triangles[0],0);if(two)mesh.SetTriangles(triangles[1],1);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;}
  }
  static Transform Group(Transform p,string n){var g=new GameObject(n);g.transform.SetParent(p,false);return g.transform;}
  static Renderer Visual(Transform p,string n,Geometry g,Material[] mats)
  {var mesh=g.Mesh(n,mats.Length>1);AssetDatabase.CreateAsset(mesh,Art+"Meshes/"+n+".asset");var t=Group(p,n);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mats;t.gameObject.isStatic=true;return r;}
  static Material floorMat,wallMat,metal,paint,diffuser;
  static Texture2D Texture(string stem,bool srgb,bool normal=false)
  {string p=Art+"Textures/concrete_floor_worn_001_"+stem+"_1k.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.sRGBTexture=srgb;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.anisoLevel=4;if(normal)importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
  static void Prepare()
  {
   HospitalGreyboxBuilder.Folder(Art+"Meshes");HospitalGreyboxBuilder.Folder(Art+"Materials");
   var albedo=Texture("diff",true);var norm=Texture("nor_gl",false,true);var ao=Texture("ao",false);
   // Decode source roughness as linear values, then pack URP smoothness into alpha.
   var rough=Texture("rough",false);var raw=new Texture2D(2,2,TextureFormat.RGBA32,false,true);raw.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(rough)));var values=raw.GetPixels();for(int i=0;i<values.Length;i++)values[i]=new Color(0,0,0,1-values[i].r);raw.SetPixels(values);raw.Apply();var packed=Art+"Textures/Concrete_MetalSmooth.png";File.WriteAllBytes(packed,raw.EncodeToPNG());Object.DestroyImmediate(raw);AssetDatabase.ImportAsset(packed);var packer=(TextureImporter)AssetImporter.GetAtPath(packed);packer.sRGBTexture=false;packer.maxTextureSize=1024;packer.textureCompression=TextureImporterCompression.CompressedHQ;packer.mipmapEnabled=true;packer.SaveAndReimport();
   floorMat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="ConcreteFloor_PBR",color=new Color(.72f,.76f,.75f)};floorMat.SetTexture("_BaseMap",albedo);floorMat.SetTexture("_BumpMap",norm);floorMat.SetTexture("_OcclusionMap",ao);floorMat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packed));floorMat.SetFloat("_Smoothness",1);floorMat.SetFloat("_BumpScale",.5f);floorMat.EnableKeyword("_NORMALMAP");floorMat.EnableKeyword("_METALLICSPECGLOSSMAP");floorMat.EnableKeyword("_OCCLUSIONMAP");floorMat.enableInstancing=true;AssetDatabase.CreateAsset(floorMat,Art+"Materials/ConcreteFloor_PBR.mat");
   wallMat=new Material(floorMat){name="StairSoffit_Concrete",color=new Color(.85f,.86f,.81f)};AssetDatabase.CreateAsset(wallMat,Art+"Materials/StairSoffit_Concrete.mat");
   metal=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_TheLastShift/Art/Prompt06B/Materials/Metal_Brushed.mat")){name="RailAndFixtureMetal_10B"};metal.color=new Color(.40f,.44f,.44f);metal.enableInstancing=true;AssetDatabase.CreateAsset(metal,Art+"Materials/RailAndFixtureMetal.mat");
   paint=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_TheLastShift/Art/Prompt06B/Materials/Wall_AgedPaint.mat")){name="Wing03_AgedPaint",color=new Color(.65f,.69f,.66f)};AssetDatabase.CreateAsset(paint,Art+"Materials/Wing03_AgedPaint.mat");
   diffuser=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="PoweredDiffuser",color=new Color(.68f,.78f,.76f)};diffuser.EnableKeyword("_EMISSION");diffuser.SetColor("_EmissionColor",new Color(.05f,.07f,.07f));AssetDatabase.CreateAsset(diffuser,Art+"Materials/PoweredDiffuser.mat");
  }
  static void SurfaceUV(MeshFilter f,Material m)
  {
   var src=f.sharedMesh;var result=Object.Instantiate(src);var vertices=src.vertices;var normals=src.normals;var uv=new Vector2[vertices.Length];var scale=f.transform.lossyScale;
   for(int i=0;i<uv.Length;i++){var v=Vector3.Scale(vertices[i],scale);var n=normals[i];uv[i]=Mathf.Abs(n.y)>.5f?new Vector2(v.x,v.z)/3:Mathf.Abs(n.x)>.5f?new Vector2(v.z,v.y)/3:new Vector2(v.x,v.y)/3;}
   result.uv=uv;result.RecalculateTangents();result.name="UV03_"+f.name;AssetDatabase.CreateAsset(result,Art+"Meshes/"+result.name+".asset");f.sharedMesh=result;f.GetComponent<Renderer>().sharedMaterial=m;
  }
  static void Flight(Transform p,bool west)
  {
   var g=new Geometry();float x=west?1:5,b=west?4:6;float direction=west?-1:1,z0=west?-4:-12;
   for(int i=0;i<10;i++)
   {
    float a=z0+direction*i*.8f,z=z0+direction*(i+1)*.8f,top=b+(i+1)*.2f,prev=b+i*.2f;
    var A=new Vector3(x-1.5f,top,a);var B=new Vector3(x+1.5f,top,a);var C=new Vector3(x+1.5f,top,z);var D=new Vector3(x-1.5f,top,z);
    if(west)g.Quad(A,B,C,D);else g.Quad(D,C,B,A);
    var lowA=new Vector3(x-1.5f,prev,a);var lowB=new Vector3(x+1.5f,prev,a);if(west)g.Quad(lowA,lowB,B,A);else g.Quad(lowB,lowA,A,B);
    float underA=b+i*.2f-.25f,underB=b+(i+1)*.2f-.25f;
    foreach(int side in new[]{-1,1}){float sx=x+side*1.5f;var q0=new Vector3(sx,underA,a);var q1=new Vector3(sx,underB,z);var q2=new Vector3(sx,top,z);var q3=new Vector3(sx,top,a);if((west?1:-1)*side>0)g.Quad(q0,q1,q2,q3,1);else g.Quad(q3,q2,q1,q0,1);}
    // Metal anti-slip nosing, integrated into the flight mesh rather than separate primitive objects.
    g.Cuboid(new Vector3(x,top+.008f,a+direction*.035f),new Vector3(2.95f,.015f,.065f),1);
   }
   float end=z0+direction*8;var a0=new Vector3(x-1.5f,b-.25f,z0);var a1=new Vector3(x+1.5f,b-.25f,z0);var e0=new Vector3(x-1.5f,b+1.75f,end);var e1=new Vector3(x+1.5f,b+1.75f,end);if(west)g.Quad(a0,e0,e1,a1,1);else g.Quad(a1,e1,e0,a0,1);
   Visual(p,west?"Flight03_West_Authored":"Flight03_East_Authored",g,new[]{floorMat,wallMat});
   var rails=new Geometry();foreach(float rx in west?new[]{2.65f,-.65f}:new[]{3.35f,6.65f})
   {var a=new Vector3(rx,b+1.05f,z0+direction*.4f);var c=new Vector3(rx,b+2.85f,z0+direction*7.6f);rails.Tube(a,c,.037f);rails.Tube(a-Vector3.up*.43f,c-Vector3.up*.43f,.019f);for(int i=0;i<6;i++){float f=i/5f;var top=Vector3.Lerp(a,c,f);rails.Tube(top-Vector3.up*.93f,top,.024f);}}
   Visual(p,west?"Rail03_West_Tubular":"Rail03_East_Tubular",rails,new[]{metal});
  }
  static Renderer Fixture(Transform p,string name,Vector3 pos)
  {
   var g=new Geometry();g.Cuboid(new Vector3(0,.04f,0),new Vector3(1.3f,.12f,.34f));
   foreach(float z in new[]{-.085f,.085f})g.Tube(new Vector3(-.55f,-.04f,z),new Vector3(.55f,-.04f,z),.038f,1);
   foreach(float x in new[]{-.6f,-.3f,0,.3f,.6f})g.Tube(new Vector3(x,-.08f,-.18f),new Vector3(x,-.08f,.18f),.009f);
   if(!name.Contains("Stair")){float ceiling=name.Contains("303")?12.5f:name.Contains("304")?11:11.5f;foreach(float x in new[]{-.45f,.45f})g.Tube(new Vector3(x,.1f,0),new Vector3(x,ceiling-pos.y,0),.01f);}
   var r=Visual(p,name,g,new[]{metal,diffuser});r.transform.position=pos;return r;
  }
  static void Circuit(Transform p,string n,Vector3 pos,Vector3 aim,float range,float off,float on,SerializedProperty list)
  {
   var r=Fixture(p,n+"_Fixture",pos);var t=Group(r.transform,n+"_Light");t.position=pos+Vector3.down*.1f;t.rotation=Quaternion.LookRotation(aim-t.position);var light=t.gameObject.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(.72f,.84f,.82f);light.range=range;light.spotAngle=120;light.innerSpotAngle=76;light.shadows=LightShadows.None;light.intensity=off;
   if(n.Contains("Stair")){var rotation=t.rotation;r.transform.rotation=Quaternion.Euler(0,0,90);t.SetPositionAndRotation(pos,rotation);}
   int i=list.arraySize;list.InsertArrayElementAtIndex(i);var c=list.GetArrayElementAtIndex(i);c.FindPropertyRelative("light").objectReferenceValue=light;c.FindPropertyRelative("diffuser").objectReferenceValue=r;c.FindPropertyRelative("emergencyIntensity").floatValue=off;c.FindPropertyRelative("poweredIntensity").floatValue=on;c.FindPropertyRelative("emissionColor").colorValue=new Color(.5f,.7f,.65f);
  }
  [MenuItem("The Last Shift/Floor 03/Apply Prompt 10B Stairs and Power")]
  public static void Build()
  {
   var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath||scene.isDirty||EditorApplication.isPlaying)throw new Exception("Need saved HospitalLevel in EditMode");var root=Root();if(root.Find("Presentation10B")!=null)throw new Exception("10B already applied; do not duplicate");if(!File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint and before images first");
   Prepare();var art=Group(root,"Presentation10B");
   // Keep original step/guard MeshFilters and every collider/transform intact; replace visible skins only.
   foreach(var t in root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Stair03_")||t.name=="Guard03_West"||t.name=="Guard03_East"))t.GetComponent<Renderer>().enabled=false;
   Flight(art,true);Flight(art,false);
   foreach(var f in root.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&!f.transform.IsChildOf(art)&&(f.name.StartsWith("Floor0")||f.name.StartsWith("Wall03_")||f.name.StartsWith("Ceiling03_"))))SurfaceUV(f,f.name.StartsWith("Floor0")?floorMat:f.name.StartsWith("Ceiling")?wallMat:paint);
   // Ceiling service run, deliberately one room-local mesh. Architectural detail, not substitute furniture.
   var services=new Geometry();foreach(float z in new[]{-1.9f,-1.65f}){services.Tube(new Vector3(-8.6f,11.12f,z),new Vector3(14.5f,11.12f,z),.055f);foreach(float x in new[]{-7f,-1f,5f,11f})services.Tube(new Vector3(x,11.12f,z),new Vector3(x,11.4f,z),.018f);}
   foreach(float x in new[]{-6f,2f,10f}){services.Cuboid(new Vector3(x,11.31f,.95f),new Vector3(1.5f,.15f,.35f));for(int i=0;i<12;i++)services.Tube(new Vector3(x-.65f+i*.12f,11.22f,.8f),new Vector3(x-.65f+i*.12f,11.22f,1.1f),.01f);}
   Visual(art,"Corridor03_PipesAndVentGrilles",services,new[]{metal});
   var lights=Group(root,"PoweredLighting03");var so=new SerializedObject(Controller());var list=so.FindProperty("circuits");if(list.arraySize!=18)throw new Exception("Expected original 18 circuits");
   Circuit(lights,"F3_StairWest",new Vector3(-.65f,7.35f,-8.5f),new Vector3(1,5.25f,-8.5f),2.9f,.025f,8,list);
   Circuit(lights,"F3_StairEast",new Vector3(6.65f,9.35f,-8.5f),new Vector3(5,7.25f,-8.5f),2.9f,.025f,8,list);
   Circuit(lights,"F3_StairSoffitWash",new Vector3(6.4f,3.8f,-10.5f),new Vector3(3.5f,6.2f,-8.5f),8,.015f,8,list);
   foreach(float x in new[]{-6.5f,-.5f,5.5f,11.5f})Circuit(lights,"F3_Corridor_"+x,new Vector3(x,10.65f,-.5f),new Vector3(x,8,-.5f),3.15f,.018f,8,list);
   Circuit(lights,"F3_Room301",new Vector3(-5,10.65f,5),new Vector3(-5,8,5),3.15f,0,8,list);
   Circuit(lights,"F3_Room302",new Vector3(2.5f,10.65f,5),new Vector3(2.5f,8,5),3.15f,0,8,list);
   Circuit(lights,"F3_Room303_Front",new Vector3(10.5f,10.85f,5),new Vector3(10.5f,8,5),3.35f,0,10,list);
   Circuit(lights,"F3_Room303_Rear",new Vector3(10.5f,10.85f,10),new Vector3(10.5f,8,10),3.35f,0,10,list);
   Circuit(lights,"F3_Room304",new Vector3(-5,10.35f,-5),new Vector3(-5,8,-5),2.85f,0,6,list);
   so.ApplyModifiedPropertiesWithoutUndo();
   // One existing licensed authored desk, no row of clones and no pseudo-medical Cube furniture.
   var lab=root.Find("Room301_EchoResearchLab");var island=lab.Find("Landmark301_ResearchIsland");island.GetComponent<Renderer>().enabled=false;
   var desk=Group(lab,"ResearchDesk_PolyHaven_09B");desk.position=new Vector3(-5,8,5.6f);desk.gameObject.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Models/MetalOfficeDesk_Combined.asset");desk.gameObject.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Materials/MetalOfficeDesk_URP.mat");desk.gameObject.isStatic=true;
   var bounds=desk.GetComponent<Renderer>().bounds;var collider=island.GetComponent<BoxCollider>();collider.center=island.InverseTransformPoint(bounds.center);collider.size=new Vector3(bounds.size.x/island.lossyScale.x,bounds.size.y/island.lossyScale.y,bounds.size.z/island.lossyScale.z);
   TuneLights();BakeWorldSigns();RefineRailMounts();
   Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Save failed");AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);Validate();WriteCounts("After");Capture("After");
  }
  public static void Validate()
  {
   var baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var all=All();var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>Id(c));var rows=new List<string>();int approved=0;
   foreach(var b in baseline.entries){if(!now.TryGetValue(b.id,out var c))throw new Exception("Removed original component "+b.name);if(PathOf(c.transform)!=b.name)throw new Exception("Moved original object "+b.name);if(Canonical(c)==b.json)continue;bool f3=b.name.StartsWith("EnvironmentRoot/Hospital/Floor03/");bool okay=f3&&(c is MeshFilter||c is Renderer);okay|=c is BoxCollider&&b.name.EndsWith("/Landmark301_ResearchIsland");okay|=c is LightingStateController;if(!okay)throw new Exception("Protected component changed "+b.name+" "+b.type);approved++;rows.Add("ALLOWED "+b.name+" "+b.type);}
   var a=CircuitSnapshot(Controller(),18);var b0=JsonUtility.FromJson<Circuits>(File.ReadAllText(E+"Checkpoint/OriginalCircuits.json"));if(JsonUtility.ToJson(a)!=JsonUtility.ToJson(b0))throw new Exception("Original circuit values/references changed");
   int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));int broken=all.Count(t=>PrefabUtility.GetPrefabInstanceStatus(t.gameObject)==PrefabInstanceStatus.MissingAsset);if(missing+broken>0)throw new Exception("Scene reference integrity failed");rows.Add("Compared "+baseline.entries.Length+" baseline components; approved visual/circuit changes="+approved+"; unexpected=0; all original transforms/stair colliders/scripts preserved; only desk collider fitted to replacement; first 18 circuits identical");rows.Add("Missing scripts="+missing+"; broken prefabs="+broken);File.WriteAllLines(E+"SceneIntegrity.txt",rows);Debug.Log(rows.Last());
  }
  public static void TuneLights()
  {
   var root=Root();if(All().Where(t=>!t.IsChildOf(root)).SelectMany(t=>t.GetComponents<Renderer>()).Any(r=>(r.renderingLayerMask&2u)!=0))throw new Exception("Rendering bit 2 is already used by legacy renderers");
   foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.renderingLayerMask|=2u;
   var additionalType=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalLightData")).First(t=>t!=null);
   var so=new SerializedObject(Controller());var list=so.FindProperty("circuits");
   for(int i=18;i<list.arraySize;i++)
   {
    var c=list.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;bool wash=l.name.Contains("SoffitWash"),stairs=l.name.Contains("Stair");
    c.FindPropertyRelative("poweredIntensity").floatValue=wash?8:stairs?12:l.name.Contains("303")?12:l.name.Contains("304")?7.5f:10;
    c.FindPropertyRelative("emissionColor").colorValue=new Color(1.3f,1.9f,1.7f);l.spotAngle=wash?100:150;l.innerSpotAngle=wash?80:115;l.range=wash?8:stairs?4:4.5f;
    var data=l.GetComponent(additionalType)??l.gameObject.AddComponent(additionalType);additionalType.GetProperty("renderingLayers").SetValue(data,(RenderingLayerMask)2u,null);l.renderingLayerMask=2;EditorUtility.SetDirty(data);
    if(wash){l.transform.parent.position=new Vector3(6.4f,3.8f,-10.5f);l.transform.position=l.transform.parent.position;l.transform.rotation=Quaternion.LookRotation(new Vector3(3.5f,6.2f,-8.5f)-l.transform.position);}
   }
   so.ApplyModifiedPropertiesWithoutUndo();Controller().RefreshPowerState();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
  public static void BakeWorldSigns()
  {
   var signs=Root().GetComponentsInChildren<TextMesh>();if(signs.All(s=>s.transform.Find("StaticSign10B")!=null))return;
   var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");font.RequestCharactersInTexture(string.Join("",signs.Select(s=>s.text).ToArray()),64,FontStyle.Normal);
   var atlas=font.material.mainTexture;var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(atlas.width,atlas.height,0);var tex=new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false);
   try{Graphics.Blit(atlas,rt);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);tex.Apply();File.WriteAllBytes(Art+"Textures/Floor03_SignAtlas.png",tex.EncodeToPNG());}finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
   AssetDatabase.ImportAsset(Art+"Textures/Floor03_SignAtlas.png");var importer=(TextureImporter)AssetImporter.GetAtPath(Art+"Textures/Floor03_SignAtlas.png");importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
   var mat=new Material(Shader.Find("TheLastShift/GreyboxDepthText")){name="Floor03_StaticDepthSigns",mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Textures/Floor03_SignAtlas.png")};AssetDatabase.CreateAsset(mat,Art+"Materials/Floor03_StaticDepthSigns.mat");
   foreach(var source in signs)
   {
    var g=new Geometry();var lines=source.text.Split('\n');
    for(int row=0;row<lines.Length;row++)
    {
     float width=0;foreach(char ch in lines[row]){CharacterInfo info;if(font.GetCharacterInfo(ch,out info,64,FontStyle.Normal))width+=info.advance;}float x=-width/2,y=-row*76;
     foreach(char ch in lines[row]){CharacterInfo ci;if(!font.GetCharacterInfo(ch,out ci,64,FontStyle.Normal))continue;int n=g.v.Count;g.Quad(new Vector3(x+ci.minX,y+ci.minY,0),new Vector3(x+ci.minX,y+ci.maxY,0),new Vector3(x+ci.maxX,y+ci.maxY,0),new Vector3(x+ci.maxX,y+ci.minY,0));g.uv[n]=ci.uvBottomLeft;g.uv[n+1]=ci.uvTopLeft;g.uv[n+2]=ci.uvTopRight;g.uv[n+3]=ci.uvBottomRight;x+=ci.advance;}
    }
    var bounds=new Bounds(g.v[0],Vector3.zero);foreach(var v in g.v)bounds.Encapsulate(v);float desired=source.name=="WingIdentity"?3.3f:source.name=="ReturnWayfinding"?2.6f:2.5f;float scale=desired/Mathf.Max(1,bounds.size.x);for(int j=0;j<g.v.Count;j++)g.v[j]=(g.v[j]-bounds.center)*scale;
    var mesh=g.Mesh("StaticSign_"+source.name);mesh.colors=Enumerable.Repeat(source.color,mesh.vertexCount).ToArray();AssetDatabase.CreateAsset(mesh,Art+"Meshes/"+mesh.name+".asset");var t=Group(source.transform,"StaticSign10B");t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.renderingLayerMask=3u;source.GetComponent<Renderer>().enabled=false;
   }
   EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
  public static void RefineRailMounts()
  {
   foreach(bool west in new[]{true,false})
   {
    var filter=Root().GetComponentsInChildren<MeshFilter>().Single(f=>f.name==(west?"Rail03_West_Tubular":"Rail03_East_Tubular"));var owned=filter.sharedMesh;if(owned.name.EndsWith("_Mounted"))continue;var mounts=new Geometry();float b=west?4:6,z0=west?-4:-12,d=west?-1:1;
    foreach(float x in west?new[]{2.65f,-.65f}:new[]{3.35f,6.65f})for(int i=0;i<6;i++){float f=i/5f;float z=z0+d*(.4f+f*7.2f),y=b+1.05f+f*1.8f;float edge=west?(x<0?-.48f:2.48f):(x<5?3.52f:6.48f);mounts.Tube(new Vector3(x,y-.85f,z),new Vector3(edge,y-.85f,z),.027f);if((west&&x<0||!west&&x>6)&&i%2==0)mounts.Tube(new Vector3(x,y-.10f,z),new Vector3(west?-.77f:6.77f,y-.10f,z),.023f);}
    var extra=mounts.Mesh("RailMounts");var merged=new Mesh();merged.CombineMeshes(new[]{new CombineInstance{mesh=owned,transform=Matrix4x4.identity},new CombineInstance{mesh=extra,transform=Matrix4x4.identity}},true,true);string name=owned.name+"_Mounted";EditorUtility.CopySerialized(merged,owned);owned.name=name;EditorUtility.SetDirty(owned);Object.DestroyImmediate(extra);Object.DestroyImmediate(merged);
   }
   AssetDatabase.SaveAssets();
  }
  static void WriteCounts(string phase)
  {var a=All();var f=Root();File.WriteAllText(E+phase+"Counts.txt","Scene objects="+a.Length+"; renderer components="+a.SelectMany(t=>t.GetComponents<Renderer>()).Count()+"; enabled renderers="+a.SelectMany(t=>t.GetComponents<Renderer>()).Count(r=>r.enabled)+"; lights="+a.SelectMany(t=>t.GetComponents<Light>()).Count()+"; circuits="+Controller().CircuitCount+"\nFloor03 objects="+f.GetComponentsInChildren<Transform>(true).Length+"; renderer components="+f.GetComponentsInChildren<Renderer>(true).Length+"; enabled renderers="+f.GetComponentsInChildren<Renderer>(true).Count(r=>r.enabled)+"\n");}
  public static void Capture(string phase)
  {
   var names=new[]{"Stair02to03","Corridor03","Room301","Room302","Room303","Room304","Overview03"};var pos=new[]{new Vector3(5,5.65f,-3.2f),new Vector3(-7.5f,9.65f,-.5f),new Vector3(-4.5f,9.65f,2.1f),new Vector3(4,9.65f,4.5f),new Vector3(10.5f,9.65f,2.1f),new Vector3(-5,9.65f,-3),new Vector3(3,35,-1)};var aim=new[]{new Vector3(1,5.5f,-10),new Vector3(13,9.65f,-.5f),new Vector3(-5,9.4f,7),new Vector3(10.5f,8.5f,9),new Vector3(10.5f,9.1f,9),new Vector3(-5,9.2f,-6.5f),new Vector3(3,8,-1)};
   var lights=All().SelectMany(t=>t.GetComponents<Light>()).ToArray();var original=lights.Select(l=>EditorJsonUtility.ToJson(l)).ToArray();var previous=RenderTexture.active;var temp=new List<GameObject>();var hidden=new Dictionary<Renderer,bool>();
   try
   {
    for(int state=0;state<2;state++)
    {
     if(state==1){var manager=All().Select(t=>t.GetComponent<GameProgressionManager>()).Single(m=>m!=null);manager.SetFlag(GameProgressionManager.PowerRestored);}Controller().RefreshPowerState();
     for(int i=0;i<names.Length;i++)
     {
      if(i==6)foreach(var r in All().Where(t=>t.name.StartsWith("Ceiling03_")||t.name=="Ceiling_Stairwell"||t.name=="Roof_Stairwell").SelectMany(t=>t.GetComponents<Renderer>())){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
      var go=new GameObject("10B_EvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};temp.Add(go);var cam=go.AddComponent<Camera>();var source=All().SelectMany(t=>t.GetComponents<Camera>()).FirstOrDefault(c=>c!=cam&&c.CompareTag("MainCamera"));if(source!=null){cam.CopyFrom(source);foreach(var sc in source.GetComponents<Component>().Where(c=>c!=null&&c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")){var copy=go.AddComponent(sc.GetType());EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(sc),copy);}}
      go.transform.position=pos[i];go.transform.LookAt(aim[i]);cam.fieldOfView=65;cam.aspect=1920f/1080;cam.nearClipPlane=.05f;cam.farClipPlane=120;cam.targetTexture=null;if(i==6){cam.orthographic=true;cam.orthographicSize=16;}
      var caption=Group(go.transform,"QA_Label");caption.localPosition=i==6?new Vector3(-25,14,.5f):new Vector3(-.85f,.44f,1);var text=caption.gameObject.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=48;text.characterSize=i==6?.16f:.006f;text.anchor=TextAnchor.UpperLeft;text.color=Color.yellow;text.text=phase+" / "+names[i]+" / "+(state==0?"POWER OFF":"POWER ON")+" / GAME LIGHTING"+(i==6?" / CUTAWAY":"");
      text.font.RequestCharactersInTexture(text.text,48,FontStyle.Normal);caption.GetComponent<Renderer>().sharedMaterial=text.font.material;
      var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(E+phase+"_"+names[i]+"_Power"+(state==0?"Off":"On")+".png",tex.EncodeToPNG());}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);}Object.DestroyImmediate(go);temp.Remove(go);foreach(var h in hidden)h.Key.forceRenderingOff=h.Value;hidden.Clear();
     }
    }
   }
   finally{RenderTexture.active=previous;foreach(var h in hidden)if(h.Key!=null)h.Key.forceRenderingOff=h.Value;foreach(var g in temp)if(g!=null)Object.DestroyImmediate(g);for(int i=0;i<lights.Length;i++)if(lights[i]!=null)EditorJsonUtility.FromJsonOverwrite(original[i],lights[i]);EditorSceneManager.OpenScene(ScenePath);}
   AssetDatabase.Refresh();
  }
 }
}
