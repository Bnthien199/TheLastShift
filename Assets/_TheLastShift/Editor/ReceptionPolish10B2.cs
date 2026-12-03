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
 // Explicit editor authoring. No runtime component, automatic scene rebuild, or gameplay changes.
 public static class ReceptionPolish10B2
 {
  public const string ScenePath="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B2/";
  public const string A="Assets/_TheLastShift/Art/Prompt10B2/";
  static Transform[] All()=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static Transform Named(string n)=>All().Single(t=>t.name==n);
  static LightingStateController Controller()=>All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);
  static Transform Group(Transform p,string n){var g=new GameObject(n);if(p!=null)g.transform.SetParent(p,false);return g.transform;}
  static void Folder(string p){Directory.CreateDirectory(p);}
  static T Load<T>(string p) where T:Object {var a=AssetDatabase.LoadAssetAtPath<T>(p);if(a==null)throw new Exception("Missing "+p);return a;}
  static void Save(Object o,string p){AssetDatabase.CreateAsset(o,p);}
  static Texture2D ImportTexture(string p,bool srgb,bool normal=false)
  {AssetDatabase.ImportAsset(p);var i=(TextureImporter)AssetImporter.GetAtPath(p);i.sRGBTexture=srgb;i.maxTextureSize=1024;i.mipmapEnabled=true;i.anisoLevel=4;i.isReadable=false;i.textureCompression=TextureImporterCompression.CompressedHQ;if(normal)i.textureType=TextureImporterType.NormalMap;i.SaveAndReimport();return Load<Texture2D>(p);}
  public static void Prepare()
  {
   Folder(A+"Materials");Folder(A+"Meshes");Folder(A+"Textures");AssetDatabase.Refresh();
   foreach(string dir in Directory.GetDirectories(A+"Imported"))
   {
    string key=System.IO.Path.GetFileName(dir);string[] files=Directory.GetFiles(dir,"*.jpg");string diff=files.Single(f=>f.Contains("_diff_")),norm=files.Single(f=>f.Contains("_nor_gl_")),arm=files.Single(f=>f.Contains("_arm_"));
    var albedo=ImportTexture(diff,true);var normal=ImportTexture(norm,false,true);ImportTexture(arm,false);
    var data=new Texture2D(2,2,TextureFormat.RGBA32,false,true);data.LoadImage(File.ReadAllBytes(arm));var source=data.GetPixels();var packed=new Color[source.Length];var ao=new Color[source.Length];
    for(int j=0;j<source.Length;j++){packed[j]=new Color(source[j].b,0,0,1-source[j].g);ao[j]=new Color(source[j].r,source[j].r,source[j].r,1);}data.SetPixels(packed);data.Apply();string pp=A+"Textures/"+key+"_MetalSmooth.png";File.WriteAllBytes(pp,data.EncodeToPNG());data.SetPixels(ao);data.Apply();string ap=A+"Textures/"+key+"_AO.png";File.WriteAllBytes(ap,data.EncodeToPNG());Object.DestroyImmediate(data);
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key+"_URP",color=Color.white,enableInstancing=true};m.SetTexture("_BaseMap",albedo);m.SetTexture("_BumpMap",normal);m.SetTexture("_MetallicGlossMap",ImportTexture(pp,false));m.SetTexture("_OcclusionMap",ImportTexture(ap,false));m.SetFloat("_Smoothness",1);m.SetFloat("_BumpScale",key=="painted_plaster_wall"?.35f:.65f);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICSPECGLOSSMAP");m.EnableKeyword("_OCCLUSIONMAP");Save(m,A+"Materials/"+key+".mat");
    var model=Directory.GetFiles(dir,"*.fbx").SingleOrDefault();if(model==null)continue;
    var mi=(ModelImporter)AssetImporter.GetAtPath(model);mi.importAnimation=false;mi.addCollider=false;mi.isReadable=true;mi.materialImportMode=ModelImporterMaterialImportMode.None;mi.SaveAndReimport();
    var prefab=Load<GameObject>(model);var filters=prefab.GetComponentsInChildren<MeshFilter>(true).Where(f=>key!="binder_notebook"||f.name=="binder_notebook_closed").Where(f=>key!="metal_trash_can"||!f.name.Contains("rust")).ToArray();
    var parts=filters.SelectMany(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Select(i=>new CombineInstance{mesh=f.sharedMesh,subMeshIndex=i,transform=f.transform.localToWorldMatrix})).ToArray();
    var mesh=new Mesh{name=key+"_UV_Combined",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(parts,true,true);mesh.RecalculateBounds();var bounds=mesh.bounds;var vs=mesh.vertices;var offset=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);for(int j=0;j<vs.Length;j++)vs[j]-=offset;mesh.vertices=vs;mesh.RecalculateBounds();mesh.RecalculateTangents();if(mesh.uv.Length!=mesh.vertexCount)throw new Exception("UV missing "+key);Save(mesh,A+"Meshes/"+key+".asset");
   }
   AssetDatabase.SaveAssets();Stats("Before");
  }
  public static void Stats(string phase)
  {
   var all=All();var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();var active=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();var mats=active.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();var textures=mats.SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).Where(t=>t!=null).Distinct().ToArray();long tris=all.SelectMany(t=>t.GetComponents<MeshFilter>()).Where(f=>f.sharedMesh!=null&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&f.gameObject.activeInHierarchy).Sum(f=>(long)f.sharedMesh.triangles.Length/3);
   File.WriteAllText(E+phase+"RenderingFacts.txt","objects="+all.Length+"\nrendererComponents="+rs.Length+"\nenabledActiveRenderers="+active.Length+"\nvisibleMeshTriangleInstances="+tris+"\nuniqueMaterials="+mats.Length+"\nuniqueTextures="+textures.Length+"\nEditorTextureRuntimeBytesEstimate="+textures.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t))+"\nlights="+all.SelectMany(t=>t.GetComponents<Light>()).Count()+"\ncircuits="+Controller().CircuitCount+"\nNo standalone frame-time measurement. Editor texture estimate includes Editor overhead.\n");
   File.WriteAllLines(E+phase+"ModelFacts.csv",AssetDatabase.FindAssets("t:Mesh",new[]{A+"Meshes"}).Select(g=>Load<Mesh>(AssetDatabase.GUIDToAssetPath(g))).Select(m=>m.name+","+m.vertexCount+","+m.triangles.Length/3+","+m.bounds.size.ToString("F4")).ToArray());
  }
  // For a single-node FBX the root carries the axis/unit conversion. Preserve it when baking.
  public static void FixSingleNodeModels()
  {
   foreach(string key in new[]{"SchoolChair_01","wheelchair_01","painted_wooden_bench"})
   {
    string path=A+"Meshes/"+key+"_AxisFixed.asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(path)!=null)continue;
    var prefab=Load<GameObject>(A+"Imported/"+key+"/"+key+"_1k.fbx");var f=prefab.GetComponentInChildren<MeshFilter>();var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,name=key+"_AxisFixed"};mesh.CombineMeshes(new[]{new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix}},true,true);mesh.RecalculateBounds();var b=mesh.bounds;var vs=mesh.vertices;for(int i=0;i<vs.Length;i++)vs[i]-=new Vector3(b.center.x,b.min.y,b.center.z);mesh.vertices=vs;mesh.RecalculateBounds();mesh.RecalculateTangents();Save(mesh,path);
   }AssetDatabase.SaveAssets();
  }
  static Renderer Visual(Transform p,string n,Mesh mesh,params Material[] materials)
  {var t=Group(p,n);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=materials;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;t.gameObject.layer=2;t.gameObject.isStatic=true;return r;}
  static Material Mat(string key)=>Load<Material>(A+"Materials/"+key+".mat");
  static Renderer Prop(Transform p,string n,string key,Vector3 position,float yaw=0,float scale=1)
  {var r=Visual(p,n,(AssetDatabase.LoadAssetAtPath<Mesh>(A+"Meshes/"+key+"_AxisFixed.asset")??Load<Mesh>(A+"Meshes/"+key+".asset")),Mat(key));r.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));r.transform.localScale=Vector3.one*scale;return r;}
  static Mesh Owned(Mesh src,string n){var m=Object.Instantiate(src);m.name=n;Save(m,A+"Meshes/"+n+".asset");return m;}
  static void Surface(MeshFilter f,Material mat,float metres=2)
  {var m=Owned(f.sharedMesh,"Surface10B2_"+f.name+"_"+f.GetEntityId());var vs=m.vertices;var ns=m.normals;var uv=new Vector2[vs.Length];for(int i=0;i<vs.Length;i++){var v=f.transform.TransformPoint(vs[i]);var n=f.transform.TransformDirection(ns[i]);uv[i]=(Mathf.Abs(n.y)>.5f?new Vector2(v.x,v.z):Mathf.Abs(n.x)>.5f?new Vector2(v.z,v.y):new Vector2(v.x,v.y))/metres;}m.uv=uv;m.RecalculateTangents();EditorUtility.SetDirty(m);f.sharedMesh=m;f.GetComponent<Renderer>().sharedMaterial=mat;}
  static void Hide(params string[] names){foreach(var t in All().Where(t=>names.Contains(t.name))){var r=t.GetComponent<Renderer>();if(r!=null)r.enabled=false;}}
  static bool InReception(Vector3 v)=>v.x> -25.8f&&v.x< -12.2f&&v.y>-.1f&&v.y<3.5f&&v.z> -14.8f&&v.z<6.8f;
  static void FilterOldArt(string name)
  {
   var f=Named(name).GetComponent<MeshFilter>();var m=Owned(f.sharedMesh,name+"_ReceptionRemoved10B2");var vs=m.vertices;
   for(int sub=0;sub<m.subMeshCount;sub++){var old=m.GetTriangles(sub);var keep=new List<int>();for(int i=0;i<old.Length;i+=3){var center=f.transform.TransformPoint((vs[old[i]]+vs[old[i+1]]+vs[old[i+2]])/3);if(!InReception(center))keep.AddRange(new[]{old[i],old[i+1],old[i+2]});}m.SetTriangles(keep,sub);}m.RecalculateBounds();f.sharedMesh=m;EditorUtility.SetDirty(m);
  }
  static Mesh DetailMesh(string n,Action<object> draw)
  {var type=typeof(Floor03Polish10B).GetNestedType("Geometry",System.Reflection.BindingFlags.NonPublic);var g=Activator.CreateInstance(type,true);draw(g);var m=(Mesh)type.GetMethod("Mesh").Invoke(g,new object[]{n,false});Save(m,A+"Meshes/"+n+".asset");return m;}
  static void Box(object g,Vector3 c,Vector3 size)=>g.GetType().GetMethod("Cuboid").Invoke(g,new object[]{c,size,0});
  static void Tube(object g,Vector3 a,Vector3 b,float radius)=>g.GetType().GetMethod("Tube").Invoke(g,new object[]{a,b,radius,0,12});
  static void Detail(Transform p,string n,Material m,Action<object> draw)=>Visual(p,n,DetailMesh(n,draw),m);
  static void CloneStairMesh(Transform p,string source,string name,float y,Material[] mats)
  {var r=Visual(p,name,Named(source).GetComponent<MeshFilter>().sharedMesh,mats);r.transform.position=Vector3.up*y;}
  [MenuItem("The Last Shift/Art/Apply Reception 10B2")]
  public static void Build()
  {
   var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!=ScenePath||scene.isDirty)throw new Exception("Clean saved HospitalLevel required");if(All().Any(t=>t.name=="EnvironmentArt_10B2"))throw new Exception("10B2 already applied");if(!File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint required");FixSingleNodeModels();
   var art=Group(null,"EnvironmentArt_10B2");var room=Group(art,"Reception101");
   // Remove obsolete lower-floor visual triangles only. Originals and all their components remain recoverable.
   FilterOldArt("EnvironmentArt_06B");FilterOldArt("EnvironmentArt_09A");
   Hide("StaffWorkSurface","StaffStorage_-20","StaffStorage_-16","StaffChairSeat","StaffChairBack","StaffChairBase","DeskMonitor","MonitorFoot","WaitingBench","BenchBack","QueuePost");
   var reception=Named("Room101_Reception");foreach(var f in reception.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Floor_")||f.name.StartsWith("WallLobby")))Surface(f,Mat(f.name.StartsWith("Floor")?"worn_tile_floor":"painted_plaster_wall"));
   var painted=new Material(Mat("painted_plaster_wall")){name="Reception_SageEnamel",color=new Color(.34f,.48f,.43f)};painted.SetFloat("_BumpScale",.12f);Save(painted,A+"Materials/Reception_SageEnamel.mat");
   var top=new Material(Load<Material>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Materials/MetalOfficeDesk_URP.mat")){name="Counter_WornLaminate",color=new Color(.76f,.79f,.73f)};top.SetFloat("_Smoothness",.32f);Save(top,A+"Materials/Counter_WornLaminate.mat");
   var trim=Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/RailAndFixtureMetal.mat");
   foreach(var f in reception.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("ReceptionCounter")))Surface(f,painted,2);
   // Existing counter is an architectural built-in, not a substitute imported hero model.
   foreach(var f in reception.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Countertop")))Surface(f,top,2);
   Detail(room,"Counter_TrimAndPanelReveals",trim,g=>{foreach(float y in new[]{.10f,.98f}){Box(g,new Vector3(-18,y,-8.438f),new Vector3(6.92f,.025f,.025f));Box(g,new Vector3(-15.562f,y,-6.6f),new Vector3(.025f,.025f,4.72f));}for(int i=0;i<6;i++)Box(g,new Vector3(-20.85f+i*1.12f,.54f,-8.437f),new Vector3(.012f,.83f,.015f));for(int i=0;i<4;i++)Box(g,new Vector3(-15.563f,.54f,-8.25f+i*1.05f),new Vector3(.015f,.83f,.012f));});
   // One correctly proportioned retained desk behind the counter, with room to sit and access storage.
   var desk=Visual(room,"StaffDesk_PolyHaven09B",Load<Mesh>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Models/MetalOfficeDesk_Combined.asset"),Load<Material>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Materials/MetalOfficeDesk_URP.mat"));desk.transform.position=new Vector3(-19.2f,0,-11.5f);desk.transform.rotation=Quaternion.Euler(0,180,0);
   Prop(room,"StaffComputer_ClassicLaptop","classic_laptop",new Vector3(-19.2f,.788f,-11.5f),0,.78f);
   Prop(room,"StaffChair","SchoolChair_01",new Vector3(-19.2f,0,-10.45f),180,.86f);
   Prop(room,"ArchiveCabinet","drawer_cabinet",new Vector3(-23.7f,0,-13.9f),0,1);
   Prop(room,"PatientTransferWheelchair","wheelchair_01",new Vector3(-24.4f,0,-5.7f),85,.88f);
   Prop(room,"CounterLedger","binder_notebook",new Vector3(-20.2f,1.132f,-9),-15,1.25f);
   Prop(room,"StaffLedger","binder_notebook",new Vector3(-19.9f,.788f,-11.45f),18,1.1f);
   Prop(room,"WasteBin","metal_trash_can",new Vector3(-24.7f,0,-12.6f),0,.78f);
   // New waiting seats remain inside the original two seat collider envelopes.
   foreach(var t in reception.GetComponentsInChildren<Transform>().Where(t=>t.name=="WaitingBench"))
   {
    var p=t.position;for(int i=0;i<3;i++)Prop(room,"WaitingChair_"+p.x+"_"+i,"SchoolChair_01",new Vector3(p.x+(i-1)*.83f,0,p.z),180,.86f);
   }
   Prop(room,"ArchiveBench","painted_wooden_bench",new Vector3(-21.3f,0,-13.85f),0,1.2f);
   // Counter and desk composition deliberately leaves x=-23 and z=0 circulation routes clear.
   Detail(room,"ReceptionWallProtection",painted,g=>{Box(g,new Vector3(-25.72f,.92f,-8.1f),new Vector3(.035f,.22f,12.8f));Box(g,new Vector3(-19,.92f,-14.72f),new Vector3(13,.22f,.035f));});
   // Existing fixture moved locally toward the staff counter: identical circuit gains, no new source.
   Named("Reception").position=new Vector3(-19.4f,2.9f,-7.25f);
   var corridor=Group(art,"Corridor01");var f1=Named("Floor01");foreach(var f in f1.GetComponentsInChildren<MeshFilter>().Where(f=>PathOf(f.transform).Contains("/Corridor/")&&f.name=="Floor_Corridor"||PathOf(f.transform).Contains("/Structure/")&&f.name.StartsWith("Wall")&&f.GetComponent<Renderer>().bounds.min.x<0&&f.GetComponent<Renderer>().bounds.max.x<8))Surface(f,Mat(f.name=="Floor_Corridor"?"worn_tile_floor":"painted_plaster_wall"));
   Detail(corridor,"Corridor01_ServiceRuns",trim,g=>{foreach(float z in new[]{-2.28f,-2.04f}){Tube(g,new Vector3(-11.5f,3.15f,z),new Vector3(-.5f,3.15f,z),.038f);foreach(float x in new[]{-10f,-7f,-4f,-1f})Tube(g,new Vector3(x,3.15f,z),new Vector3(x,3.47f,z),.014f);}foreach(float x in new[]{-10f,-8f,-4f})for(int j=0;j<10;j++)Box(g,new Vector3(x-.4f+j*.085f,3.42f,1.7f),new Vector3(.045f,.02f,.38f));});
   // Reuse the accepted upper stair authored mesh at the same lower step elevations.
   var stairs=Group(art,"Stairwell01to02");Hide("StairWest_0","StairWest_1","StairWest_2","StairWest_3","StairWest_4","StairWest_5","StairWest_6","StairWest_7","StairWest_8","StairWest_9","StairEast_0","StairEast_1","StairEast_2","StairEast_3","StairEast_4","StairEast_5","StairEast_6","StairEast_7","StairEast_8","StairEast_9");
   foreach(var t in Named("StairDetails").GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Nosing")||t.name.Contains("Post_")||t.name.StartsWith("Handrail")))t.GetComponent<Renderer>().enabled=false;
   var floor=Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/ConcreteFloor_PBR.mat");var soffit=Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/StairSoffit_Concrete.mat");
   foreach(string side in new[]{"West","East"}){CloneStairMesh(stairs,"Flight03_"+side+"_Authored","Flight01_"+side+"_Authored",-4,new[]{floor,soffit});CloneStairMesh(stairs,"Rail03_"+side+"_Tubular","Rail01_"+side+"_Tubular",-4,new[]{trim});}
   foreach(var f in Named("CentralStaircase").GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("WallStair")||f.name.StartsWith("Floor_")||f.name.Contains("Landing")))Surface(f,f.name.StartsWith("Wall")?Mat("painted_plaster_wall"):floor,f.name.StartsWith("Wall")?2:3);
   Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);Validate();Stats("After");Capture("After");
  }
  public static void Validate()
  {
   var baseline=JsonUtility.FromJson<Floor03Polish10B.Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var now=All().SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>GlobalObjectId.GetGlobalObjectIdSlow(c).ToString());var changes=new List<string>();
   foreach(var b in baseline.entries)
   {Component c;if(!now.TryGetValue(b.id,out c))throw new Exception("Missing original "+b.name);if(PathOf(c.transform)!=b.name)throw new Exception("Original root moved "+b.name);if(EditorJsonUtility.ToJson(c)==b.json)continue;bool allowed=(c is Renderer||c is MeshFilter)&&!b.name.Contains("/Floor03/")&&!b.name.StartsWith("GameplayRoot/WorldPickups/")&&!b.name.StartsWith("GameplayRoot/Documents/");allowed|=c is Transform&&b.name.EndsWith("/InspectionLighting/Reception");if(!allowed)throw new Exception("Protected component changed "+b.name+" "+b.type);changes.Add(b.type+" "+b.name);}
   string circuits=JsonUtility.ToJson(Floor03Polish10B.CircuitSnapshot(Controller(),30));if(circuits!=File.ReadAllText(E+"Checkpoint/Circuits30.json"))throw new Exception("30 circuits changed");if(Controller().CircuitCount!=30)throw new Exception("30 circuits required");
   var art=Named("EnvironmentArt_10B2");if(art.GetComponentsInChildren<Collider>(true).Length!=0||art.GetComponentsInChildren<MonoBehaviour>(true).Length!=0||art.GetComponentsInChildren<Light>(true).Length!=0)throw new Exception("Visual-only art required");changes.Add("Original "+baseline.entries.Length+" components retained; colliders, triggers, gameplay and Floor03 unchanged. All 30 circuits identical. Approved visual/light-transform differences="+(changes.Count));File.WriteAllLines(E+"SceneIntegrity.txt",changes);Debug.Log(changes.Last());
  }
  // A final local art adjustment; repeat-safe, preserving all gameplay data and light circuit values.
  public static void Refine()
  {
   var room=Named("EnvironmentArt_10B2").Find("Reception101");
   var countertop=Load<Material>(A+"Materials/Counter_WornLaminate.mat");var concrete=Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/ConcreteFloor_PBR.mat");countertop.CopyPropertiesFromMaterial(concrete);countertop.name="Counter_HonedConcrete";countertop.color=new Color(.85f,.86f,.81f);countertop.SetFloat("_Smoothness",.3f);countertop.SetFloat("_BumpScale",.2f);EditorUtility.SetDirty(countertop);
   foreach(string key in new[]{"painted_plaster_wall","Reception_SageEnamel"}){var m=Mat(key);m.SetFloat("_Smoothness",.22f);m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");EditorUtility.SetDirty(m);}Mat("worn_tile_floor").SetFloat("_Smoothness",.45f);EditorUtility.SetDirty(Mat("worn_tile_floor"));
   // Freshly assigned axis-baked FBX assets retain the original UVs and tangent basis.
   foreach(string key in new[]{"SchoolChair_01","wheelchair_01","painted_wooden_bench"}){var fixedMesh=Load<Mesh>(A+"Meshes/"+key+"_AxisFixed.asset");foreach(var f in room.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&f.sharedMesh.name.StartsWith(key)))f.sharedMesh=fixedMesh;}
   var trim=Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/RailAndFixtureMetal.mat");
   // The original utility table collider remains, with a smaller visual occupying its original envelope.
   var wt=Named("WaitingTable");wt.GetComponent<Renderer>().enabled=false;
   if(room.Find("UtilityTable_Replacement")==null)Detail(room,"UtilityTable_Replacement",trim,g=>{Box(g,new Vector3(-22,.685f,-7.2f),new Vector3(.58f,.025f,.58f));foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Tube(g,new Vector3(-22+x*.24f,.03f,-7.2f+z*.24f),new Vector3(-22+x*.24f,.67f,-7.2f+z*.24f),.017f);});
   if(room.Find("Flashlight_RaisedEquipmentTray")==null)Detail(room,"Flashlight_RaisedEquipmentTray",trim,g=>{Box(g,new Vector3(-18,1.516f,-8.91f),new Vector3(.56f,.018f,.32f));foreach(float x in new[]{-18.23f,-17.77f}){Tube(g,new Vector3(x,1.14f,-9.04f),new Vector3(x,1.5f,-9.04f),.015f);Tube(g,new Vector3(x,1.14f,-8.78f),new Vector3(x,1.5f,-8.78f),.015f);}Tube(g,new Vector3(-18.27f,1.53f,-9.06f),new Vector3(-17.73f,1.53f,-9.06f),.01f);});
   if(room.Find("NoticeBoard_Frame")==null)Detail(room,"NoticeBoard_Frame",trim,g=>{Box(g,new Vector3(-25.715f,1.95f,-7.8f),new Vector3(.06f,1.30f,2.1f));});
   if(room.Find("NoticeBoard_Documents")==null)Detail(room,"NoticeBoard_Documents",Mat("painted_plaster_wall"),g=>{foreach(float z in new[]{-8.45f,-7.8f,-7.15f})Box(g,new Vector3(-25.675f,1.93f,z),new Vector3(.012f,.85f,.50f));});
   if(room.Find("FrozenSigns")==null)Signs(room);
   var scene=SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Validate();Stats("After");Capture("After");
  }
  static void Signs(Transform room)
  {
   var parent=Group(room,"FrozenSigns");
   var names=new[]{"ReceptionIdentity","RecordsNotice","WaitingNotice","CounterLabel","CorridorWayfinding10B2","Stair01","Stair02"};
   var labels=new[]{"AN BINH\n101 / TIEP NHAN","HO SO BENH NHAN\nECHO / 2014\nLuu tru noi bo","KHU VUC CHO\nVui long giu yen lang","101 / TIEP NHAN","102  AN NINH   >\n103  LUU TRU   >\n104  KY THUAT  >","01 / TIEP NHAN\n02 / KHU DIEU TRI  ^","02 / KHU DIEU TRI\n03 / ECHO RESEARCH  ^"};
   var positions=new[]{new Vector3(-18.7f,2.35f,-14.72f),new Vector3(-25.66f,1.97f,-7.8f),new Vector3(-21,1.85f,6.72f),new Vector3(-18, .65f,-8.415f),new Vector3(-10.1f,1.9f,-2.475f),new Vector3(6.70f,1.9f,-5.4f),new Vector3(-.72f,5.9f,-5.4f)};
   var widths=new[]{3.8f,1.7f,2.6f,2.0f,2.6f,2f,2f};
   var rotations=new[]{Quaternion.Euler(0,180,0),Quaternion.Euler(0,270,0),Quaternion.identity,Quaternion.Euler(0,180,0),Quaternion.Euler(0,180,0),Quaternion.Euler(0,90,0),Quaternion.Euler(0,270,0)};
   var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");font.RequestCharactersInTexture(string.Join("",labels),64,FontStyle.Normal);
   var glyphs=new Dictionary<char,CharacterInfo>();foreach(char c in string.Join("",labels).Distinct()){CharacterInfo ci;if(font.GetCharacterInfo(c,out ci,64,FontStyle.Normal))glyphs[c]=ci;}
   var atlas=font.material.mainTexture;var rt=RenderTexture.GetTemporary(atlas.width,atlas.height,0);var old=RenderTexture.active;var tex=new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false);try{Graphics.Blit(atlas,rt);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);var pixels=tex.GetPixels32();for(int i=0;i<pixels.Length;i++){pixels[i].r=255;pixels[i].g=255;pixels[i].b=255;}tex.SetPixels32(pixels);tex.Apply();File.WriteAllBytes(A+"Textures/Reception_Signs.png",tex.EncodeToPNG());}finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}AssetDatabase.ImportAsset(A+"Textures/Reception_Signs.png");
   var imp=(TextureImporter)AssetImporter.GetAtPath(A+"Textures/Reception_Signs.png");imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
   var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Reception_StaticDepthSigns",color=new Color(.62f,.67f,.61f,1)};mat.SetTexture("_BaseMap",Load<Texture2D>(A+"Textures/Reception_Signs.png"));mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.3f);mat.SetFloat("_Cull",0);mat.SetFloat("_Smoothness",.1f);mat.SetFloat("_SpecularHighlights",0);mat.EnableKeyword("_ALPHATEST_ON");mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");mat.renderQueue=2450;mat.SetOverrideTag("RenderType","TransparentCutout");Save(mat,A+"Materials/Reception_StaticDepthSigns.mat");
   for(int j=0;j<names.Length;j++)
   {
    var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();var lines=labels[j].Split('\n');
    for(int row=0;row<lines.Length;row++){float width=lines[row].Where(c=>glyphs.ContainsKey(c)).Sum(c=>glyphs[c].advance);float x=-width*.5f,y=-row*82;foreach(char c in lines[row]){CharacterInfo ci;if(!glyphs.TryGetValue(c,out ci))continue;int n=v.Count;v.AddRange(new[]{new Vector3(x+ci.minX,y+ci.minY,0),new Vector3(x+ci.minX,y+ci.maxY,0),new Vector3(x+ci.maxX,y+ci.maxY,0),new Vector3(x+ci.maxX,y+ci.minY,0)});uv.AddRange(new[]{ci.uvBottomLeft,ci.uvTopLeft,ci.uvTopRight,ci.uvBottomRight});tr.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});x+=ci.advance;}}
    var bounds=new Bounds(v[0],Vector3.zero);foreach(var point in v)bounds.Encapsulate(point);float scale=widths[j]/bounds.size.x;for(int i=0;i<v.Count;i++)v[i]=(v[i]-bounds.center)*scale;
    var mesh=new Mesh{name=names[j]+"_Glyphs"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tr,0);mesh.colors=Enumerable.Repeat(new Color(.65f,.77f,.69f),v.Count).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh,A+"Meshes/"+mesh.name+".asset");var renderer=Visual(parent,names[j],mesh,mat);renderer.transform.SetPositionAndRotation(positions[j],rotations[j]);
   }
  }
  public static void Capture(string phase)
  {
   var names=new[]{"ReceptionEntrance","CounterClose","StaffArea","WaitingArea","CorridorWide","CorridorSurface","StairFloor01","StairFloor02","StairFloor03"};
   var pos=new[]{new Vector3(-23,1.65f,-3),new Vector3(-20,1.65f,-7),new Vector3(-21.2f,1.65f,-12.8f),new Vector3(-20,1.65f,-1.5f),new Vector3(-10,1.65f,.2f),new Vector3(-9.8f,1.65f,.8f),new Vector3(1,1.65f,-3.8f),new Vector3(5,5.65f,-3.2f),new Vector3(5,9.65f,-3.2f)};
   var aim=new[]{new Vector3(-18,1.1f,-9.1f),new Vector3(-17.5f,1.1f,-9.3f),new Vector3(-19.1f,1.05f,-11.2f),new Vector3(-21,1,-4.8f),new Vector3(12,1.5f,0),new Vector3(-7,1,-2.5f),new Vector3(1,2,-11),new Vector3(1,5.3f,-10),new Vector3(1,8.7f,-10)};
   var oldRT=RenderTexture.active;var temp=new List<GameObject>();
   try
   {
    for(int state=0;state<2;state++)
    {
     if(state==1)All().Select(t=>t.GetComponent<GameProgressionManager>()).Single(m=>m!=null).SetFlag(GameProgressionManager.PowerRestored);Controller().RefreshPowerState();
     for(int i=0;i<names.Length;i++)
     {
      var go=new GameObject("10B2_EvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};temp.Add(go);var cam=go.AddComponent<Camera>();var source=All().SelectMany(t=>t.GetComponents<Camera>()).First(c=>c!=cam&&c.CompareTag("MainCamera"));cam.CopyFrom(source);
      foreach(var sc in source.GetComponents<Component>().Where(c=>c!=null&&c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")){var copy=go.AddComponent(sc.GetType());EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(sc),copy);}
      cam.transform.position=pos[i];cam.transform.LookAt(aim[i]);cam.fieldOfView=65;cam.aspect=1920f/1080;cam.nearClipPlane=.05f;cam.farClipPlane=120;cam.targetTexture=null;
      var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
      try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(E+phase+"_"+names[i]+"_Power"+(state==0?"Off":"On")+".png",tex.EncodeToPNG());}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(go);temp.Remove(go);}
     }
    }
   }
   finally{RenderTexture.active=oldRT;foreach(var g in temp)if(g!=null)Object.DestroyImmediate(g);EditorSceneManager.OpenScene(ScenePath);}
   AssetDatabase.Refresh();
  }
 }
}

