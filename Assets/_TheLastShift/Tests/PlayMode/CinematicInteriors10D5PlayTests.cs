#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class CinematicInteriors10D5PlayTests
    {
        [Serializable] sealed class Baseline { public int[] geometry; }
        [Serializable] sealed class SafetyResult { public float minimumVerticalMarginMetres,fullStrikeTop;public int checkedLowVertices,newHighSolidCount;public bool originalPlannerGeometryUnchanged; }
        readonly List<string> shots=new List<string>();
        readonly List<string> frames=new List<string>();
        string output;
        Camera camera;
        GameObject player;
        FlashlightController flash;
        bool oldBackground;
        EditorWindow gameView;
        object sizeGroup;
        PropertyInfo sizeIndex;
        int originalSize, customStart;
        const BindingFlags Instance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;

        static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
        void InitGameView()
        {
            var editor=typeof(EditorWindow).Assembly;
            var viewType=editor.GetType("UnityEditor.GameView");
            gameView=EditorWindow.GetWindow(viewType);
            gameView.Focus();
            sizeIndex=viewType.GetProperty("selectedSizeIndex",Instance);
            originalSize=(int)sizeIndex.GetValue(gameView);
            var sizesType=editor.GetType("UnityEditor.GameViewSizes");
            var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
            var group=Enum.Parse(editor.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone");
            sizeGroup=sizesType.GetMethod("GetGroup",Instance).Invoke(singleton,new[]{group});
            customStart=(int)sizeGroup.GetType().GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
        }
        void SelectSize(int width,int height)
        {
            var groupType=sizeGroup.GetType();
            int builtin=(int)groupType.GetMethod("GetBuiltinCount",Instance).Invoke(sizeGroup,null);
            int custom=(int)groupType.GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
            var at=groupType.GetMethod("GetGameViewSize",Instance);
            for(int i=0;i<builtin+custom;i++)
            {
                var item=at.Invoke(sizeGroup,new object[]{i});
                var type=item.GetType();
                if((int)type.GetProperty("width",Instance).GetValue(item)!=width||
                   (int)type.GetProperty("height",Instance).GetValue(item)!=height)continue;
                sizeIndex.SetValue(gameView,i);
                return;
            }
            var editor=typeof(EditorWindow).Assembly;
            var fixedSize=Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.3 temporary capture"},null);
            groupType.GetMethod("AddCustomSize",Instance).Invoke(sizeGroup,new[]{size});
            sizeIndex.SetValue(gameView,builtin+custom);
        }
        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale=1;
            Application.runInBackground=oldBackground;
            if(gameView!=null&&sizeIndex!=null)sizeIndex.SetValue(gameView,originalSize);
            if(sizeGroup!=null)
            {
                var type=sizeGroup.GetType();
                int count=(int)type.GetMethod("GetCustomCount",Instance).Invoke(sizeGroup,null);
                for(int i=count-1;i>=customStart;i--)type.GetMethod("RemoveCustomSize",Instance).Invoke(sizeGroup,new object[]{i});
            }
            yield return null;
        }
        IEnumerator Shot(string name,bool sceneFrame=false)
        {
            Canvas.ForceUpdateCanvases();
            for(int i=0;i<10;i++)yield return null;
            if(sceneFrame)
            {
                for(int i=0;i<32;i++)
                {
                    yield return null;
                    frames.Add(FormattableString.Invariant($"{name},{Time.unscaledDeltaTime*1000f:F4},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}"));
                }
            }
            shots.Add(FormattableString.Invariant($"{name},{Screen.width},{Screen.height},{(camera!=null?camera.transform.position.ToString("F4").Replace(',',';'):"")},{(camera!=null?camera.transform.rotation.ToString("F5").Replace(',',';'):"")},{(flash!=null&&flash.IsOn)}"));
            ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
            for(int i=0;i<4;i++)yield return null;
        }
        IEnumerator UiShot(string name)
        {
            yield return Shot(name);
            SelectSize(1920,1080);yield return Shot(name+"1920");
            SelectSize(1366,768);
        }
        IEnumerator Room(string name,Vector3 position,Vector3 aim,bool lamp)
        {
            player.transform.position=position;
            camera.transform.rotation=Quaternion.LookRotation(aim-camera.transform.position);
            if(flash.IsOn!=lamp)Assert.That(flash.TryToggle(),Is.True);
            yield return Shot(name,true);
        }
        [UnityTest,Timeout(45000)]
        public IEnumerator HighEquipmentKeepsVerifiedCollisionWorldAndSightline()
        {
            oldBackground=Application.runInBackground;Application.runInBackground=true;Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var dir="Assets/_TheLastShift/Documentation/Validation/Prompt10D5/";
            var baseline=JsonUtility.FromJson<Baseline>(File.ReadAllText(dir+"BeforeScene.json")).geometry;
            Assert.That(TheLastShift.Navigation.Subject017VerifiedRoutes.Equal(baseline,TheLastShift.Navigation.Subject017VerifiedRoutes.CaptureGeometry()),Is.True,"Original exact Floor3 obstacle token must remain unchanged");
            var root=GameObject.Find("D5_CinematicInteriors");var strike=Resources.Load<TheLastShift.AI.Subject017StrikeProfile>("Subject017StrikeProfile");
            float top=8.005f+strike.envelope.center.y+strike.envelope.half.y;
            var boxes=root.GetComponentsInChildren<BoxCollider>().Where(c=>c.bounds.max.y>8.003f).ToArray();
            float margin=boxes.Min(c=>c.bounds.min.y-top);Assert.That(margin,Is.GreaterThan(.10f),"Solid equipment intrudes into original complete strike/recovery envelope height");
            var glass=GameObject.Find("ObservationPane_Placeholder").GetComponent<BoxCollider>().bounds;
            var bench=GameObject.Find("Landmark301_ResearchIsland").GetComponent<BoxCollider>().bounds;
            int checkedVertices=0;
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var r=mf.GetComponent<Renderer>();if(r.bounds.max.y<8.003f)continue;
                // Runtime static batches can be non-readable and contain unrelated objects.
                // Read each original rendered mesh asset, using its real scene transform.
                var authored=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10D5/Meshes/"+mf.transform.parent.name+"_"+mf.name+".asset");
                if(authored==null)authored=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_TheLastShift/Art/Prompt10D4/Meshes/television_02_television_02.asset");
                Assert.That(authored,Is.Not.Null,"Missing source mesh for "+mf.name);
                foreach(var local in authored.vertices)
                {
                    var v=mf.transform.TransformPoint(local);if(v.y>=9.65f)continue;
                    bool behindGlass=glass.Contains(v);
                    bool aboveBench=v.x>=bench.min.x&&v.x<=bench.max.x&&v.z>=bench.min.z&&v.z<=bench.max.z&&v.y>=bench.max.y;
                    Assert.That(behindGlass||aboveBench,Is.True,"Low equipment vertex leaves glass/bench justified footprint: "+mf.name+" "+v);checkedVertices++;
                }
            }
            Assert.That(checkedVertices,Is.GreaterThan(0));
            var ray=new Ray(new Vector3(4,9.95f,5),Vector3.right);
            Assert.That(boxes.Any(c=>c.Raycast(ray,out var hit,4)),Is.False,"New solid equipment blocks the original observation eye line");
            File.WriteAllText(dir+"HighEquipmentSafety.json",JsonUtility.ToJson(new SafetyResult{minimumVerticalMarginMetres=margin,fullStrikeTop=top,checkedLowVertices=checkedVertices,originalPlannerGeometryUnchanged=true,newHighSolidCount=boxes.Length},true));
        }
        [UnityTest,Timeout(120000)]
        public IEnumerator MatchedHeroRoomsCapture()
        {
            oldBackground=Application.runInBackground;
            Application.runInBackground=true; Time.timeScale=1;
            InitGameView();SelectSize(1920,1080);
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            output=Path.GetFullPath("Temp/Prompt10D5/"+(GameObject.Find("D5_CinematicInteriors")==null?"Before":"After"));
            Directory.CreateDirectory(output);
            player=GameObject.Find("Player");camera=Camera.main;
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            flash=player.GetComponent<FlashlightController>();
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(Find<PlayerInventory>()),Is.True);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            yield return new WaitForSecondsRealtime(2);
            yield return Room("301_Wide",new Vector3(-4.5f,8.03f,2.78f),new Vector3(-5,9.7f,6.8f),true);
            yield return Room("301_Workstation",new Vector3(-6.9f,8.03f,5.8f),new Vector3(-5,10.1f,8.1f),true);
            yield return Room("302_Wide",new Vector3(2.4f,8.03f,4.64f),new Vector3(5,9.8f,5.6f),true);
            yield return Room("302_Console",new Vector3(2.0f,8.03f,2.5f),new Vector3(5.8f,10.0f,5.4f),true);
            yield return Room("204_Wide",new Vector3(15.5f,4.03f,4.95f),new Vector3(15.5f,5.35f,11.8f),true);
            yield return Room("204_Equipment",new Vector3(13.3f,4.03f,8.7f),new Vector3(16.2f,5.1f,11.5f),true);
            File.WriteAllLines(Path.Combine(output,"Cameras.csv"),new[]{"Name,Width,Height,CameraPosition,CameraRotation,Flashlight"}.Concat(shots));
            File.WriteAllLines(Path.Combine(output,"Frames.csv"),new[]{"Name,Ms,DrawCalls,SetPass,Triangles"}.Concat(frames));
        }
    }
}
#endif
