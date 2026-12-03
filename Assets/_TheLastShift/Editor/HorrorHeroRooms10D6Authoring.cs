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
    public static class HorrorHeroRooms10D6Authoring
    {
        const string A="Assets/_TheLastShift/Art/Prompt10D6";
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
                for(int i=0;i<points.Length-1;i++)for(int n=0;n<5;n++)
                {
                    float t=n/5f,t2=t*t,t3=t2*t;var p0=points[Mathf.Max(0,i-1)];var p1=points[i];var p2=points[i+1];var p3=points[Mathf.Min(points.Length-1,i+2)];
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
        static Material CreateMaterial(string name, Material source, Color tint, float smoothness)
        {
            string path = A+"/Materials/"+name+".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material == null)
            {
                material = new Material(source) { name = name };
                AssetDatabase.CreateAsset(material,path);
            }
            else material.CopyPropertiesFromMaterial(source);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Texture(string file, TextureImporterType type, bool srgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            if(importer == null)
            {
                AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
                importer = (TextureImporter)AssetImporter.GetAtPath(file);
            }
            if (importer == null) throw new InvalidOperationException("Missing texture "+file);
            if (importer.textureType != type || importer.sRGBTexture != srgb || importer.maxTextureSize != 1024)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        }

        static Material Pbr(string name, string folder, string stem, string arm, Material template)
        {
            var m = CreateMaterial(name, template, Color.white, .72f);
            string p = A+"/Imported/"+folder+"/";
            m.SetTexture("_BaseMap", Texture(p+stem+"_diff_1k.jpg",TextureImporterType.Default,true));
            m.SetTexture("_BumpMap", Texture(p+stem+"_nor_gl_1k.png",TextureImporterType.NormalMap,false));
            m.SetTexture("_MetallicGlossMap", Texture(p+arm+"_MetalSmooth.png",TextureImporterType.Default,false));
            m.SetTexture("_OcclusionMap", Texture(p+arm+"_AO.png",TextureImporterType.Default,false));
            m.SetFloat("_Metallic", 1);
            m.SetFloat("_BumpScale", .85f);
            m.SetFloat("_OcclusionStrength", .75f);
            m.SetFloat("_SmoothnessTextureChannel", 0);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject PlaceMedicalBox(Assembly a, Material m)
        {
            const string file = A+"/Imported/MedicalBox/medical_box_1k.fbx";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, a.root.transform);
            model.name = "MedicalBox_PolyHaven";
            model.transform.SetPositionAndRotation(new Vector3(-8.08f,5.05f,11.00f),Quaternion.Euler(0,153,0));
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = m;
            var r = model.GetComponentsInChildren<Renderer>();
            var bounds = r[0].bounds;
            foreach(var x in r.Skip(1)) bounds.Encapsulate(x.bounds);
            model.transform.position += Vector3.up * (5.035f-bounds.min.y);
            // The cart's collision already owns the footprint. Add a conservative top box
            // for the rigid case, within the cart's horizontal silhouette.
            a.Solid("Solid_MedicalCaseOnCart",new Vector3(-8.08f,5.115f,11.00f),new Vector3(.46f,.16f,.32f));
            return model;
        }

        static void Pipe(Assembly a, string module, Vector3 center, Quaternion rotation, float scale, Material material)
        {
            const string file = A+"/Imported/Pipes/modular_industrial_pipes_01_1k.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            var source = prefab.GetComponentsInChildren<MeshFilter>().Single(x=>x.name.EndsWith(module,StringComparison.Ordinal));
            var go = new GameObject("PolyHaven_"+module);
            go.transform.SetParent(a.root.transform,false);
            go.transform.SetPositionAndRotation(center,rotation);
            go.transform.localScale = Vector3.one*(100*scale);
            go.transform.position -= go.transform.TransformVector(source.sharedMesh.bounds.center);
            go.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
        }

        static void Fastener(Assembly a, Vector3 face, Vector3 outward, Material metal)
        {
            a.Cylinder(face,face+outward*.018f,.018f,metal,6);
        }

        static void Dial(Assembly a, Vector3 face, Vector3 outwards, Material dial, Material hardware, Material needle, float size)
        {
            Vector3 horizontal = Vector3.Cross(Vector3.up,outwards);
            a.Cylinder(face,face+outwards*.045f,size,hardware,24);
            a.Cylinder(face+outwards*.045f,face+outwards*.049f,size*.82f,dial,24);
            var front=face+outwards*.053f;
            for(int tick=0;tick<9;tick++)
            {
                float angle=(tick-4)*.55f;
                var d=Vector3.up*Mathf.Cos(angle)+horizontal*Mathf.Sin(angle);
                a.Cylinder(front+d*size*.66f,front+d*size*.74f,.0045f,hardware,5);
            }
            a.Cylinder(front,front+(Vector3.up*.39f+horizontal*.48f)*size,.0065f,needle,6);
        }

        static void Operating(Transform parent, Material enamel, Material steel, Material black, Material ivory, Material rust, Material pipe1, Material pipe2, Material box)
        {
            var a = new Assembly("202_OperatingServices",parent);
            Vector3 n = Vector3.back;
            // The original table, lamp, electrical fixture and escape aisle remain in place.
            // The services dock faces the operating table. Its footprint is confined to the rear wall.
            a.Bevel(new Vector3(-6.1f,5.77f,13.66f),new Vector3(5.50f,1.67f,.17f),.08f,steel);
            a.Solid("Solid_SurgicalServicesDock",new Vector3(-6.1f,5.77f,13.55f),new Vector3(5.49f,1.65f,.38f));
            for(int i=0;i<4;i++)
            {
                float x = -8.17f+i*1.38f;
                a.Bevel(new Vector3(x,5.91f,13.55f),new Vector3(1.29f,1.22f,.14f),.055f,enamel);
                foreach(float dx in new[]{-.55f,.55f})
                    foreach(float dy in new[]{-.52f,.52f})
                        Fastener(a,new Vector3(x+dx,5.91f+dy,13.47f),n,steel);
                a.Bevel(new Vector3(x,5.48f,13.45f),new Vector3(1.04f,.19f,.09f),.028f,black);
                for (int port=0;port<4;port++)
                {
                    var p = new Vector3(x-.36f+port*.24f,5.48f,13.397f);
                    a.Cylinder(p,p+n*.039f,.052f,port%3==1?rust:steel,12);
                    a.Cylinder(p+n*.038f,p+n*.042f,.024f,black,12);
                }
                if(i!=3)
                    Dial(a,new Vector3(x+.24f,6.13f,13.475f),n,ivory,steel,rust,.155f);
                else
                    for (int row=0;row<6;row++)
                        a.Bevel(new Vector3(x,6.22f-row*.07f,13.453f),new Vector3(.91f,.028f,.036f),.01f,black);
            }
            Pipe(a,"pipe02",new Vector3(-7.45f,6.71f,13.47f),Quaternion.Euler(0,90,0),1.1f,pipe1);
            Pipe(a,"pipe02",new Vector3(-5.07f,6.71f,13.47f),Quaternion.Euler(0,90,0),1.1f,pipe1);
            Pipe(a,"pipe08",new Vector3(-3.71f,6.71f,13.47f),Quaternion.Euler(0,90,0),.84f,pipe2);
            for(int i=0;i<3;i++)
            {
                float x=-8.25f+i*.52f;
                a.Cable(new[]{new Vector3(x,5.46f,13.36f),new Vector3(x-.10f,5.29f,13.27f),new Vector3(x+.10f,5.12f,13.29f),new Vector3(x+.42f,5.30f,13.37f)},.024f,i==1?rust:black);
            }

            // A clear high-mounted transverse support, split away from the production light.
            a.Bevel(new Vector3(-5.53f,7.28f,9.07f),new Vector3(3.65f,.23f,.36f),.047f,enamel);
            a.Solid("Solid_OperatingCeilingRail",new Vector3(-5.53f,7.28f,9.07f),new Vector3(3.65f,.23f,.36f));
            foreach(float x in new[]{-7.13f,-3.93f})
            {
                a.Bevel(new Vector3(x,7.43f,9.08f),new Vector3(.28f,.12f,.42f),.028f,steel);
                a.Cylinder(new Vector3(x,7.30f,9.08f),new Vector3(x,6.71f,9.08f),.083f,steel);
                a.Cylinder(new Vector3(x,6.70f,9.08f),new Vector3(x,6.60f,9.08f),.155f,enamel);
                a.Cylinder(new Vector3(x,6.60f,9.08f),new Vector3(x,6.59f,9.08f),.115f,ivory);
                a.Solid("Solid_CeilingPendant",new Vector3(x,6.95f,9.08f),new Vector3(.29f,.72f,.28f));
            }
            a.Cable(new[]{new Vector3(-7.12f,6.89f,9.08f),new Vector3(-6.83f,6.79f,9.13f),new Vector3(-6.54f,6.81f,9.10f),new Vector3(-6.43f,7.20f,9.10f)},.025f,black);
            a.Cable(new[]{new Vector3(-4.0f,6.89f,9.08f),new Vector3(-4.30f,6.84f,9.14f),new Vector3(-4.55f,6.91f,9.11f),new Vector3(-4.58f,7.22f,9.10f)},.021f,black);
            PlaceMedicalBox(a,box);
            a.Bake();
        }

        static void Experiment(Transform parent, Material enamel, Material steel, Material black, Material ivory, Material rust, Material pipe1, Material pipe2)
        {
            var a=new Assembly("303_ContainmentStation",parent);
            Vector3 n=Vector3.left;
            // Ceiling-supported articulated frame. The bottom of every large solid is above
            // both the verified full strike volume and the standing CharacterController.
            foreach(float z in new[]{5.51f,7.52f})
            {
                a.Bevel(new Vector3(13.06f,10.43f,z),new Vector3(3.49f,.31f,.27f),.06f,enamel);
                a.Solid("Solid_ContainmentCrossRail",new Vector3(13.06f,10.43f,z),new Vector3(3.49f,.31f,.27f));
                a.Bevel(new Vector3(14.68f,10.49f,z),new Vector3(.26f,.59f,.54f),.06f,steel);
                foreach(float x in new[]{11.64f,14.27f})
                {
                    a.Cylinder(new Vector3(x,10.54f,z),new Vector3(x,12.44f,z),.072f,steel);
                    a.Bevel(new Vector3(x,12.44f,z),new Vector3(.42f,.12f,.39f),.038f,enamel);
                    a.Cylinder(new Vector3(x,10.45f,z),new Vector3(x,10.64f,z),.135f,steel);
                }
            }
            foreach(float x in new[]{11.64f,14.27f})
            {
                a.Bevel(new Vector3(x,10.43f,6.52f),new Vector3(.24f,.31f,2.18f),.045f,steel);
                a.Solid("Solid_ContainmentSideRail",new Vector3(x,10.43f,6.52f),new Vector3(.24f,.31f,2.18f));
            }

            a.Bevel(new Vector3(12.64f,10.53f,6.53f),new Vector3(2.04f,.24f,.24f),.053f,steel);
            a.Bevel(new Vector3(12.52f,10.34f,6.44f),new Vector3(.94f,.31f,.67f),.075f,enamel);
            a.Solid("Solid_AssayHead",new Vector3(12.52f,10.34f,6.44f),new Vector3(.94f,.31f,.67f));
            foreach(float z in new[]{6.24f,6.64f})
            {
                a.Cylinder(new Vector3(12.53f,10.29f,z),new Vector3(12.53f,10.105f,z),.139f,steel,20);
                a.Cylinder(new Vector3(12.53f,10.11f,z),new Vector3(12.53f,10.099f,z),.108f,black,20);
                a.Cylinder(new Vector3(12.53f,10.105f,z),new Vector3(12.53f,10.094f,z),.081f,ivory,20);
            }

            a.Bevel(new Vector3(14.74f,10.69f,6.47f),new Vector3(.28f,1.22f,2.32f),.086f,enamel);
            a.Solid("Solid_AssayWallCabinet",new Vector3(14.62f,10.69f,6.47f),new Vector3(.52f,1.22f,2.32f));
            for(int i=0;i<3;i++)
            {
                float z=5.76f+i*.72f;
                a.Bevel(new Vector3(14.55f,10.74f,z),new Vector3(.18f,.94f,.66f),.052f,steel);
                Dial(a,new Vector3(14.44f,10.94f,z),n,ivory,black,rust,.168f);
                for(int row=0;row<4;row++)
                    a.Bevel(new Vector3(14.44f,10.62f-row*.075f,z),new Vector3(.035f,.028f,.48f),.008f,black);
            }

            Pipe(a,"pipe02",new Vector3(14.43f,11.46f,6.45f),Quaternion.identity,1.06f,pipe1);
            Pipe(a,"pipe08",new Vector3(14.37f,11.46f,5.17f),Quaternion.identity,.96f,pipe2);
            Pipe(a,"pipe06",new Vector3(14.47f,11.46f,7.65f),Quaternion.Euler(0,0,90),.82f,pipe2);
            for(int i=0;i<3;i++)
            {
                float d=i*.14f;
                a.Cable(new[]{new Vector3(14.38f,10.74f,6.85f+d),new Vector3(13.75f,10.83f,6.90f+d),new Vector3(13.14f,10.57f,6.72f+d),new Vector3(12.80f,10.47f,6.60f+d)},.025f,i==1?rust:black);
            }
            a.Cable(new[]{new Vector3(14.48f,10.43f,5.59f),new Vector3(14.05f,10.40f,5.59f),new Vector3(13.50f,10.34f,5.60f),new Vector3(13.48f,9.67f,5.62f),new Vector3(13.50f,9.33f,5.72f)},.033f,black);

            // Existing bed collider bounds x=11.91..13.09, z=5.31..7.69, y<=9.10.
            // Surface details share that physical footprint, including the two open jaws.
            foreach(float x in new[]{12.03f,12.97f})
            {
                foreach(float z in new[]{5.92f,7.03f})
                {
                    a.Bevel(new Vector3(x,8.86f,z),new Vector3(.18f,.16f,.24f),.038f,steel);
                    a.Cylinder(new Vector3(x-.079f,8.93f,z),new Vector3(x+.079f,8.93f,z),.063f,steel,14);
                    float direction=x<12.5f?1:-1;
                    a.Cable(new[]{new Vector3(x,8.91f,z),new Vector3(x+direction*.035f,9.011f,z-.10f),new Vector3(x+direction*.15f,9.047f,z-.11f),new Vector3(x+direction*.19f,9.012f,z-.02f)},.032f,(x<12.5f&&z>7)?rust:steel);
                    a.Bevel(new Vector3(x+direction*.124f,9.005f,z+.095f),new Vector3(.14f,.051f,.105f),.024f,black);
                }
            }
            a.Bake();
        }

        static Material LoadMaterial(string path)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null)throw new InvalidOperationException("Missing source material "+path);
            return m;
        }

        public static string Build()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.name!="HospitalLevel"||scene.isDirty||GameObject.Find("D6_HorrorHeroRooms")!=null)
                throw new InvalidOperationException("Open saved 10D.5 HospitalLevel before authoring");
            foreach(string folder in new[]{"Materials","Meshes"})
                if(!AssetDatabase.IsValidFolder(A+"/"+folder))AssetDatabase.CreateFolder(A,folder);
            var template=LoadMaterial("Assets/_TheLastShift/Art/Prompt10B3B/Materials/MedicalEnamel.mat");
            var steel=LoadMaterial("Assets/_TheLastShift/Art/Prompt10B/Materials/RailAndFixtureMetal.mat");
            var black=LoadMaterial("Assets/_TheLastShift/Art/Prompt10D5/Materials/Cable_Rubber.mat");
            var ivory=LoadMaterial("Assets/_TheLastShift/Art/Prompt10B3B/Materials/PaperIvory.mat");
            var enamel=CreateMaterial("D6_AgedClinicalEnamel",template,new Color(.64f,.73f,.67f),.47f);
            var rust=CreateMaterial("D6_OxideControlRed",template,new Color(.36f,.12f,.062f),.29f);
            var box=Pbr("D6_MedicalBox","MedicalBox","medical_box","arm",template);
            var pipe1=Pbr("D6_IndustrialPipe01","Pipes","modular_industrial_pipes_01_group01","group01_arm",template);
            var pipe2=Pbr("D6_IndustrialPipe02","Pipes","modular_industrial_pipes_01_group02","group02_arm",template);
            var geometryType=typeof(TheLastShift.Navigation.Subject017VerifiedRoutes);
            int[] before=(int[])geometryType.GetMethod("CaptureGeometry").Invoke(null,null);
            var root=new GameObject("D6_HorrorHeroRooms");
            Operating(root.transform,enamel,steel,black,ivory,rust,pipe1,pipe2,box);
            Experiment(root.transform,enamel,steel,black,ivory,rust,pipe1,pipe2);
            Physics.SyncTransforms();
            int[] after=(int[])geometryType.GetMethod("CaptureGeometry").Invoke(null,null);
            if(!before.SequenceEqual(after))throw new InvalidOperationException("New solids change verified navigation geometry");
            var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var colliders=root.GetComponentsInChildren<Collider>();
            if(colliders.Any(c=>lights.Any(l=>c.bounds.Contains(l.transform.position))))
                throw new InvalidOperationException("A new solid contains a production light");
            var experiment=root.transform.Find("303_ContainmentStation");
            if(experiment.GetComponentsInChildren<Collider>().Any(c=>c.bounds.min.y<10.0f))
                throw new InvalidOperationException("A 303 solid drops below y=10.0");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Save failed");
            return "202 and 303 saved with "+colliders.Length+" new BoxColliders, "+lights.Length+" lights and unchanged Floor 3 planner geometry";
        }
    }
}
#endif
