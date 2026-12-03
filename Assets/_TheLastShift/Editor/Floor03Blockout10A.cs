using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLastShift.Editor
{
    // Explicit editor-only authoring/QA entry points. Never runs on startup or in a player.
    public static class Floor03Blockout10A
    {
        public const string ScenePath = "Assets/_TheLastShift/Scenes/HospitalLevel.unity";
        public const string Evidence = "Assets/_TheLastShift/Documentation/Validation/Prompt10A/";
        [Serializable] public class Entry { public string id, name, type, json; }
        [Serializable] public class Snapshot { public Entry[] entries; }
        static Transform[] All(Scene s) => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent)+"/"+t.name;
        static string Canonical(Component c)
        {return System.Text.RegularExpressions.Regex.Replace(EditorJsonUtility.ToJson(c),"\\\"instanceID\\\":(-?[0-9]+)",m=>{int id=int.Parse(m.Groups[1].Value);var o=id==0?null:EditorUtility.EntityIdToObject(id);return "\"stableObject\":\""+(o==null?"null":GlobalObjectId.GetGlobalObjectIdSlow(o).ToString())+"\"";});}
        public static void Audit()
        {
            var s=EditorSceneManager.OpenScene(ScenePath); Directory.CreateDirectory(Evidence);
            var all=All(s); var rows=new List<string>();
            foreach(var t in all.Where(t=>t.name.Contains("Stair")||t.name.Contains("Landing")||t.name.Contains("Roof_")||t.name.Contains("Stairwell")||t.name=="Player"))
            {
                var c=t.GetComponent<Collider>();var b=c==null?new Bounds(t.position,Vector3.zero):c.bounds;
                rows.Add(PathOf(t)+" pos="+t.position.ToString("F3")+" scale="+t.localScale.ToString("F3")+" collision="+(c!=null&&c.enabled)+" bounds="+b.ToString("F3"));
            }
            rows.Add("TOTAL "+all.Length+" objects; "+all.SelectMany(t=>t.GetComponents<Renderer>()).Count()+" renderers");
            File.WriteAllLines(Evidence+"BaselineAudit.txt",rows);
            if(!File.Exists(Evidence+"Checkpoint/Components.json"))
                File.WriteAllText(Evidence+"Checkpoint/Components.json",JsonUtility.ToJson(new Snapshot {entries=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).Select(c=>new Entry{id=GlobalObjectId.GetGlobalObjectIdSlow(c).ToString(),name=PathOf(c.transform),type=c.GetType().FullName,json=EditorJsonUtility.ToJson(c)}).ToArray()}));
            Debug.Log("10A AUDIT COMPLETE "+all.Length);AssetDatabase.Refresh();
        }
        const string Art="Assets/_TheLastShift/Art/Prompt10A/";
        static readonly Dictionary<string,Material> Mats=new Dictionary<string,Material>();
        static Transform Group(Transform p,string n){var g=new GameObject(n);if(p!=null)g.transform.SetParent(p,false);return g.transform;}
        static Material Mat(string n,Color c,bool emissive=false)
        {
            if(Mats.TryGetValue(n,out var m))return m;
            m=AssetDatabase.LoadAssetAtPath<Material>(Art+n+".mat");
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n,color=c};m.SetFloat("_Smoothness",.15f);if(emissive){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.65f);}AssetDatabase.CreateAsset(m,Art+n+".mat");}
            Mats[n]=m;return m;
        }
        static GameObject Box(Transform p,string n,Vector3 pos,Vector3 size,string mat,bool solid=true)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.position=pos;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=Mats[mat];g.isStatic=true;if(!solid)Object.DestroyImmediate(g.GetComponent<BoxCollider>());return g;
        }
        static void Slab(Transform p,string n,float x0,float x1,float z0,float z1,float top,string mat="Floor")
        {Box(p,n,new Vector3((x0+x1)/2,top-.125f,(z0+z1)/2),new Vector3(x1-x0,.25f,z1-z0),mat);}
        static void WX(Transform p,string n,float x0,float x1,float z,float bottom,float height,params Vector2[] gaps)
        {
            float start=x0;int i=0;foreach(var gap in gaps.OrderBy(v=>v.x))
            {if(gap.x>start)Box(p,n+"_"+i++,new Vector3((start+gap.x)/2,bottom+height/2,z),new Vector3(gap.x-start,height,.2f),"Wall");Box(p,n+"_Header"+i,new Vector3((gap.x+gap.y)/2,bottom+(2.7f+height)/2,z),new Vector3(gap.y-gap.x,height-2.7f,.2f),"Wall");start=gap.y;}
            if(start<x1)Box(p,n+"_"+i,new Vector3((start+x1)/2,bottom+height/2,z),new Vector3(x1-start,height,.2f),"Wall");
        }
        static void WZ(Transform p,string n,float x,float z0,float z1,float bottom,float height)
        {Box(p,n,new Vector3(x,bottom+height/2,(z0+z1)/2),new Vector3(.2f,height,z1-z0),"Wall");}
        static void Text(Transform p,string n,string text,Vector3 pos,float width,float yaw=0)
        {
            var g=Group(p,n);g.position=pos;var tm=g.gameObject.AddComponent<TextMesh>();tm.text=text;tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.fontSize=64;tm.characterSize=.08f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(.75f,.92f,.87f);
            g.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_TheLastShift/Materials/Greybox/GreyboxLabels.mat");
            float w=g.GetComponent<Renderer>().bounds.size.x;tm.characterSize*=Mathf.Min(1,width/Mathf.Max(.01f,w));g.rotation=Quaternion.Euler(0,yaw,0);
        }
        static void Sign(Transform p,string id,string title,float x,float z,float y=10.95f,float yaw=0)
        {Box(p,"SignPlate_"+id,new Vector3(x,y,z),new Vector3(2.7f,.42f,.05f),"Dark",false);Text(p,"SignText_"+id,id+"  "+title,new Vector3(x,y,z+(yaw==0?-.035f:.035f)),2.5f,yaw);}
        static void Frame(Transform p,string n,float x,float z,float y=8)
        {foreach(int side in new[]{-1,1})Box(p,n+"_Jamb"+side,new Vector3(x+side*1.15f,y+1.35f,z),new Vector3(.1f,2.7f,.28f),"Dark");Box(p,n+"_Lintel",new Vector3(x,y+2.67f,z),new Vector3(2.4f,.06f,.28f),"Accent",false);}
        static void Marker(Transform p,string n,Vector3 pos){var t=Group(p,n);t.position=pos;}
        static void Rail(Transform p,string n,Vector3 a,Vector3 b)
        {var g=Box(p,n,(a+b)/2,new Vector3(.10f,1.02f,Vector3.Distance(a,b)),"Dark");g.transform.rotation=Quaternion.FromToRotation(Vector3.forward,(b-a).normalized);}
        [MenuItem("The Last Shift/Floor 03/Build Prompt 10A Blockout")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop PlayMode first.");
            var s=EditorSceneManager.OpenScene(ScenePath);var hospital=s.GetRootGameObjects().Single(g=>g.name=="EnvironmentRoot").transform.Find("Hospital");
            if(hospital.Find("Floor03")!=null)throw new InvalidOperationException("Floor03 already exists; never duplicate or overwrite a reviewed wing.");
            if(!File.Exists(Evidence+"Checkpoint/Components.json"))throw new InvalidOperationException("Create baseline audit first.");
            if(!File.Exists(Evidence+"Checkpoint/ComponentsCanonical.json"))
                File.WriteAllText(Evidence+"Checkpoint/ComponentsCanonical.json",JsonUtility.ToJson(new Snapshot{entries=All(s).SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).Select(c=>new Entry{id=GlobalObjectId.GetGlobalObjectIdSlow(c).ToString(),name=PathOf(c.transform),type=c.GetType().FullName,json=Canonical(c)}).ToArray()}));
            HospitalGreyboxBuilder.Folder(Art.TrimEnd('/'));Mats.Clear();
            Mat("Wall",new Color(.34f,.41f,.41f));Mat("Floor",new Color(.22f,.28f,.29f));Mat("Dark",new Color(.10f,.15f,.17f));Mat("Accent",new Color(.13f,.45f,.42f),true);Mat("Danger",new Color(.45f,.14f,.12f),true);
            var root=Group(hospital,"Floor03");Group(root,"Ownership_Prompt10A_Blockout_Optional");
            var stairs=Group(root,"StairContinuation_02_to_03");
            // Preserve every original step and landing. Only move the two stairwell caps up four metres.
            foreach(string path in new[]{"Floor02_Ceilings/Ceiling_Stairwell","Roof/Roof_Stairwell"})
            {var t=hospital.Find(path);t.position+=Vector3.up*4;PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
            Slab(stairs,"Floor02_TransferLanding",-.5f,3.5f,-4,-2.5f,4);
            for(int i=0;i<10;i++)
            {
                float h=(i+1)*.2f;
                Box(stairs,"Stair03_West_"+i,new Vector3(1,4+h/2,-4.4f-i*.8f),new Vector3(3,h,.8f),"Floor");
                Box(stairs,"Stair03_East_"+i,new Vector3(5,6+h/2,-11.6f+i*.8f),new Vector3(3,h,.8f),"Floor");
            }
            Slab(stairs,"Floor03_MidLanding",-.75f,6.75f,-14.75f,-12,6);
            Slab(stairs,"Floor03_UpperLanding",3.5f,6.5f,-4,-2.5f,8);
            WZ(stairs,"Wall03_StairWest",-.875f,-15,-2.5f,7.5f,4);
            WZ(stairs,"Wall03_StairEast",6.875f,-15,-2.5f,7.5f,4);
            WX(stairs,"Wall03_StairSouth",-1,7,-14.875f,7.5f,4);
            Rail(stairs,"Guard03_West",new Vector3(2.65f,4.75f,-4.4f),new Vector3(2.65f,6.55f,-11.6f));
            Rail(stairs,"Guard03_East",new Vector3(3.35f,6.75f,-11.6f),new Vector3(3.35f,8.55f,-4.4f));
            // Prevent stepping from the new Floor02 landing into the original stair void.
            Box(stairs,"TransferLanding_SouthGuard",new Vector3(3,4.5f,-4),new Vector3(1,1,.1f),"Dark");
            Sign(stairs,"03","ECHO RESEARCH / OPTIONAL",1,-2.72f,6.7f);
            Text(stairs,"ReturnWayfinding","RETURN TO FLOORS 02 / 01",new Vector3(5,9.5f,-2.7f),2.6f,180);
            var c=Group(root,"Corridor03_RestrictedSpine");Slab(c,"Floor03_Corridor",-9,15,-2.5f,1.5f,8);
            WX(c,"Wall03_CorridorSouth",-9,15,-2.5f,8,3.5f,new Vector2(-6.1f,-3.9f),new Vector2(3.3f,6.7f),new Vector2(9,12));
            WZ(c,"Wall03_CorridorWest",-9,-2.5f,1.5f,8,3.5f);WZ(c,"Wall03_CorridorEast",15,-2.5f,1.5f,8,3.5f);
            Slab(c,"Ceiling03_Corridor",-9,15,-2.5f,1.5f,11.75f);
            // A recessed utility bay; no machinery, pickups or active systems.
            var utility=Group(root,"UtilityRecess03");Slab(utility,"Floor03_Utility",9,12,-4.5f,-2.5f,8);WZ(utility,"Wall03_UtilityWest",9,-4.5f,-2.6f,8,3.5f);WZ(utility,"Wall03_UtilityEast",12,-4.5f,-2.6f,8,3.5f);WX(utility,"Wall03_UtilityBack",9,12,-4.5f,8,3.5f);Slab(utility,"Ceiling03_Utility",9,12,-4.5f,-2.5f,11.75f);
            var lab=Group(root,"Room301_EchoResearchLab");Slab(lab,"Floor03_301",-9,-1,1.5f,8.5f,8);
            WX(lab,"Wall03_301_Front",-9,-1,1.5f,8,3.5f,new Vector2(-5.6f,-3.4f));WX(lab,"Wall03_301_Back",-9,-1,8.5f,8,3.5f);WZ(lab,"Wall03_301_West",-9,1.5f,8.5f,8,3.5f);WZ(lab,"Wall03_301_East",-1,1.5f,8.5f,8,3.5f);Slab(lab,"Ceiling03_301",-9,-1,1.5f,8.5f,11.75f);Frame(lab,"Doorway301",-4.5f,1.5f);Sign(lab,"301","ECHO RESEARCH",-4.5f,1.36f);
            Box(lab,"Landmark301_ResearchIsland",new Vector3(-5,8.45f,5.6f),new Vector3(3.1f,.9f,1.3f),"Dark");Marker(lab,"EchoResearchDesk_301",new Vector3(-5,8,5.6f));
            var obs=Group(root,"Room302_Observation");Slab(obs,"Floor03_302",-1,6,1.5f,8.5f,8);
            WX(obs,"Wall03_302_Front",-1,6,1.5f,8,3.5f,new Vector2(1.4f,3.6f));WX(obs,"Wall03_302_Back",-1,6,8.5f,8,3.5f);Slab(obs,"Ceiling03_302",-1,6,1.5f,8.5f,11.75f);Frame(obs,"Doorway302",2.5f,1.5f);Sign(obs,"302","OBSERVATION",2.5f,1.36f);
            // Large observation opening shared with 303. No active one-way rendering system yet.
            WZ(obs,"ObservationPartition_Front",6,1.5f,3,8,3.5f);WZ(obs,"ObservationPartition_Back",6,7,8.5f,8,3.5f);
            Box(obs,"ObservationPartition_Sill",new Vector3(6,8.55f,5),new Vector3(.2f,1.1f,4),"Wall");Box(obs,"ObservationPartition_Header",new Vector3(6,11,5),new Vector3(.2f,1,4),"Wall");
            // Thin physical transparent pane, simple blockout rather than an opaque wall masquerading as glass.
            var glass=Mat("ObservationGlass",new Color(.16f,.34f,.35f,.18f));glass.SetFloat("_Surface",1);glass.SetFloat("_SrcBlend",5);glass.SetFloat("_DstBlend",10);glass.SetFloat("_ZWrite",0);glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
            Box(obs,"ObservationPane_Placeholder",new Vector3(6,9.8f,5),new Vector3(.03f,1.4f,4),"ObservationGlass");
            Box(obs,"Landmark302_ControlLedge",new Vector3(5,8.55f,5),new Vector3(.65f,1.1f,3.5f),"Dark");Marker(obs,"ObservationConsole_302",new Vector3(4.2f,8,5));
            var chamber=Group(root,"Room303_ExperimentChamber");Slab(chamber,"Floor03_303",6,15,1.5f,13,8);
            WX(chamber,"Wall03_303_Front",6,15,1.5f,8,4.5f,new Vector2(9.1f,11.9f));WX(chamber,"Wall03_303_Back",6,15,13,8,4.5f);WZ(chamber,"Wall03_303_East",15,1.5f,13,8,4.5f);WZ(chamber,"Wall03_303_WestExtension",6,8.5f,13,8,4.5f);Box(chamber,"ObservationPartition_Upper303",new Vector3(6,12,5),new Vector3(.2f,1,7),"Wall");Slab(chamber,"Ceiling03_303",6,15,1.5f,13,12.75f);Frame(chamber,"Doorway303",10.5f,1.5f);Sign(chamber,"303","EXPERIMENT CHAMBER",10.5f,1.36f);
            Box(chamber,"Landmark303_EmptyContainmentPlinth",new Vector3(10.5f,8.15f,9),new Vector3(3.2f,.3f,3.2f),"Danger");Marker(chamber,"Subject017RevealPoint_303",new Vector3(10.5f,8.3f,9));
            var archive=Group(root,"Room304_RestrictedArchive");Slab(archive,"Floor03_304",-8,-2,-7,-2.5f,8);
            WX(archive,"Wall03_304_Back",-8,-2,-7,8,3);WZ(archive,"Wall03_304_West",-8,-7,-2.5f,8,3);WZ(archive,"Wall03_304_East",-2,-7,-2.5f,8,3);Slab(archive,"Ceiling03_304",-8,-2,-7,-2.5f,11.25f);Frame(archive,"Doorway304",-5,-2.5f);Sign(archive,"304","RESTRICTED ARCHIVE",-5,-2.36f,10.95f,180);
            foreach(float x in new[]{-7.25f,-2.75f})Box(archive,"Landmark304_FileStorage_"+x,new Vector3(x,9.1f,-5.25f),new Vector3(.6f,2.2f,2.5f),"Dark");Marker(archive,"EchoArchiveKeyItem_304",new Vector3(-5,8,-6));
            Text(c,"WingIdentity","PROJECT ECHO-017 / RESEARCH WING",new Vector3(-8.87f,9.8f,-.5f),3.3f,-90);
            Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(s);if(!EditorSceneManager.SaveScene(s))throw new IOException("Save failed");AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Validate();Capture();Debug.Log("10A BUILD COMPLETE");
        }
        public static void Validate()
        {
            var s=EditorSceneManager.OpenScene(ScenePath);var all=All(s);var f=all.Single(t=>t.name=="Floor03");var lines=new List<string>();
            int missing=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));int broken=all.Count(t=>PrefabUtility.GetPrefabInstanceStatus(t.gameObject)==PrefabInstanceStatus.MissingAsset);
            lines.Add("Missing scripts="+missing+"; broken prefabs="+broken);if(missing+broken!=0)throw new Exception("Invalid scene references");
            var baseline=JsonUtility.FromJson<Snapshot>(File.ReadAllText(Evidence+"Checkpoint/ComponentsCanonical.json"));var now=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c!=null).ToDictionary(c=>GlobalObjectId.GetGlobalObjectIdSlow(c).ToString());
            int diffs=0;foreach(var b in baseline.entries)
            {if(!now.TryGetValue(b.id,out var c))throw new Exception("Removed original component "+b.name);if(PathOf(c.transform)!=b.name)throw new Exception("Moved original object "+b.name);if(Canonical(c)==b.json)continue;
                bool allowed=c is Transform&&(b.name=="EnvironmentRoot/Hospital"||b.name=="EnvironmentRoot/Hospital/Floor02_Ceilings/Ceiling_Stairwell"||b.name=="EnvironmentRoot/Hospital/Roof/Roof_Stairwell");lines.Add((allowed?"ALLOWED ":"UNEXPECTED ")+b.name+" "+b.type);if(!allowed)throw new Exception("Protected component changed "+b.name);diffs++;}
            lines.Add("Compared "+baseline.entries.Length+" baseline components; allowed diffs="+diffs+"; unexpected=0");
            lines.Add("Scene total objects="+all.Length+" renderers="+all.SelectMany(t=>t.GetComponents<Renderer>()).Count()+" lights="+all.SelectMany(t=>t.GetComponents<Light>()).Count());
            lines.Add("Floor03 objects="+f.GetComponentsInChildren<Transform>(true).Length+" renderers="+f.GetComponentsInChildren<Renderer>(true).Length+" runtime scripts="+f.GetComponentsInChildren<MonoBehaviour>(true).Length);
            File.WriteAllLines(Evidence+"SceneIntegrity.txt",lines);Debug.Log(string.Join("\n",lines));
        }
        public static void Capture()
        {
            var s=SceneManager.GetActiveScene();var f=All(s).Single(t=>t.name=="Floor03");
            var names=new[]{"01_StairConnection","02_Corridor03","03_Room301","04_Room302","05_Room303","06_Room304","07_Overview"};
            var pos=new[]{new Vector3(5,5.65f,-3.2f),new Vector3(-7.5f,9.65f,-.5f),new Vector3(-4.5f,9.65f,2.1f),new Vector3(4,9.65f,4.5f),new Vector3(10.5f,9.65f,2.1f),new Vector3(-5,9.65f,-3),new Vector3(3,35,-1)};
            var aim=new[]{new Vector3(1,5.5f,-10),new Vector3(13,9.65f,-.5f),new Vector3(-5,9.4f,7),new Vector3(10.5f,8.5f,9),new Vector3(10.5f,9.1f,9),new Vector3(-5,9.2f,-6.5f),new Vector3(3,8,-1)};
            var temps=new List<GameObject>();var hidden=new Dictionary<Renderer,bool>();var prev=RenderTexture.active;
            try
            {
                foreach(var pair in new[]{new[]{1.3f,45f,-30f},new[]{.55f,25f,140f}}){var g=new GameObject("10A_DIAGNOSTIC_ONLY_Light"){hideFlags=HideFlags.HideAndDontSave};temps.Add(g);var l=g.AddComponent<Light>();l.type=LightType.Directional;l.intensity=pair[0];l.color=Color.white;l.shadows=LightShadows.None;g.transform.rotation=Quaternion.Euler(pair[1],pair[2],0);}
                for(int i=0;i<names.Length;i++)
                {
                    if(i==6)foreach(var r in All(s).Where(t=>t.name.StartsWith("Ceiling03_")||t.name=="Ceiling_Stairwell"||t.name=="Roof_Stairwell").SelectMany(t=>t.GetComponents<Renderer>())){hidden[r]=r.forceRenderingOff;r.forceRenderingOff=true;}
                    var go=new GameObject("10A_DIAGNOSTIC_ONLY_Camera"){hideFlags=HideFlags.HideAndDontSave};temps.Add(go);var cam=go.AddComponent<Camera>();go.transform.position=pos[i];go.transform.LookAt(aim[i]);cam.fieldOfView=65;cam.nearClipPlane=.05f;cam.farClipPlane=100;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.07f,.09f,.1f);if(i==6){cam.orthographic=true;cam.orthographicSize=16;}
                    var label=Group(go.transform,"DiagnosticCaption");label.localPosition=new Vector3(-.85f,.44f,1);label.localRotation=Quaternion.identity;var tm=label.gameObject.AddComponent<TextMesh>();tm.text="PROMPT 10A / "+names[i]+" / DIAGNOSTIC LIGHTING";tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.fontSize=48;tm.characterSize=.006f;tm.color=Color.yellow;tm.anchor=TextAnchor.UpperLeft;
                    if(i==6)
                    {
                        label.localPosition=new Vector3(-25,14,.5f);tm.characterSize=.16f;tm.text="PROMPT 10A / CUTAWAY OVERVIEW / DIAGNOSTIC LIGHTING";
                        var tags=new[]{"301  RESEARCH","302  OBSERVATION","303  EXPERIMENT","304  ARCHIVE","CORRIDOR 03","STAIRS 02 - 03"};var pts=new[]{new Vector3(-5,8,6),new Vector3(2.5f,8,6),new Vector3(10.5f,8,10),new Vector3(-5,8,-4),new Vector3(3,8,-.5f),new Vector3(3,8,-10)};
                        for(int k=0;k<tags.Length;k++){var t=Group(go.transform,"OverviewTag"+k);var v=go.transform.InverseTransformPoint(pts[k]);t.localPosition=new Vector3(v.x,v.y,.6f);var tag=t.gameObject.AddComponent<TextMesh>();tag.text=tags[k];tag.font=tm.font;tag.fontSize=48;tag.characterSize=.13f;tag.anchor=TextAnchor.MiddleCenter;tag.color=Color.yellow;}
                    }
                    var rt=RenderTexture.GetTemporary(1920,1080,24);var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();File.WriteAllBytes(Evidence+names[i]+"_Diagnostic.png",tex.EncodeToPNG());}finally{cam.targetTexture=null;Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);}Object.DestroyImmediate(go);temps.Remove(go);
                    foreach(var h in hidden)if(h.Key!=null)h.Key.forceRenderingOff=h.Value;hidden.Clear();
                }
            }
            finally{RenderTexture.active=prev;foreach(var h in hidden)if(h.Key!=null)h.Key.forceRenderingOff=h.Value;foreach(var g in temps)if(g!=null)Object.DestroyImmediate(g);}
            // Reload the saved scene so temporary capture state can never be saved into production.
            EditorSceneManager.OpenScene(ScenePath);Validate();AssetDatabase.Refresh();
        }
    }
}
