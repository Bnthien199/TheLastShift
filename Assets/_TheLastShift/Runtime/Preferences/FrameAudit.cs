using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Profiling;

namespace TheLastShift.UI
{
    // Optional QA recording. Launch the standalone player with -tls-frame-audit.
    public sealed class FrameAudit : MonoBehaviour
    {
        const int SampleCount=600;
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly float[] intervals=new float[SampleCount];
        readonly double[] gpu=new double[SampleCount];
        ProfilerRecorder gc,draws,passes,memory;
        int count,warmup;
        long allocated,drawSum,passSum;
        string scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(Application.isEditor || Array.IndexOf(System.Environment.GetCommandLineArgs(),"-tls-frame-audit")<0)return;
            var go=new GameObject("Frame audit");
            DontDestroyOnLoad(go);
            go.AddComponent<FrameAudit>();
        }

        void OnEnable()
        {
            gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            passes=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
            memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
        }

        void Update()
        {
            string active=SceneManager.GetActiveScene().name;
            if(active!=scene){scene=active;warmup=0;count=0;allocated=drawSum=passSum=0;}
            FrameTimingManager.CaptureFrameTimings();
            if(warmup++<120)return;
            intervals[count]=Time.unscaledDeltaTime*1000;
            gpu[count]=FrameTimingManager.GetLatestTimings(1,timing)>0?timing[0].gpuFrameTime:0;
            if(gc.Valid)allocated+=gc.LastValue;
            if(draws.Valid)drawSum+=draws.LastValue;
            if(passes.Valid)passSum+=passes.LastValue;
            if(++count<SampleCount)return;
            Array.Sort(intervals);
            double total=0,tail=0,gpuTotal=0;int gpuCount=0;
            for(int i=0;i<count;i++){
                total+=intervals[i];
                if(i>=count-count/100)tail+=intervals[i];
                if(gpu[i]>0){gpuTotal+=gpu[i];gpuCount++;}
            }
            Debug.Log(FormattableString.Invariant($"TLS_FRAME_AUDIT scene={scene} resolution={Screen.width}x{Screen.height} n={count} fps={1000*count/total:F2} low1={1000*(count/100)/tail:F2} maxMs={intervals[count-1]:F3} gpuMs={(gpuCount==0?-1:gpuTotal/gpuCount):F3} gcBytes={(gc.Valid?allocated/count:-1)} draws={(draws.Valid?drawSum/count:-1)} setPass={(passes.Valid?passSum/count:-1)} usedBytes={(memory.Valid?memory.LastValue:-1)}"));
            count=0;allocated=drawSum=passSum=0;
        }

        void OnDisable(){gc.Dispose();draws.Dispose();passes.Dispose();memory.Dispose();}
    }
}

