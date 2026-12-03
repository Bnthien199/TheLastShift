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
    public sealed class IncidentFocus10D13PlayTests
    {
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.13 temporary capture"},null);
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
        static readonly string[] Views={"101","102","103","104","105","201","202","203","204","205","301","302","303","304","C01","C02","C03","S12","S23","Near202","Near205","Near303","Landing12","Landing23","Bench02"};
        static readonly Vector3[] Feet={new Vector3(-23f,0.03f,-6.8f),new Vector3(-7.9f,0.03f,4.5f),new Vector3(5.9f,0.03f,4.5f),new Vector3(16f,0.03f,4.3f),new Vector3(27.5f,0.03f,-4.3f),new Vector3(-16.4f,4.03f,5.6f),new Vector3(-7.4f,4.03f,4.1f),new Vector3(5.1f,4.03f,4.55f),new Vector3(14.4f,4.03f,6.8f),new Vector3(24.15f,4.03f,5.45f),new Vector3(-6.7f,8.03f,2.99f),new Vector3(1.35f,8.03f,3.0f),new Vector3(8.25f,8.03f,4.7f),new Vector3(-3.65f,8.03f,-3.22f),new Vector3(8f,0.03f,1.0f),new Vector3(4f,4.03f,-1.25f),new Vector3(5f,8.03f,-0.9f),new Vector3(5f,4.015f,-3.05f),new Vector3(5f,8.015f,-3.05f),new Vector3(-4.02f,4.03f,7.29f),new Vector3(24.96f,4.03f,8.04f),new Vector3(10.83f,8.03f,5.94f),new Vector3(2.58f,2.03f,-13.38f),new Vector3(2.6f,6.03f,-13.38f),new Vector3(8.72f,4.03f,-0.55f)};
        static readonly Vector3[] Aim={new Vector3(-17.8f,0.97f,-9.1f),new Vector3(-5.85f,0.96f,8.2f),new Vector3(5.4f,0.87f,9.4f),new Vector3(18.65f,1.0f,9.6f),new Vector3(26.2f,0.8f,-9.4f),new Vector3(-15f,4.9f,10.4f),new Vector3(-5.2f,4.86f,9.2f),new Vector3(7.2f,4.94f,9.2f),new Vector3(15.65f,5.03f,11.65f),new Vector3(25.8f,4.9f,10.1f),new Vector3(-4.9f,8.92f,5.75f),new Vector3(4.6f,8.95f,5.7f),new Vector3(11.35f,9.05f,9.6f),new Vector3(-6.25f,8.85f,-6.15f),new Vector3(16f,1.1f,-0.25f),new Vector3(13f,5.05f,-0.2f),new Vector3(-6.3f,9.05f,-0.25f),new Vector3(4.6f,2.6f,-11f),new Vector3(4.6f,6.6f,-11f),new Vector3(-5.34f,4.74f,8.92f),new Vector3(25.9f,4.6f,9.9f),new Vector3(12.3f,8.57f,6.58f),new Vector3(6.6f,3.0f,-12.95f),new Vector3(6.5f,7.13f,-12.92f),new Vector3(12.08f,4.9f,-2.05f)};
        const string LogRoot="Logs/Prompt10D13/";
        static string V(Vector3 value)=>FormattableString.Invariant($"{value.x:F4}|{value.y:F4}|{value.z:F4}");
        static string Q(Quaternion value)=>FormattableString.Invariant($"{value.x:F5}|{value.y:F5}|{value.z:F5}|{value.w:F5}");

        [UnityTest,Timeout(90000)]
        public IEnumerator CheckTransferAtObliqueAngles()
        {
            oldBackground=Application.runInBackground;
            oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;
            InitGameView();
            SelectSize(1920,1080);
            yield return SceneManager.LoadSceneAsync("HospitalLevel");
            yield return null;
            var player=GameObject.Find("Player");
            var flash=player.GetComponent<FlashlightController>();
            var inventory=player.GetComponent<PlayerInventory>();
            var pickup=GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>();
            Assert.That(pickup.TryInteract(inventory),Is.True);
            if(!flash.IsOn)Assert.That(flash.TryToggle(),Is.True);
            Find<GameProgressionManager>().SetFlag(GameProgressionManager.PowerRestored);
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            var controller=player.GetComponent<CharacterController>();
            controller.enabled=false;
            var camera=player.GetComponentInChildren<Camera>();
            string output=Path.GetFullPath("Logs/Prompt10D13/Oblique");
            Directory.CreateDirectory(output);
            var locations=new[]{"Near202","Near205","Near303"};
            foreach(string location in locations)
            {
                int index=Array.IndexOf(Views,location);
                var aim=Aim[index];
                var feet=Feet[index];
                var tangent=Vector3.Cross(Vector3.up,(aim-feet).normalized).normalized;
                for(int frame=0;frame<13;frame++)
                {
                    // A short lateral camera pass plus a return to the starting pose.
                    float offset=(frame<=6?frame:12-frame)*.040f;
                    var position=feet+tangent*offset;
                    Assert.That(Physics.CheckCapsule(position+Vector3.up*(controller.radius+.015f),
                        position+Vector3.up*(controller.height-controller.radius),controller.radius,
                        ~0,QueryTriggerInteraction.Ignore),Is.False,location+" camera space");
                    player.transform.position=position;
                    camera.transform.rotation=Quaternion.LookRotation(aim-camera.transform.position);
                    for(int settle=0;settle<3;settle++)yield return null;
                    string file=Path.Combine(output,location+"_"+frame.ToString("D2")+".png");
                    ScreenCapture.CaptureScreenshot(file);
                    for(int settle=0;settle<3;settle++)yield return null;
                }
            }
        }


        [UnityTest,Timeout(240000)]
        public IEnumerator MatchedHospitalViews()
        {
            oldBackground=Application.runInBackground;oldCaptureRate=Time.captureFramerate;
            Application.runInBackground=true;Time.captureFramerate=0;Time.timeScale=1;
            InitGameView();SelectSize(1920,1080);
            yield return SceneManager.LoadSceneAsync("HospitalLevel");yield return null;
            var player=GameObject.Find("Player");
            player.GetComponent<FirstPersonController>().SetGameplayInputEnabled(false);
            player.GetComponent<CharacterController>().enabled=false;
            var camera=player.GetComponentInChildren<Camera>();
            var flash=player.GetComponent<FlashlightController>();
            var inventory=player.GetComponent<PlayerInventory>();
            var progression=Find<GameProgressionManager>();
            var lighting=Find<LightingStateController>();
            Assert.That(GameObject.Find("Pickup_FlashlightPickup_101").GetComponent<PickupItem>().TryInteract(inventory),Is.True);
            Assert.That(lighting.IsPowered,Is.False);
            string stage=GameObject.Find("Incident_203_Objects").GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Focus13_")?"After":"Before";
            string output=Path.GetFullPath(LogRoot+stage);
            Directory.CreateDirectory(output);
            var shots=new List<string>{"Image,Position,Quaternion,Powered,Flashlight,Quality,Width,Height,FOV"};
            var frames=new List<string>{"View,Frame,EditorFrameMs,CpuFrameMs,CpuMainMs,GpuFrameMs,DrawCalls,SetPass,Triangles"};
            var timing=new FrameTiming[1];
            var live=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Renderer>())
                .Where(r=>r.enabled).ToArray();
            var mats=live.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().Count();
            long triangles=0;
            foreach(var r in live)
            {
                var filter=r.GetComponent<MeshFilter>();
                var m=r is SkinnedMeshRenderer skin?skin.sharedMesh:filter!=null?filter.sharedMesh:null;
                if(m==null)continue;
                for(int i=0;i<m.subMeshCount;i++)if(m.GetTopology(i)==MeshTopology.Triangles)triangles+=(long)m.GetIndexCount(i)/3;
            }
            var running=System.Diagnostics.Process.GetProcessesByName("Unity");
            File.WriteAllText(Path.Combine(output,"Context.txt"),
                $"EditorPID={System.Diagnostics.Process.GetCurrentProcess().Id}\nUnityProcesses={running.Length}\n"+
                $"Quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}\nGPU={SystemInfo.graphicsDeviceName}\n"+
                $"API={SystemInfo.graphicsDeviceType}\nFrameTiming={FrameTimingManager.IsFeatureEnabled()}\n"+
                $"ActiveRenderers={live.Length}\nTriangleInstances={triangles}\nDistinctMaterials={mats}\n");

            for(int power=0;power<=1;power++)
            {
                if(power==1)
                {
                    // Beauty/photo states only. Traversal verifies the real generator separately.
                    progression.SetFlag(GameProgressionManager.PowerRestored);
                }
                Assert.That(lighting.IsPowered,Is.EqualTo(power==1));
                for(int lamp=1;lamp<=1;lamp++)
                {
                    if(flash.IsOn!=(lamp==1))Assert.That(flash.TryToggle(),Is.True);
                    for(int view=0;view<Views.Length;view++)
                    {
                        string viewName=Views[view];
                        if(power==0 && !(viewName=="202"||viewName=="205"||viewName=="303"||viewName=="C02"||viewName=="S12"||viewName=="S23"))continue;
                        player.transform.position=Feet[view];
                        camera.transform.rotation=Quaternion.LookRotation(Aim[view]-camera.transform.position);
                        for(int n=0;n<8;n++)yield return null;
                        float deadline=Time.realtimeSinceStartup+35;
                        while(ShaderUtil.anythingCompiling&&Time.realtimeSinceStartup<deadline)yield return null;
                        Assert.That(ShaderUtil.anythingCompiling,Is.False);
                        if(power==1 && view<19)
                        {
                            for(int n=0;n<24;n++){FrameTimingManager.CaptureFrameTimings();yield return null;}
                            for(int n=0;n<48;n++)
                            {
                                FrameTimingManager.CaptureFrameTimings();yield return null;
                                var t=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0]:default;
                                frames.Add(FormattableString.Invariant($"{Views[view]},{n},{Time.unscaledDeltaTime*1000:F4},{t.cpuFrameTime:F4},{t.cpuMainThreadFrameTime:F4},{t.gpuFrameTime:F4},{UnityStats.drawCalls},{UnityStats.setPassCalls},{UnityStats.triangles}"));
                            }
                        }
                        string file=$"{Views[view]}_P{power}_F{lamp}.png";
                        Assert.That(Screen.width,Is.EqualTo(1920));Assert.That(Screen.height,Is.EqualTo(1080));
                        shots.Add(FormattableString.Invariant($"{file},{V(camera.transform.position)},{Q(camera.transform.rotation)},{lighting.IsPowered},{flash.IsOn},{QualitySettings.GetQualityLevel()},{Screen.width},{Screen.height},{camera.fieldOfView:F3}"));
                        ScreenCapture.CaptureScreenshot(Path.Combine(output,file));
                        for(int n=0;n<5;n++)yield return null;
                    }
                }
            }
            Assert.That(shots.Count,Is.EqualTo(32));
            File.WriteAllLines(Path.Combine(output,"Captures.csv"),shots);
            File.WriteAllLines(Path.Combine(output,"Performance.csv"),frames);
        }
    }
}
#endif
