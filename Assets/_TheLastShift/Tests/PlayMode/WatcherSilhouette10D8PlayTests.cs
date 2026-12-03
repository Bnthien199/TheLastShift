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
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace TheLastShift.Tests
{
    public sealed class WatcherSilhouette10D8PlayTests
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
        WatcherAI watcher;
        CharacterController controller;
        NavMeshAgent agent;
        int width, height;
        const string Prefix="Logs/Prompt10D8/";
        static readonly Vector3 CameraPosition=new Vector3(-5.48f,5.68f,3.355f);
        static readonly Quaternion CameraRotation=Quaternion.LookRotation(new Vector3(-6.83f,5.35f,8.10f)-CameraPosition);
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.8 temporary capture"},null);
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
        void FrameCamera()
        {
            camera.transform.SetPositionAndRotation(CameraPosition,CameraRotation);
        }

        void SaveShot(string name)
        {
            FrameCamera();
            Assert.That(Screen.width,Is.EqualTo(width));
            Assert.That(Screen.height,Is.EqualTo(height));
            shots.Add(FormattableString.Invariant($"{name},{Screen.width},{Screen.height},{camera.transform.position.ToString("F4").Replace(',',';')},{camera.transform.rotation.ToString("F5").Replace(',',';')},{lighting.IsPowered},{flash.IsOn},{watcher.State},{watcher.transform.position.ToString("F4").Replace(',',';')},{agent.velocity.magnitude:F4},{Time.time:F4}"));
            ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
        }

        IEnumerator StaticShot(string name,bool torch,bool measure)
        {
            if(flash.IsOn!=torch)Assert.That(flash.TryToggle(),Is.True);
            FrameCamera();
            Canvas.ForceUpdateCanvases();
            for(int i=0;i<16;i++)yield return null;
            float deadline=Time.realtimeSinceStartup+30;
            while(ShaderUtil.anythingCompiling&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(ShaderUtil.anythingCompiling,Is.False,"Production shader variants still compiling");
            if(measure)
            {
                Assert.That(Time.captureFramerate,Is.Zero);
                for(int i=0;i<32;i++){FrameTimingManager.CaptureFrameTimings();yield return null;}
                for(int i=0;i<64;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    var sample=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0]:default;
                    var casters=shadowCounter==null?-1:Convert.ToInt32(shadowCounter.GetValue(null));
                    frames.Add(FormattableString.Invariant($"{width},{name},{i},{Time.unscaledDeltaTime*1000f:F4},{sample.cpuFrameTime:F4},{sample.cpuMainThreadFrameTime:F4},{sample.gpuFrameTime:F4},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles},{casters}"));
                }
            }
            SaveShot(name);
            for(int i=0;i<3;i++)yield return null;
        }

        void CheckPower(bool on)
        {
            lighting.RefreshPowerState();
            Assert.That(lighting.IsPowered,Is.EqualTo(on));
            Assert.That(lighting.CircuitCount,Is.EqualTo(30));
            Assert.That(Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length,Is.EqualTo(33));
            var settings=new SerializedObject(lighting).FindProperty("circuits");
            for(int i=0;i<settings.arraySize;i++)
            {
                var row=settings.GetArrayElementAtIndex(i);
                var light=(Light)row.FindPropertyRelative("light").objectReferenceValue;
                Assert.That(light,Is.Not.Null);
                float expected=row.FindPropertyRelative(on?"poweredIntensity":"emergencyIntensity").floatValue;
                Assert.That(light.intensity,Is.EqualTo(expected).Within(.001f),light.name);
                Assert.That(light.enabled,Is.EqualTo(expected>0),light.name);
                powerChecks.Add(FormattableString.Invariant($"{width},{on},{light.name},{expected:F3},{light.enabled},{light.shadows}"));
            }
        }

        IEnumerator OpenRoom()
        {
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            player=GameObject.Find("Player");
            camera=Camera.main;
            lighting=Find<LightingStateController>();
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            controller=player.GetComponent<CharacterController>();
            controller.enabled=false;
            flash=player.GetComponent<FlashlightController>();
            watcher=Find<WatcherAI>();
            agent=watcher.GetComponent<NavMeshAgent>();
            Assert.That(flash.TryToggle(),Is.False,"Flashlight requires pickup");
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(Find<PlayerInventory>()),Is.True);
            player.transform.position=new Vector3(-5.48f,4.03f,3.40f);
            FrameCamera();
            yield return new WaitForSecondsRealtime(2.7f);
        }

        IEnumerator Encounter()
        {
            Time.captureFramerate=60;
            player.transform.position=new Vector3(-5.48f,4.025f,3.11f);
            controller.enabled=true;
            Physics.SyncTransforms();
            var trigger=Find<WatcherRevealTrigger>();
            var start=watcher.transform.position;
            var chaseStart=Vector3.zero;
            var videoFolder=Path.Combine(output,"Video");
            bool video=isAfter&&width==1366;
            if(video)Directory.CreateDirectory(videoFolder);
            var videoRows=new List<string>();
            var videoAliases=new List<KeyValuePair<int,string>>();
            bool reveal=false,moved=false,chase=false,approach=false;
            int first=-1,approachFrame=-1;
            for(int i=0;i<960;i++)
            {
                float step=player.transform.position.z<3.41f?.045f:0;
                controller.Move(new Vector3(0,-.025f,step));
                FrameCamera();
                yield return null;

                if(watcher.State==WatcherState.Caught)break;
                string still=null;
                if(!reveal&&trigger.HasActivated)
                {
                    Assert.That(watcher.State,Is.EqualTo(WatcherState.Patrol));
                    Assert.That(Vector3.Distance(start,watcher.transform.position),Is.LessThan(.12f));
                    SaveShot(still="Reveal");
                    reveal=true;first=i;
                }
                if(reveal&&!moved&&Vector3.Distance(start,watcher.transform.position)>.18f&&agent.velocity.magnitude>.15f)
                { SaveShot(still="FirstMotion");moved=true; }
                if(!chase&&watcher.State==WatcherState.Chase)
                {
                    SaveShot(still="EarlyChase");
                    chase=true;chaseStart=watcher.transform.position;
                }
                if(chase&&!approach&&watcher.State==WatcherState.Chase&&agent.velocity.magnitude>.2f&&
                    Vector3.Distance(chaseStart,watcher.transform.position)>.55f&&
                    Vector3.Distance(chaseStart,player.transform.position)-Vector3.Distance(watcher.transform.position,player.transform.position)>.36f)
                { SaveShot(still="Approach");approach=true;approachFrame=i; }
                if(video&&first>=0&&(i-first)%3==0&&videoRows.Count<180)
                {
                    var id=videoRows.Count;
                    if(still==null)
                        ScreenCapture.CaptureScreenshot(Path.Combine(videoFolder,id.ToString("D4")+".png"));
                    else
                        videoAliases.Add(new KeyValuePair<int,string>(id,still));
                    videoRows.Add(FormattableString.Invariant($"{id},{i},{watcher.State},{agent.velocity.magnitude:F4}"));
                }
                if(approach&&i-approachFrame>=9)break;
            }
            Assert.That(reveal&&moved&&chase&&approach,Is.True,
                $"Actual trigger/AI/agent events: reveal={reveal} moved={moved} chase={chase} approach={approach} state={watcher.State} position={watcher.transform.position} player={player.transform.position} issue={watcher.LastNavigationIssue}");
            if(video)
            {
                foreach(var alias in videoAliases)
                    File.Copy(Path.Combine(output,alias.Value+".png"),Path.Combine(videoFolder,alias.Key.ToString("D4")+".png"),true);
                File.WriteAllLines(Path.Combine(videoFolder,"Frames.csv"),new[]{"Id,SimulationFrame,State,Speed"}.Concat(videoRows));
            }
            Time.captureFramerate=0;
        }

        IEnumerator CaptureResolution(int w,int h)
        {
            width=w;height=h;SelectSize(w,h);
            yield return OpenRoom();
            isAfter=AssetDatabase.GetAssetPath(watcher.GetComponentsInChildren<MeshRenderer>(true).Single(x=>x.name=="Body").sharedMaterial).Contains("Prompt10D8");
            output=Path.GetFullPath(Prefix+(isAfter?"After":"Before")+"/"+width);
            Directory.CreateDirectory(output);

            CheckPower(false);
            yield return StaticShot("PowerOff_TorchOff",false,true);
            yield return StaticShot("PowerOff_TorchOn",true,false);
            controller.enabled=true;
            Physics.SyncTransforms();
            for(int i=0;i<8;i++){controller.Move(Vector3.forward*.035f+Vector3.down*.025f);yield return null;}
            Assert.That(watcher.State,Is.EqualTo(WatcherState.Dormant),"Power OFF must not activate Watcher even at reveal");
            for(int i=0;i<28;i++){controller.Move(Vector3.back*.045f+Vector3.down*.025f);yield return null;}
            controller.enabled=false;
            player.transform.position=new Vector3(-5.48f,4.03f,3.11f);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            CheckPower(true);
            yield return StaticShot("PowerOn_TorchOn",true,false);
            yield return StaticShot("PowerOn_TorchOff",false,true);
            Assert.That(watcher.State,Is.EqualTo(WatcherState.Dormant));
            yield return Encounter();
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator NativeWatcherRevealChaseAndMatchedFrames()
        {
            oldBackground=Application.runInBackground;
            oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;
            Time.captureFramerate=0;
            Time.timeScale=1;
            initialQuality=QualitySettings.GetQualityLevel();
            using(var current=System.Diagnostics.Process.GetCurrentProcess())editorPid=current.Id;
            var editors=System.Diagnostics.Process.GetProcessesByName("Unity");
            int count=editors.Count(p=>p.MainWindowHandle!=IntPtr.Zero);
            foreach(var process in editors)process.Dispose();
            Assert.That(count,Is.EqualTo(1));
            shadowCounter=typeof(UnityStats).GetProperty("shadowCasters",BindingFlags.Public|BindingFlags.Static);
            InitGameView();
            yield return CaptureResolution(1920,1080);
            yield return CaptureResolution(1366,768);
            var root=Path.GetDirectoryName(output);
            Assert.That(QualitySettings.GetQualityLevel(),Is.EqualTo(initialQuality));
            File.WriteAllLines(Path.Combine(root,"Cameras.csv"),new[]{"Name,Width,Height,CameraPosition,CameraRotation,Power,Flashlight,State,ActorPosition,AgentSpeed,GameTime"}.Concat(shots));
            File.WriteAllLines(Path.Combine(root,"Frames.csv"),new[]{"Width,Name,Sample,FrameMs,CpuMs,CpuMainMs,GpuMs,DrawCalls,SetPass,Triangles,ShadowCasters"}.Concat(frames));
            File.WriteAllLines(Path.Combine(root,"Power.csv"),new[]{"Width,Power,Light,Intensity,Enabled,Shadows"}.Concat(powerChecks));
            File.WriteAllText(Path.Combine(root,"Context.txt"),
                $"EditorPID={editorPid}\nInteractiveEditors={count}\nQuality={QualitySettings.names[initialQuality]}\nGPU={SystemInfo.graphicsDeviceName}\nAPI={SystemInfo.graphicsDeviceType}\nFrameTiming={FrameTimingManager.IsFeatureEnabled()}\n");
        }
    }
}
#endif
