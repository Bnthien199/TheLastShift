using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace TheLastShift.Editor
{
 public static class HospitalPolish06CR
 {
  const string A="Assets/_TheLastShift/Art/Prompt06CR/";
  const string V="Assets/_TheLastShift/Documentation/Validation/Prompt06C_R/";
  static Mesh cube,cylinder;static List<CombineInstance>[] pieces;
  static Mesh Primitive(PrimitiveType type){var g=GameObject.CreatePrimitive(type);var m=g.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(g);return m;}
  static void Box(float x,float y,float z,float sx,float sy,float sz,int mat,float angle=0)
  {pieces[mat].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,angle,0),new Vector3(sx,sy,sz))});}
  static void Tube(Vector3 a,Vector3 b,float radius,int mat)
  {var dir=b-a;pieces[mat].Add(new CombineInstance{mesh=cylinder,transform=Matrix4x4.TRS((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,dir),new Vector3(radius*2,dir.magnitude*.5f,radius*2))});}
  static void Print(Vector3 p,float w,float h,int cell,Vector3 normal)
  {
   var right=Vector3.Cross(normal,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;var up=Vector3.Cross(right,normal).normalized;
   var m=new Mesh();m.vertices=new[]{p-right*w/2-up*h/2,p+right*w/2-up*h/2,p+right*w/2+up*h/2,p-right*w/2+up*h/2};
   float x=cell%4*.25f,y=1-(cell/4+1)*.25f;m.uv=new[]{new Vector2(x+.008f,y+.008f),new Vector2(x+.242f,y+.008f),new Vector2(x+.242f,y+.242f),new Vector2(x+.008f,y+.242f)};m.triangles=new[]{0,2,1,0,3,2};m.RecalculateNormals();pieces[5].Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});
  }
  static void Papers(float x,float y,float z,int count=4)
  {for(int i=0;i<count;i++){Box(x+Mathf.Sin(i*3)*.025f,y+i*.009f,z+Mathf.Cos(i*2)*.02f,.22f,.006f,.3f,3,i*7);if(i==count-1)Print(new Vector3(x,y+i*.009f+.004f,z),.2f,.27f,14,Vector3.up);}}
  static void Tray(float x,float top,float z,float width,float depth,int material,bool reverse=false)
  {Box(x,top-.02f,z,width,.035f,depth,material);Box(x-width*.5f+.015f,top+.065f,z,.03f,.17f,depth,material);Box(x+width*.5f-.015f,top+.065f,z,.03f,.17f,depth,material);Box(x,top+.065f,z+(reverse?-1:1)*(depth*.5f-.015f),width,.17f,.03f,material);}
  static void Shelf(float x,float top,float z,float width,float depth,int mat)
  {Box(x,top-.035f,z,width,.065f,depth,mat);for(int side=-1;side<=1;side+=2)Box(x+side*(width*.5f-.035f),top*.5f-.02f,z,.055f,top-.05f,depth*.8f,0);}
  static void Cup(float x,float y,float z){Tube(new Vector3(x,y,z),new Vector3(x,y+.11f,z),.037f,3);Tube(new Vector3(x,y+.113f,z),new Vector3(x,y+.116f,z),.029f,0);}
  static void Vials(float x,float y,float z,int count=5)
  {Tray(x,y,z,.38f,.18f,1);for(int i=0;i<count;i++){Tube(new Vector3(x-.14f+i*.065f,y+.015f,z),new Vector3(x-.14f+i*.065f,y+.13f,z),.016f,3);Tube(new Vector3(x-.14f+i*.065f,y+.13f,z),new Vector3(x-.14f+i*.065f,y+.15f,z),.019f,0);}}
  static void Hiding()
  {
   // An open countertop pigeonhole; original interaction anchors and generous hit volumes stay fixed.
   Shelf(-18,1.507f,-8.9f,.78f,.45f,2);Tray(-18,1.512f,-8.9f,.78f,.45f,2,true);
   Box(-18,1.78f,-9.07f,.78f,.035f,.12f,2);Papers(-18.24f,1.53f,-8.91f,5);Print(new Vector3(-18.4f,1.35f,-8.65f),.25f,.16f,15,Vector3.forward);
   // Card remains visible at the front edge of a paperwork organiser.
   for(int i=0;i<5;i++)Box(-6,.88f+i*.029f,8,.49f,.023f,.37f,i%2==0?4:2,i*2);
   Tray(-6,1.04f,8,.38f,.3f,0);Papers(-6.12f,1.055f,8.06f,2);Print(new Vector3(-5.68f,1.012f,7.85f),.18f,.12f,7,Vector3.up);
   Shelf(6,.955f,9,.82f,.58f,1);Tray(6,.966f,9,.7f,.52f,2);
   for(int i=0;i<4;i++)Box(5.75f+i*.032f,1.09f,9.15f,.028f,.24f,.24f,i%2==0?3:4,-7+i*3);
   Print(new Vector3(6,1.085f,9.276f),.35f,.13f,10,Vector3.back);
   Shelf(15,.95f,9,.84f,.6f,1);Tray(15,.968f,9,.7f,.5f,0);Box(15,1.19f,9.265f,.7f,.39f,.035f,0);
   Print(new Vector3(15,1.2f,9.24f),.35f,.16f,15,Vector3.back);
   for(int i=0;i<3;i++){Tube(new Vector3(14.76f+i*.055f,1.006f,8.85f),new Vector3(14.76f+i*.055f,1.006f,9.12f),.012f,1);}
  }
  static void Clutter(Transform[] scene)
  {
   // Keep all new floor-standing visual pieces at room perimeters, away from doors/chase paths.
   Papers(-19.1f,1.14f,-8.95f,6);Papers(-16.5f,1.14f,-8.95f,3);Tray(-20.1f,1.15f,-9,.48f,.36f,0);Cup(-17.15f,1.14f,-9.15f);
   Papers(-23.3f,.62f,-5.4f,3);Box(-23.2f,.05f,-7.3f,.28f,.012f,.35f,3,22);
   Papers(-6.9f,.88f,7.9f,6);Cup(-5,.88f,8.2f);Tray(-5.25f,.89f,7.95f,.38f,.28f,0);
   for(int i=0;i<6;i++){Box(-8.7f+i*.19f,1.02f,10.7f,.15f,.26f,.3f,i%2==0?2:3,i*2);}
   foreach(var shelf in scene.Where(t=>t.name=="Shelf"))
   {for(int i=0;i<5;i++){float z=shelf.position.z-1.55f+i*.72f;if(i==2&&shelf.position.y<.8f)continue;Box(shelf.position.x,shelf.position.y+.19f,z,.79f,.27f,.54f,2,(i%3-1)*3);Print(new Vector3(shelf.position.x,shelf.position.y+.2f,z-.276f),.34f,.13f,10,Vector3.back);}}
   for(int i=0;i<2;i++){Box(20.5f+i*.8f,.25f,11.9f,.64f,.5f,.58f,2);Print(new Vector3(20.5f+i*.8f,.29f,11.6f),.36f,.14f,15,Vector3.back);}
   for(int i=0;i<5;i++)Tube(new Vector3(21.1f,1.05f,10.7f+i*.12f),new Vector3(21.6f,1.05f,10.9f+i*.12f),.018f,0);
   foreach(var t in scene.Where(t=>t.name=="MetalFrame"))
   {float y=t.position.y-.45f;float x=t.position.x+1.05f,z=t.position.z+.5f;Shelf(x,y+.72f,z,.43f,.4f,3);Cup(x-.1f,y+.73f,z);Papers(x+.08f,y+.73f,z,2);Tube(new Vector3(x+.12f,y+.76f,z-.12f),new Vector3(x+.12f,y+.91f,z-.12f),.024f,3);}
   Papers(-8.02f,4.89f,11.02f,2);Vials(-8,4.92f,11.22f,4);Tray(-7.65f,4.9f,10.85f,.27f,.3f,1);
   for(int i=0;i<5;i++)Tube(new Vector3(-7.73f+i*.03f,4.94f,10.75f),new Vector3(-7.73f+i*.03f,4.94f,10.96f),.005f,1);
   // Research workstation, ECHO control desks and isolation support equipment.
   Shelf(8.8f,4.91f,11.8f,.8f,.6f,3);Vials(8.8f,4.96f,11.8f);Papers(8.4f,4.96f,11.65f,5);
   Papers(14,5.07f,11.7f,4);Papers(17,5.07f,11.7f,3);Cup(16.3f,5.07f,11.8f);Tray(13,5.06f,11.7f,.38f,.3f,0);
   Shelf(29.5f,4.85f,12.7f,.6f,.5f,3);Vials(29.5f,4.9f,12.7f,4);Papers(28.7f,5.02f,13.3f,3);
  }
  static void Visual(Transform parent,string name,Mesh mesh,Vector3 p,Vector3 size,Quaternion rotation)
  {var t=parent.Find(name);t.GetComponent<MeshFilter>().sharedMesh=mesh;t.localPosition=p;t.localScale=size;t.localRotation=rotation;}
  static void Items()
  {
   var light=GameObject.Find("Pickup_FlashlightPickup_101").transform;var rot=Quaternion.Euler(0,0,90);
   Visual(light,"Body",cylinder,new Vector3(.015f,0,.09f),new Vector3(.042f,.10f,.042f),rot);
   Visual(light,"LensHousing",cylinder,new Vector3(-.105f,0,.09f),new Vector3(.065f,.025f,.065f),rot);
   Visual(light,"Lens",cylinder,new Vector3(-.133f,0,.09f),new Vector3(.055f,.004f,.055f),rot);
   var card=GameObject.Find("Pickup_SecurityKeycard_102").transform;
   Visual(card,"Card",cube,new Vector3(0,-.002f,-.055f),new Vector3(.086f,.003f,.054f),Quaternion.identity);
   Visual(card,"Stripe",cube,new Vector3(0,0,-.041f),new Vector3(.078f,.001f,.009f),Quaternion.identity);
   foreach(var name in new[]{"Pickup_Fuse01_103","Pickup_Fuse02_104"})
   {var fuse=GameObject.Find(name).transform;rot=Quaternion.Euler(90,0,0);Visual(fuse,"FuseBody",cylinder,new Vector3(0,0,-.055f),new Vector3(.033f,.045f,.033f),rot);Visual(fuse,"CapFront",cylinder,new Vector3(0,0,-.107f),new Vector3(.04f,.008f,.04f),rot);Visual(fuse,"CapBack",cylinder,new Vector3(0,0,-.003f),new Vector3(.04f,.008f,.04f),rot);}
  }
  static void Lighting(Transform[] scene)
  {
   var lc=UnityEngine.Object.FindFirstObjectByType<TheLastShift.Environment.LightingStateController>();var so=new SerializedObject(lc);var circuits=so.FindProperty("circuits");
   float[] e={.23f,.26f,.23f,.20f,.16f,.21f,.17f};float[] p={.78f,.92f,.78f,.78f,.65f,.84f,.67f};float[] ranges={6.8f,7.2f,6.8f,7f,6.2f,6.8f,6.4f};var log=new List<string>{"Name,EmergencyOld,EmergencyNew,PoweredOld,PoweredNew,Range,PointToSpot"};
   for(int i=0;i<7;i++){var c=circuits.GetArrayElementAtIndex(i);var l=(Light)c.FindPropertyRelative("light").objectReferenceValue;log.Add(l.name+","+c.FindPropertyRelative("emergencyIntensity").floatValue+","+e[i]+","+c.FindPropertyRelative("poweredIntensity").floatValue+","+p[i]+","+ranges[i]+",true");c.FindPropertyRelative("emergencyIntensity").floatValue=e[i];c.FindPropertyRelative("poweredIntensity").floatValue=p[i];c.FindPropertyRelative("emissionColor").colorValue*=.5f;l.type=LightType.Spot;l.spotAngle=116;l.innerSpotAngle=78;l.range=ranges[i];l.transform.rotation=Quaternion.Euler(90,0,0);EditorUtility.SetDirty(l);}
   var reception=circuits.GetArrayElementAtIndex(7);reception.FindPropertyRelative("emergencyIntensity").floatValue=.95f;reception.FindPropertyRelative("poweredIntensity").floatValue=1.65f;so.ApplyModifiedPropertiesWithoutUndo();lc.RefreshPowerState();
   // Reduce indirect fill only on corridor materials; global ambient and task surfaces stay unchanged.
   var ao=new Texture2D(64,64,TextureFormat.RGB24,false);var pixels=new Color[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++){float v=.21f+.06f*Mathf.PerlinNoise(x*.14f,y*.14f);pixels[y*64+x]=new Color(1,v,1);}ao.SetPixels(pixels);ao.Apply();File.WriteAllBytes(A+"CorridorOcclusion.png",ao.EncodeToPNG());UnityEngine.Object.DestroyImmediate(ao);AssetDatabase.ImportAsset(A+"CorridorOcclusion.png");var ti=(TextureImporter)AssetImporter.GetAtPath(A+"CorridorOcclusion.png");ti.sRGBTexture=false;ti.SaveAndReimport();
   var clones=new Dictionary<Material,Material>();int count=0;
   foreach(var t in scene.Where(t=>t.name.StartsWith("WallNorthCorridor")||t.name.StartsWith("WallSouthCorridor")||t.name=="Floor_Corridor"||t.name=="Ceiling_Corridor"||t.name.StartsWith("WallEastEnd")||t.name.StartsWith("WallWestEnd")))
   {var r=t.GetComponent<Renderer>();if(r==null)continue;var source=r.sharedMaterial;Material mat;if(!clones.TryGetValue(source,out mat)){mat=new Material(source){name=source.name+"_Corridor06CR"};mat.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"CorridorOcclusion.png"));mat.SetFloat("_OcclusionStrength",1);mat.EnableKeyword("_OCCLUSIONMAP");AssetDatabase.CreateAsset(mat,A+mat.name+".mat");clones.Add(source,mat);}r.sharedMaterial=mat;count++;}
   var fx=lc.gameObject.AddComponent<TheLastShift.Environment.CorridorLightInstability>();var fso=new SerializedObject(fx);var fixtures=fso.FindProperty("fixtures");string[] names={"Corridor1_2","Corridor2_0","Corridor2_1","Corridor2_3"};fixtures.arraySize=names.Length;for(int i=0;i<names.Length;i++)fixtures.GetArrayElementAtIndex(i).objectReferenceValue=scene.Single(t=>t.name==names[i]).GetComponent<Light>();fso.ApplyModifiedPropertiesWithoutUndo();
   File.WriteAllLines(V+"LightingChanges.csv",log.ToArray());File.WriteAllText(V+"CorridorMaterialAssignment.txt",count+" corridor renderers; "+clones.Count+"shared clones; local indirect occlusion, global ambient unchanged.");
  }

  public static string RebuildDecoration()
  {
   if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
   string basePath=A+"DecorationBase_Pre06CR.asset";
   if(!File.Exists(basePath)){File.Copy(V+"Backup/HospitalPresentation.asset.txt",basePath);AssetDatabase.ImportAsset(basePath);}
   var basis=AssetDatabase.LoadAssetAtPath<Mesh>(basePath);var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
   cube=Primitive(PrimitiveType.Cube);cylinder=Primitive(PrimitiveType.Cylinder);pieces=Enumerable.Range(0,7).Select(i=>new List<CombineInstance>()).ToArray();
   Hiding();Clutter(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray());
   var groups=new List<CombineInstance>();
   for(int i=0;i<7;i++){var parts=new List<CombineInstance>{new CombineInstance{mesh=basis,subMeshIndex=i,transform=Matrix4x4.identity}};parts.AddRange(pieces[i]);var group=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};group.CombineMeshes(parts.ToArray(),true,true);groups.Add(new CombineInstance{mesh=group,transform=Matrix4x4.identity});}
   var result=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.CombineMeshes(groups.ToArray(),false,true);result.RecalculateBounds();
   var art=GameObject.Find("EnvironmentArt_06B").GetComponent<MeshFilter>().sharedMesh;
   art.Clear();art.indexFormat=result.indexFormat;art.vertices=result.vertices;art.normals=result.normals;art.uv=result.uv;art.subMeshCount=7;for(int i=0;i<7;i++)art.SetTriangles(result.GetTriangles(i),i);art.bounds=result.bounds;art.UploadMeshData(false);EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
   return "Rebuilt only 06CR decorative additions from preserved base mesh; "+art.vertexCount+" vertices";
  }

  public static string Build()
  {
   if(EditorApplication.isPlaying)throw new Exception("Stop Play first");if(File.Exists(V+"AuthoringComplete.txt"))throw new Exception("06CR already authored; use checkpoint to repeat");Directory.CreateDirectory(A);
   var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();cube=Primitive(PrimitiveType.Cube);cylinder=Primitive(PrimitiveType.Cylinder);pieces=Enumerable.Range(0,7).Select(i=>new List<CombineInstance>()).ToArray();Hiding();Clutter(transforms);
   var art=GameObject.Find("EnvironmentArt_06B").GetComponent<MeshFilter>().sharedMesh;var groups=new List<CombineInstance>();
   for(int i=0;i<7;i++){var parts=new List<CombineInstance>{new CombineInstance{mesh=art,subMeshIndex=i,transform=Matrix4x4.identity}};parts.AddRange(pieces[i]);var group=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};group.CombineMeshes(parts.ToArray(),true,true);groups.Add(new CombineInstance{mesh=group,transform=Matrix4x4.identity});}
   var result=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.CombineMeshes(groups.ToArray(),false,true);result.RecalculateBounds();art.Clear();art.indexFormat=result.indexFormat;art.vertices=result.vertices;art.normals=result.normals;art.uv=result.uv;art.subMeshCount=7;for(int i=0;i<7;i++)art.SetTriangles(result.GetTriangles(i),i);art.bounds=result.bounds;art.UploadMeshData(false);EditorUtility.SetDirty(art);
   Items();Lighting(transforms);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);var output="06CR authored: "+pieces.Sum(g=>g.Count)+" combined decorative pieces; art="+art.vertexCount+" vertices / "+(art.triangles.Length/3)+" triangles. No new object/renderer/collider. Pickup roots/interaction hit volumes preserved; visual scale/hiding presentation changed.";File.WriteAllText(V+"AuthoringComplete.txt",output);return output;
  }
 }
}
