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
using TheLastShift.Environment;
using TheLastShift.Progression;
using TheLastShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class CinematicLighting10D7PlayTests
    {
        readonly List<string> shots=new List<string>();
        readonly List<string> frames=new List<string>();
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly List<string> powerChecks=new List<string>();
        LightingStateController lighting;
        PropertyInfo shadowCounter;
        int initialQuality;
        int editorPid;
        bool isAfter;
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.7 temporary capture"},null);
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
                Assert.That(Time.captureFramerate,Is.Zero);
                for(int i=0;i<32;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                }
                for(int i=0;i<64;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    var got=FrameTimingManager.GetLatestTimings(1,timing);
                    var f=got>0?timing[0]:default;
                    var shadow=shadowCounter==null?-1:Convert.ToInt32(shadowCounter.GetValue(null));
                    frames.Add(FormattableString.Invariant($"{name},{i},{Time.unscaledDeltaTime*1000f:F4},{f.cpuFrameTime:F4},{f.cpuMainThreadFrameTime:F4},{f.gpuFrameTime:F4},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{shadow}"));
                }
            }
            Assert.That(Screen.width,Is.EqualTo(1920));
            Assert.That(Screen.height,Is.EqualTo(1080));
            shots.Add(FormattableString.Invariant($"{name},{Screen.width},{Screen.height},{camera.transform.position.ToString("F4").Replace(',',';')},{camera.transform.rotation.ToString("F5").Replace(',',';')},{lighting.IsPowered},{flash.IsOn},{QualitySettings.GetQualityLevel()},{camera.fieldOfView:F3}"));
            ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
            for(int i=0;i<4;i++)yield return null;
        }
        IEnumerator Room(string name,Vector3 position,Vector3 aim,bool lamp,bool sample)
        {
            player.transform.position=position;
            camera.transform.rotation=Quaternion.LookRotation(aim-camera.transform.position);
            if(flash.IsOn!=lamp)Assert.That(flash.TryToggle(),Is.True);
            yield return Shot(name,sample);
        }

        void CheckPower(string room,bool expected)
        {
            lighting.RefreshPowerState();
            Assert.That(lighting.IsPowered,Is.EqualTo(expected));
            Assert.That(lighting.CircuitCount,Is.EqualTo(30));
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length,Is.EqualTo(33));
            var settings=new SerializedObject(lighting).FindProperty("circuits");
            for(int i=0;i<settings.arraySize;i++)
            {
                var circuit=settings.GetArrayElementAtIndex(i);
                var light=(Light)circuit.FindPropertyRelative("light").objectReferenceValue;
                Assert.That(light,Is.Not.Null);
                float value=circuit.FindPropertyRelative(expected?"poweredIntensity":"emergencyIntensity").floatValue;
                Assert.That(light.intensity,Is.EqualTo(value).Within(.001f),light.name);
                Assert.That(light.enabled,Is.EqualTo(value>0),light.name);
                powerChecks.Add(FormattableString.Invariant($"{room},{expected},{light.name},{light.intensity:F3},{light.enabled},{light.shadows}"));
            }
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator MatchedProductionLightingAndPower()
        {
            oldBackground=Application.runInBackground;
            oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;
            Time.captureFramerate=0;
            Time.timeScale=1;
            initialQuality=QualitySettings.GetQualityLevel();
            using(var current=System.Diagnostics.Process.GetCurrentProcess()) editorPid=current.Id;
            var editors=System.Diagnostics.Process.GetProcessesByName("Unity");
            int visibleEditors=editors.Count(p=>p.MainWindowHandle!=IntPtr.Zero);
            foreach(var process in editors)process.Dispose();
            Assert.That(visibleEditors,Is.EqualTo(1),"Frame sampling requires a single interactive Unity Editor");
            shadowCounter=typeof(UnityStats).GetProperty("shadowCasters",BindingFlags.Static|BindingFlags.Public);
            InitGameView();
            SelectSize(1920,1080);

            yield return OpenRoom();
            isAfter=AssetDatabase.GetAssetPath(GameObject.Find("D6_HorrorHeroRooms").GetComponentsInChildren<MeshRenderer>()
                .Single(r=>r.name=="D6_AgedClinicalEnamel"&&r.transform.parent.name=="202_OperatingServices").sharedMaterial).Contains("Prompt10D7");
            output=Path.GetFullPath("Logs/Prompt10D7/"+(isAfter?"After":"Before"));
            Directory.CreateDirectory(output);
            var wide202=new Vector3(-5.52f,4.03f,3.25f);
            var aim202=new Vector3(-5.60f,5.82f,10.0f);
            CheckPower("202",false);
            yield return Room("202_Off",wide202,aim202,false,true);
            yield return Room("202_OffTorch",wide202,aim202,true,false);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            CheckPower("202",true);
            yield return Room("202_Wide",wide202,aim202,false,true);
            yield return Room("202_Equipment",new Vector3(-8.14f,4.03f,8.04f),new Vector3(-5.55f,5.85f,10.72f),false,true);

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
            var wide303=new Vector3(10.42f,8.03f,2.77f);
            var aim303=new Vector3(12.5f,9.8f,7.80f);
            CheckPower("303",false);
            yield return Room("303_Off",wide303,aim303,false,true);
            yield return Room("303_OffTorch",wide303,aim303,true,false);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            CheckPower("303",true);
            yield return Room("303_Wide",wide303,aim303,false,true);
            yield return Room("303_Equipment",new Vector3(10.65f,8.03f,7.66f),new Vector3(12.7f,9.70f,6.24f),false,true);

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

            Assert.That(QualitySettings.GetQualityLevel(),Is.EqualTo(initialQuality));
            File.WriteAllLines(Path.Combine(output,"Cameras.csv"),new[]{"Name,Width,Height,CameraPosition,CameraRotation,Power,Flashlight,QualityLevel,Fov"}.Concat(shots));
            File.WriteAllLines(Path.Combine(output,"Frames.csv"),new[]{"Name,Sample,FrameMs,CpuMs,CpuMainMs,GpuMs,DrawCalls,SetPass,Triangles,ShadowCasters"}.Concat(frames));
            File.WriteAllLines(Path.Combine(output,"Power.csv"),new[]{"Room,Power,Light,Intensity,Enabled,Shadows"}.Concat(powerChecks));
            File.WriteAllText(Path.Combine(output,"Context.txt"),
                $"EditorPID={editorPid}\nInteractiveEditors={visibleEditors}\nQuality={QualitySettings.names[initialQuality]}\n"+ 
                $"GPU={SystemInfo.graphicsDeviceName}\nAPI={SystemInfo.graphicsDeviceType}\nFrameTiming={FrameTimingManager.IsFeatureEnabled()}\n");
        }

        IEnumerator OpenRoom()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            player=GameObject.Find("Player");
            camera=Camera.main;
            lighting=Find<LightingStateController>();
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            flash=player.GetComponent<FlashlightController>();
            Assert.That(flash.IsOn,Is.False);
            Assert.That(flash.TryToggle(),Is.False,"Production flashlight requires pickup");
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(Find<PlayerInventory>()),Is.True);
            yield return new WaitForSecondsRealtime(2.7f);
        }
    }
}
#endif
