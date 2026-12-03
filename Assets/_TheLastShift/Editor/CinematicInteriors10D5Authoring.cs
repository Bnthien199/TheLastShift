#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace TheLastShift.EditorArt
{
    // Baked editor-only authored equipment. No runtime behaviour or primitive GameObjects.
    public static class CinematicInteriors10D5Authoring
    {
        const string A="Assets/_TheLastShift/Art/Prompt10D5";
        sealed class Buffer
        {
            public readonly List<Vector3> v=new();public readonly List<Vector3> n=new();
            public readonly List<Vector2> uv=new();public readonly List<int> t=new();
            public void Face(Vector3[] p,Vector3 normal,Rect? tile=null)
            {
                if(Vector3.Dot(Vector3.Cross(p[1]-p[0],p[2]-p[0]),normal)<0)Array.Reverse(p);
                int at=v.Count;
                for(int i=0;i<p.Length;i++)
                {
                    v.Add(p[i]);n.Add(normal.normalized);
                    if(tile.HasValue){var r=tile.Value;uv.Add(new Vector2(i==0||i==3?r.xMin:r.xMax,i<2?r.yMin:r.yMax));}
                    else{var q=p[i];var an=new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));uv.Add((an.z>=an.x&&an.z>=an.y?new Vector2(q.x,q.y):an.x>=an.y?new Vector2(q.z,q.y):new Vector2(q.x,q.z))/2.5f);}
                }
                for(int i=1;i<p.Length-1;i++){t.Add(at);t.Add(at+i);t.Add(at+i+1);}
            }
        }
        sealed class Assembly
        {
            public readonly GameObject root;readonly Dictionary<Material,Buffer> buffers=new();
            public Assembly(string name,Transform parent){root=new GameObject(name);root.transform.SetParent(parent,false);}
            Buffer B(Material m){if(!buffers.TryGetValue(m,out var b))buffers.Add(m,b=new Buffer());return b;}
            public void Face(Material m,Vector3[] p,Vector3 n,Rect? uv=null)=>B(m).Face(p,n,uv);
            public void Bevel(Vector3 center,Vector3 size,float bevel,Material m)
            {
                var h=size*.5f;float b=Mathf.Min(bevel,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.8f);
                Vector3[] axis={Vector3.right,Vector3.up,Vector3.forward};
                for(int a=0;a<3;a++)for(int sign=-1;sign<=1;sign+=2)
                {
                    int u=(a+1)%3,w=(a+2)%3;var p=new Vector3[4];int i=0;
                    foreach(var pair in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)})p[i++]=center+axis[a]*h[a]*sign+axis[u]*(h[u]-b)*pair.x+axis[w]*(h[w]-b)*pair.y;
                    Face(m,p,axis[a]*sign);
                }
                for(int a=0;a<3;a++)for(int u=a+1;u<3;u++)for(int sa=-1;sa<=1;sa+=2)for(int su=-1;su<=1;su+=2)
                {
                    int w=3-a-u;var p=new Vector3[4];
                    p[0]=center+axis[a]*h[a]*sa+axis[u]*(h[u]-b)*su-axis[w]*(h[w]-b);
                    p[1]=center+axis[a]*(h[a]-b)*sa+axis[u]*h[u]*su-axis[w]*(h[w]-b);
                    p[2]=p[1]+axis[w]*2*(h[w]-b);p[3]=p[0]+axis[w]*2*(h[w]-b);
                    Face(m,p,(axis[a]*sa+axis[u]*su).normalized);
                }
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                {
                    var sign=new Vector3(x,y,z);var inside=Vector3.Scale(h-Vector3.one*b,sign);
                    Face(m,new[]{center+inside+Vector3.right*b*x,center+inside+Vector3.up*b*y,center+inside+Vector3.forward*b*z},sign.normalized);
                }
            }
            public void Cylinder(Vector3 from,Vector3 to,float radius,Material m,int sides=16)
            {
                var axis=(to-from).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;var w=Vector3.Cross(axis,u);var a=new Vector3[sides];var b=new Vector3[sides];
                for(int i=0;i<sides;i++){float angle=i*Mathf.PI*2/sides;var q=(u*Mathf.Cos(angle)+w*Mathf.Sin(angle))*radius;a[i]=from+q;b[i]=to+q;}
                for(int i=0;i<sides;i++){int j=(i+1)%sides;Face(m,new[]{a[i],a[j],b[j],b[i]},((a[i]+a[j])*.5f-from).normalized);}
                Face(m,a,-axis);Face(m,b,axis);
            }
            public void Cable(Vector3[] points,float radius,Material m)
            {
                var path=new List<Vector3>();
                for(int i=0;i<points.Length-1;i++)for(int n=0;n<8;n++)
                {
                    float t=n/8f,t2=t*t,t3=t2*t;var p0=points[Mathf.Max(0,i-1)];var p1=points[i];var p2=points[i+1];var p3=points[Mathf.Min(points.Length-1,i+2)];
                    path.Add(.5f*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t2+(-p0+3*p1-3*p2+p3)*t3));
                }
                path.Add(points[^1]);for(int i=0;i<path.Count-1;i++)Cylinder(path[i],path[i+1],radius,m,8);
            }
            public void Solid(string name,Vector3 center,Vector3 size)
            {
                var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.position=center;go.AddComponent<BoxCollider>().size=size;
            }
            public void Bake()
            {
                foreach(var kv in buffers)
                {
                    var b=kv.Value;var mesh=new Mesh{name=root.name+"_"+kv.Key.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(b.v);mesh.SetNormals(b.n);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.t,0);mesh.RecalculateBounds();mesh.RecalculateTangents();
                    AssetDatabase.CreateAsset(mesh,A+"/Meshes/"+mesh.name+".asset");var go=new GameObject(kv.Key.name);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=kv.Key;GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
                }
            }
        }
        static Material enamel,metal,rubber,display,dial;
        static Material Simple(string name,Color color,float metallic,float smooth)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smooth);AssetDatabase.CreateAsset(m,A+"/Materials/"+name+".mat");return m;
        }
        static GameObject TV(Assembly a,Vector3 basePosition,float yaw,float scale,int channel)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TheLastShift/Art/Prompt10D4/Prefabs/television_02.prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name="CRT_Channel_"+channel;go.transform.SetParent(a.root.transform,false);go.transform.position=basePosition;go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=Vector3.one*scale;
            // Shallow curved raster sits within the CRT glass, never substitutes for its housing.
            var rot=go.transform.rotation;
            for(int i=0;i<8;i++)
            {
                float x0=Mathf.Lerp(-.143f,.143f,i/8f),x1=Mathf.Lerp(-.143f,.143f,(i+1)/8f);
                float z0=.182f-.006f*(x0/.143f)*(x0/.143f),z1=.182f-.006f*(x1/.143f)*(x1/.143f);
                var p=new[]{new Vector3(x0,.146f,z0),new Vector3(x1,.146f,z1),new Vector3(x1,.359f,z1),new Vector3(x0,.359f,z0)}.Select(v=>basePosition+rot*v*scale).ToArray();
                a.Face(display,p,rot*Vector3.forward,new Rect((channel%3+i/8f)/3f,0,1/24f,1));
            }
            return go;
        }
        static void Gauge(Assembly a,Vector3 p,float r,float angle)
        {
            a.Cylinder(p+Vector3.forward*.025f,p-Vector3.forward*.022f,r,metal,24);a.Cylinder(p-Vector3.forward*.023f,p-Vector3.forward*.027f,r*.81f,dial,24);
            for(int i=0;i<11;i++){float t=(i*24+150)*Mathf.Deg2Rad;var n=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);a.Cylinder(p+n*r*.64f-Vector3.forward*.03f,p+n*r*.74f-Vector3.forward*.03f,.004f,rubber,6);}
            var d=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*r*.63f;a.Cylinder(p-Vector3.forward*.036f,p+d-Vector3.forward*.036f,.006f,rubber,8);
        }
        public static string Build()
        {
            if(Application.isPlaying||GameObject.Find("D5_CinematicInteriors")!=null)throw new InvalidOperationException("Edit mode / once only");
            foreach(var d in new[]{"Meshes","Materials"})System.IO.Directory.CreateDirectory(A+"/"+d);
            AssetDatabase.Refresh();
            foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{A+"/Textures"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.maxTextureSize=1024;if(path.Contains("nor_gl")){imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;}else if(path.Contains("_arm_")||path.Contains("_MetalSmooth")||path.Contains("_AO"))imp.sRGBTexture=false;imp.SaveAndReimport();
            }
            enamel=Simple("Scuffed_Enamel",new Color(.88f,.94f,.9f),1,1);enamel.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"/Textures/blue_metal_plate_diff_1k.jpg"));enamel.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"/Textures/blue_metal_plate_nor_gl_1k.jpg"));enamel.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"/Textures/Enamel_MetalSmooth.png"));enamel.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"/Textures/Enamel_AO.png"));foreach(var k in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP"})enamel.EnableKeyword(k);
            dial=Simple("Ceramic_DialFace",new Color(.68f,.7f,.61f),0,.24f);metal=Simple("Machined_Hardware",new Color(.4f,.44f,.42f),.8f,.38f);rubber=Simple("Cable_Rubber",new Color(.035f,.046f,.042f),0,.17f);display=Simple("Static_Instrument_Readouts",Color.white,0,.38f);display.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"/Textures/InstrumentReadouts.png"));
            var root=new GameObject("D5_CinematicInteriors");var lab=new Assembly("301_AnalysisGantry",root.transform);
            // Hollow sheet-metal chassis, removable instrument bays and mechanically distinct face parts.
            lab.Bevel(new Vector3(-5,10.35f,8.345f),new Vector3(4.8f,1.1f,.07f),.025f,enamel);
            foreach(float y in new[]{9.845f,10.855f})lab.Bevel(new Vector3(-5,y,8.135f),new Vector3(4.8f,.09f,.49f),.022f,enamel);
            foreach(float x in new[]{-7.355f,-5.80f,-4.20f,-2.645f})lab.Bevel(new Vector3(x,10.35f,8.135f),new Vector3(.09f,.94f,.49f),.02f,metal);
            foreach(float x in new[]{-6.58f,-5,-3.42f})lab.Bevel(new Vector3(x,10.35f,8.20f),new Vector3(1.43f,.9f,.11f),.035f,enamel);
            TV(lab,new Vector3(-5.32f,9.98f,8.14f),180,1.1f,0);TV(lab,new Vector3(-4.68f,9.98f,8.14f),180,1.1f,1);
            Gauge(lab,new Vector3(-6.9f,10.42f,8.13f),.18f,1.4f);Gauge(lab,new Vector3(-6.35f,10.42f,8.13f),.13f,2.2f);
            for(int i=0;i<5;i++){float x=-7.05f+i*.22f;lab.Cylinder(new Vector3(x,10.05f,8.14f),new Vector3(x,10.05f,8.04f),.037f,metal,12);lab.Bevel(new Vector3(x,10.05f,8.015f),new Vector3(.012f,.055f,.025f),.004f,rubber);}
            for(int row=0;row<3;row++)for(int col=0;col<4;col++)lab.Cylinder(new Vector3(-3.95f+col*.31f,10.1f+row*.21f,8.14f),new Vector3(-3.95f+col*.31f,10.1f+row*.21f,8.04f),.043f,col==3?metal:rubber,12);
            foreach(float x in new[]{-7.28f,-5.72f,-4.12f,-2.72f})foreach(float y in new[]{9.93f,10.77f})lab.Cylinder(new Vector3(x,y,7.95f),new Vector3(x,y,7.925f),.018f,metal,6);
            lab.Solid("HighWallAnalysisChassis",new Vector3(-5,10.35f,8.14f),new Vector3(4.8f,1.1f,.49f));
            lab.Bevel(new Vector3(-5,11.08f,6.85f),new Vector3(.15f,.14f,2.6f),.025f,metal);lab.Bevel(new Vector3(-5,11.25f,5.6f),new Vector3(.44f,.27f,.38f),.035f,enamel);
            lab.Bevel(new Vector3(-5,10.55f,5.6f),new Vector3(.96f,.42f,.52f),.065f,enamel);
            lab.Cylinder(new Vector3(-5,10.99f,5.6f),new Vector3(-5,10.76f,5.6f),.06f,metal,16);
            Gauge(lab,new Vector3(-5,10.55f,5.32f),.12f,1.5f);foreach(float x in new[]{-5.2f,-4.8f}){lab.Cylinder(new Vector3(x,10.35f,5.6f),new Vector3(x,10.28f,5.6f),.10f,metal,20);lab.Cylinder(new Vector3(x,10.279f,5.6f),new Vector3(x,10.27f,5.6f),.072f,rubber,20);}lab.Solid("SuspendedAnalysisHead",new Vector3(-5,10.515f,5.58f),new Vector3(.96f,.5f,.64f));lab.Solid("GantrySupport",new Vector3(-5,11.1f,6.85f),new Vector3(.44f,.45f,2.6f));
            foreach(float x in new[]{-5.28f,-4.72f})lab.Cable(new[]{new Vector3(x,10.34f,5.65f),new Vector3(x,10.05f,5.73f),new Vector3(x+.04f,9.7f,5.7f),new Vector3(x,9.3f,5.7f),new Vector3(x,8.9f,5.65f)},.016f,rubber);
            lab.Cable(new[]{new Vector3(-3.4f,10.9f,8.1f),new Vector3(-3.4f,11.15f,8.05f),new Vector3(-5,11.2f,8.05f),new Vector3(-5,11.15f,5.6f)},.025f,rubber);
            lab.Bake();
            var observation=new Assembly("302_ObservationBridge",root.transform);
            // Perimeter frame lies entirely inside the already solid observation pane collider.
            foreach(float y in new[]{9.145f,10.455f})observation.Bevel(new Vector3(6,y,5),new Vector3(.026f,.09f,4),.007f,metal);
            foreach(float z in new[]{3.045f,6.955f})observation.Bevel(new Vector3(6,9.8f,z),new Vector3(.026f,1.31f,.09f),.007f,metal);
            observation.Bevel(new Vector3(5.8f,10.55f,5),new Vector3(.34f,.10f,3.48f),.023f,metal);
            for(int i=0;i<3;i++)
            {
                float z=3.85f+i*1.15f;TV(observation,new Vector3(5.72f,10.6f,z),270,1.5f,i);
                observation.Bevel(new Vector3(5.9f,10.85f,z),new Vector3(.17f,.56f,.11f),.02f,enamel);
                observation.Solid("High_CRT_"+i,new Vector3(5.72f,10.91f,z),new Vector3(.53f,.62f,.61f));
            }
            observation.Bevel(new Vector3(5.99f,10.93f,5),new Vector3(.08f,.78f,3.6f),.025f,enamel);observation.Bevel(new Vector3(5.75f,11.36f,5),new Vector3(.50f,.10f,3.8f),.025f,enamel);foreach(float z in new[]{3.15f,6.85f})observation.Bevel(new Vector3(5.75f,10.98f,z),new Vector3(.50f,.66f,.1f),.025f,metal);observation.Solid("HighRackFrame",new Vector3(5.75f,10.98f,5),new Vector3(.50f,.86f,3.8f));
            observation.Solid("High_MonitorRail",new Vector3(5.8f,10.55f,5),new Vector3(.34f,.10f,3.48f));
            foreach(float z in new[]{3.055f,6.945f})observation.Cable(new[]{new Vector3(6,10.44f,z),new Vector3(6,10,z),new Vector3(6,9.55f,z),new Vector3(6,9.16f,z)},.009f,rubber);
            observation.Bake();
            // Remove obsolete wall graphics only, preserving desk paper and every gameplay root.
            TrimGraphic("D3_301_Research",p=>p.z<7);TrimGraphic("D3_302_Observation",p=>p.y<9.6f);
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            return "301/302 authored, production lights unchanged";
        }
        public static string Rebuild()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Edit mode only");
            foreach(var n in new[]{"D3_301_Research","D3_302_Observation"})GameObject.Find(n).GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10D3/"+n+".asset");
            var root=GameObject.Find("D5_CinematicInteriors");if(root!=null)Object.DestroyImmediate(root);
            AssetDatabase.DeleteAsset(A+"/Meshes");AssetDatabase.DeleteAsset(A+"/Materials");
            return Build();
        }
        public static string BuildControl()
        {
            enamel=AssetDatabase.LoadAssetAtPath<Material>(A+"/Materials/Scuffed_Enamel.mat");metal=AssetDatabase.LoadAssetAtPath<Material>(A+"/Materials/Machined_Hardware.mat");rubber=AssetDatabase.LoadAssetAtPath<Material>(A+"/Materials/Cable_Rubber.mat");display=AssetDatabase.LoadAssetAtPath<Material>(A+"/Materials/Static_Instrument_Readouts.mat");dial=AssetDatabase.LoadAssetAtPath<Material>(A+"/Materials/Ceramic_DialFace.mat");
            var root=GameObject.Find("D5_CinematicInteriors");if(root.transform.Find("204_PowerInstrumentation")!=null)throw new InvalidOperationException("Already built 204");
            var a=new Assembly("204_PowerInstrumentation",root.transform);
            foreach(float x in new[]{13.5f,15.5f,17.5f})
            {
                GameObject.Find("ControlWallMonitor_"+x.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)).GetComponent<MeshRenderer>().enabled=false;
                TV(a,new Vector3(x,6.08f,13.28f),180,1.6f,(int)(x-13.5f));
                a.Bevel(new Vector3(x,6.43f,13.55f),new Vector3(.84f,.83f,.27f),.045f,enamel);
                a.Solid("WallCRT_"+x,new Vector3(x,6.43f,13.35f),new Vector3(.85f,.84f,.67f));
            }
            a.Bevel(new Vector3(15.5f,6.9f,13.57f),new Vector3(5.3f,.10f,.18f),.025f,metal);
            for(int i=0;i<3;i++)
            {
                float x=13.95f+i*1.55f;a.Bevel(new Vector3(x,4.49f,11.41f),new Vector3(1.47f,.72f,.08f),.025f,enamel);
                a.Bevel(new Vector3(x,4.49f,11.36f),new Vector3(1.24f,.55f,.025f),.008f,metal);
                if(i==1){Gauge(a,new Vector3(x-.25f,4.52f,11.33f),.14f,1.7f);Gauge(a,new Vector3(x+.25f,4.52f,11.33f),.14f,2.4f);}
                else for(int n=0;n<8;n++)a.Bevel(new Vector3(x,4.28f+n*.056f,11.33f),new Vector3(.9f,.014f,.035f),.004f,rubber);
                foreach(float sx in new[]{-.65f,.65f})foreach(float sy in new[]{-.28f,.28f})a.Cylinder(new Vector3(x+sx,4.49f+sy,11.365f),new Vector3(x+sx,4.49f+sy,11.34f),.014f,metal,6);
            }
            a.Solid("ConsoleServiceFascia",new Vector3(15.5f,4.49f,11.4f),new Vector3(4.7f,.76f,.19f));
            foreach(float x in new[]{12.9f,18.1f})a.Cable(new[]{new Vector3(x,6.9f,13.58f),new Vector3(x,6.5f,13.58f),new Vector3(x,6.0f,13.58f),new Vector3(x,5.4f,13.58f)},.026f,rubber);
            GameObject.Find("D3_204_Control").GetComponent<MeshRenderer>().enabled=false;
            a.Bake();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return "204 wall equipment and solid console fascia built";
        }
        static void TrimGraphic(string name,Func<Vector3,bool> keep)
        {
            var go=GameObject.Find(name);var mf=go.GetComponent<MeshFilter>();var src=mf.sharedMesh;var t=src.triangles;var v=src.vertices;var kept=new List<int>();for(int i=0;i<t.Length;i+=3)if(keep(go.transform.TransformPoint(v[t[i]]))&&keep(go.transform.TransformPoint(v[t[i+1]]))&&keep(go.transform.TransformPoint(v[t[i+2]]))){kept.Add(t[i]);kept.Add(t[i+1]);kept.Add(t[i+2]);}var clone=Object.Instantiate(src);clone.name=name+"_D5Trim";clone.triangles=kept.ToArray();AssetDatabase.CreateAsset(clone,A+"/Meshes/"+clone.name+".asset");mf.sharedMesh=clone;
        }
    }
}
#endif
