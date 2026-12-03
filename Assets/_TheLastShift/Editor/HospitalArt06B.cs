using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace TheLastShift.Editor
{
 // One-off art pass. Does not call the hospital generator or change gameplay colliders.
 public static class HospitalArt06B
 {
  const string Root="Assets/_TheLastShift/Art/Prompt06B";
  static List<CombineInstance>[] parts;
  static Mesh cube,sphere,cylinder;
  static Material[] mats;
  static Transform[] scene;
  static int uvIndex;
  static Matrix4x4 M(Vector3 p,Vector3 size,Quaternion r){return Matrix4x4.TRS(p,r,size);}
  static void Add(Mesh mesh,Matrix4x4 matrix,int material){parts[material].Add(new CombineInstance{mesh=mesh,transform=matrix});}
  static Mesh Primitive(PrimitiveType type){var g=GameObject.CreatePrimitive(type);var mesh=g.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(g);return mesh;}
  static void Box(Vector3 p,Vector3 size,int mat){Add(cube,M(p,size,Quaternion.identity),mat);}
  static void Box(float x,float y,float z,float a,float b,float c,int mat){Box(new Vector3(x,y,z),new Vector3(a,b,c),mat);}
  static void Tube(Vector3 a,Vector3 b,float radius,int mat){var d=b-a;Add(cylinder,M((a+b)*.5f,new Vector3(radius*2,d.magnitude*.5f,radius*2),Quaternion.FromToRotation(Vector3.up,d)),mat);}
  static void Ball(Vector3 p,Vector3 scale,int mat){Add(sphere,M(p,scale,Quaternion.identity),mat);}
  // Beveled horizontal rectangular extrusion, used for upholstered seats and equipment housings.
  static void Round(Vector3 p,Vector3 size,int mat,float bevel=.07f)
  {
   float hx=size.x*.5f,hz=size.z*.5f,h=size.y*.5f,r=Mathf.Min(bevel,Mathf.Min(hx,hz)*.4f);
   Vector2[] ring={new Vector2(-hx+r,-hz),new Vector2(hx-r,-hz),new Vector2(hx,-hz+r),new Vector2(hx,hz-r),new Vector2(hx-r,hz),new Vector2(-hx+r,hz),new Vector2(-hx,hz-r),new Vector2(-hx,-hz+r)};
   var vertices=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
   for(int f=0;f<8;f++){int j=(f+1)%8;int start=vertices.Count;vertices.Add(p+new Vector3(ring[f].x,-h,ring[f].y));vertices.Add(p+new Vector3(ring[j].x,-h,ring[j].y));vertices.Add(p+new Vector3(ring[j].x,h,ring[j].y));vertices.Add(p+new Vector3(ring[f].x,h,ring[f].y));uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});tris.AddRange(new[]{start,start+3,start+2,start,start+2,start+1});}
   for(int side=0;side<2;side++){int s=vertices.Count;float y=side==0?-h:h;vertices.Add(p+new Vector3(0,y,0));uv.Add(new Vector2(.5f,.5f));for(int i=0;i<8;i++){vertices.Add(p+new Vector3(ring[i].x,y,ring[i].y));uv.Add(new Vector2(ring[i].x/size.x+.5f,ring[i].y/size.z+.5f));}for(int i=0;i<8;i++){int a=s+1+i,b=s+1+(i+1)%8;tris.AddRange(side==0?new[]{s,a,b}:new[]{s,b,a});}}
   var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();Add(mesh,Matrix4x4.identity,mat);
  }
  // Atlas placard facing the requested normal, with no Collider or new GameObject.
  static void Print(Vector3 p,float width,float height,int cell,Vector3 normal,bool display=false)
  {
   Vector3 right=Vector3.Cross(normal,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;
   Vector3 up=Vector3.Cross(right,normal).normalized;
   var mesh=new Mesh();mesh.vertices=new[]{p-right*width/2-up*height/2,p+right*width/2-up*height/2,p+right*width/2+up*height/2,p-right*width/2+up*height/2};
   float x=(cell%4)*.25f,y=1-(cell/4+1)*.25f;mesh.uv=new[]{new Vector2(x+.006f,y+.006f),new Vector2(x+.244f,y+.006f),new Vector2(x+.244f,y+.244f),new Vector2(x+.006f,y+.244f)};
   mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();Add(mesh,Matrix4x4.identity,display?10:9);
  }
  static Mesh Finish(string name)
  {
   var groups=new List<CombineInstance>();for(int i=0;i<parts.Length;i++){var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};if(parts[i].Count>0)m.CombineMeshes(parts[i].ToArray(),true,true);groups.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});}
   var final=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};final.CombineMeshes(groups.ToArray(),false,true);final.RecalculateBounds();AssetDatabase.CreateAsset(final,Root+"/Meshes/"+name+".asset");return final;
  }
  static void Clear(){parts=Enumerable.Range(0,mats.Length).Select(i=>new List<CombineInstance>()).ToArray();}
  static void Monitor(Vector3 p,float width=.72f,float height=.47f,int cell=8)
  {
   Round(p,new Vector3(width+.08f,height+.08f,.13f),4,.035f);
   Print(p+Vector3.back*.071f,width,height,cell,Vector3.back,true);
   Tube(p+Vector3.down*height*.5f,p+Vector3.down*(height*.5f+.16f),.035f,5);
   Round(p+Vector3.down*(height*.5f+.18f),new Vector3(width*.48f,.035f,.28f),4,.05f);
  }
  static void Keyboard(Vector3 p)
  {Round(p,new Vector3(.45f,.035f,.17f),4,.025f);for(int i=0;i<10;i++)for(int j=0;j<3;j++)Box(p+new Vector3((i-4.5f)*.039f,.022f,(j-1)*.045f),new Vector3(.03f,.009f,.028f),7);}
  static void Paper(Vector3 p,int cell=14){Print(p,.23f,.31f,cell,Vector3.up);}
  static void Bed(Vector3 p)
  {
   for(int side=-1;side<=1;side+=2)
   {
    float x=p.x+side*.53f;Tube(new Vector3(x,p.y+.68f,p.z-.6f),new Vector3(x,p.y+.68f,p.z+.75f),.023f,5);
    for(int j=0;j<4;j++)Tube(new Vector3(x,p.y+.49f,p.z-.6f+j*.45f),new Vector3(x,p.y+.68f,p.z-.6f+j*.45f),.018f,5);
    for(int end=-1;end<=1;end+=2){var q=p+new Vector3(side*.43f,.11f,end*.9f);Ball(q,new Vector3(.13f,.13f,.08f),4);}
   }
   Round(p+new Vector3(0,.76f,.68f),new Vector3(.83f,.12f,.43f),8,.12f);
   Round(p+new Vector3(0,.73f,-.3f),new Vector3(1.04f,.045f,1.1f),8,.035f);
   for(int j=0;j<4;j++)Box(p+new Vector3(0,.759f,-.72f+j*.24f),new Vector3(1.0f,.009f,.009f),7);
  }
  static void Cabinet(Vector3 p,float width=1)
  {for(int i=0;i<3;i++){Box(p+new Vector3(0,-.5f+i*.48f,-.366f),new Vector3(width*.9f,.43f,.025f),7);Tube(p+new Vector3(-.12f,-.5f+i*.48f,-.39f),p+new Vector3(.12f,-.5f+i*.48f,-.39f),.014f,5);}}
  static void IV(Vector3 p)
  {Tube(p+Vector3.up*.12f,p+Vector3.up*1.9f,.018f,5);for(int i=0;i<3;i++){var d=Quaternion.Euler(0,i*120,0)*Vector3.right*.32f;Tube(p+Vector3.up*.12f,p+d,.018f,5);}Tube(p+new Vector3(-.2f,1.83f,0),p+new Vector3(.2f,1.83f,0),.018f,5);Round(p+new Vector3(.14f,1.61f,0),new Vector3(.16f,.3f,.07f),7,.035f);Tube(p+new Vector3(.14f,1.45f,0),p+new Vector3(.19f,.6f,.08f),.005f,5);}
  static void Reception()
  {
   // Fascia insets and edge trims leave pickups/documents above the work surfaces untouched.
   for(float x=-20.8f;x<=-15.4f;x+=.9f){Round(new Vector3(x,.52f,-8.438f),new Vector3(.82f,.78f,.018f),6,.03f);Box(x,.93f,-8.42f,.86f,.035f,.025f,5);}
   for(float z=-8.4f;z<=-4.7f;z+=.9f)Round(new Vector3(-15.563f,.5f,z),new Vector3(.018f,.75f,.82f),6,.025f);
   Tube(new Vector3(-21.5f,1.145f,-8.365f),new Vector3(-14.4f,1.145f,-8.365f),.018f,5);
   Monitor(new Vector3(-19.7f,1.2f,-9.04f),.72f,.46f,7);Keyboard(new Vector3(-19.7f,.827f,-9.6f));
   Round(new Vector3(-17,1.18f,-9),new Vector3(.3f,.08f,.24f),4,.04f);Tube(new Vector3(-17.12f,1.23f,-9),new Vector3(-16.88f,1.23f,-9),.035f,4);
   for(int i=0;i<3;i++){Box(-20.8f,.86f+i*.07f,-9.6f,.36f,.02f,.27f,5);Paper(new Vector3(-20.8f,.88f+i*.07f,-9.6f));}
   Print(new Vector3(-18,2.22f,-14.73f),3.4f,1.2f,0,Vector3.forward);
   Print(new Vector3(-25.73f,2.9f,.1f),1.3f,.48f,13,Vector3.right);
   Print(new Vector3(-12.275f,2.35f,-3.3f),1.1f,1.4f,2,Vector3.left);
   Print(new Vector3(-25.72f,1.8f,-7.8f),1.15f,1.45f,11,Vector3.right);
   foreach(var p in new[]{new Vector3(-21,0,-5.4f),new Vector3(-17.4f,0,-3.4f)})
   {
    Round(p+new Vector3(0,.53f,0),new Vector3(2.7f,.1f,.72f),8,.12f);
    for(int i=-1;i<=1;i++){float x=p.x+i*.88f;Tube(new Vector3(x-.4f,.62f,p.z-.28f),new Vector3(x-.4f,.62f,p.z+.23f),.025f,5);Round(new Vector3(x,.8f,p.z+.35f),new Vector3(.8f,.42f,.06f),8,.08f);}
   }
   Tube(new Vector3(-24.3f,.08f,-9.6f),new Vector3(-24.3f,.7f,-9.6f),.21f,4);
   Round(new Vector3(-24.3f,.73f,-9.6f),new Vector3(.46f,.06f,.46f),7,.11f);
  }
  static void Engineering()
  {
   Round(new Vector3(19,.75f,9),new Vector3(2.94f,1.46f,1.94f),4,.12f);
   Round(new Vector3(19,1.69f,9),new Vector3(1.96f,.36f,.96f),5,.08f);
   for(int i=0;i<13;i++){Box(18.2f+i*.13f,.61f,8.014f,.07f,.58f,.025f,5);}
   Print(new Vector3(19.95f,1.18f,8.012f),.55f,.55f,3,Vector3.back);
   Tube(new Vector3(18,1.45f,9.3f),new Vector3(18,2.1f,9.3f),.085f,5);
   Tube(new Vector3(18,2.1f,9.3f),new Vector3(18.5f,2.1f,9.3f),.085f,5);
   for(int i=0;i<6;i++){Round(new Vector3(22.405f,.82f+i*.19f,7),new Vector3(.025f,.12f,1.65f),4,.01f);}
   Print(new Vector3(22.4f,1.3f,6.8f),1.15f,.8f,15,Vector3.left);
   for(int i=0;i<3;i++)Tube(new Vector3(22.37f,.2f,5.1f+i*.12f),new Vector3(22.37f,2.9f,5.1f+i*.12f),.018f,5);
   Print(new Vector3(22.435f,1.4f,5),.57f,.46f,15,Vector3.left);
  }
  static void Operating()
  {
   // Art fits the original table/cart collider envelopes; the reveal path is untouched.
   Round(new Vector3(-5.5f,4.12f,9),new Vector3(.78f,.2f,1.75f),5,.12f);
   Tube(new Vector3(-5.5f,4.2f,9),new Vector3(-5.5f,4.78f,9),.18f,5);
   for(int i=0;i<3;i++)Round(new Vector3(-5.5f,4.9f,8.3f+i*.69f),new Vector3(.83f,.17f,.65f),8,.11f);
   Tube(new Vector3(-5.95f,4.83f,8.1f),new Vector3(-5.95f,4.83f,9.9f),.021f,5);
   Tube(new Vector3(-5.05f,4.83f,8.1f),new Vector3(-5.05f,4.83f,9.9f),.021f,5);
   Tube(new Vector3(-5.5f,7.3f,9),new Vector3(-5.5f,6.75f,9),.055f,5);
   Ball(new Vector3(-5.5f,6.7f,9),new Vector3(1.18f,.2f,1.18f),7);
   for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var p=new Vector3(-5.5f+Mathf.Cos(a)*.37f,6.59f,9+Mathf.Sin(a)*.37f);Ball(p,new Vector3(.23f,.065f,.23f),5);}
   for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2)Tube(new Vector3(-8+side*.43f,4.1f,11+end*.32f),new Vector3(-8+side*.43f,4.85f,11+end*.32f),.025f,5);
   Round(new Vector3(-8,4.85f,11),new Vector3(.99f,.045f,.79f),5,.07f);Round(new Vector3(-8,4.24f,11),new Vector3(.99f,.035f,.79f),5,.07f);
   for(int i=0;i<4;i++)Tube(new Vector3(-8.27f+i*.15f,4.89f,10.78f),new Vector3(-8.27f+i*.15f,4.89f,11.15f),.009f,5);
   Monitor(new Vector3(-1.85f,5.4f,11.8f),.72f,.48f,8);
   Print(new Vector3(-5.5f,6.1f,13.73f),2.2f,.75f,5,Vector3.back);
   IV(new Vector3(-2.2f,4,10.7f));
  }
  static void Secondary()
  {
   foreach(var t in scene.Where(t=>t.name=="MetalFrame"))Bed(new Vector3(t.position.x,t.position.y-.45f,t.position.z));
   foreach(var t in scene.Where(t=>t.name=="Cabinet"||t.name=="MedicalCabinet"))Cabinet(t.position,t.lossyScale.x);
   foreach(var t in scene.Where(t=>t.name=="ArchiveBox"))Print(t.position+Vector3.back*(t.lossyScale.z*.5f+.008f),.4f,.16f,10,Vector3.back);
   foreach(var t in scene.Where(t=>t.name=="Shelf")){for(int i=-1;i<=1;i+=2)Tube(t.position+new Vector3(i*.53f,-.3f,-1.9f),t.position+new Vector3(i*.53f,.3f,-1.9f),.02f,5);}
   foreach(var t in scene.Where(t=>t.name=="Monitor")){Print(t.position+Vector3.back*(t.lossyScale.z*.5f+.009f),t.lossyScale.x*.88f,t.lossyScale.y*.83f,t.position.y>4?9:7,Vector3.back,true);}
   Keyboard(new Vector3(-6.65f,.88f,7.7f));Keyboard(new Vector3(-5.35f,.88f,7.7f));
   for(int i=0;i<3;i++){Keyboard(new Vector3(13.5f+i*2,5.02f,11.6f));}
   for(int i=0;i<2;i++){Monitor(new Vector3(2.5f,5.6f,7.5f+i*3),.65f,.4f,6);Tube(new Vector3(2.8f,5,7.5f+i*3),new Vector3(3.1f,5,8.1f+i*3),.012f,4);}
   Print(new Vector3(5.5f,6.2f,13.73f),2.3f,.7f,6,Vector3.back);
   Print(new Vector3(15.5f,6.5f,13.73f),3.4f,.8f,9,Vector3.back);
   Print(new Vector3(-10.73f,2.1f,9.5f),1.2f,1.5f,7,Vector3.right);
   IV(new Vector3(29.0f,0,-9.4f));IV(new Vector3(-19,4,11.4f));
   foreach(int floor in new[]{0,4})foreach(float x in new[]{-16f,-4f,8f,24f})
   {Print(new Vector3(x,floor+2.05f,-2.36f),.9f,.68f,x==24?12:2,Vector3.forward);}
   // 205 monitoring, ECHO identity and restraint webbing. No portrait changes.
   Print(new Vector3(29.45f,5.7f,10),.92f,.72f,8,Vector3.left,true);
   Print(new Vector3(25.5f,6.3f,15.73f),2.6f,.85f,4,Vector3.back);
   Print(new Vector3(21.27f,5.8f,8),1.2f,1.5f,12,Vector3.right);
   Box(26,4.77f,9.62f,1.04f,.027f,.09f,6);Box(26,4.77f,10.5f,1.04f,.027f,.09f,6);
   Monitor(new Vector3(28.8f,5.4f,13.6f),.65f,.43f,1);IV(new Vector3(28,4,11.5f));
   Print(new Vector3(23,4.77f,11.59f),.65f,.22f,4,Vector3.back);
  }
  public static void Build()
  {
   if(EditorApplication.isPlaying)throw new Exception("Stop Play before art authoring");
   Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");
   scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
   if(scene.Any(t=>t.name=="EnvironmentArt_06B"))throw new Exception("Art already authored; restore checkpoint for a full rebuild.");
   cube=Primitive(PrimitiveType.Cube);sphere=Primitive(PrimitiveType.Sphere);cylinder=Primitive(PrimitiveType.Cylinder);
   string[] names={"Wall_AgedPaint","Floor_OldVinyl","Floor_DirtyTile","Ceiling_AgedWhite","Metal_Dark","Metal_Brushed","Wood_Worn","Plastic_Yellowed","Fabric_Faded","Hospital_Print","ECHO_Display","Warning_Red","Watcher_Fabric"};
   string[] tex={"AgedPaint","OldVinyl","DirtyTile","Ceiling","BrushedMetal","BrushedMetal","WornWood","StainedPaint","FadedFabric","HospitalAtlas","HospitalAtlas",null,"FadedFabric"};
   mats=new Material[names.Length];
   for(int i=0;i<mats.Length;i++)
   {
    var mat=new Material(Shader.Find(i==10?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit")){name=names[i]};
    if(tex[i]!=null)mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+tex[i]+".png"));
    mat.SetColor("_BaseColor",i==4?new Color(.23f,.28f,.29f):i==7?new Color(1.15f,1.1f,.95f):i==11?new Color(.35f,.14f,.12f):i==12?new Color(.15f,.17f,.17f):Color.white);
    mat.SetFloat("_Smoothness",i==5?.36f:i==4?.2f:.13f);mat.SetFloat("_Metallic",i==5?.7f:i==4?.2f:0);
    AssetDatabase.CreateAsset(mat,Root+"/Materials/"+names[i]+".mat");mats[i]=mat;
   }
   foreach(var r in scene.Select(t=>t.GetComponent<MeshRenderer>()).Where(r=>r!=null))
   {
    if(r.transform.GetComponentInParent<TheLastShift.AI.WatcherAI>()!=null)continue;
    string n=r.name,old=r.sharedMaterial==null?"":r.sharedMaterial.name;int index=-1;
    if(n.StartsWith("Wall")||n=="NorthEnvelope"||old=="ReceptionWarm"||old=="StructureGrey")index=0;
    if(n.StartsWith("Floor")&&r.GetComponent<BoxCollider>()!=null)index=r.transform.position.y>2?2:1;
    if(n.StartsWith("Ceiling"))index=3;
    if(old=="FrameDark"||old=="Trim")index=4;
    if(old=="PropGrey")index=7;
    if(old=="CounterOak")index=6;
    if(old=="Mattress")index=8;
    if(n=="MetalFrame"||n=="Leg"||n=="Shelf"||n=="MedicalStand")index=5;
    if(n=="ArchiveBox")index=6;
    if(n=="Headboard")index=7;
    if(n.StartsWith("Countertop"))index=5;
    if(index<0)continue;r.sharedMaterial=mats[index];
    var mf=r.GetComponent<MeshFilter>();
    if(mf!=null && mf.sharedMesh!=null && (index==0||index==1||index==2||index==3))
    {
     var mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name="SurfaceUV_"+uvIndex;
     var v=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[v.Length];float tile=index==3?2.4f:4;
     for(int j=0;j<v.Length;j++){var w=r.transform.TransformPoint(v[j]);var nrm=r.transform.TransformDirection(normals[j]);uv[j]=Mathf.Abs(nrm.y)>.5f?new Vector2(w.x,w.z)/tile:Mathf.Abs(nrm.x)>.5f?new Vector2(w.z,w.y)/tile:new Vector2(w.x,w.y)/tile;}
     mesh.uv=uv;AssetDatabase.CreateAsset(mesh,Root+"/Meshes/SurfaceUV_"+(uvIndex++)+".asset");mf.sharedMesh=mesh;
    }
   }
   foreach(var t in scene.Where(t=>new[]{"GeneratorProxy","GeneratorTop","OperatingTable","SurgicalCart"}.Contains(t.name)))t.GetComponent<Renderer>().enabled=false;
   // Replace exactly one obsolete decorative renderer, retaining its original object/filter and all colliders.
   var oldLamp=scene.Single(t=>t.name=="MedicalLightingProxy");UnityEngine.Object.DestroyImmediate(oldLamp.GetComponent<MeshRenderer>());
   Clear();Reception();Engineering();Operating();Secondary();var art=Finish("HospitalPresentation");
   var go=new GameObject("EnvironmentArt_06B");go.transform.SetParent(scene.Single(t=>t.name=="GameplayRoot"),false);go.AddComponent<MeshFilter>().sharedMesh=art;go.AddComponent<MeshRenderer>().sharedMaterials=mats.Where((m,i)=>parts[i].Count>0).ToArray();go.isStatic=true;
   // Retain the original 18 circuits and keep room ranges conservative.
   foreach(var t in scene.Where(t=>t.name.StartsWith("FixtureRoom_")&&t.GetComponent<Light>()!=null))
   {var light=t.GetComponent<Light>();light.type=LightType.Point;light.range=t.name.Contains("202")?7:6.5f;}
   // Emission is subdued independently from emergency/powered light intensities.
   var lc=scene.Select(t=>t.GetComponent<TheLastShift.Environment.LightingStateController>()).Single(c=>c!=null);var settings=new SerializedObject(lc);var circuits=settings.FindProperty("circuits");for(int i=0;i<circuits.arraySize;i++){var color=circuits.GetArrayElementAtIndex(i).FindPropertyRelative("emissionColor");color.colorValue*=.32f;}settings.ApplyModifiedPropertiesWithoutUndo();lc.RefreshPowerState();
   var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(sc);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(sc);
   File.Copy(sc.path,"Assets/_TheLastShift/Documentation/Validation/Prompt06B/AfterEnvironment.unity.txt",true);
   Debug.Log("06B environment authored: "+art.vertexCount+" vertices; "+uvIndex+" surface UV meshes.");
  }

  public static void ReceptionIdentity()
  {
   mats=new Material[13];Clear();Print(new Vector3(-12.27f,2.22f,-8.7f),2.9f,1.1f,0,Vector3.left);
   var art=GameObject.Find("EnvironmentArt_06B");var mesh=art.GetComponent<MeshFilter>().sharedMesh;var materials=art.GetComponent<MeshRenderer>().sharedMaterials;var groups=new List<CombineInstance>();
   for(int i=0;i<mesh.subMeshCount;i++)
   {
    var group=new List<CombineInstance>{new CombineInstance{mesh=mesh,subMeshIndex=i,transform=Matrix4x4.identity}};
    if(materials[i].name=="Hospital_Print")group.AddRange(parts[9]);
    var combined=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};combined.CombineMeshes(group.ToArray(),true,true);groups.Add(new CombineInstance{mesh=combined,transform=Matrix4x4.identity});
   }
   var result=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.CombineMeshes(groups.ToArray(),false,true);result.name=mesh.name;EditorUtility.CopySerialized(result,mesh);EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssets();
  }


  public static void LightingPresentation()
  {
   foreach(var t in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.StartsWith("FixtureRoom_")&&t.GetComponent<Light>()!=null))
   {
    var filter=t.GetComponent<MeshFilter>();if(filter.sharedMesh.name.StartsWith("EmitterPivot_"))continue;
    if(t.GetComponent<Collider>()!=null)throw new Exception("Fixture collider requires separate preservation");
    var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name="EmitterPivot_"+t.name;
    Vector3 offset=t.InverseTransformVector(Vector3.up*.5f);mesh.vertices=mesh.vertices.Select(v=>v+offset).ToArray();mesh.RecalculateBounds();
    AssetDatabase.CreateAsset(mesh,Root+"/Meshes/"+mesh.name+".asset");filter.sharedMesh=mesh;t.position-=Vector3.up*.5f;
   }
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  }

  public static void Watcher()
  {
   cube=Primitive(PrimitiveType.Cube);sphere=Primitive(PrimitiveType.Sphere);cylinder=Primitive(PrimitiveType.Cylinder);
   mats=Enumerable.Range(0,13).Select(i=>AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Metal_Dark.mat")).ToArray();mats[12]=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Watcher_Fabric.mat");Clear();
   // Ring loft: asymmetrical hanging medical gown, tilted forward, no rig/collider.
   var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
   float[] ys={.61f,.75f,1.05f,1.38f,1.64f,1.81f};float[] widths={.25f,.27f,.22f,.18f,.29f,.2f};
   for(int j=0;j<ys.Length;j++)for(int i=0;i<16;i++){float a=i*Mathf.PI/8;float fold=1+.07f*Mathf.Sin(i*3.1f+j*.7f);verts.Add(new Vector3(Mathf.Cos(a)*widths[j]*fold,ys[j]+(j==4?Mathf.Cos(a)*.035f:0),Mathf.Sin(a)*.13f*fold+.07f+(ys[j]-1)*.11f));uv.Add(new Vector2(i/16f,j*.4f));}
   for(int j=0;j<ys.Length-1;j++)for(int i=0;i<16;i++){int a=j*16+i,b=j*16+(i+1)%16,c=a+16,d=b+16;tris.AddRange(new[]{a,c,d,a,d,b});}
   var gown=new Mesh();gown.SetVertices(verts);gown.SetUVs(0,uv);gown.SetTriangles(tris,0);gown.RecalculateNormals();Add(gown,Matrix4x4.identity,12);
   Ball(new Vector3(.018f,1.96f,.24f),new Vector3(.23f,.32f,.245f),12);
   Tube(new Vector3(.02f,1.73f,.16f),new Vector3(.018f,1.91f,.23f),.065f,12);
   foreach(int side in new[]{-1,1})
   {
    var shoulder=new Vector3(side*.27f,side<0?1.67f:1.73f,.14f);
    var elbow=new Vector3(side*.35f,1.12f,.18f);var wrist=new Vector3(side*.31f,.55f,.28f);
    Tube(shoulder,elbow,.065f,12);Ball(elbow,new Vector3(.13f,.14f,.13f),12);Tube(elbow,wrist,.043f,12);Ball(wrist,new Vector3(.09f,.19f,.085f),12);
    for(int i=0;i<3;i++)Tube(wrist+new Vector3((i-1)*.025f,-.06f,0),wrist+new Vector3((i-1)*.024f,-.22f,.025f),.009f,12);
    Tube(new Vector3(side*.1f,.75f,.07f),new Vector3(side*.12f,.16f,.02f),.055f,12);Round(new Vector3(side*.12f,.075f,.09f),new Vector3(.13f,.13f,.3f),12,.04f);
   }
   var mesh=Finish("WatcherPresentation");
   string path="Assets/_TheLastShift/Prefabs/Enemies/TheWatcher.prefab";var root=PrefabUtility.LoadPrefabContents(path);var visual=root.transform.Find("VisualRoot");var body=visual.Find("Body");
   body.GetComponent<MeshFilter>().sharedMesh=mesh;body.GetComponent<MeshRenderer>().sharedMaterials=mats.Where((m,i)=>parts[i].Count>0).ToArray();body.localPosition=Vector3.zero;body.localRotation=Quaternion.identity;body.localScale=Vector3.one;
   foreach(var r in visual.GetComponentsInChildren<MeshRenderer>())if(r.transform!=body)r.enabled=false;
   PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
   EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
  }
 }
}