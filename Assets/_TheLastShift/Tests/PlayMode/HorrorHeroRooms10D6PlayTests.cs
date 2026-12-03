#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastShift.AI;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.Navigation;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class HorrorHeroRooms10D6PlayTests
    {
        readonly List<string> shots=new List<string>();
        readonly List<string> frames=new List<string>();
        string output;
        Camera camera;
        GameObject player;
        FlashlightController flash;
        bool oldBackground;
        int oldCaptureRate;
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.6 temporary capture"},null);
            groupType.GetMethod("AddCustomSize",Instance).Invoke(sizeGroup,new[]{size});
            sizeIndex.SetValue(gameView,builtin+custom);
        }
        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale=1;
            Time.captureFramerate=oldCaptureRate;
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
            float shaderDeadline=Time.realtimeSinceStartup+30;
            while(ShaderUtil.anythingCompiling&&Time.realtimeSinceStartup<shaderDeadline)yield return null;
            Assert.That(ShaderUtil.anythingCompiling,Is.False,"Wait for production shader variants before capturing");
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
        IEnumerator Room(string name,Vector3 position,Vector3 aim,bool lamp)
        {
            player.transform.position=position;
            camera.transform.rotation=Quaternion.LookRotation(aim-camera.transform.position);
            if(flash.IsOn!=lamp)Assert.That(flash.TryToggle(),Is.True);
            yield return Shot(name,true);
        }
        [UnityTest,Timeout(120000)]
        public IEnumerator MatchedHeroRoomsCapture()
        {
            oldBackground=Application.runInBackground;
            oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;
            Time.timeScale=1;
            InitGameView();
            SelectSize(1920,1080);
            yield return OpenRoom();
            output=Path.GetFullPath("Logs/Prompt10D6/"+(GameObject.Find("D6_HorrorHeroRooms")==null?"Before":"After"));
            Directory.CreateDirectory(output);
            yield return Room("202_Wide",new Vector3(-5.52f,4.03f,3.25f),new Vector3(-5.60f,5.82f,10.0f),true);
            yield return Room("202_Equipment",new Vector3(-8.30f,4.03f,8.36f),new Vector3(-5.40f,5.78f,9.62f),true);

            Time.captureFramerate=60;
            var watcher=Find<WatcherAI>();
            var controller=player.GetComponent<CharacterController>();
            player.transform.position=new Vector3(-5.48f,4.025f,3.13f);
            controller.enabled=true;
            Physics.SyncTransforms();
            for(int i=0;i<30 && watcher.State==WatcherState.Dormant;i++)
            {
                controller.Move(new Vector3(0,-.025f,.045f));
                yield return null;
            }
            Assert.That(watcher.State,Is.Not.EqualTo(WatcherState.Dormant));
            camera.transform.position=new Vector3(-5.48f,5.68f,3.355f);
            camera.transform.rotation=Quaternion.LookRotation(new Vector3(-6.83f,5.47f,8.10f)-camera.transform.position);
            Time.timeScale=0;
            yield return Shot("202_Encounter");
            Time.timeScale=1;
            Time.captureFramerate=0;

            yield return OpenRoom();
            yield return Room("303_Wide",new Vector3(10.42f,8.03f,2.77f),new Vector3(12.5f,9.8f,7.80f),true);
            yield return Room("303_Equipment",new Vector3(10.65f,8.03f,7.66f),new Vector3(12.7f,9.55f,6.24f),true);

            Time.captureFramerate=60;
            var subject=Find<Subject017Encounter>();
            controller=player.GetComponent<CharacterController>();
            player.transform.position=new Vector3(10.49f,8.028f,2.53f);
            controller.enabled=true;
            Physics.SyncTransforms();
            for(int i=0;i<50 && subject.State==Subject017State.Dormant;i++)
            {
                controller.Move(new Vector3(0,-.026f,.058f));
                yield return null;
            }
            Assert.That(subject.State,Is.EqualTo(Subject017State.Reveal));
            for(int i=0;i<54;i++)yield return null;
            Assert.That(subject.State,Is.EqualTo(Subject017State.Reveal));
            camera.transform.position=new Vector3(10.49f,9.68f,3.052f);
            camera.transform.rotation=Quaternion.LookRotation(new Vector3(11.2f,9.30f,8.74f)-camera.transform.position);
            Time.timeScale=0;
            yield return Shot("303_Encounter");

            File.WriteAllLines(Path.Combine(output,"Cameras.csv"),new[]{"Name,Width,Height,CameraPosition,CameraRotation,Flashlight"}.Concat(shots));
            File.WriteAllLines(Path.Combine(output,"Frames.csv"),new[]{"Name,Ms,DrawCalls,SetPass,Triangles"}.Concat(frames));
        }

        [Serializable]
        sealed class BaselineGeometry
        {
            public int[] geometry;
        }

        [UnityTest,Timeout(60000)]
        public IEnumerator MajorEquipmentRetainsClearanceAndBlocksPlayerIn202()
        {
            oldBackground=Application.runInBackground;
            oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;
            yield return OpenRoom();
            var root=GameObject.Find("D6_HorrorHeroRooms");
            Assert.That(root,Is.Not.Null);
            var experiment=root.transform.Find("303_ContainmentStation");
            var originalBed=GameObject.Find("Landmark303_EmptyContainmentPlinth").GetComponent<BoxCollider>().bounds;
            var originalRack=GameObject.Find("Experiment303").GetComponents<BoxCollider>().Select(c=>c.bounds).ToArray();
            var strike=Resources.Load<Subject017StrikeProfile>("Subject017StrikeProfile");
            float strikeTop=8.005f+strike.envelope.center.y+strike.envelope.half.y;
            var boxes=experiment.GetComponentsInChildren<BoxCollider>();
            Assert.That(boxes.Length,Is.GreaterThan(0));
            float margin=boxes.Min(c=>c.bounds.min.y-strikeTop);
            Assert.That(margin,Is.GreaterThan(.35f));
            Assert.That(boxes.Min(c=>c.bounds.min.y),Is.GreaterThan(8.03f+player.GetComponent<CharacterController>().height));
            var ray=new Ray(new Vector3(4,9.95f,5),Vector3.right);
            Assert.That(boxes.Any(c=>c.Raycast(ray,out _,9)),Is.False,"Observation eye line blocked");

            int lowVertices=0;
            foreach(var renderer in experiment.GetComponentsInChildren<MeshRenderer>())
            {
                if(renderer.bounds.min.y>=10)continue;
                // Static batching can replace sharedMesh at runtime. Verify the original
                // rendered asset at the actual production transform.
                string path="Assets/_TheLastShift/Art/Prompt10D6/Meshes/"+experiment.name+"_"+renderer.name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                Assert.That(mesh,Is.Not.Null,path);
                foreach(var local in mesh.vertices)
                {
                    var world=renderer.transform.TransformPoint(local);
                    if(world.y>=10)continue;
                    Assert.That(originalBed.Contains(world)||originalRack.Any(b=>b.Contains(world)),
                        Is.True,$"Low 303 geometry exceeds verified furniture volume {renderer.name} at {world.ToString("F4")}");
                    lowVertices++;
                }
            }
            Assert.That(lowVertices,Is.GreaterThan(0));
            string file="Assets/_TheLastShift/Documentation/Validation/Prompt10D5/BeforeScene.json";
            var baseline=JsonUtility.FromJson<BaselineGeometry>(File.ReadAllText(file)).geometry;
            Assert.That(Subject017VerifiedRoutes.Equal(baseline,Subject017VerifiedRoutes.CaptureGeometry()),Is.True);

            var controller=player.GetComponent<CharacterController>();
            player.transform.position=new Vector3(-6.42f,4.03f,12.32f);
            controller.enabled=true;
            Physics.SyncTransforms();
            var dock=root.transform.Find("202_OperatingServices/Solid_SurgicalServicesDock").GetComponent<BoxCollider>();
            var flags=CollisionFlags.None;
            for(int i=0;i<30;i++)
            {
                flags|=controller.Move(new Vector3(0,-.028f,.07f));
                yield return null;
            }
            Assert.That((flags&CollisionFlags.Sides)!=0,Is.True);
            float z=player.transform.position.z;
            Assert.That(z,Is.InRange(12.70f,dock.bounds.min.z-.05f),"Player must hit the new dock before the original rear wall");
            Assert.That(dock.bounds.min.z,Is.LessThan(13.6f));
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length,Is.EqualTo(33));
            string evidence=Path.GetFullPath("Logs/Prompt10D6/Safety.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            File.WriteAllText(evidence,FormattableString.Invariant($"303 planner token unchanged; lowVertices={lowVertices}; strikeTop={strikeTop:F6}; minimumSolidMargin={margin:F6}; 202 dock front={dock.bounds.min.z:F3}; controller stopped at z={z:F3}; 302 eye line clear."));
        }

        IEnumerator OpenRoom()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            player=GameObject.Find("Player");
            camera=Camera.main;
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            flash=player.GetComponent<FlashlightController>();
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(Find<PlayerInventory>()),Is.True);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            yield return new WaitForSecondsRealtime(1.3f);
        }
    }
}
#endif
