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
 public static class HospitalArt09A
 {
  const string Root="Assets/_TheLastShift/Art/Prompt09A";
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
   var groups=new List<CombineInstance>();for(int i=0;i<parts.Length;i++){if(parts[i].Count==0)continue;var m=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.CombineMeshes(parts[i].ToArray(),true,true);groups.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});}
   var final=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};final.CombineMeshes(groups.ToArray(),false,true);final.RecalculateBounds();var path=Root+"/Meshes/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved!=null){EditorUtility.CopySerialized(final,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(final);return saved;}AssetDatabase.CreateAsset(final,path);return final;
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
  static void Papers(Vector3 p,int n=5){for(int i=0;i<n;i++){Box(p+new Vector3(.012f*i,.008f*i,0),new Vector3(.24f,.007f,.32f),7); }Paper(p+new Vector3(.012f*(n-1),.008f*n,0));}
  static void Trolley(Vector3 p){for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){var q=p+new Vector3(i*.32f,.08f,j*.22f);Ball(q,new Vector3(.09f,.09f,.06f),4);Tube(q,p+new Vector3(i*.32f,.86f,j*.22f),.017f,5);}foreach(float y in new[]{.26f,.84f}){Round(p+Vector3.up*y,new Vector3(.74f,.035f,.54f),5,.04f);for(int i=-1;i<=1;i+=2)Tube(p+new Vector3(i*.36f,y+.05f,-.26f),p+new Vector3(i*.36f,y+.05f,.26f),.012f,5);}Tube(p+new Vector3(-.35f,.84f,.25f),p+new Vector3(-.35f,1.03f,.25f),.018f,5);Tube(p+new Vector3(.35f,.84f,.25f),p+new Vector3(.35f,1.03f,.25f),.018f,5);Tube(p+new Vector3(-.35f,1.03f,.25f),p+new Vector3(.35f,1.03f,.25f),.018f,5);}
  static void Oxygen(Vector3 p){Tube(p+Vector3.up*.18f,p+Vector3.up*1.03f,.105f,7);Ball(p+Vector3.up*1.03f,new Vector3(.21f,.16f,.21f),7);Tube(p+Vector3.up*1.09f,p+Vector3.up*1.19f,.026f,5);Tube(p+new Vector3(-.08f,1.2f,0),p+new Vector3(.08f,1.2f,0),.014f,5);Round(p+Vector3.up*.11f,new Vector3(.36f,.07f,.36f),4);for(int i=0;i<9;i++){float a=i*.35f;Tube(p+new Vector3(.12f+Mathf.Sin(a)*.09f,1.15f-i*.06f,.05f),p+new Vector3(.12f+Mathf.Sin(a+.35f)*.09f,1.09f-i*.06f,.05f),.007f,4);}}
  static void WallPanel(Vector3 p,float w=1){Round(p,new Vector3(w,.4f,.08f),7,.035f);for(int i=0;i<4;i++){Box(p+new Vector3((i-1.5f)*w*.2f,0,-.05f),new Vector3(.08f,.1f,.025f),4);}Print(p+new Vector3(0,.12f,-.052f),w*.8f,.09f,15,Vector3.back);}
  static void Rack(Vector3 p,int n=5){for(int y=0;y<3;y++){Box(p+Vector3.up*(.3f+y*.48f),new Vector3(1.5f,.035f,.42f),5);for(int x=0;x<n;x++){var q=p+new Vector3(-.6f+x*.28f,.43f+y*.48f,0);Round(q,new Vector3(.23f,.22f,.34f),x%3==0?6:7,.025f);Print(q+Vector3.back*.176f,.13f,.06f,10,Vector3.back);}}for(int i=-1;i<=1;i+=2)Tube(p+new Vector3(i*.74f,.05f,0),p+new Vector3(i*.74f,1.75f,0),.025f,5);}
  static void Group(string name,Action draw){Clear();draw();var mesh=Finish(name);var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(GameObject.Find("EnvironmentArt_09A").transform,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterials=mats.Where((m,i)=>parts[i].Count>0).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;go.layer=2;go.isStatic=false;}
  public static string Build(){if(EditorApplication.isPlaying)throw new Exception("Stop Play first");var existing=GameObject.Find("EnvironmentArt_09A");if(existing!=null)UnityEngine.Object.DestroyImmediate(existing);Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();cube=Primitive(PrimitiveType.Cube);sphere=Primitive(PrimitiveType.Sphere);cylinder=Primitive(PrimitiveType.Cylinder);var old=GameObject.Find("EnvironmentArt_06B").GetComponent<Renderer>().sharedMaterials;mats=new Material[13];for(int i=0;i<13;i++)mats[i]=old[0];for(int i=4;i<=10;i++)mats[i]=old[i-4];new GameObject("EnvironmentArt_09A");
   Group("Reception101",()=>{Rack(new Vector3(-22.7f,1.15f,-10.7f));Papers(new Vector3(-19,1.17f,-9.15f),7);Papers(new Vector3(-16.1f,1.17f,-9.15f),4);Keyboard(new Vector3(-18,1.18f,-9.5f));Round(new Vector3(-16.5f,1.26f,-9.6f),new Vector3(.28f,.12f,.22f),4);Tube(new Vector3(-16.6f,1.35f,-9.6f),new Vector3(-16.4f,1.35f,-9.6f),.03f,4);for(int i=0;i<3;i++)Print(new Vector3(-23.3f+i*.55f,2.15f,-14.72f),.43f,.6f,11+i,Vector3.forward);WallPanel(new Vector3(-24,1.35f,-14.67f));});
   Group("Operating202",()=>{Trolley(new Vector3(-8.7f,4,12.7f));Oxygen(new Vector3(-1.65f,4,12.9f));WallPanel(new Vector3(-5.5f,5.5f,13.65f),1.8f);for(int i=0;i<7;i++){Tube(new Vector3(-8.94f+i*.06f,4.88f,12.5f),new Vector3(-8.94f+i*.06f,4.88f,12.78f),.006f,5);}for(int i=0;i<12;i++){Round(new Vector3(-9.48f+i*.12f,5.4f,13.55f),new Vector3(.15f,1.7f,.045f),8,.015f);}Tube(new Vector3(-9.6f,6.35f,13.5f),new Vector3(-7.95f,6.35f,13.5f),.018f,5);});
   Group("Isolation205",()=>{WallPanel(new Vector3(26,5.55f,15.6f),1.7f);Oxygen(new Vector3(29.35f,4,14.85f));Trolley(new Vector3(22,4,14.9f));Monitor(new Vector3(22,5.2f,14.9f),.6f,.38f,8);foreach(float z in new[]{9.4f,10.4f}){Round(new Vector3(26,4.82f,z),new Vector3(1.06f,.025f,.085f),4,.025f);Round(new Vector3(26.52f,4.83f,z),new Vector3(.08f,.04f,.12f),5,.01f);}Print(new Vector3(26,6.3f,15.65f),1.65f,.6f,12,Vector3.back);});
   Group("CorridorDetails",()=>{foreach(float y in new[]{0f,4f})foreach(float x in new[]{-9f,8f,21f}){WallPanel(new Vector3(x,y+1.5f,-2.32f),.65f);Tube(new Vector3(x-2,y+2.95f,-2.3f),new Vector3(x+2,y+2.95f,-2.3f),.025f,5);for(int i=0;i<3;i++)Box(x-1.8f+i*1.6f,y+2.95f,-2.31f,.045f,.12f,.07f,4);}});
   Group("SecondaryRooms",()=>{Rack(new Vector3(9.8f,0,11.45f));Monitor(new Vector3(-7.1f,1.25f,8.2f),.55f,.37f,7);Papers(new Vector3(-7.3f,.88f,8.2f));WallPanel(new Vector3(20.5f,2.1f,11.65f));Rack(new Vector3(14.2f,0,11.4f),3);Trolley(new Vector3(8.9f,4,13.2f));for(int i=0;i<6;i++){var p=new Vector3(8.65f+i*.08f,4.88f,13.15f);Tube(p,p+Vector3.up*.15f,.021f,7);Tube(p+Vector3.up*.15f,p+Vector3.up*.18f,.023f,4);}Rack(new Vector3(18.6f,4,13.45f),4);foreach(var p in new[]{new Vector3(27,0,-11.65f),new Vector3(-15.5f,4,13.65f)})WallPanel(p+Vector3.up*1.45f);});
   Consolidate();AssetDatabase.SaveAssets();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Authored five combined room groups, no colliders/lights/scripts added";}
  public static string Consolidate(){var root=GameObject.Find("EnvironmentArt_09A");var renderers=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.gameObject!=root).ToArray();if(renderers.Length==0)return "Already combined";var materials=renderers.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();var groups=new List<CombineInstance>();foreach(var mat in materials){var pieces=new List<CombineInstance>();foreach(var r in renderers){var mesh=r.GetComponent<MeshFilter>().sharedMesh;for(int i=0;i<r.sharedMaterials.Length;i++)if(r.sharedMaterials[i]==mat)pieces.Add(new CombineInstance{mesh=mesh,subMeshIndex=i,transform=r.localToWorldMatrix});}var group=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};group.CombineMeshes(pieces.ToArray(),true,true);groups.Add(new CombineInstance{mesh=group,transform=Matrix4x4.identity});}var final=new Mesh{name="Interiors09A",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};final.CombineMeshes(groups.ToArray(),false,true);var path=Root+"/Meshes/Interiors09A.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved!=null){EditorUtility.CopySerialized(final,saved);EditorUtility.SetDirty(saved);}else{AssetDatabase.CreateAsset(final,path);saved=final;}root.AddComponent<MeshFilter>().sharedMesh=saved;var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;root.layer=2;foreach(var r in renderers)UnityEngine.Object.DestroyImmediate(r.gameObject);return "Combined five groups into one renderer, shared material submeshes";}
  public static string Capture(string suffix){string[] names={"Reception101","Corridor1","Corridor2","Security102","Archive103","Engineering104","Operating202","Laboratory203","Control204","Isolation205"};Vector3[] pos={new Vector3(-23,1.65f,-4),new Vector3(-9,1.65f,0),new Vector3(-18,5.65f,0),new Vector3(-6,1.65f,4),new Vector3(5,1.65f,4),new Vector3(17,1.65f,4),new Vector3(-8,5.65f,4.5f),new Vector3(4,5.65f,4.5f),new Vector3(14,5.65f,4.5f),new Vector3(23,5.65f,5.5f)};Vector3[] look={new Vector3(-18,1.2f,-9),new Vector3(22,1.65f,0),new Vector3(24,5.65f,0),new Vector3(-6,1,9),new Vector3(8,1,10),new Vector3(20,1,10),new Vector3(-4,5,11),new Vector3(8,5,12),new Vector3(17,5,12),new Vector3(26,4.9f,11)};for(int i=0;i<names.Length;i++){var go=new GameObject("ArtEvidenceCamera"){hideFlags=HideFlags.HideAndDontSave};var cam=go.AddComponent<Camera>();cam.transform.position=pos[i];cam.transform.LookAt(look[i]);cam.fieldOfView=65;cam.nearClipPlane=.05f;var rt=RenderTexture.GetTemporary(1280,720,24);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("Assets/_TheLastShift/Documentation/Validation/Prompt09A/"+names[i]+"_"+suffix+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}finally{RenderTexture.active=previous;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(go);}}return "10 actual scene renders saved; unchanged lighting";}
 }
}
