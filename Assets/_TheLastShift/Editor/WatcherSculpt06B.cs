using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace TheLastShift.Editor
{
 // Incremental presentation-only authoring. Updates assets in place, preserving GUIDs.
 public static class WatcherSculpt06B
 {
  const string Root="Assets/_TheLastShift/Art/Prompt06B/";
  static readonly List<Vector3> vertices=new List<Vector3>();
  static readonly List<Vector2> uv=new List<Vector2>();
  static readonly List<int> triangles=new List<int>();
  struct Ring
  {
   public Vector3 p; public float x,z;
   public Ring(float px,float y,float pz,float rx,float rz){p=new Vector3(px,y,pz);x=rx;z=rz;}
  }
  static Vector3 Spline(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
  {return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);}
  // Rings ascend in Y. Smooth path/radii eliminate the cylindrical elbow joints of the old model.
  static void Loft(Ring[] nodes,int sides,int steps,bool skin,float folds,float seed,bool hem=false)
  {
   int start=vertices.Count;int rows=(nodes.Length-1)*steps+1;
   for(int j=0;j<rows;j++)
   {
    float time=(float)j/(rows-1)*(nodes.Length-1);int k=Mathf.Min((int)time,nodes.Length-2);float t=time-k;
    Ring a=nodes[Mathf.Max(0,k-1)],b=nodes[k],c=nodes[k+1],d=nodes[Mathf.Min(nodes.Length-1,k+2)];
    Vector3 center=Spline(a.p,b.p,c.p,d.p,t);
    Vector3 size=Spline(new Vector3(a.x,a.z,0),new Vector3(b.x,b.z,0),new Vector3(c.x,c.z,0),new Vector3(d.x,d.z,0),t);
    for(int i=0;i<=sides;i++)
    {
     float angle=(float)i/sides*Mathf.PI*2;
     float pleat=1+folds*(.55f*Mathf.Sin(angle*9+seed+center.y*1.6f)+.3f*Mathf.Sin(angle*17+seed*.7f-center.y*3));
     float asym=.006f*Mathf.Sin(angle*3+center.y*7+seed);
     Vector3 v=center+new Vector3(Mathf.Cos(angle)*Mathf.Max(.001f,size.x)*pleat,0,Mathf.Sin(angle)*Mathf.Max(.001f,size.y)*pleat);
     if(hem)v.y+=Mathf.Exp(-j*.45f)*(.018f*Mathf.Sin(angle*7+seed)+.008f*Mathf.Cos(angle*13));
     v.z+=asym*(skin?.3f:1f);
     vertices.Add(v);uv.Add(new Vector2((float)i/sides,skin?.54f+.42f*(float)j/(rows-1):.02f+.44f*(float)j/(rows-1)));
    }
   }
   for(int j=0;j<rows-1;j++)for(int i=0;i<sides;i++)
   {int a=start+j*(sides+1)+i,b=a+1,c=a+sides+1,d=c+1;triangles.AddRange(new[]{a,c,b,b,c,d});}
   // End caps are inset and hidden inside adjoining surfaces where possible.
   for(int end=0;end<2;end++)
   {
    int ring=start+end*(rows-1)*(sides+1),mid=vertices.Count;Vector3 center=Vector3.zero;
    for(int i=0;i<sides;i++)center+=vertices[ring+i];center/=sides;vertices.Add(center);uv.Add(new Vector2(.5f,skin?.75f:.25f));
    for(int i=0;i<sides;i++)triangles.AddRange(end==0?new[]{mid,ring+i,ring+i+1}:new[]{mid,ring+i+1,ring+i});
   }
  }
  static Ring R(float x,float y,float z,float rx,float rz){return new Ring(x,y,z,rx,rz);}
  static void Gown()
  {
   Loft(new[]{R(-.015f,.53f,.035f,.255f,.135f),R(-.01f,.68f,.035f,.27f,.14f),R(-.01f,.91f,.065f,.238f,.135f),R(0,1.15f,.09f,.205f,.12f),R(-.01f,1.39f,.12f,.22f,.135f),R(-.025f,1.58f,.155f,.275f,.15f),R(-.035f,1.68f,.17f,.27f,.125f),R(-.045f,1.755f,.195f,.115f,.085f)},48,6,false,.12f,1,true);
   // Raised front placket, broken seam and collar; same material atlas and mesh.
   Loft(new[]{R(-.04f,.62f,.174f,.011f,.004f),R(-.025f,1.02f,.214f,.009f,.004f),R(-.01f,1.4f,.253f,.009f,.004f),R(-.04f,1.71f,.287f,.014f,.006f)},10,5,false,.1f,4);
   Loft(new[]{R(-.05f,1.69f,.2f,.1f,.08f),R(-.055f,1.75f,.21f,.084f,.071f),R(-.06f,1.78f,.215f,.071f,.063f)},32,4,false,.12f,7);
  }
  static void Head()
  {
   Loft(new[]{R(-.05f,1.72f,.2f,.058f,.055f),R(-.07f,1.8f,.225f,.047f,.05f),R(-.1f,1.9f,.27f,.045f,.054f),R(-.09f,1.98f,.29f,.055f,.06f)},32,5,true,.035f,2);
   // Small slumped head. No eyes, mouth or arbitrary portrait likeness.
   Loft(new[]{R(-.08f,1.9f,.318f,.022f,.03f),R(-.09f,1.94f,.331f,.067f,.07f),R(-.1f,2.015f,.322f,.093f,.102f),R(-.105f,2.095f,.292f,.1f,.099f),R(-.1f,2.16f,.263f,.074f,.071f),R(-.09f,2.19f,.253f,.012f,.012f)},48,6,true,.04f,5);
  }
  static void Arm(int side)
  {
   float s=side,drop=side<0?-.06f:.025f;
   Loft(new[]{R(s*.342f,.82f+drop,.17f,.052f,.052f),R(s*.36f,1.02f+drop,.145f,.069f,.065f),R(s*.358f,1.16f+drop,.13f,.075f,.073f),R(s*.334f,1.38f+drop,.137f,.074f,.08f),R(s*.285f,1.6f+drop,.165f,.091f,.094f),R(s*.22f,1.68f+drop,.17f,.085f,.087f)},32,5,false,.105f,side+3,true);
   Loft(new[]{R(s*.32f,.42f+drop,.265f,.028f,.034f),R(s*.338f,.58f+drop,.235f,.037f,.041f),R(s*.35f,.74f+drop,.195f,.049f,.048f),R(s*.343f,.91f+drop,.157f,.046f,.046f)},32,6,true,.045f,side+7);
   Loft(new[]{R(s*.319f,.285f+drop,.295f,.04f,.019f),R(s*.321f,.35f+drop,.287f,.048f,.025f),R(s*.32f,.435f+drop,.265f,.032f,.03f),R(s*.32f,.47f+drop,.255f,.027f,.029f)},24,5,true,.035f,side);
   for(int finger=0;finger<4;finger++)
   {
    float x=s*.319f+(finger-1.5f)*.022f,y=.285f+drop;float length=.13f-Mathf.Abs(finger-1.3f)*.022f;
    Loft(new[]{R(x+.008f*s,y-length,.33f,.0035f,.0045f),R(x+.009f*s,y-length*.67f,.328f,.007f,.0075f),R(x+.003f*s,y-length*.3f,.307f,.009f,.008f),R(x,y+.035f,.29f,.0095f,.009f)},12,4,true,.02f,finger);
   }
   Loft(new[]{R(s*.249f,.292f+drop,.343f,.004f,.005f),R(s*.25f,.34f+drop,.325f,.009f,.01f),R(s*.27f,.395f+drop,.28f,.014f,.013f),R(s*.3f,.41f+drop,.27f,.019f,.016f)},16,4,true,.02f,side);
  }
  static void Legs(int side)
  {
   float s=side;
   Loft(new[]{R(s*.115f,.115f,.022f,.041f,.05f),R(s*.12f,.28f,.012f,.043f,.05f),R(s*.125f,.46f,.025f,.062f,.063f),R(s*.103f,.63f,.061f,.07f,.075f)},28,6,false,.065f,side);
   Loft(new[]{R(s*.115f,.025f,.075f,.055f,.13f),R(s*.115f,.055f,.077f,.062f,.15f),R(s*.115f,.105f,.057f,.055f,.13f),R(s*.115f,.15f,.015f,.04f,.057f)},28,4,false,.025f,side);
  }
  static float Height(int x,int y,int n)
  {
   float u=(float)x/n,v=(float)y/n;
   return .5f+.16f*Mathf.Sin(u*512*Mathf.PI)*Mathf.Sin(v*1024*Mathf.PI)+.2f*Mathf.PerlinNoise(u*33,v*51)+.08f*Mathf.Sin(u*90+Mathf.Sin(v*13)*1.1f);
  }
  static void Texture()
  {
   const int n=512;var color=new Texture2D(n,n,TextureFormat.RGB24,false);var normal=new Texture2D(n,n,TextureFormat.RGB24,false);var pixels=new Color[n*n];var normals=new Color[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++)
   {
    float u=(float)x/n,v=(float)y/n;bool skin=v>.5f;
    float broad=Mathf.PerlinNoise(u*7+13,v*11+2),grain=Mathf.PerlinNoise(u*210,v*260);
    float fold=Mathf.Sin(u*91+Mathf.Sin(v*18)*.9f),stain=Mathf.SmoothStep(.3f,.75f,broad);
    float shade=.73f+.2f*grain+.12f*fold-.22f*stain;
    if(!skin)shade-=.13f*Mathf.Exp(-Mathf.Pow((v-.035f)*17,2));
    Color baseColor=skin?new Color(.46f,.49f,.455f):new Color(.32f,.385f,.36f);
    pixels[y*n+x]=baseColor*shade;
    float dx=(Height(x+1,y,n)-Height(x-1,y,n))*(skin?.15f:.65f),dy=(Height(x,y+1,n)-Height(x,y-1,n))*(skin?.15f:.65f);
    Vector3 normalValue=new Vector3(-dx,-dy,1).normalized;normals[y*n+x]=new Color(normalValue.x*.5f+.5f,normalValue.y*.5f+.5f,normalValue.z*.5f+.5f);
   }
   color.SetPixels(pixels);color.Apply();normal.SetPixels(normals);normal.Apply();
   string a=Root+"Textures/WatcherSurface.png",b=Root+"Textures/WatcherSurface_Normal.png";
   File.WriteAllBytes(a,color.EncodeToPNG());File.WriteAllBytes(b,normal.EncodeToPNG());UnityEngine.Object.DestroyImmediate(color);UnityEngine.Object.DestroyImmediate(normal);
   AssetDatabase.ImportAsset(a);AssetDatabase.ImportAsset(b);
   var importer=(TextureImporter)AssetImporter.GetAtPath(b);importer.textureType=TextureImporterType.NormalMap;importer.convertToNormalmap=false;importer.SaveAndReimport();
   var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Watcher_Fabric.mat");material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(a));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(b));material.EnableKeyword("_NORMALMAP");material.SetFloat("_BumpScale",.55f);material.SetColor("_BaseColor",new Color(.65f,.68f,.66f));material.SetFloat("_Smoothness",.16f);material.SetFloat("_Metallic",0);EditorUtility.SetDirty(material);
  }
  public static string Build()
  {
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before authoring.");
   vertices.Clear();uv.Clear();triangles.Clear();Gown();Head();Arm(-1);Arm(1);Legs(-1);Legs(1);
   var mesh=new Mesh{name="WatcherPresentation",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
   // Average the duplicate ring-seam normals to remove a visible vertical lighting seam.
   var normals=mesh.normals;var sums=new Dictionary<Vector3,Vector3>();for(int i=0;i<vertices.Count;i++){var p=vertices[i];if(sums.ContainsKey(p))sums[p]+=normals[i];else sums[p]=normals[i];}for(int i=0;i<vertices.Count;i++)normals[i]=sums[vertices[i]].normalized;mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
   var asset=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Meshes/WatcherPresentation.asset");if(asset==null)throw new InvalidOperationException("Expected existing presentation mesh.");asset.Clear();asset.indexFormat=mesh.indexFormat;asset.vertices=mesh.vertices;asset.uv=mesh.uv;asset.normals=mesh.normals;asset.tangents=mesh.tangents;asset.triangles=mesh.triangles;asset.bounds=mesh.bounds;asset.UploadMeshData(false);EditorUtility.SetDirty(asset);UnityEngine.Object.DestroyImmediate(mesh);Texture();AssetDatabase.SaveAssets();
   return "Watcher refinement: "+asset.vertexCount+" vertices / "+(asset.triangles.Length/3)+" triangles; "+asset.bounds+". No GameObject/component/physics/AI changes.";
  }
 }
}
