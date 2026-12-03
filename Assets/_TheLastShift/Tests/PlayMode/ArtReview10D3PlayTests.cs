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
    public sealed class ArtReview10D3PlayTests
    {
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
        [UnityTest,Timeout(150000)]
        public IEnumerator D3MatchedNativeArtAndUiCapture()
        {
            oldBackground=Application.runInBackground;
            Application.runInBackground=true;
            Time.timeScale=1;
            shots.Clear();frames.Clear();
            InitGameView();SelectSize(1366,768);
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            output=Path.GetFullPath("Temp/Prompt10D3/"+(GameObject.Find("D3_EnvironmentalGraphics")==null?"Before":"After"));
            Directory.CreateDirectory(output);
            player=GameObject.Find("Player");camera=Camera.main;
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            flash=player.GetComponent<FlashlightController>();
            var inv=Find<PlayerInventory>();
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(inv),Is.True);
            yield return Room("102",new Vector3(-6,.03f,5.5f),new Vector3(-6,1.35f,10),true);
            yield return Room("103",new Vector3(6,.03f,5.45f),new Vector3(6,1.2f,9.8f),true);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            yield return new WaitForSecondsRealtime(1.8f);
            yield return Room("101",new Vector3(-23,.03f,-7.65f),new Vector3(-17.5f,1.25f,-9.1f),false);
            yield return Room("104",new Vector3(18,.03f,4.95f),new Vector3(19,1.3f,8.1f),true);
            yield return Room("105",new Vector3(27,.03f,-5.75f),new Vector3(27,1.1f,-9),true);
            yield return Room("202",new Vector3(-5.5f,4.03f,3.35f),new Vector3(-5.5f,5.15f,9.1f),true);
            yield return Room("204",new Vector3(15.5f,4.03f,4.95f),new Vector3(15.5f,5.35f,11.8f),true);
            yield return Room("205",new Vector3(25.5f,4.03f,4.45f),new Vector3(25.4f,5.2f,10),true);
            yield return Room("301",new Vector3(-4.5f,8.03f,2.78f),new Vector3(-5,9.2f,6.1f),true);
            yield return Room("302",new Vector3(2.4f,8.03f,4.64f),new Vector3(5,9.15f,5.6f),true);
            yield return Room("303",new Vector3(10.5f,8.03f,4.85f),new Vector3(11.5f,9.15f,9.4f),true);
            yield return Room("304",new Vector3(-5,8.03f,-4.53f),new Vector3(-6.5f,9.15f,-6.28f),true);
            yield return Room("C03",new Vector3(5,8.03f,-.60f),new Vector3(-7,9.2f,-.25f),true);

            var ui=Find<UIStateManager>();
            yield return Room("UiWorld",new Vector3(-23,.03f,-7.65f),new Vector3(-17.5f,1.25f,-9.1f),false);
            var prompt=Find<InteractionPromptView>();
            player.GetComponent<PlayerInteraction>().enabled=false;
            prompt.Show("Nhặt thẻ an ninh");
            yield return UiShot("Prompt");
            prompt.Hide();
            Assert.That(ui.TryOpenInventory(),Is.True);yield return UiShot("Inventory");ui.CloseOverlay();
            var document=AssetDatabase.LoadAssetAtPath<TheLastShift.Inspect.DocumentDefinition>("Assets/_TheLastShift/Settings/Documents/patient_echo_017.asset");
            Assert.That(ui.TryOpenInspect(document),Is.True);yield return UiShot("Inspect");ui.CloseOverlay();
            var keypad=GameObject.Find("Keypad_203_Interaction").GetComponent<KeypadController>();
            Assert.That(keypad.TryInteract(inv),Is.True);yield return UiShot("Keypad");ui.CloseOverlay();
            Assert.That(ui.TryPause(),Is.True);yield return UiShot("Pause");
            Find<PauseSettingsView>().SettingsButton.onClick.Invoke();
            Assert.That(ui.State,Is.EqualTo(UIState.AudioSettings));yield return UiShot("Settings");ui.CloseOverlay();
            var chase=ui.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="ChaseWarning").gameObject;
            chase.SetActive(true);yield return UiShot("Chase");chase.SetActive(false);
            Assert.That(Find<WatcherGameOverView>().TryPresentCaught(GameOverCause.Subject017),Is.True);
            yield return Shot("GameOver");
            SelectSize(1920,1080);yield return Shot("GameOver1920");
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var ending=Find<LevelCompletionView>();
            Assert.That(GameObject.Find("Pickup_EscapeKey_205").GetComponent<PickupItem>().TryInteract(Find<PlayerInventory>()),Is.True);
            Assert.That(GameObject.Find("MainExitDoor_101").GetComponent<DoorController>().TryInteract(Find<PlayerInventory>()),Is.True);
            float until=Time.realtimeSinceStartup+8;
            while(!ending.IsCompleted&&Time.realtimeSinceStartup<until)yield return null;
            Assert.That(ending.IsCompleted,Is.True);ending.Sequence.SkipToCredits();
            yield return Shot("Credits1920");SelectSize(1366,768);yield return Shot("Credits");
            Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("MainMenu");yield return null;
            yield return Shot("MainMenu");SelectSize(1920,1080);yield return Shot("MainMenu1920");
            File.WriteAllLines(Path.Combine(output,"Cameras.csv"),new[]{"Name,Width,Height,CameraPosition,CameraRotation,Flashlight"}.Concat(shots));
            File.WriteAllLines(Path.Combine(output,"Frames.csv"),new[]{"Name,Ms,DrawCalls,SetPass,Triangles"}.Concat(frames));
        }
    }
}
#endif
