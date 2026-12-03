using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLastShift.Editor
{
    public static partial class HospitalGreyboxBuilder
    {
        public const string ScenePath = "Assets/_TheLastShift/Scenes/HospitalLevel.unity";
        public const string AssetRoot = "Assets/_TheLastShift/";
        public const string Owner = "Ownership_Prompt02_Generator";
        public sealed class Room
        {
            public int id, floor; public string name; public float x0,x1,z0,z1,door;
            public float elevation => floor == 1 ? 0f : 4f;
            public Room(int id,int floor,string name,float x0,float x1,float z0,float z1,float door)
            {this.id=id;this.floor=floor;this.name=name;this.x0=x0;this.x1=x1;this.z0=z0;this.z1=z1;this.door=door;}
        }
        public static readonly Room[] Rooms = {
            new Room(101,1,"Reception",-26,-12,-15,7,0),
            new Room(102,1,"Security",-11,-1,2.5f,12,-6),
            new Room(103,1,"Archive",1,11,2.5f,12,6),
            new Room(104,1,"Engineering",13,23,2.5f,12,18),
            new Room(105,1,"OldWard",24,30,-12,2.5f,27),
            new Room(201,2,"PatientWard",-20,-11,2.5f,14,-15.5f),
            new Room(202,2,"Operating",-10,-1,2.5f,14,-5.5f),
            new Room(203,2,"Laboratory",1,10,2.5f,14,5.5f),
            new Room(204,2,"Control",11,20,2.5f,14,15.5f),
            new Room(205,2,"Isolation",21,30,2.5f,16,25.5f)
        };
        public static readonly string[] RequiredMarkers = {
            "FlashlightPickup_101","SecurityKeycard_102","Fuse01_103","Fuse02_104",
            "Generator_104","FuseBox_104","NarrativeNote_105","PlayerSpawn_101","FinalExit_101",
            "PatientRecord_201","MonsterReveal_202","Keypad_203","ControlConsole_204","AudioLog_204",
            "IsolationUnlock_204","EscapeKey_205","Photograph017_205","FinalChaseTrigger_205",
            "Patrol_01","Patrol_02","Patrol_03","Patrol_04"
        };
        static readonly Dictionary<string,Material> Materials = new Dictionary<string,Material>();
        static GameObject unit;
        static Font font;
        static Transform gameplay;
        static Transform Group(Transform p,string name)
        {var g=new GameObject(name); if(p!=null)g.transform.SetParent(p,false);return g.transform;}
        public static void Folder(string path)
        {
            var current="Assets"; foreach(var segment in path.Substring(7).Split('/'))
            {var next=current+"/"+segment;if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,segment);current=next;}
        }
        static Material Mat(string name,Color color)
        {
            if(Materials.TryGetValue(name,out var cached)&&cached!=null)return cached;
            string path=AssetRoot+"Materials/Greybox/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;AssetDatabase.CreateAsset(m,path);}
            Materials[name]=m;return m;
        }
        static void PrepareAssets()
        {
            Folder(AssetRoot+"Materials/Greybox");Folder(AssetRoot+"Prefabs/Environment/Greybox");
            Mat("StructureGrey",new Color(.56f,.59f,.61f));Mat("Floor01BlueGrey",new Color(.30f,.41f,.48f));
            Mat("Floor02ClinicalGreen",new Color(.36f,.51f,.45f));Mat("ReceptionWarm",new Color(.62f,.53f,.40f));
            Mat("FrameDark",new Color(.13f,.18f,.21f));Mat("ObjectiveYellow",new Color(1f,.76f,.08f));
            Mat("PuzzleCyan",new Color(.05f,.8f,.9f));Mat("DangerRed",new Color(.8f,.13f,.15f));
            Mat("SafeGreen",new Color(.2f,.85f,.35f));Mat("PropGrey",new Color(.36f,.39f,.42f));
            Mat("Mattress",new Color(.68f,.74f,.71f));Mat("Screen",new Color(.13f,.42f,.44f));
            foreach(string n in new[]{"UnitWall","UnitFloor","UnitProp"})
            {
                string path=AssetRoot+"Prefabs/Environment/Greybox/"+n+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null)continue;
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.GetComponent<Renderer>().sharedMaterial=Materials["StructureGrey"];
                PrefabUtility.SaveAsPrefabAsset(g,path);Object.DestroyImmediate(g);
            }
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var labelMat=AssetDatabase.LoadAssetAtPath<Material>(AssetRoot+"Materials/Greybox/GreyboxLabels.mat");
            if(labelMat==null){labelMat=new Material(Shader.Find("TheLastShift/GreyboxDepthText"));labelMat.mainTexture=font.material.mainTexture;AssetDatabase.CreateAsset(labelMat,AssetRoot+"Materials/Greybox/GreyboxLabels.mat");}
            Materials["LabelDepth"]=labelMat;
        }
        static GameObject Box(Transform parent,string name,Vector3 position,Vector3 scale,string material="StructureGrey",bool collision=true)
        {
            string module=name.StartsWith("Floor")?"UnitFloor":name.StartsWith("Wall")||name.StartsWith("Frame")?"UnitWall":"UnitProp";
            unit=AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"Prefabs/Environment/Greybox/"+module+".prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(unit,parent);
            go.name=name;go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=Materials[material];
            go.GetComponent<BoxCollider>().enabled=collision;go.isStatic=true;return go;
        }
        static void Slab(Transform p,string n,float x0,float x1,float z0,float z1,float y,string mat)
        {Box(p,n,new Vector3((x0+x1)/2,y-.125f,(z0+z1)/2),new Vector3(x1-x0,.25f,z1-z0),mat);}
        static void Label(Transform p,string name,string text,Vector3 position,float size=.11f,bool floor=false)
        {
            var g=Group(p,name);g.position=position;if(floor)g.rotation=Quaternion.Euler(90,0,0);
            var t=g.gameObject.AddComponent<TextMesh>();t.text=text;t.font=font;t.fontSize=64;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=Color.white;
            g.GetComponent<MeshRenderer>().sharedMaterial=Materials["LabelDepth"];
        }
        static void WallX(Transform p,string name,float x0,float x1,float z,float y,params Vector2[] openings)
        {
            float start=x0;int i=0;
            foreach(var gap in openings.OrderBy(v=>v.x))
            {
                if(gap.x>start)Box(p,name+"_Segment"+i++,new Vector3((start+gap.x)/2,y+1.75f,z),new Vector3(gap.x-start,3.5f,.25f));
                Box(p,name+"_Header"+i,new Vector3((gap.x+gap.y)/2,y+3,z),new Vector3(gap.y-gap.x,1,.25f));
                start=gap.y;
            }
            if(start<x1)Box(p,name+"_Segment"+i,new Vector3((start+x1)/2,y+1.75f,z),new Vector3(x1-start,3.5f,.25f));
        }
        static void WallZ(Transform p,string name,float x,float z0,float z1,float y,params Vector2[] gaps)
        {
            float start=z0;int i=0;
            foreach(var gap in gaps.OrderBy(v=>v.x))
            {
                if(gap.x>start)Box(p,name+"_Segment"+i++,new Vector3(x,y+1.75f,(start+gap.x)/2),new Vector3(.25f,3.5f,gap.x-start));
                Box(p,name+"_Header"+i,new Vector3(x,y+3,(gap.x+gap.y)/2),new Vector3(.25f,1,gap.y-gap.x));start=gap.y;
            }
            if(start<z1)Box(p,name+"_Segment"+i,new Vector3(x,y+1.75f,(start+z1)/2),new Vector3(.25f,3.5f,z1-start));
        }
        static void Door(Transform parent,string name,Vector3 center,float width=1.8f,bool alongZ=false)
        {
            var p=Group(parent,name);p.position=center;
            // Center stores finished floor; no door leaf and no invisible collider in the clear opening.
            var d=alongZ?Vector3.forward:Vector3.right;
            foreach(int side in new[]{-1,1})
                Box(p,"FramePost_"+side,center+d*(width/2+.05f)*side+Vector3.up*1.25f,alongZ?new Vector3(.32f,2.5f,.1f):new Vector3(.1f,2.5f,.32f),"FrameDark");
            Box(p,"FrameLintel",center+Vector3.up*2.55f,alongZ?new Vector3(.32f,.1f,width+.2f):new Vector3(width+.2f,.1f,.32f),"FrameDark");
            Group(p,"ClearOpening_"+width.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"x2.5");
        }
        static void Prop(Transform p,string n,float x,float y,float z,float w,float h,float depth,string mat="PropGrey")
        {Box(p,n,new Vector3(x,y+h/2,z),new Vector3(w,h,depth),mat);}
        static void Bed(Transform p,string n,float x,float y,float z,bool red=false)
        {
            var b=Group(p,n);
            Prop(b,"MetalFrame",x,y+.35f,z,1.45f,.15f,2.8f,"FrameDark");
            Prop(b,"Mattress",x,y+.5f,z,1.35f,.2f,2.65f,"Mattress");
            Prop(b,"Headboard",x,y,z+1.35f,1.5f,1.1f,.12f,red?"DangerRed":"FrameDark");
            foreach(float dx in new[]{-.55f,.55f})foreach(float dz in new[]{-1.1f,1.1f})Prop(b,"Leg",x+dx,y,z+dz,.1f,.4f,.1f,"FrameDark");
        }
        [MenuItem("The Last Shift/Architecture/Refine Hospital 02.1")]
        [MenuItem("The Last Shift/Greybox/Rebuild Hospital Prompt 02")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath||Application.dataPath.Replace('\\','/')!="F:/Study/CongNgheMoi/CuoiKy/TheLastShift/Assets")
                throw new InvalidOperationException("Wrong project or scene.");
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty)
                throw new InvalidOperationException("Stop Play Mode and save/review changes first.");
            var hospital=scene.GetRootGameObjects().Single(g=>g.name=="EnvironmentRoot").transform.Find("Hospital");
            if(hospital==null||hospital.Find(Owner)==null)throw new InvalidOperationException("Reviewed Prompt02 hospital required; never reconstruct from scratch.");
            PrepareAssets();
            RefineArchitecture(hospital);
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Save failed.");
            AssetDatabase.SaveAssets();
        }
        static void Prop(Transform p,string n,float x,float y,float z,float w,float h,float depth,string mat,bool collision)
        {Box(p,n,new Vector3(x,y+h/2,z),new Vector3(w,h,depth),mat,collision);}
        public static string NavigationAudit()
        {
            var hospital=SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name=="EnvironmentRoot").transform.Find("Hospital");
            var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(hospital,~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.3f;settings.agentHeight=1.8f;settings.agentClimb=.25f;settings.agentSlope=45;settings.overrideVoxelSize=true;settings.voxelSize=.08f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(new Vector3(2,4,1),new Vector3(65,14,40)),Vector3.zero,Quaternion.identity);
            if(data==null)throw new InvalidOperationException("NavMesh bake returned null.");
            var instance=NavMesh.AddNavMeshData(data);
            try
            {
                var output=new List<string>();var start=new Vector3(-23,0,-4);
                var targets=Rooms.Select(r=>new Vector3(r.id==101?-20:r.door,r.elevation,r.id==101?0:r.id==105?-5:4.3f)).Concat(new[]{new Vector3(23,4,10.5f)}).ToArray();
                foreach(var target in targets)
                {
                    if(!NavMesh.SamplePosition(start,out var a,1,NavMesh.AllAreas)||!NavMesh.SamplePosition(target,out var b,1,NavMesh.AllAreas))
                    {output.Add(target+": SAMPLE_FAILED");continue;}
                    var path=new NavMeshPath();bool ok=NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);
                    output.Add(target+": "+(ok?path.status.ToString():"FAILED")+" corners="+path.corners.Length);
                }
                var patrols=new[]{new Vector3(-16,4,0),new Vector3(-4,4,0),new Vector3(9,4,0),new Vector3(24,4,0)};
                for(int i=0;i<5;i++)
                {
                    var from=i<4?patrols[i]:new Vector3(23,4,10.5f);
                    var to=i<4?patrols[(i+1)%4]:start;
                    string label=i<4?"Patrol_"+(i+1)+"_to_"+((i+1)%4+1):"Room205_to_Reception";
                    if(!NavMesh.SamplePosition(from,out var a,1,NavMesh.AllAreas)||!NavMesh.SamplePosition(to,out var b,1,NavMesh.AllAreas)){output.Add(label+": SAMPLE_FAILED");continue;}
                    var route=new NavMeshPath();bool complete=NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,route);
                    output.Add(label+": "+(complete?route.status.ToString():"FAILED")+" corners="+route.corners.Length);
                }
                return string.Join("\n",output);
            }
            finally{instance.Remove();Object.DestroyImmediate(data);}
        }

        // Drives the unchanged real CharacterController, not keyboard/mouse input.
        public static string TraverseExistingPlayer(float metresPerSecond=3f)
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play Mode required.");
            var player=SceneManager.GetActiveScene().GetRootGameObjects().Single(g=>g.name=="PlayerRoot").GetComponentInChildren<TheLastShift.Player.FirstPersonController>();
            var cc=player.GetComponent<CharacterController>();var oldPosition=player.transform.position;var oldRotation=player.transform.rotation;bool oldEnabled=player.enabled;
            var points=new List<Vector3>{new Vector3(-23,0,-4),new Vector3(-20,0,0)};
            foreach(var r in Rooms.Where(r=>r.floor==1&&r.id!=101&&r.id!=105)){points.Add(new Vector3(r.door,0,0));points.Add(new Vector3(r.door,0,5));points.Add(new Vector3(r.door,0,0));}
            points.Add(new Vector3(27,0,0));points.Add(new Vector3(27,0,-5));points.Add(new Vector3(27,0,0));points.Add(new Vector3(1,0,0));
            points.Add(new Vector3(1,0,-4));points.Add(new Vector3(1,2,-13));points.Add(new Vector3(5,2,-13));points.Add(new Vector3(5,4,-3.2f));points.Add(new Vector3(5,4,0));
            foreach(var r in Rooms.Where(r=>r.floor==2)){points.Add(new Vector3(r.door,4,0));points.Add(new Vector3(r.door,4,5));points.Add(new Vector3(r.door,4,0));}
            points.Add(new Vector3(25.5f,4,4.5f));points.Add(new Vector3(23,4,6));points.Add(new Vector3(23,4,10.5f));points.Add(new Vector3(23,4,6));points.Add(new Vector3(25.5f,4,4.5f));points.Add(new Vector3(25.5f,4,0));
            points.Add(new Vector3(5,4,0));points.Add(new Vector3(5,4,-3.2f));points.Add(new Vector3(5,2,-13));points.Add(new Vector3(1,2,-13));points.Add(new Vector3(1,0,-3.2f));points.Add(new Vector3(1,0,0));points.Add(new Vector3(-20,0,0));points.Add(new Vector3(-23,0,0));
            try
            {
                player.enabled=false;cc.enabled=false;player.transform.position=points[0]+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
                int reached=0;float minY=100,maxY=-100;
                foreach(var target in points.Skip(1))
                {
                    int step=0;float vertical=0;
                    while(step++<1800)
                    {
                        var d=target-player.transform.position;d.y=0;
                        if(d.magnitude<.12f&&Mathf.Abs(player.transform.position.y-target.y)<.35f)break;
                        if(cc.isGrounded&&vertical<0)vertical=-2;vertical=Mathf.Max(vertical-20/60f,-50);
                        cc.Move(d.normalized*Mathf.Min(metresPerSecond/60f,d.magnitude)+Vector3.up*vertical/60f);
                        minY=Mathf.Min(minY,player.transform.position.y);maxY=Mathf.Max(maxY,player.transform.position.y);
                        if(player.transform.position.y<-.5f)throw new InvalidOperationException("Fell below floor near "+target);
                    }
                    if(step>=1800)throw new InvalidOperationException("Blocked target "+target+" actual "+player.transform.position);
                    reached++;
                }
                return "PASS at "+metresPerSecond+" m/s: reached "+reached+" route waypoints; room entrances 101-205, ascent/descent and return; feet range "+minY.ToString("F2")+".."+maxY.ToString("F2")+". No keyboard or mouse simulated.";
            }
            finally {cc.enabled=false;player.transform.SetPositionAndRotation(oldPosition,oldRotation);cc.enabled=true;player.enabled=oldEnabled;Physics.SyncTransforms();}
        }
    }
}
