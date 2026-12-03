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
    public sealed class Stairwell10D11PlayTests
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
            var size=Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),Instance,null,new object[]{fixedSize,width,height,"10D.11 temporary capture"},null);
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
        static readonly string[] Views={"12_Below","12_Above","12_Mid","12_Fixture","23_Below","23_Above","23_Mid","23_Fixture"};
        static readonly Vector3[] Feet={
            new Vector3(1,.015f,-3.85f),new Vector3(5,4.015f,-3.05f),
            new Vector3(1.65f,2.015f,-13.45f),new Vector3(4.9f,2.45f,-11.1f),
            new Vector3(1,4.015f,-3.85f),new Vector3(5,8.015f,-3.05f),
            new Vector3(1.65f,6.015f,-13.45f),new Vector3(1.38f,5.18f,-8.55f)
        };
        static readonly Vector3[] Aim={
            new Vector3(1.36f,1.17f,-9.7f),new Vector3(4.73f,2.9f,-9.2f),
            new Vector3(4.62f,2.89f,-10.15f),new Vector3(3.15f,6.5f,-12.7f),
            new Vector3(1.36f,5.24f,-9.7f),new Vector3(4.72f,6.9f,-9.2f),
            new Vector3(4.62f,6.89f,-10.15f),new Vector3(-.66f,7.2f,-8.5f)
        };
        const string LogRoot="Logs/Prompt10D11/";
        static string V(Vector3 value)=>FormattableString.Invariant($"{value.x:F4}|{value.y:F4}|{value.z:F4}");
        static string Q(Quaternion value)=>FormattableString.Invariant($"{value.x:F5}|{value.y:F5}|{value.z:F5}|{value.w:F5}");

        [UnityTest,Timeout(240000)]
        public IEnumerator MatchedFirstPersonStairwells()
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
            bool after=GameObject.Find("StairVisuals10D11")!=null;
            string output=Path.GetFullPath(LogRoot+(after?"After":"Before"));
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
                for(int lamp=0;lamp<=1;lamp++)
                {
                    if(flash.IsOn!=(lamp==1))Assert.That(flash.TryToggle(),Is.True);
                    for(int view=0;view<Views.Length;view++)
                    {
                        player.transform.position=Feet[view];
                        camera.transform.rotation=Quaternion.LookRotation(Aim[view]-camera.transform.position);
                        for(int n=0;n<8;n++)yield return null;
                        float deadline=Time.realtimeSinceStartup+35;
                        while(ShaderUtil.anythingCompiling&&Time.realtimeSinceStartup<deadline)yield return null;
                        Assert.That(ShaderUtil.anythingCompiling,Is.False);
                        if(power==1&&lamp==0&&view%4<3)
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
            File.WriteAllLines(Path.Combine(output,"Captures.csv"),shots);
            File.WriteAllLines(Path.Combine(output,"Performance.csv"),frames);
        }
    }
}
#endif
