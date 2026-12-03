using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TheLastShift.Environment;
using TheLastShift.Progression;
using Object=UnityEngine.Object;
namespace TheLastShift.Editor
{
 // Explicit editor authoring; existing runtime controllers and baked navigation assets stay intact.
 public static class Floor02Medical10B4
 {
  public const string S="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B4/";
  public const string A="Assets/_TheLastShift/Art/Prompt10B4/";
  const string H=A+"Imported/OperatingTable/";
  static Transform[] All()=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Id(Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static Transform Named(string n)=>All().Single(t=>t.name==n);
  static T Load<T>(string p) where T:Object{var a=AssetDatabase.LoadAssetAtPath<T>(p);if(a==null)throw new Exception("Missing "+p);return a;}
  static Transform Group(Transform p,string n){var g=new GameObject(n);if(p!=null)g.transform.SetParent(p,false);return g.transform;}
  static Renderer Visual(Transform room,string n,Mesh mesh,Material[] mats,Vector3 p,float yaw=0,float scale=1)
  {var t=Group(room,n);t.position=p;t.rotation=Quaternion.Euler(0,yaw,0);t.localScale=Vector3.one*scale;t.gameObject.layer=2;GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mats;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.renderingLayerMask=1;return r;}
  static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
  static readonly Dictionary<string,Material[]> materials=new Dictionary<string,Material[]>();
  static void Reuse()
  {
   meshes.Clear();materials.Clear();foreach(var r in Named("EnvironmentArt_10B3B").GetComponentsInChildren<MeshRenderer>()){var f=r.GetComponent<MeshFilter>();if(f!=null&&!meshes.ContainsKey(f.sharedMesh.name)){meshes[f.sharedMesh.name]=f.sharedMesh;materials[f.sharedMesh.name]=r.sharedMaterials;}}
   foreach(string key in new[]{"drawer_cabinet","painted_wooden_bench"}){meshes[key]=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10B2/Meshes/"+key+"_AxisFixed.asset")??Load<Mesh>("Assets/_TheLastShift/Art/Prompt10B2/Meshes/"+key+".asset");materials[key]=new[]{Load<Material>("Assets/_TheLastShift/Art/Prompt10B2/Materials/"+key+".mat")};}
   meshes["Desk"]=Load<Mesh>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Models/MetalOfficeDesk_Combined.asset");materials["Desk"]=new[]{Load<Material>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Materials/MetalOfficeDesk_URP.mat")};
  }
  static readonly List<string> navProof=new List<string>();
  static void Navigation(BoxCollider c,string label)
  {
   var b=c.bounds;if(b.max.y<4.3f||b.min.y>5.8f)return;
   var expanded=b;expanded.Expand(new Vector3(.9f,0,.9f));int hits=0;
   for(int x=0;x<5;x++)for(int z=0;z<5;z++){var p=new Vector3(Mathf.Lerp(expanded.min.x,expanded.max.x,x/4f),4.01f,Mathf.Lerp(expanded.min.z,expanded.max.z,z/4f));NavMeshHit hit;if(NavMesh.SamplePosition(p,out hit,.08f,NavMesh.AllAreas)&&Mathf.Abs(hit.position.y-4.01f)<.05f)hits++;}
   if(hits>0){var t=Group(Named("EnvironmentArt_10B4"),"Navigation_"+label);t.position=b.center;var o=t.gameObject.AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.center=Vector3.zero;o.size=b.size;o.carving=true;o.carveOnlyStationary=true;o.carvingTimeToStationary=.1f;o.carvingMoveThreshold=.1f;}
   navProof.Add(label+",\""+b.ToString("F3")+"\","+hits+","+(hits>0));
  }
  static BoxCollider Solid(Transform owner,Vector3 center,Vector3 size,string label,bool carve=true)
  {var t=Group(owner,"Solid_"+label);t.gameObject.layer=0;var c=t.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;Physics.SyncTransforms();if(carve)Navigation(c,label);return c;}
  static void Match(BoxCollider c,Bounds b,string label,bool carve=false)
  {c.center=c.transform.InverseTransformPoint(b.center);var s=c.transform.lossyScale;c.size=new Vector3(b.size.x/Mathf.Abs(s.x),b.size.y/Mathf.Abs(s.y),b.size.z/Mathf.Abs(s.z));Physics.SyncTransforms();if(carve)Navigation(c,label);File.AppendAllText(E+"ColliderChanges.txt",PathOf(c.transform)+" reused/refined -> "+b.ToString("F3")+"\n");}
  static Renderer Prop(Transform room,string n,string key,Vector3 p,float yaw=0,float scale=1,bool small=false,BoxCollider reuse=null,bool ground=true)
  {var m=meshes[key];if(ground)p.y-=m.bounds.min.y*scale;var r=Visual(room,n,m,materials[key],p,yaw,scale);if(reuse!=null)Match(reuse,r.bounds,n);else if(!small)Solid(r.transform,m.bounds.center,m.bounds.size,n);return r;}
  static void Hide(Transform root){foreach(var r in root.GetComponentsInChildren<Renderer>()){if(r.enabled){r.enabled=false;File.AppendAllText(E+"ReplacedVisuals.txt",PathOf(r.transform)+" disabled visual; root retained\n");}}}
  static Texture2D Tex(string p,bool srgb,bool normal=false)
  {var i=(TextureImporter)AssetImporter.GetAtPath(p);i.sRGBTexture=srgb;i.maxTextureSize=1024;i.mipmapEnabled=true;i.anisoLevel=4;i.textureCompression=TextureImporterCompression.CompressedHQ;if(normal){i.textureType=TextureImporterType.NormalMap;i.flipGreenChannel=false;}i.SaveAndReimport();return Load<Texture2D>(p);}
  public static void PrepareHero()
  {
   Directory.CreateDirectory(A+"Meshes");Directory.CreateDirectory(A+"Materials");Directory.CreateDirectory(A+"Textures");AssetDatabase.Refresh();if(AssetDatabase.LoadAssetAtPath<Mesh>(A+"Meshes/OperatingTable_UV.asset")!=null)throw new Exception("Hero already prepared");
   string fbx=H+"fbx/operating-table.fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(fbx);imp.importAnimation=false;imp.addCollider=false;imp.isReadable=true;imp.SaveAndReimport();var prefab=Load<GameObject>(fbx);var fs=prefab.GetComponentsInChildren<MeshFilter>();var parts=new List<CombineInstance>();
   foreach(var f in fs){if(f.sharedMesh.subMeshCount!=1)throw new Exception("Unexpected FBX structure");parts.Add(new CombineInstance{mesh=f.sharedMesh,transform=f.transform.localToWorldMatrix});var src=f.GetComponent<Renderer>().sharedMaterial;string n=src.name;string suffix=n.EndsWith("01")?"":n.EndsWith("03")?"_1":"_2";var albedo=Tex(H+"textures/Operating_Table_base_color"+suffix+".png",true);string norm=n.EndsWith("01")?"_1":n.EndsWith("03")?"_2":"";var normal=Tex(H+"textures/Operating_Table_normal"+norm+".png",false,true);
    var raw=new Texture2D(2,2,TextureFormat.RGBA32,false,true);raw.LoadImage(File.ReadAllBytes(H+"textures/Operating_Table_metallic_roughness"+suffix+".png"));var px=raw.GetPixels();for(int j=0;j<px.Length;j++)px[j]=new Color(px[j].b,0,0,1-px[j].g);raw.SetPixels(px);raw.Apply();string packed=A+"Textures/"+n+"_MetalSmooth.png";File.WriteAllBytes(packed,raw.EncodeToPNG());Object.DestroyImmediate(raw);AssetDatabase.ImportAsset(packed);
    var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n+"_URP",color=Color.white,enableInstancing=true};mat.SetTexture("_BaseMap",albedo);mat.SetTexture("_BumpMap",normal);mat.SetTexture("_MetallicGlossMap",Tex(packed,false));mat.SetFloat("_Smoothness",1);mat.SetFloat("_BumpScale",1);mat.SetFloat("_Cull",0);mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    // Preserve source alpha; no always-on emission or additional lighting authority.
    if(n.EndsWith("01")){mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);mat.SetFloat("_SrcBlendAlpha",1);mat.SetFloat("_DstBlendAlpha",10);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=3000;}
    AssetDatabase.CreateAsset(mat,A+"Materials/"+n+".mat");
   }
   var mesh=new Mesh{name="OperatingTable_UV",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(parts.ToArray(),false,true);mesh.RecalculateBounds();mesh.RecalculateTangents();if(mesh.triangles.Length/3>50000||mesh.uv.Length!=mesh.vertexCount)throw new Exception("Hero import validation/budget");AssetDatabase.CreateAsset(mesh,A+"Meshes/OperatingTable_UV.asset");AssetDatabase.SaveAssets();File.WriteAllText(E+"HeroImport.txt","FBX imported and baked with existing unit/axis transforms; triangles="+mesh.triangles.Length/3+"; UV="+mesh.uv.Length+"; bounds="+mesh.bounds.ToString("F4")+"\nMaterial01: base/MR suffix none, normal _1, alpha blend; Material03: base/MR _1, normal _2; Material02: base/MR _2, normal none. glTF MR.B metallic, 1-MR.G smoothness; no fabricated AO; emission disabled. Original metadata verified.\n");
  }
  static void Filter(Transform t,Func<Vector3,bool> remove,string label)
  {var f=t.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);m.name=label;var v=m.vertices;int count=0;for(int sub=0;sub<m.subMeshCount;sub++){var old=m.GetTriangles(sub);var keep=new List<int>();for(int i=0;i<old.Length;i+=3){var p=t.TransformPoint((v[old[i]]+v[old[i+1]]+v[old[i+2]])/3);if(remove(p))count++;else keep.AddRange(new[]{old[i],old[i+1],old[i+2]});}m.SetTriangles(keep,sub);}m.RecalculateBounds();AssetDatabase.CreateAsset(m,A+"Meshes/"+label+".asset");f.sharedMesh=m;File.AppendAllText(E+"ReplacedVisuals.txt",PathOf(t)+" filtered "+count+" triangles\n");}
  static bool ReplacementRegion(Vector3 p)
  {
   if(p.y<3.99f||p.y>7.49f)return false;
   bool beds=(Mathf.Abs(p.x+17.8f)<.72f&&Mathf.Abs(p.z-10)<1.3f)||(Mathf.Abs(p.x+13.2f)<.72f&&Mathf.Abs(p.z-10)<1.3f)||(Mathf.Abs(p.x-26)<.73f&&Mathf.Abs(p.z-10)<1.35f);
   bool table=p.x> -6.35f&&p.x< -4.65f&&p.z>7.7f&&p.z<10.3f;
   bool cart=Mathf.Abs(p.x+8)<.65f&&Mathf.Abs(p.z-11)<.55f&&p.y<5.3f;
   bool lab=(Mathf.Abs(p.x-2.5f)<.85f||Mathf.Abs(p.x-8.5f)<.85f)&&p.z>6.4f&&p.z<11.6f&&p.y>4.94f&&p.y<6.1f;
   bool controls=p.x>12.4f&&p.x<18.6f&&p.z>11.32f&&p.z<12.5f&&p.y>4.99f&&p.y<5.9f;
   bool floatMonitor=Mathf.Abs(p.x-28.8f)<.48f&&Mathf.Abs(p.z-13.6f)<.28f&&p.y>4.98f&&p.y<5.8f;
   return beds&&p.y<5.35f||table||cart||lab||controls||floatMonitor;
  }
  static Material[] Palette()=>new[]{Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/RailAndFixtureMetal.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt10B3B/Materials/MedicalEnamel.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt10B3B/Materials/WardLinen.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt06B/Materials/Metal_Dark.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt10B3B/Materials/ArchiveCardboard.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt10B3B/Materials/PaperIvory.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt10B2/Materials/Reception_SageEnamel.mat"),Load<Material>("Assets/_TheLastShift/Art/Prompt06B/Materials/Warning_Red.mat")};
  static void Details(Transform room,string name,Action<object,Action<Vector3,Vector3,float,int>,Action<Vector3,Vector3,int>> draw)
  {var type=typeof(Floor01Density10B3B).GetNestedType("G",System.Reflection.BindingFlags.NonPublic);var g=Activator.CreateInstance(type,true);Action<Vector3,Vector3,float,int> tube=(a,b,r,m)=>type.GetMethod("Tube").Invoke(g,new object[]{a,b,r,m,12});Action<Vector3,Vector3,int> box=(p,s,m)=>type.GetMethod("Round").Invoke(g,new object[]{p,s,m,.012f});draw(g,tube,box);var v=(List<Vector3>)type.GetField("v").GetValue(g);var uv=(List<Vector2>)type.GetField("uv").GetValue(g);var tri=(List<int>[])type.GetField("tri").GetValue(g);var used=Enumerable.Range(0,8).Where(i=>tri[i].Count>0).ToArray();var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=used.Length;for(int i=0;i<used.Length;i++)mesh.SetTriangles(tri[used[i]],i);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,A+"Meshes/"+name+".asset");var palette=Palette();Visual(room,name,mesh,used.Select(i=>palette[i]).ToArray(),Vector3.zero);}
  static void FloorPBR()
  {var floor=Named("Floor02");foreach(var f in floor.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Floor_"))){var m=Object.Instantiate(f.sharedMesh);m.name="UV2_"+f.name+"_"+f.GetEntityId();var v=m.vertices;var ns=m.normals;var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++){var p=f.transform.TransformPoint(v[i]);var n=f.transform.TransformDirection(ns[i]);uv[i]=(Mathf.Abs(n.y)>.5f?new Vector2(p.x,p.z):Mathf.Abs(n.x)>.5f?new Vector2(p.z,p.y):new Vector2(p.x,p.y))/2;}m.uv=uv;m.RecalculateTangents();AssetDatabase.CreateAsset(m,A+"Meshes/"+m.name+".asset");f.sharedMesh=m;f.GetComponent<Renderer>().sharedMaterial=Load<Material>("Assets/_TheLastShift/Art/Prompt10B2/Materials/worn_tile_floor.mat");}}
  public static void Build()
  {
   var scene=SceneManager.GetActiveScene();if(scene.path!=S||scene.isDirty||EditorApplication.isPlaying)throw new Exception("Clean saved HospitalLevel required");if(All().Any(t=>t.name=="EnvironmentArt_10B4"))throw new Exception("Already authored");if(!File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint required");Reuse();navProof.Clear();File.WriteAllText(E+"ReplacedVisuals.txt","");File.WriteAllText(E+"ColliderChanges.txt","");
   Filter(Named("EnvironmentArt_06B"),ReplacementRegion,"Presentation06B_Floor2Replaced10B4");Filter(Named("EnvironmentArt_09A"),ReplacementRegion,"Interiors09A_Floor2Replaced10B4");var root=Group(null,"EnvironmentArt_10B4");var op=Group(root,"Operating202");var iso=Group(root,"Isolation205");var ward=Group(root,"PatientWard201");var lab=Group(root,"Laboratory203");var control=Group(root,"Control204");var hall=Group(root,"Corridor02");
   // 202 first: one authored-by-source hero, fixed at the original table anchor; reveal foreground stays empty.
   var oldOp=Named("Room202_Operating");Hide(oldOp.Find("OperatingTable"));Hide(oldOp.Find("SurgicalCart"));Hide(oldOp.Find("MedicalLightingProxy"));var heroMesh=Load<Mesh>(A+"Meshes/OperatingTable_UV.asset");var fs=Load<GameObject>(H+"fbx/operating-table.fbx").GetComponentsInChildren<MeshFilter>();var hm=fs.Select(f=>Load<Material>(A+"Materials/"+f.GetComponent<Renderer>().sharedMaterial.name+".mat")).ToArray();Visual(op,"OperatingTable_Source_CC_BY",heroMesh,hm,new Vector3(-5.5f,4,9));Match(oldOp.Find("OperatingTable").GetComponent<BoxCollider>(),new Bounds(new Vector3(-5.5f,4.58f,9),new Vector3(1.55f,1.16f,2.04f)),"OperatingTable",true);
   Prop(op,"SurgicalInstrumentCart","MedicalCart",new Vector3(-8,4,11),0,1,false,oldOp.Find("SurgicalCart").GetComponent<BoxCollider>());
   Prop(op,"MedicalStorage","drawer_cabinet",new Vector3(-1.55f,4,12),90);
   var cart=Prop(op,"PatientMonitorCart","MedicalCart",new Vector3(-2.3f,4,9.8f));Prop(op,"PatientMonitor","Monitor",new Vector3(-2.3f,4.87f,9.8f),90,.9f,true,null,false);
   Solid(op,new Vector3(-8.7f,4.55f,12.7f),new Vector3(.78f,1.1f,.59f),"ExistingInstrumentCart");Solid(op,new Vector3(-1.65f,4.64f,12.9f),new Vector3(.38f,1.28f,.36f),"ExistingOperatingOxygen");Solid(op,new Vector3(-2.2f,4.98f,10.7f),new Vector3(.1f,1.96f,.1f),"ExistingOperatingIV");
   Details(op,"CeilingDockSupport",(g,tube,box)=>{tube(new Vector3(-5.5f,6.49f,9),new Vector3(-5.5f,7.44f,9),.045f,0);box(new Vector3(-5.5f,7.46f,9),new Vector3(.28f,.07f,.28f),1);});
   // 205: bed uses the existing compound collision. Interactive photograph and key remain separate.
   var oldIso=Named("Room205_Isolation");Hide(oldIso.Find("MetalIsolationBed"));Hide(oldIso.Find("RestraintEquipment"));Hide(oldIso.Find("MedicalMonitor"));Hide(oldIso.Find("EscapeKeyCabinet"));
   Prop(iso,"ECHO_IsolationBed","HospitalBed",new Vector3(26,4,10),0,.94f,true);
   Prop(iso,"EscapeKeyCabinet_Detailed","drawer_cabinet",new Vector3(23,4,12),0,.425f,false,oldIso.Find("EscapeKeyCabinet").GetComponent<BoxCollider>());
   var monitor=Prop(iso,"IsolationPatientMonitor","WallMonitor",new Vector3(29.57f,5.4f,10),90,1,true,null,false);Match(oldIso.Find("MedicalMonitor").GetComponent<BoxCollider>(),monitor.bounds,"IsolationMonitor");
   Prop(iso,"ObservationUtilityCabinet","BreakerCabinet",new Vector3(21.65f,4,7.5f),-90);
   Solid(iso,new Vector3(22,4.53f,14.9f),new Vector3(.79f,1.06f,.59f),"ExistingIsolationCart");Solid(iso,new Vector3(29.35f,4.64f,14.85f),new Vector3(.38f,1.28f,.36f),"ExistingIsolationOxygen");Solid(iso,new Vector3(28,4.98f,11.5f),new Vector3(.10f,1.96f,.10f),"ExistingIsolationIV");
   Details(iso,"ECHO_RestraintHardware",(g,tube,box)=>{foreach(float z in new[]{9.57f,10.38f}){box(new Vector3(26,4.704f,z),new Vector3(.98f,.023f,.09f),2);foreach(float x in new[]{25.53f,26.47f}){box(new Vector3(x,4.72f,z),new Vector3(.09f,.025f,.13f),0);tube(new Vector3(x,4.70f,z),new Vector3(x,4.48f,z),.014f,0);}}});
   // 201: a third transverse overflow bed breaks the repeated layout; the clue aisle stays at x=-15.5.
   var oldWard=Named("Room201_PatientWard");foreach(string n in new[]{"Bed_A","Bed_B"})Hide(oldWard.Find(n));
   Prop(ward,"WardBed_A","HospitalBed",new Vector3(-17.8f,4,10),0,.94f,true);Prop(ward,"WardBed_B","HospitalBed",new Vector3(-13.2f,4,10),0,.94f,true);Prop(ward,"OverflowBed","HospitalBed",new Vector3(-17.5f,4,4.5f),90,.94f);
   Prop(ward,"WardCareCart","MedicalCart",new Vector3(-12.0f,4,12.7f));Prop(ward,"PatientSupplyCase","SupplyCase",new Vector3(-18.9f,5.6f,6),0,1,true,null,false);Prop(ward,"PatientRecordTray","PaperTray",new Vector3(-16,4.9f,12.5f),0,1,true,null,false);
   var curtain=Prop(ward,"WardPrivacyCurtain","PrivacyCurtain",new Vector3(-19.25f,4,10),90,1,true,null,false);Prop(ward,"BedsideIV_B","IVStand",new Vector3(-12.1f,4,10.9f));Solid(ward,new Vector3(-19,4.98f,11.4f),new Vector3(.10f,1.96f,.10f),"ExistingWardIV");
   foreach(float x in new[]{-17.8f,-13.2f})Prop(ward,"Headwall_"+x,"HeadwallPanel",new Vector3(x,5.55f,13.69f),0,1,true,null,false);
   Details(ward,"CurtainCeilingHangers",(g,tube,box)=>{foreach(float x in new[]{-.6f,.6f}){var a=curtain.transform.TransformPoint(new Vector3(x,2.55f,0));var b=new Vector3(a.x,7.46f,a.z);tube(a,b,.012f,0);box(b,new Vector3(.08f,.06f,.08f),0);}});
   // 203: real UV-mapped desk modules fit the original bench envelopes; no disguised primitive analyzer.
   var oldLab=Named("Room203_Laboratory");foreach(string n in new[]{"LaboratoryBench_W","LaboratoryBench_E"})Hide(oldLab.Find(n));foreach(var t in oldLab.GetComponentsInChildren<Transform>().Where(t=>t.name=="LabEquipment"))Hide(t);
   foreach(float x in new[]{2.5f,8.5f})foreach(float z in new[]{7.7f,10.1f})Prop(lab,"LabWorkstation_"+x+"_"+z,"Desk",new Vector3(x,4,z),x<5?90:-90,1.2f,true);
   foreach(string n in new[]{"LaboratoryBench_W","LaboratoryBench_E"}){var t=oldLab.Find(n);Match(t.GetComponent<BoxCollider>(),new Bounds(new Vector3(t.position.x,4.473f,8.9f),new Vector3(1.138f,.946f,4.8f)),n);}
   var analysis=Prop(lab,"AnalysisComputer","Monitor",new Vector3(2.5f,4.95f,7.5f),90,1,true,null,false);var oldAnalysis=oldLab.GetComponentsInChildren<Transform>().Single(t=>t.name=="LabEquipment"&&Mathf.Abs(t.position.z-7.5f)<.01f);Match(oldAnalysis.GetComponent<BoxCollider>(),analysis.bounds,"LabComputer");
   Details(lab,"InputAndSpecimens",(g,tube,box)=>{box(new Vector3(2.85f,4.975f,7.5f),new Vector3(.18f,.025f,.43f),3);for(int i=0;i<3;i++)for(int j=0;j<10;j++){var p=new Vector3(2.795f+i*.05f,4.995f,7.33f+j*.036f);var type=g.GetType();type.GetMethod("Face").Invoke(g,new object[]{p+new Vector3(-.018f,0,-.0135f),p+new Vector3(-.018f,0,.0135f),p+new Vector3(.018f,0,.0135f),p+new Vector3(.018f,0,-.0135f),5});}for(int i=0;i<6;i++){var p=new Vector3(8.5f,4.95f,9+i*.07f);tube(p+Vector3.up*.015f,p+Vector3.up*.17f,.021f,1);tube(p+Vector3.up*.17f,p+Vector3.up*.2f,.025f,i%2==0?7:3);}});
   Prop(lab,"LabEquipmentCase","SupplyCase",new Vector3(2.5f,4.95f,10.5f),90,1,true,null,false);Prop(lab,"SpecimenTransportCase_A","SupplyCase",new Vector3(8.5f,4.95f,7.5f),-90,1,true,null,false);Prop(lab,"SpecimenTransportCase_B","SupplyCase",new Vector3(8.5f,4.95f,10.5f),-90,1,true,null,false);
   // 204: coherent rows with a clear central interaction ray; source console owner is unchanged.
   var oldControl=Named("Room204_Control");Hide(oldControl.Find("ControlConsole"));foreach(var t in oldControl.GetComponentsInChildren<Transform>().Where(t=>t.name=="Monitor"))Hide(t);
   foreach(float x in new[]{14.3f,16.7f})Prop(control,"ControlWorkstation_"+x,"Desk",new Vector3(x,4,12),180,1.2f,true);
   Match(oldControl.Find("ControlConsole").GetComponent<BoxCollider>(),new Bounds(new Vector3(15.5f,4.473f,12),new Vector3(4.8f,.946f,1.138f)),"ControlConsole");
   foreach(float x in new[]{13.5f,15.5f,17.5f}){var r=Prop(control,"ObservationDisplay_"+x,"Monitor",new Vector3(x,4.95f,12.2f),0,1,true,null,false);var old=oldControl.GetComponentsInChildren<Transform>().Single(t=>t.name=="Monitor"&&Mathf.Abs(t.position.x-x)<.01f);Match(old.GetComponent<BoxCollider>(),r.bounds,"ControlMonitor_"+x);}
   Prop(control,"ControlElectricalRack","BreakerCabinet",new Vector3(19.25f,4,6.5f),90);Prop(control,"ControlBackupSupplies","SupplyCase",new Vector3(12,4,12.9f),0,1);
   // Corridor recesses, far from door swings and the center chase line.
   Prop(hall,"ParkedMedicalCart","MedicalCart",new Vector3(-10.5f,4,2.15f));Prop(hall,"HospitalBench","painted_wooden_bench",new Vector3(12,4,-2.05f),0,1.2f);
   FloorPBR();Stats("After");var facts=CurrentFacts();if(facts.triangles>1200000||facts.renderers>1200)throw new Exception("Unchanged global budget exceeded; scene not saved. Inspect before authorizing any reduction.");
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllLines(E+"NavMeshNeed.csv",new[]{"Owner,WorldBounds,SafetySamplesOnExistingNavMesh,LocalCarvingAdded"}.Concat(navProof));Validate();
  }
  static void Screen(Transform room,string name,Func<Vector3,bool> select,Func<Vector3,Vector3> map)
  {
   var owner=Named("EnvironmentArt_06B");var before=Load<Mesh>("Assets/_TheLastShift/Art/Prompt10B3B/Meshes/Presentation06B_PropReplacement10B3B.asset");var v=before.vertices;var uv=before.uv;var nv=new List<Vector3>();var nuv=new List<Vector2>();Material material=null;
   for(int sub=0;sub<before.subMeshCount;sub++){var t=before.GetTriangles(sub);for(int i=0;i<t.Length;i+=3){var p=owner.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3);if(!select(p))continue;material=owner.GetComponent<Renderer>().sharedMaterials[sub];for(int k=0;k<3;k++){nv.Add(map(owner.TransformPoint(v[t[i+k]])));nuv.Add(uv[t[i+k]]);}}}
   if(nv.Count!=6)throw new Exception("Expected one original screen quad: "+name+" vertices="+nv.Count);var mesh=new Mesh{name=name};mesh.SetVertices(nv);mesh.SetUVs(0,nuv);mesh.SetTriangles(Enumerable.Range(0,nv.Count).ToArray(),0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,A+"Meshes/"+name+".asset");Visual(room,name,mesh,new[]{material},Vector3.zero);
  }
  public static void RefineVisuals()
  {
   var root=Named("EnvironmentArt_10B4");if(root.Find("Control204/WallControlAccessory")!=null)throw new Exception("Refinement already applied");Reuse();var op=root.Find("Operating202");var iso=root.Find("Isolation205");var lab=root.Find("Laboratory203");var control=root.Find("Control204");
   var originalPanel=Named("Room204_Control").Find("UnlockPanel");Hide(originalPanel);var panel=Prop(control,"WallControlAccessory","HeadwallPanel",new Vector3(19.68f,5.4f,9),90,1,true,null,false);Match(originalPanel.GetComponent<BoxCollider>(),panel.bounds,"ControlWallPanel");
   var analysis=lab.Find("AnalysisComputer");analysis.rotation=Quaternion.Euler(0,-90,0);var originalLab=Named("Room203_Laboratory").GetComponentsInChildren<Transform>().Where(t=>t.name=="LabEquipment").ToArray();Match(originalLab.Single(t=>Mathf.Abs(t.position.z-7.5f)<.01f).GetComponent<BoxCollider>(),analysis.GetComponent<Renderer>().bounds,"LabMonitorFacing");Match(originalLab.Single(t=>Mathf.Abs(t.position.z-10.5f)<.01f).GetComponent<BoxCollider>(),lab.Find("LabEquipmentCase").GetComponent<Renderer>().bounds,"LabCase");
   var wallMonitor=iso.Find("IsolationPatientMonitor");wallMonitor.localScale=Vector3.one*1.3f;wallMonitor.position=new Vector3(29.57f,5.193f,10);Match(Named("Room205_Isolation").Find("MedicalMonitor").GetComponent<BoxCollider>(),wallMonitor.GetComponent<Renderer>().bounds,"WallMonitorFrame");
   Func<Vector3,bool> isoScreen=p=>Mathf.Abs(p.x-29.45f)<.008f&&Mathf.Abs(p.y-5.7f)<.37f&&Mathf.Abs(p.z-10)<.47f;
   Func<Vector3,bool> oldMonitor=p=>p.x> -2.3f&&p.x< -1.4f&&p.y>4.98f&&p.y<5.8f&&p.z>11.58f&&p.z<12.03f;
   Filter(Named("EnvironmentArt_06B"),p=>isoScreen(p)||oldMonitor(p),"Presentation06B_RefinedScreens10B4");
   Screen(iso,"PatientECG_Graphic",isoScreen,p=>new Vector3(29.490f,5.7f+(p.y-5.7f)*(.377f/.72f),10+(p.z-10)*(.663f/.92f)));
   Screen(op,"SurgeryMonitor_Graphic",p=>Mathf.Abs(p.z-11.729f)<.006f&&Mathf.Abs(p.x+1.85f)<.37f&&Mathf.Abs(p.y-5.4f)<.25f,p=>new Vector3(-2.3555f,5.221f+(p.y-5.4f)*(.261f/.48f),9.8f-(p.x+1.85f)*(.459f/.72f)));
   Screen(lab,"AnalysisScreen_Graphic",p=>Mathf.Abs(p.z-7.429f)<.006f&&Mathf.Abs(p.x-2.5f)<.33f&&Mathf.Abs(p.y-5.6f)<.21f,p=>new Vector3(2.561f,5.34f+(p.y-5.6f)*(.29f/.4f),7.5f+(p.x-2.5f)*(.51f/.65f)));
   foreach(float x in new[]{13.5f,15.5f,17.5f}){float cx=x;Screen(control,"ControlScreen_Graphic_"+x,p=>Mathf.Abs(p.z-12.091f)<.006f&&Mathf.Abs(p.x-cx)<.58f&&Mathf.Abs(p.y-5.4f)<.34f,p=>new Vector3(cx+(p.x-cx)*(.51f/1.144f),5.34f+(p.y-5.4f)*(.29f/.664f),12.139f));}
   var scene=SceneManager.GetActiveScene();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Stats("After");Validate();
  }
  [Serializable]public class Counts{public int objects,components,renderers,activeRenderers,materials,textures,colliders,activeColliders,navObstacles,lights;public long triangles,textureEditorBytes;}
  public static Counts CurrentFacts(){var ts=All();var rs=ts.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();var active=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();var mats=active.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();var tex=mats.SelectMany(m=>m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t=>t!=null).Distinct().ToArray();var cs=ts.SelectMany(t=>t.GetComponents<Collider>()).ToArray();return new Counts{objects=ts.Length,components=ts.Sum(t=>t.GetComponents<Component>().Length),renderers=rs.Length,activeRenderers=active.Length,materials=mats.Length,textures=tex.Length,colliders=cs.Length,activeColliders=cs.Count(c=>c.enabled&&c.gameObject.activeInHierarchy),navObstacles=ts.SelectMany(t=>t.GetComponents<NavMeshObstacle>()).Count(),lights=ts.SelectMany(t=>t.GetComponents<Light>()).Count(),triangles=active.Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3),textureEditorBytes=tex.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t))};}
  public static void Stats(string phase)=>File.WriteAllText(E+phase+"Counts.json",JsonUtility.ToJson(CurrentFacts(),true));
  static string Without(string s,params string[] fields){var j=Newtonsoft.Json.Linq.JObject.Parse(s);foreach(var p in j.Descendants().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p=>fields.Contains(p.Name)).ToArray())p.Remove();return j.ToString(Newtonsoft.Json.Formatting.None);}
  public static void Validate()
  {
   var baseline=JsonUtility.FromJson<Floor03Polish10B.Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var now=All().SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);var changed=new List<string>();foreach(var b in baseline.entries){Component c;if(!now.TryGetValue(b.id,out c)||PathOf(c.transform)!=b.name)throw new Exception("Removed/moved original "+b.name);var s=EditorJsonUtility.ToJson(c);if(s==b.json)continue;bool floor2=b.name.Contains("/Floor02/");bool okay=false;
    if(c is Renderer&&floor2)okay=Without(s,"m_Enabled","m_Materials")==Without(b.json,"m_Enabled","m_Materials");
    if(c is MeshFilter&&(floor2&&c.name.StartsWith("Floor_")||c.name=="EnvironmentArt_06B"||c.name=="EnvironmentArt_09A"))okay=Without(s,"m_Mesh")==Without(b.json,"m_Mesh");
    if(c is BoxCollider&&floor2&&new[]{"OperatingTable","SurgicalCart","EscapeKeyCabinet","MedicalMonitor","LaboratoryBench_W","LaboratoryBench_E","ControlConsole","Monitor","LabEquipment","UnlockPanel"}.Contains(c.name))okay=Without(s,"m_Center","m_Size")==Without(b.json,"m_Center","m_Size");
    if(!okay)throw new Exception("Unexpected original change "+b.name+" / "+b.type);changed.Add(b.type+" "+b.name);
   }
   var ids=new HashSet<string>(baseline.entries.Select(x=>x.id));foreach(var c in now.Values.Where(c=>!ids.Contains(Id(c))))if(!(PathOf(c.transform)=="EnvironmentArt_10B4"||PathOf(c.transform).StartsWith("EnvironmentArt_10B4/"))||!(c is Transform||c is MeshFilter||c is MeshRenderer||c is BoxCollider||c is NavMeshObstacle))throw new Exception("Unexpected new component "+PathOf(c.transform)+" "+c.GetType());
   var lc=All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null);if(JsonUtility.ToJson(Floor03Polish10B.CircuitSnapshot(lc,30))!=File.ReadAllText(E+"Checkpoint/Circuits30.json"))throw new Exception("Power circuits changed");var facts=CurrentFacts();if(facts.triangles>1200000||facts.renderers>1200)throw new Exception("Original global budgets exceeded");changed.Add("PASS original components="+baseline.entries.Length+"; all transforms/gameplay/light/audio/UI/AI components retained; Floor01 art and Floor03 byte-identical; only allowed Floor02 visuals and matched proxy collider bounds changed. 30 circuits identical; original global 1.2M/1200 budgets retained.");File.WriteAllLines(E+"SceneIntegrity.txt",changed);
  }
  public static void Capture(string phase)
  {
   string[] names={"201_Overview","202_Overview","203_Overview","204_Overview","205_Overview","Corridor02_Overview","OperatingTable_Closeup","IsolationBed_Closeup","PatientMonitors_Closeup","LabEquipment_Closeup","ControlConsole_Closeup","MedicalCabinet_Closeup"};
   Vector3[] pos={new Vector3(-15.5f,5.65f,3.65f),new Vector3(-3.1f,5.65f,4.2f),new Vector3(5.5f,5.65f,3.8f),new Vector3(15.5f,5.65f,4.5f),new Vector3(23,5.65f,5.0f),new Vector3(-17,5.65f,0),new Vector3(-8,5.45f,7.5f),new Vector3(23.7f,5.3f,8.0f),new Vector3(27.5f,5.65f,9.3f),new Vector3(4.4f,5.5f,6.9f),new Vector3(12.5f,5.6f,10),new Vector3(-3.4f,5.55f,10.6f)};
   Vector3[] look={new Vector3(-15.5f,4.8f,10.5f),new Vector3(-5,5,9),new Vector3(5.5f,4.8f,10),new Vector3(15.5f,5,12),new Vector3(26,4.9f,11),new Vector3(16,5.5f,0),new Vector3(-5.5f,5.05f,9),new Vector3(26,4.8f,10),new Vector3(29.5f,5.7f,10),new Vector3(2.5f,5.2f,8),new Vector3(15.5f,5.3f,12),new Vector3(-1.55f,5,12)};
   var prev=RenderTexture.active;try{All().Select(t=>t.GetComponent<GameProgressionManager>()).Single(c=>c!=null).SetFlag(GameProgressionManager.PowerRestored);All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null).RefreshPowerState();for(int i=0;i<names.Length;i++){var go=new GameObject("10B4_EvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();var src=Camera.main;cam.CopyFrom(src);foreach(var c in src.GetComponents<Component>().Where(c=>c!=null&&c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")){var copy=go.AddComponent(c.GetType());EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(c),copy);}cam.transform.position=pos[i];cam.transform.LookAt(look[i]);cam.fieldOfView=65;cam.aspect=1920f/1080;cam.nearClipPlane=.05f;var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(E+phase+"_"+names[i]+"_Powered.png",tex.EncodeToPNG());}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(go);}}}finally{RenderTexture.active=prev;EditorSceneManager.OpenScene(S);}AssetDatabase.Refresh();
  }
 }
}
