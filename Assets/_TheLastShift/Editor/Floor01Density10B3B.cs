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
 // Explicit editor authoring only. No runtime component, scene generator, or auto-rebuild.
 public static class Floor01Density10B3B
 {
  public const string ScenePath="Assets/_TheLastShift/Scenes/HospitalLevel.unity";
  public const string E="Assets/_TheLastShift/Documentation/Validation/Prompt10B3B/";
  public const string A="Assets/_TheLastShift/Art/Prompt10B3B/";
  const string Reuse="Assets/_TheLastShift/Art/Prompt10B2/";
  static Material[] palette;
  static readonly Dictionary<string,Mesh> kit=new Dictionary<string,Mesh>();
  static readonly Dictionary<string,Material[]> kitMaterials=new Dictionary<string,Material[]>();
  static readonly List<string> placements=new List<string>();
  static Transform[] All()=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
  static string Id(Object o)=>GlobalObjectId.GetGlobalObjectIdSlow(o).ToString();
  static Transform Named(string n)=>All().Single(t=>t.name==n);
  static T Load<T>(string p) where T:Object {var o=AssetDatabase.LoadAssetAtPath<T>(p);if(o==null)throw new Exception("Missing "+p);return o;}
  static Transform Group(Transform parent,string n){var g=new GameObject(n);if(parent!=null)g.transform.SetParent(parent,false);return g.transform;}
  static Renderer Visual(Transform parent,string n,Mesh mesh,Material[] mats,Vector3 p,float yaw=0,Vector3? scale=null)
  {var t=Group(parent,n);t.position=p;t.rotation=Quaternion.Euler(0,yaw,0);t.localScale=scale??Vector3.one;t.gameObject.layer=2;GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mats;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.renderingLayerMask=parent.name=="Reception101"?5u:parent.name=="Corridor01"?9u:1u;return r;}
  static BoxCollider Solid(Transform parent,string n,Vector3 center,Vector3 size)
  {var t=Group(parent,n);t.gameObject.layer=0;var c=t.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;return c;}
  static Renderer Imported(Transform room,string n,string key,Vector3 p,float yaw=0,float scale=1,bool solid=true)
  {var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Reuse+"Meshes/"+key+"_AxisFixed.asset")??Load<Mesh>(Reuse+"Meshes/"+key+".asset");var r=Visual(room,n,mesh,new[]{Load<Material>(Reuse+"Materials/"+key+".mat")},p,yaw,Vector3.one*scale);if(solid)Solid(r.transform,"Solid_"+n,mesh.bounds.center,mesh.bounds.size);placements.Add(room.name+","+n+","+key+",\""+p.ToString("F3")+"\","+solid);return r;}
  static Renderer Authored(Transform room,string n,string key,Vector3 p,float yaw=0,bool solid=true,Vector3? scale=null)
  {var r=Visual(room,n,kit[key],kitMaterials[key],p,yaw,scale);if(solid){var b=kit[key].bounds;Solid(r.transform,"Solid_"+n,b.center,b.size);}placements.Add(room.name+","+n+","+key+",\""+p.ToString("F3")+"\","+solid);return r;}
  static void Desk(Transform room,string n,Vector3 p,float yaw=0,float scale=1)
  {var m=Load<Mesh>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Models/MetalOfficeDesk_Combined.asset");var r=Visual(room,n,m,new[]{Load<Material>("Assets/_TheLastShift/Art/Prompt09B/MetalOfficeDesk/Materials/MetalOfficeDesk_URP.mat")},p,yaw,Vector3.one*scale);Solid(r.transform,"Solid_"+n,m.bounds.center,m.bounds.size);placements.Add(room.name+","+n+",MetalOfficeDesk09B,\""+p+"\",true");}
  // Room-local reusable UV-mapped models. Rounded profiles, folded sheet edges, tubular frames,
  // caster assemblies and raised details are real geometry; no primitive GameObjects or flat-card density.
  sealed class G
  {
   public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int>[] tri=Enumerable.Range(0,8).Select(i=>new List<int>()).ToArray();
   public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
   {int n=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,new Vector2(Vector3.Distance(a,b)*2,0),new Vector2(Vector3.Distance(a,b)*2,Vector3.Distance(b,c)*2),new Vector2(0,Vector3.Distance(a,d)*2)});tri[mat].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
   public void Triangle(Vector3 a,Vector3 b,Vector3 c,int mat)
   {int n=v.Count;v.AddRange(new[]{a,b,c});uv.AddRange(new[]{Vector2.zero,Vector2.right*.15f,Vector2.up*.15f});tri[mat].AddRange(new[]{n,n+1,n+2});}
   public void Tube(Vector3 a,Vector3 b,float radius,int mat,int sides=12)
   {var dir=(b-a).normalized;var u=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Vector3.forward:Vector3.up).normalized;var w=Vector3.Cross(dir,u);for(int i=0;i<sides;i++){float x=i*Mathf.PI*2/sides,y=(i+1)*Mathf.PI*2/sides;var n=u*Mathf.Cos(x)+w*Mathf.Sin(x);var m=u*Mathf.Cos(y)+w*Mathf.Sin(y);Face(a+n*radius,a+m*radius,b+m*radius,b+n*radius,mat);Triangle(a,a+m*radius,a+n*radius,mat);Triangle(b,b+n*radius,b+m*radius,mat);}}
   public void Round(Vector3 p,Vector3 size,int mat,float corner=.025f)
   {
    float hx=size.x/2,hz=size.z/2,hy=size.y/2,r=Mathf.Min(corner,Mathf.Min(hx,hz)*.7f),bevel=Mathf.Min(.012f,hy*.35f);var rings=new Vector3[4][];
    for(int j=0;j<4;j++){float inset=j==0||j==3?bevel:0,y=j==0?-hy:j==1?-hy+bevel:j==2?hy-bevel:hy;rings[j]=new Vector3[20];for(int k=0;k<4;k++)for(int i=0;i<5;i++){float ang=(k*90+i*22.5f)*Mathf.Deg2Rad;float cx=(k==0||k==3?1:-1)*(hx-r-inset),cz=(k<2?1:-1)*(hz-r-inset);rings[j][k*5+i]=p+new Vector3(cx+Mathf.Cos(ang)*r,y,cz+Mathf.Sin(ang)*r);}}
    for(int j=0;j<3;j++)for(int i=0;i<20;i++)Face(rings[j][i],rings[j+1][i],rings[j+1][(i+1)%20],rings[j][(i+1)%20],mat);
    for(int i=0;i<20;i++){Triangle(p+Vector3.up*hy,rings[3][(i+1)%20],rings[3][i],mat);Triangle(p-Vector3.up*hy,rings[0][i],rings[0][(i+1)%20],mat);}
   }
   public void Wheel(float x,float z)
   {Tube(new Vector3(x,.105f,z-.034f),new Vector3(x,.105f,z+.034f),.085f,3,16);Tube(new Vector3(x,.105f,z-.04f),new Vector3(x,.105f,z+.04f),.035f,0);Round(new Vector3(x,.21f,z),new Vector3(.1f,.15f,.09f),0,.015f);}
  }
  static void Model(string key,Action<G> draw)
  {var g=new G();draw(g);var used=Enumerable.Range(0,8).Where(i=>g.tri[i].Count>0).ToArray();var m=new Mesh{name=key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(g.v);m.SetUVs(0,g.uv);m.subMeshCount=used.Length;for(int j=0;j<used.Length;j++)m.SetTriangles(g.tri[used[j]],j);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();AssetDatabase.CreateAsset(m,A+"Meshes/"+key+".asset");kit[key]=m;kitMaterials[key]=used.Select(i=>palette[i]).ToArray();}
  static Material Copy(string src,string n,Color c,float smooth)
  {var m=new Material(Load<Material>(src)){name=n,color=c,enableInstancing=true};m.SetFloat("_Smoothness",smooth);AssetDatabase.CreateAsset(m,A+"Materials/"+n+".mat");return m;}
  static void Prepare()
  {
   Directory.CreateDirectory(A+"Meshes");Directory.CreateDirectory(A+"Materials");AssetDatabase.Refresh();
   string b="Assets/_TheLastShift/Art/Prompt06B/Materials/";
   palette=new[]{Load<Material>("Assets/_TheLastShift/Art/Prompt10B/Materials/RailAndFixtureMetal.mat"),Copy(b+"Plastic_Yellowed.mat","MedicalEnamel",new Color(.66f,.69f,.59f),.3f),Copy(b+"Fabric_Faded.mat","WardLinen",new Color(.64f,.65f,.53f),.08f),Load<Material>(b+"Metal_Dark.mat"),Copy(b+"Wood_Worn.mat","ArchiveCardboard",new Color(.50f,.39f,.25f),.08f),Copy(b+"Plastic_Yellowed.mat","PaperIvory",new Color(.75f,.73f,.61f),.08f),Load<Material>(Reuse+"Materials/Reception_SageEnamel.mat"),Load<Material>(b+"Warning_Red.mat")};
   Model("HospitalBed",g=>{
    g.Round(new Vector3(0,.46f,0),new Vector3(1.1f,.11f,2.22f),0,.05f);
    foreach(float x in new[]{-.43f,.43f}){g.Tube(new Vector3(x,.24f,-.91f),new Vector3(x,.43f,-.91f),.032f,0);g.Tube(new Vector3(x,.24f,.91f),new Vector3(x,.43f,.91f),.032f,0);g.Wheel(x,-.91f);g.Wheel(x,.91f);}
    g.Round(new Vector3(0,.62f,0),new Vector3(1.03f,.20f,2.08f),2,.13f);g.Round(new Vector3(0,.76f,.69f),new Vector3(.80f,.13f,.41f),2,.14f);
    g.Round(new Vector3(0,.735f,-.36f),new Vector3(1.02f,.025f,1.13f),6,.07f);
    foreach(float z in new[]{-1.13f,1.13f}){g.Round(new Vector3(0,.79f,z),new Vector3(1.15f,.52f,.095f),1,.045f);g.Round(new Vector3(0,.82f,z+(z>0?.052f:-.052f)),new Vector3(.83f,.24f,.014f),6,.025f);foreach(float x in new[]{-.49f,.49f})g.Tube(new Vector3(x,.43f,z),new Vector3(x,1.05f,z),.024f,0);g.Tube(new Vector3(-.41f,1.07f,z),new Vector3(.41f,1.07f,z),.024f,0);}
    foreach(float x in new[]{-.57f,.57f}){g.Tube(new Vector3(x,.87f,-.7f),new Vector3(x,.87f,.68f),.022f,0);g.Tube(new Vector3(x,.58f,-.7f),new Vector3(x,.58f,.68f),.018f,0);for(int j=0;j<6;j++)g.Tube(new Vector3(x,.58f,-.65f+j*.25f),new Vector3(x,.87f,-.65f+j*.25f),.012f,0);}
    for(int i=0;i<13;i++)g.Round(new Vector3(-.49f,.61f,-.92f+i*.15f),new Vector3(.014f,.035f,.035f),5,.004f);
   });
   Model("MedicalCart",g=>{
    foreach(float x in new[]{-.34f,.34f})foreach(float z in new[]{-.23f,.23f}){g.Wheel(x,z);g.Tube(new Vector3(x,.2f,z),new Vector3(x,.98f,z),.022f,0);}
    foreach(float y in new[]{.32f,.86f}){g.Round(new Vector3(0,y,0),new Vector3(.8f,.045f,.59f),0,.045f);foreach(float x in new[]{-.38f,.38f})g.Tube(new Vector3(x,y+.065f,-.26f),new Vector3(x,y+.065f,.26f),.012f,0);}
    g.Tube(new Vector3(-.35f,1.05f,.23f),new Vector3(.35f,1.05f,.23f),.024f,0);g.Round(new Vector3(0,.56f,0),new Vector3(.61f,.15f,.4f),1,.025f);g.Tube(new Vector3(-.12f,.56f,-.22f),new Vector3(.12f,.56f,-.22f),.013f,0);g.Round(new Vector3(-.17f,.9f,0),new Vector3(.26f,.025f,.35f),5,.015f);g.Tube(new Vector3(.19f,.89f,0),new Vector3(.19f,1.01f,0),.065f,1);
   });
   Model("IVStand",g=>{g.Tube(new Vector3(0,.16f,0),new Vector3(0,2.04f,0),.018f,0);for(int i=0;i<5;i++){var d=Quaternion.Euler(0,i*72,0)*Vector3.right*.28f;g.Tube(new Vector3(0,.14f,0),d+Vector3.up*.065f,.017f,0);g.Tube(d+Vector3.up*.035f,d+Vector3.up*.075f,.037f,3);}g.Tube(new Vector3(-.2f,2,0),new Vector3(.2f,2,0),.015f,0);g.Round(new Vector3(.14f,1.73f,0),new Vector3(.16f,.29f,.065f),1,.05f);g.Tube(new Vector3(.14f,1.57f,0),new Vector3(.20f,.76f,.09f),.005f,3);});
   Model("OxygenCylinder",g=>{g.Tube(new Vector3(0,.16f,0),new Vector3(0,1.02f,0),.11f,6,20);g.Tube(new Vector3(0,1.02f,0),new Vector3(0,1.09f,0),.07f,6);g.Tube(new Vector3(0,1.08f,0),new Vector3(0,1.22f,0),.025f,0);g.Tube(new Vector3(-.09f,1.23f,0),new Vector3(.09f,1.23f,0),.013f,7);g.Round(new Vector3(0,.08f,0),new Vector3(.32f,.09f,.32f),3,.04f);g.Tube(new Vector3(.04f,1.18f,0),new Vector3(.17f,1.18f,0),.018f,0);g.Tube(new Vector3(.17f,1.18f,-.02f),new Vector3(.17f,1.18f,.02f),.045f,5);for(int i=0;i<12;i++){float a=i*.32f,b=(i+1)*.32f;g.Tube(new Vector3(.15f+Mathf.Sin(a)*.06f,1.12f-i*.045f,.06f),new Vector3(.15f+Mathf.Sin(b)*.06f,1.12f-(i+1)*.045f,.06f),.007f,3);}});
   Model("ArchiveBox",g=>{g.Round(new Vector3(0,.17f,0),new Vector3(.43f,.31f,.34f),4,.018f);g.Round(new Vector3(0,.335f,0),new Vector3(.46f,.045f,.36f),4,.013f);g.Round(new Vector3(0,.19f,-.174f),new Vector3(.16f,.075f,.006f),5,.005f);g.Round(new Vector3(0,.265f,-.18f),new Vector3(.08f,.025f,.008f),3,.007f);});
   Model("SteelRack",g=>{
    foreach(float x in new[]{-.79f,.79f})foreach(float z in new[]{-.29f,.29f}){g.Round(new Vector3(x,1.04f,z),new Vector3(.045f,2.06f,.045f),0,.005f);g.Round(new Vector3(x,.035f,z),new Vector3(.13f,.04f,.13f),3,.01f);for(int j=0;j<10;j++)g.Round(new Vector3(x, .18f+j*.18f,z-.027f),new Vector3(.012f,.035f,.006f),3,.003f);}
    foreach(float y in new[]{.23f,.78f,1.33f,1.88f}){g.Round(new Vector3(0,y,0),new Vector3(1.64f,.045f,.65f),6,.012f);g.Round(new Vector3(0,y-.04f,-.3f),new Vector3(1.6f,.08f,.022f),0,.004f);}
    g.Tube(new Vector3(-.78f,.25f,.28f),new Vector3(.78f,1.92f,.28f),.012f,0);g.Tube(new Vector3(.78f,.25f,.28f),new Vector3(-.78f,1.92f,.28f),.012f,0);
   });
   Model("SupplyCase",g=>{g.Round(new Vector3(0,.15f,0),new Vector3(.52f,.28f,.34f),6,.035f);g.Round(new Vector3(0,.30f,0),new Vector3(.53f,.045f,.35f),0,.02f);g.Tube(new Vector3(-.1f,.35f,0),new Vector3(.1f,.35f,0),.016f,3);foreach(float x in new[]{-.18f,.18f})g.Round(new Vector3(x,.25f,-.18f),new Vector3(.04f,.10f,.02f),0,.008f);});
   Model("Monitor",g=>{g.Round(new Vector3(0,.37f,0),new Vector3(.62f,.42f,.095f),3,.025f);g.Round(new Vector3(0,.38f,-.051f),new Vector3(.55f,.34f,.009f),6,.008f);g.Round(new Vector3(0,.39f,-.058f),new Vector3(.51f,.29f,.004f),3,.005f);g.Tube(new Vector3(0,.03f,.035f),new Vector3(0,.22f,.035f),.024f,0);g.Round(new Vector3(0,.025f,0),new Vector3(.28f,.035f,.2f),3,.04f);for(int i=0;i<5;i++)g.Round(new Vector3(.11f+i*.025f,.195f,-.052f),new Vector3(.013f,.012f,.008f),5,.003f);for(int i=0;i<9;i++)g.Round(new Vector3(-.22f+i*.05f,.4f,.05f),new Vector3(.025f,.15f,.008f),0,.003f);});
   Model("KeyboardPhone",g=>{g.Round(new Vector3(-.1f,.025f,0),new Vector3(.43f,.04f,.17f),3,.018f);for(int i=0;i<10;i++)for(int j=0;j<3;j++)g.Round(new Vector3(-.28f+i*.036f,.05f,-.049f+j*.045f),new Vector3(.028f,.012f,.027f),5,.004f);g.Round(new Vector3(.27f,.06f,.02f),new Vector3(.22f,.1f,.24f),3,.04f);g.Tube(new Vector3(.19f,.13f,.05f),new Vector3(.35f,.13f,.05f),.027f,3);for(int j=0;j<4;j++)for(int i=0;i<3;i++)g.Round(new Vector3(.23f+i*.035f,.117f,-.06f+j*.03f),new Vector3(.024f,.009f,.018f),5,.003f);});
   Model("PaperTray",g=>{foreach(float y in new[]{.035f,.12f,.205f}){g.Round(new Vector3(0,y,0),new Vector3(.34f,.018f,.27f),0,.015f);foreach(float x in new[]{-.165f,.165f})g.Round(new Vector3(x,y+.025f,0),new Vector3(.012f,.06f,.27f),0,.004f);g.Round(new Vector3(-.008f,y+.025f,.015f),new Vector3(.28f,.035f,.21f),5,.005f);}foreach(float x in new[]{-.16f,.16f})g.Tube(new Vector3(x,0,.12f),new Vector3(x,.23f,.12f),.009f,0);});
   Model("ToolReel",g=>{g.Tube(new Vector3(-.15f,.23f,0),new Vector3(.15f,.23f,0),.2f,3,24);g.Tube(new Vector3(-.17f,.23f,0),new Vector3(-.15f,.23f,0),.25f,7,24);g.Tube(new Vector3(.15f,.23f,0),new Vector3(.17f,.23f,0),.25f,7,24);for(int i=0;i<7;i++)g.Tube(new Vector3(-.13f+i*.043f,.23f,0),new Vector3(-.12f+i*.043f,.23f,0),.207f,0,20);g.Round(new Vector3(0,.035f,0),new Vector3(.4f,.04f,.48f),0,.02f);});
   Model("BreakerCabinet",g=>{g.Round(new Vector3(0,.95f,0),new Vector3(.9f,1.9f,.42f),6,.04f);g.Round(new Vector3(0,1.02f,-.221f),new Vector3(.82f,1.64f,.025f),0,.018f);g.Round(new Vector3(.29f,1.0f,-.25f),new Vector3(.025f,.2f,.022f),3,.006f);for(int i=0;i<6;i++)g.Round(new Vector3(-.17f+i*.064f,.4f,-.242f),new Vector3(.035f,.18f,.008f),3,.004f);g.Round(new Vector3(0,1.45f,-.245f),new Vector3(.28f,.2f,.012f),5,.012f);g.Round(new Vector3(0,1.45f,-.254f),new Vector3(.07f,.13f,.008f),7,.004f);});
   Model("PrivacyCurtain",g=>{g.Tube(new Vector3(-.7f,2.55f,0),new Vector3(.7f,2.55f,0),.018f,0);for(int i=0;i<14;i++){float x=-.68f+i*.1f,z=i%2==0?-.025f:.025f;g.Round(new Vector3(x,1.5f,z),new Vector3(.13f,1.9f,.034f),2,.01f);g.Tube(new Vector3(x,2.44f,z),new Vector3(x,2.55f,0),.007f,0);}});
   Model("HeadwallPanel",g=>{g.Round(Vector3.zero,new Vector3(1.1f,.29f,.065f),1,.025f);foreach(float x in new[]{-.38f,-.12f,.12f,.38f}){g.Round(new Vector3(x,0,-.04f),new Vector3(.12f,.14f,.028f),0,.015f);g.Tube(new Vector3(x,0,-.055f),new Vector3(x,0,-.068f),.025f,3);}});
   AssetDatabase.SaveAssets();
  }
  static void Rack(Transform room,string n,Vector3 p,float yaw,bool boxes=true)
  {var r=Authored(room,n,"SteelRack",p,yaw);if(boxes)for(int shelf=0;shelf<4;shelf++)for(int j=0;j<3;j++){var local=new Vector3(-.51f+j*.5f,.253f+shelf*.55f,0);Authored(room,n+"_FileBox_"+shelf+"_"+j,"ArchiveBox",r.transform.TransformPoint(local),yaw+(j==1?3:0),false);}}
  static void Papers(Transform room,string n,Vector3 p,int count=3,float yaw=0)
  {for(int i=0;i<count;i++)Imported(room,n+"_"+i,"binder_notebook",p+new Vector3(i*.018f,i*.03f,0),yaw+i*3,1.3f,false);}
  static void FilterCombined(Transform t,Func<Vector3,bool> remove,string label)
  {var f=t.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);m.name=label;var vs=m.vertices;int removed=0;for(int j=0;j<m.subMeshCount;j++){var original=m.GetTriangles(j);var keep=new List<int>();for(int i=0;i<original.Length;i+=3){var p=t.TransformPoint((vs[original[i]]+vs[original[i+1]]+vs[original[i+2]])/3);if(remove(p))removed++;else keep.AddRange(new[]{original[i],original[i+1],original[i+2]});}m.SetTriangles(keep,j);}m.RecalculateBounds();AssetDatabase.CreateAsset(m,A+"Meshes/"+label+".asset");f.sharedMesh=m;File.AppendAllText(E+"ReplacedVisuals.txt",PathOf(t)+": filtered "+removed+" obsolete triangles\n");}
  static void Hide(Transform t){foreach(var r in t.GetComponentsInChildren<Renderer>()){r.enabled=false;File.AppendAllText(E+"ReplacedVisuals.txt",PathOf(r.transform)+" renderer disabled; original root/collider retained\n");}}
  static void ExistingSolid(Transform owner,Bounds b)
  {var root=Named("EnvironmentArt_10B3B");var p=Group(root,"ExistingSolid_"+owner.name);Solid(p,"Solid_"+owner.name,b.center,b.size);}
  public static void Build()
  {
   var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.isDirty||scene.path!=ScenePath)throw new Exception("Clean saved HospitalLevel required");if(All().Any(t=>t.name=="EnvironmentArt_10B3B"))throw new Exception("Already authored; no duplication");if(!File.Exists(E+"Checkpoint/Components.json"))throw new Exception("Checkpoint first");Prepare();placements.Clear();File.WriteAllText(E+"ReplacedVisuals.txt","");
   // Remove only redundant combined visual fragments, retaining every gameplay component and position.
   Func<Vector3,bool> remove=p=>p.y>=-.01f&&p.y<2.2f&&((p.x>25.12f&&p.x<26.48f&&p.z> -9.76f&&p.z< -7.23f)||(p.x>28.02f&&p.x<29.38f&&p.z> -9.76f&&p.z< -7.23f)||(p.x>28.55f&&p.x<29.25f&&p.z> -5.35f&&p.z< -4.65f)||(p.x> -7.8f&&p.x< -4.2f&&p.z>7.3f&&p.z<8.7f)||(p.x>1.65f&&p.x<2.95f&&p.z>5.8f&&p.z<10.2f)||(p.x>9.05f&&p.x<10.35f&&p.z>5.8f&&p.z<10.2f));
   FilterCombined(Named("EnvironmentArt_06B"),remove,"Presentation06B_PropReplacement10B3B");FilterCombined(Named("EnvironmentArt_09A"),remove,"Interiors09A_PropReplacement10B3B");
   var art=Group(null,"EnvironmentArt_10B3B");var ward=Group(art,"OldWard105");var archive=Group(art,"Archive103");var security=Group(art,"Security102");var reception=Group(art,"Reception101");var engineering=Group(art,"Engineering104");var corridor=Group(art,"Corridor01");
   // 105: two existing patient stations, a care cart, transfer seat and a separate supply bay.
   var oldWard=Named("Room105_OldWard");Hide(oldWard.Find("Bed_A"));Hide(oldWard.Find("Bed_B"));Hide(oldWard.Find("MedicalStand"));Hide(oldWard.Find("BedsideCabinet"));
   Authored(ward,"PatientBed_A","HospitalBed",new Vector3(25.8f,0,-8.5f));Authored(ward,"PatientBed_B","HospitalBed",new Vector3(28.7f,0,-8.5f));
   Imported(ward,"BedsideStorage_A","drawer_cabinet",new Vector3(24.85f,0,-10.85f),0,.56f);Imported(ward,"BedsideStorage_B","drawer_cabinet",new Vector3(28.95f,0,-10.85f),0,.56f);
   Authored(ward,"CareCart","MedicalCart",new Vector3(28.9f,0,-5),-90);Authored(ward,"VitalsMonitor","Monitor",new Vector3(28.9f,.9f,-5),-90,false,.8f*Vector3.one);
   Authored(ward,"IV_A","IVStand",new Vector3(24.85f,0,-7.05f));Authored(ward,"IV_B","IVStand",new Vector3(29.25f,0,-7.05f));
   Authored(ward,"OxygenStand","OxygenCylinder",new Vector3(29.2f,0,-6.15f));Imported(ward,"TransferWheelchair","wheelchair_01",new Vector3(25.0f,0,-4.3f),-35,.86f);
   Authored(ward,"PatientPrivacy","PrivacyCurtain",new Vector3(24.55f,0,-8.6f),90,false);Authored(ward,"Headwall_A","HeadwallPanel",new Vector3(25.8f,1.55f,-11.68f),180,false);Authored(ward,"Headwall_B","HeadwallPanel",new Vector3(28.7f,1.55f,-11.68f),180,false);
   Imported(ward,"WardWaste","metal_trash_can",new Vector3(29.18f,0,-3.55f),0,.65f);Imported(ward,"CareChair","SchoolChair_01",new Vector3(27.55f,0,-10.85f),-10,.86f);Papers(ward,"BedNotes",new Vector3(24.85f,1.057f,-10.85f),2);
   // 103: loaded racks replace disconnected primitive shelves. Keep a continuous x=6 access aisle.
   foreach(var t in Named("Room103_Archive").GetComponentsInChildren<Transform>().Where(t=>t.name=="Shelf"||t.name=="ArchiveBox"))Hide(t);
   foreach(float x in new[]{2.3f,9.7f}){Rack(archive,"SideRack_"+x+"_A",new Vector3(x,0,6.95f),90);Rack(archive,"SideRack_"+x+"_B",new Vector3(x,0,8.9f),90);}
   Rack(archive,"BackFiles_A",new Vector3(4.0f,0,11.35f),0);Rack(archive,"BackFiles_B",new Vector3(7.5f,0,11.35f),0);
   Imported(archive,"IndexCabinet","drawer_cabinet",new Vector3(2.1f,0,4.25f),90,1);
   Imported(archive,"ReturnsCabinet","drawer_cabinet",new Vector3(9.4f,0,4.1f),-90,1);
   Authored(archive,"DocumentCart","MedicalCart",new Vector3(7.8f,0,6.0f),-10);Papers(archive,"Returns",new Vector3(7.8f,.89f,6),4,12);
   Authored(archive,"ArchiveOverflow_A","ArchiveBox",new Vector3(3.8f,0,4.3f),10);Authored(archive,"ArchiveOverflow_B","ArchiveBox",new Vector3(3.82f,.36f,4.3f),-4);
   // 102: preserve the keycard at (-6,1.05,8); desktop clutter stays on either side.
   var office=Named("Room102_Security");Hide(office.Find("SecurityDesk"));foreach(var t in office.GetComponentsInChildren<Transform>().Where(t=>t.name=="Monitor"))Hide(t);
   Desk(security,"CCTVDesk_A",new Vector3(-6.8f,0,8),180,.90f);Desk(security,"CCTVDesk_B",new Vector3(-5.15f,0,8),180,.90f);
   Authored(security,"CCTV_Left","Monitor",new Vector3(-6.9f,.71f,8.15f),0);Authored(security,"CCTV_Right","Monitor",new Vector3(-5.15f,.71f,8.15f),-12);Authored(security,"KeyboardAndPhone","KeyboardPhone",new Vector3(-6.95f,.712f,7.7f),0,false);
   Imported(security,"DutyChair","SchoolChair_01",new Vector3(-7.2f,0,6.7f),165,.86f);Imported(security,"SecurityFiles","drawer_cabinet",new Vector3(-9.8f,0,10.8f));Imported(security,"BackupLocker","drawer_cabinet",new Vector3(-8.4f,0,10.8f));
   Rack(security,"EquipmentShelf",new Vector3(-2,0,6),-90,false);foreach(float y in new[]{.253f,.803f,1.353f})Authored(security,"BackupSupplies_"+y,"SupplyCase",new Vector3(-2,y,6),-90,false);
   Imported(security,"WallDeskTerminal","classic_laptop",new Vector3(-8.95f,.785f,4.7f),90,.75f);Desk(security,"ShiftReviewDesk",new Vector3(-9,0,4.7f),90);
   Authored(security,"SecurityTray","PaperTray",new Vector3(-5.0f,.714f,7.7f),0,false);Papers(security,"ShiftLogs",new Vector3(-8.9f,.785f,5.3f),3,85);Imported(security,"SecurityBin","metal_trash_can",new Vector3(-3.0f,0,10.8f),0,.7f);
   // 101: perimeter bays retain the tested flashlight/document/exit approach route.
   Rack(reception,"AdmissionsShelving",new Vector3(-13.35f,0,-12.8f),-90);Imported(reception,"RecordsCabinet","drawer_cabinet",new Vector3(-13.1f,0,-10.4f),-90);
   Desk(reception,"RecordsDesk",new Vector3(-13.35f,0,-6.4f),90,.9f);Imported(reception,"RecordsChair","SchoolChair_01",new Vector3(-14.35f,0,-6.4f),90,.86f);
   Authored(reception,"CounterPhoneAndKeys","KeyboardPhone",new Vector3(-20.9f,1.14f,-8.95f),180,false);Authored(reception,"CounterDocuments","PaperTray",new Vector3(-19.25f,1.14f,-8.95f),180,false);
   Papers(reception,"AdmissionsFolders",new Vector3(-17.0f,1.14f,-9.15f),3,25);Papers(reception,"RecordsFolders",new Vector3(-13.35f,.713f,-6.3f),3,90);
   Imported(reception,"WaitingBenchExtra","painted_wooden_bench",new Vector3(-13.1f,0,-2.0f),90,1.45f);
   Imported(reception,"WaitingChairExtra_A","SchoolChair_01",new Vector3(-24.65f,0,-1.6f),90,.86f);Imported(reception,"WaitingChairExtra_B","SchoolChair_01",new Vector3(-24.65f,0,-2.5f),90,.86f);
   Authored(reception,"Supplies01","SupplyCase",new Vector3(-24.4f,0,-13.9f),10);Authored(reception,"Supplies02","SupplyCase",new Vector3(-24.4f,.33f,-13.9f),-5);
   // 104: service bays outside the x=15 fuse / x=19 generator / east fuse-box approaches.
   Rack(engineering,"MaintenanceRack",new Vector3(14.0f,0,6),90,false);foreach(float y in new[]{.253f,.803f,1.353f}){Authored(engineering,"SpareToolcase_"+y,"SupplyCase",new Vector3(14,y,5.65f),90,false);Authored(engineering,"SpareReel_"+y,"ToolReel",new Vector3(14,y,6.4f),90,false);}
   Desk(engineering,"MaintenanceBench",new Vector3(16.2f,0,11.05f),180);Authored(engineering,"RepairTools","SupplyCase",new Vector3(16.0f,.786f,11.0f),0,false);Authored(engineering,"MaintenanceRecords","PaperTray",new Vector3(16.7f,.786f,11.0f),0,false);
   Authored(engineering,"ServiceCabinet_A","BreakerCabinet",new Vector3(21.5f,0,11.2f));Authored(engineering,"ServiceCabinet_B","BreakerCabinet",new Vector3(20.4f,0,11.2f));
   Authored(engineering,"CableDrum","ToolReel",new Vector3(21.8f,0,9.8f),20);Authored(engineering,"GeneratorSpares","SupplyCase",new Vector3(17.0f,0,10.2f),5);Authored(engineering,"GeneratorSpares02","SupplyCase",new Vector3(17.0f,.33f,10.2f),-5);
   // Corridor recesses only; no object inside the x traversal line or any doorway.
   Imported(corridor,"CorridorBench","painted_wooden_bench",new Vector3(11.7f,0,-1.95f),0,1.2f);Imported(corridor,"CorridorWaste","metal_trash_can",new Vector3(22.0f,0,-1.85f),0,.65f);
   // Backfill collision for retained imported reception furniture and existing authored rack islands.
   foreach(var r in Named("EnvironmentArt_10B2").GetComponentsInChildren<Renderer>().Where(r=>PathOf(r.transform).Contains("/Reception101/")&&(r.name=="StaffDesk_PolyHaven09B"||r.name=="StaffChair"||r.name=="ArchiveCabinet"||r.name=="PatientTransferWheelchair"||r.name=="ArchiveBench"||r.name=="WasteBin"||r.name.StartsWith("WaitingChair_"))))ExistingSolid(r.transform,r.bounds);
   ExistingSolid(Named("Room104_Engineering"),new Bounds(new Vector3(14.2f,.90f,11.4f),new Vector3(1.52f,1.8f,.48f)));
   ExistingSolid(Named("Room103_Archive"),new Bounds(new Vector3(9.8f,.9f,11.45f),new Vector3(1.52f,1.8f,.48f)));
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllLines(E+"PropPlacements.csv",new[]{"Room,Object,Asset,Position,NewSolid"}.Concat(placements));Stats("After");Validate();
  }
  public static void RefineComposition()
  {
   var root=Named("EnvironmentArt_10B3B");var ward=root.Find("OldWard105");var security=root.Find("Security102");
   ward.Find("CareChair").position=new Vector3(28.1f,0,-10.85f);
   if(ward.Find("NarrativeBedsideCabinet")==null)Imported(ward,"NarrativeBedsideCabinet","drawer_cabinet",new Vector3(27.2f,0,-10.7f),0,.425f);
   Hide(Named("WardCurtain"));Hide(Named("WardCurtainTrack"));
   foreach(string n in new[]{"CCTVDesk_A","CCTVDesk_B"}){var t=security.Find(n);t.localScale=new Vector3(.9f,1.08f,.9f);t.position=new Vector3(n.EndsWith("A")?-6.9f:-5.1f,0,8);}
   foreach(string n in new[]{"CCTV_Left","CCTV_Right","KeyboardAndPhone","SecurityTray"}){var t=security.Find(n);var p=t.position;p.y=n=="CCTV_Left"||n=="CCTV_Right"?.86f:n=="KeyboardAndPhone"?.862f:.864f;t.position=p;}
   var mr=security.Find("CCTV_Left").GetComponent<MeshRenderer>();var source=mr.GetComponent<MeshFilter>().sharedMesh;string asset=A+"Meshes/WallMonitor.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
   if(mesh==null){mesh=Object.Instantiate(source);mesh.name="WallMonitor";var v=mesh.vertices;for(int sub=0;sub<mesh.subMeshCount;sub++){var old=mesh.GetTriangles(sub);var keep=new List<int>();for(int i=0;i<old.Length;i+=3)if((v[old[i]].y+v[old[i+1]].y+v[old[i+2]].y)/3>.165f)keep.AddRange(new[]{old[i],old[i+1],old[i+2]});mesh.SetTriangles(keep,sub);}mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,asset);}
   for(int row=0;row<2;row++)for(int col=0;col<3;col++){string n="CCTV_Wall_"+row+"_"+col;if(security.Find(n)==null)Visual(security,n,mesh,mr.sharedMaterials,new Vector3(-6.8f+col*.8f,1.15f+row*.51f,11.62f));}
   if(root.Find("ExistingSolid_WaitingTable")==null)ExistingSolid(Named("WaitingTable"),new Bounds(new Vector3(-22,.35f,-7.2f),new Vector3(.6f,.7f,.6f)));
   AssetDatabase.SaveAssets();var scene=SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Stats("After");Validate();
  }
  public static void ReceptionWaitingBay()
  {
   var room=Named("EnvironmentArt_10B3B").Find("Reception101");if(room.Find("LobbyWaiting_0")!=null)throw new Exception("Waiting bay already present");
   for(int i=0;i<3;i++)Imported(room,"LobbyWaiting_"+i,"SchoolChair_01",new Vector3(-21+i,0,-1.4f),180,.86f);
   Imported(room,"LobbySideBench","painted_wooden_bench",new Vector3(-15,0,3.4f),90,1.6f);Imported(room,"LobbySuppliesCabinet","drawer_cabinet",new Vector3(-24.75f,0,3.5f),90);
   AssetDatabase.SaveAssets();var scene=SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Stats("After");Validate();
  }
  public static void Stats(string phase)
  {
   var all=All();var rs=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();var active=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();var mats=active.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();var tex=mats.SelectMany(m=>m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t=>t!=null).Distinct().ToArray();long tris=active.Select(r=>r.GetComponent<MeshFilter>()).Where(f=>f!=null&&f.sharedMesh!=null).Sum(f=>(long)f.sharedMesh.triangles.Length/3);
   File.WriteAllText(E+phase+"Counts.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{objects=all.Length,components=all.Sum(t=>t.GetComponents<Component>().Length),renderers=rs.Length,activeRenderers=active.Length,visibleTriangleInstances=tris,uniqueMaterials=mats.Length,uniqueTextures=tex.Length,textureEditorBytes=tex.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)),colliders=all.SelectMany(t=>t.GetComponents<Collider>()).Count(),lights=all.SelectMany(t=>t.GetComponents<Light>()).Count(),rigidbodies=all.SelectMany(t=>t.GetComponents<Rigidbody>()).Count()},Newtonsoft.Json.Formatting.Indented));
  }
  static string Without(string s,params string[] fields){var j=Newtonsoft.Json.Linq.JObject.Parse(s);foreach(var p in j.Descendants().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p=>fields.Contains(p.Name)).ToArray())p.Remove();return j.ToString(Newtonsoft.Json.Formatting.None);}
  public static void Validate()
  {
   var baseline=JsonUtility.FromJson<Floor03Polish10B.Snapshot>(File.ReadAllText(E+"Checkpoint/Components.json"));var all=All();var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(Id);var changed=new List<string>();
   foreach(var b in baseline.entries){Component c;if(!now.TryGetValue(b.id,out c)||PathOf(c.transform)!=b.name)throw new Exception("Original removed/moved "+b.name);string s=EditorJsonUtility.ToJson(c);if(s==b.json)continue;bool allowed=c is Renderer&&Without(s,"m_Enabled")==Without(b.json,"m_Enabled")&&(b.name.Contains("/Room105_OldWard/Bed_")||b.name.EndsWith("/Room105_OldWard/MedicalStand")||b.name.EndsWith("/Room105_OldWard/BedsideCabinet")||b.name.Contains("/Room103_Archive/Shelf")||b.name.Contains("/Room103_Archive/ArchiveBox")||b.name.EndsWith("/Room102_Security/SecurityDesk")||b.name.EndsWith("/Room102_Security/Monitor")||b.name.EndsWith("/RoomDetails/WardCurtain")||b.name.EndsWith("/RoomDetails/WardCurtainTrack"));
    if(c is MeshFilter&&(c.name=="EnvironmentArt_06B"||c.name=="EnvironmentArt_09A"))allowed=Without(s,"m_Mesh")==Without(b.json,"m_Mesh");if(!allowed)throw new Exception("Unexpected original change "+b.name+" / "+b.type);changed.Add(b.type+" "+b.name);}
   var originals=new HashSet<string>(baseline.entries.Select(e=>e.id));var added=now.Values.Where(c=>!originals.Contains(Id(c))).ToArray();if(added.Any(c=>PathOf(c.transform)!="EnvironmentArt_10B3B"&&!PathOf(c.transform).StartsWith("EnvironmentArt_10B3B/"))||added.Any(c=>!(c is Transform||c is MeshFilter||c is MeshRenderer||c is BoxCollider)))throw new Exception("Unexpected new gameplay component");
   var root=Named("EnvironmentArt_10B3B");if(root.GetComponentsInChildren<Collider>().Any(c=>c.isTrigger||c.gameObject.layer!=0)||root.GetComponentsInChildren<Rigidbody>().Length!=0||root.GetComponentsInChildren<Light>().Length!=0)throw new Exception("Collision/lights configuration");
   changed.Add("PASS all "+baseline.entries.Length+" original components retained; only explicit visual replacements; every original transform/collider/gameplay/audio/light/UI/AI component identical. New art only Floor01; no Rigidbody/MeshCollider/runtime scripts/new lights.");File.WriteAllLines(E+"SceneIntegrity.txt",changed);Physics.SyncTransforms();
  }
  public static void Capture(string phase)
  {
   string[] names={"105_Overview","103_Overview","102_Overview","101_Overview","104_Overview","105_Closeup","103_Closeup","102_Closeup","101_Closeup","104_Closeup"};
   Vector3[] pos={new Vector3(27,1.65f,-3.6f),new Vector3(6,1.65f,3.5f),new Vector3(-6,1.65f,3.6f),new Vector3(-22.7f,1.65f,1.2f),new Vector3(18,1.65f,3.6f),new Vector3(27.2f,1.5f,-6.15f),new Vector3(5,1.65f,6.0f),new Vector3(-8.2f,1.6f,6.8f),new Vector3(-21.1f,1.65f,-12.8f),new Vector3(18,1.65f,6.0f)};
   Vector3[] aim={new Vector3(27,1,-8.6f),new Vector3(6,1,9),new Vector3(-6,1,8),new Vector3(-18.2f,1.05f,-6.8f),new Vector3(19,1,9),new Vector3(25.8f,.65f,-8.5f),new Vector3(2.3f,1,8),new Vector3(-6.4f,1,8),new Vector3(-19.1f,1.05f,-11.2f),new Vector3(16.2f,1,11)};
   var prev=RenderTexture.active;try{
    All().Select(t=>t.GetComponent<GameProgressionManager>()).Single(c=>c!=null).SetFlag(GameProgressionManager.PowerRestored);All().Select(t=>t.GetComponent<LightingStateController>()).Single(c=>c!=null).RefreshPowerState();
    for(int i=0;i<names.Length;i++){var go=new GameObject("10B3B_EvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();var source=Camera.main;cam.CopyFrom(source);foreach(var sc in source.GetComponents<Component>().Where(c=>c!=null&&c.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")){var copy=go.AddComponent(sc.GetType());EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(sc),copy);}cam.transform.position=pos[i];cam.transform.LookAt(aim[i]);cam.fieldOfView=65;cam.aspect=1920f/1080;cam.nearClipPlane=.05f;
     var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(E+phase+"_"+names[i]+"_Powered.png",tex.EncodeToPNG());}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(go);}}
   }finally{RenderTexture.active=prev;EditorSceneManager.OpenScene(ScenePath);}AssetDatabase.Refresh();
  }
 }
}

