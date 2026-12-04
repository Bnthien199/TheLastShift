using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastShift.UI
{
    public static class DisplayPreferences
    {
        const string Prefix = "TLS.Display.";
        static readonly int[] Limits = {30,60,120,-1};
        static readonly float[] Scales = {.7f,.85f,1f};
        static readonly FullScreenMode[] Modes = {FullScreenMode.Windowed,FullScreenMode.FullScreenWindow,FullScreenMode.ExclusiveFullScreen};
        static UniversalRenderPipelineAsset original, runtime;
        static Vector2Int[] sizes;
        static int defaultMode, defaultResolution, defaultSync, defaultLimit;
        static bool loaded;
        public static float Sensitivity {get; private set;} = 1f;
        public static bool Counter {get; private set;}
        static int Limit, Sync, Resolution, Mode, Quality, Shadow, Scale;
        static FrameRateDisplay counterView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start()
        {
            loaded=false;
            Load();
            Apply(false);
            if(!Application.isEditor && (PlayerPrefs.HasKey(Prefix+"Resolution") || PlayerPrefs.HasKey(Prefix+"Mode"))) ApplyWindow();
            var go=new GameObject("FrameRateDisplay");
            UnityEngine.Object.DontDestroyOnLoad(go);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            go.AddComponent<WindowsVSyncPacing>();
#endif
            counterView=go.AddComponent<FrameRateDisplay>();
            counterView.enabled=Counter;
        }
        public static void Load()
        {
            if(loaded)return;
            loaded=true;
            original=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            runtime=null;
            var current=new Vector2Int(Screen.width,Screen.height);
            sizes=Screen.resolutions.Select(r=>new Vector2Int(r.width,r.height)).Append(current).Distinct().OrderBy(r=>r.x).ThenBy(r=>r.y).ToArray();
            var native=Screen.currentResolution;
            var preferred=new Vector2Int(native.width,native.height);
            defaultResolution=Array.IndexOf(sizes,preferred);
            if(defaultResolution<0)defaultResolution=Array.IndexOf(sizes,current);
            defaultMode=1;
            defaultSync=QualitySettings.vSyncCount>0?1:0;
            defaultLimit=Array.IndexOf(Limits,Application.targetFrameRate);
            if(defaultLimit<0)defaultLimit=3;
            Limit=Read("Limit",defaultLimit,4);Sync=Read("Sync",defaultSync,2);
            Resolution=Array.FindIndex(sizes,r=>r.x==PlayerPrefs.GetInt(Prefix+"Width",current.x)&&r.y==PlayerPrefs.GetInt(Prefix+"Height",current.y));
            if(Resolution<0)Resolution=defaultResolution;
            Mode=Read("Mode",Math.Max(0,Array.IndexOf(Modes,Screen.fullScreenMode)),3);Quality=Read("Quality",0,2);
            Shadow=Read("Shadow",0,3);Scale=Read("Scale",0,4);Counter=Read("Counter",0,2)==1;
            float sensitivity=PlayerPrefs.GetFloat(Prefix+"Sensitivity",1);
            Sensitivity=sensitivity>=.25f && sensitivity<=3f?sensitivity:1;
        }
        static int Read(string key,int fallback,int count)
        {
            int n=PlayerPrefs.GetInt(Prefix+key,fallback);
            return n>=0&&n<count?n:fallback;
        }
        public static void Flush() => PlayerPrefs.Save();
        public static void SetSensitivity(float value)
        {
            Sensitivity=Mathf.Clamp(value,.25f,3f);
            PlayerPrefs.SetFloat(Prefix+"Sensitivity",Sensitivity);
        }
        public static string Caption(int row)
        {
            switch(row){
                case 0:return "HIỆN FPS   "+(Counter?"BẬT":"TẮT");
                case 1:return "GIỚI HẠN FPS   "+(Sync==1?"THEO VSYNC":Limit==3?"TỰ DO":Limits[Limit].ToString());
                case 2:return "VSYNC   "+(Sync==1?"BẬT":"TẮT");
                case 3:return "ĐỘ PHÂN GIẢI   "+sizes[Resolution].x+" × "+sizes[Resolution].y;
                case 4:return "MÀN HÌNH   "+new[]{"CỬA SỔ","KHÔNG VIỀN","TOÀN MÀN HÌNH"}[Mode];
                case 5:return "CHẤT LƯỢNG   "+(Quality==0?"GỐC":"THẤP");
                case 6:return "BÓNG   "+new[]{"THEO CẤU HÌNH","GẦN","TẮT"}[Shadow];
                default:return "TỈ LỆ RENDER   "+(Scale==0?"TỰ ĐỘNG":Scales[Scale-1].ToString("P0"));
            }
        }
        public static void Cycle(int row)
        {
            switch(row){
                case 0:Counter=!Counter;break;
                case 1:Limit=(Limit+1)%4;Sync=0;break;
                case 2:Sync=1-Sync;break;
                case 3:Resolution=(Resolution+1)%sizes.Length;break;
                case 4:Mode=(Mode+1)%3;break;
                case 5:Quality=1-Quality;break;
                case 6:Shadow=(Shadow+1)%3;break;
                case 7:Scale=(Scale+1)%4;break;
            }
            if(row==3||row==4){
                ApplyWindow();
                PlayerPrefs.SetInt(Prefix+"Width",sizes[Resolution].x);
                PlayerPrefs.SetInt(Prefix+"Height",sizes[Resolution].y);
                PlayerPrefs.SetInt(Prefix+"Mode",Mode);
            }
            Apply(true);
        }
        static void ApplyWindow()
        {
            var size=sizes[Resolution];
            Screen.SetResolution(size.x,size.y,Modes[Mode]);
        }
        static void Apply(bool save)
        {
            QualitySettings.vSyncCount=Sync;
            Application.targetFrameRate=Sync==1?-1:Limits[Limit];
            if(original!=null && (runtime!=null || Quality+Shadow+Scale>0)){
                if(runtime==null){runtime=UnityEngine.Object.Instantiate(original); QualitySettings.renderPipeline=runtime;}
                runtime.renderScale=Scale==0?(Quality==0?original.renderScale:Mathf.Min(.75f,original.renderScale)):Scales[Scale-1];
                runtime.shadowDistance=Shadow==2?0:Shadow==1||Quality==1?Mathf.Min(14f,original.shadowDistance):original.shadowDistance;
            }
            if(counterView!=null)counterView.enabled=Counter;
            if(!save)return;
            string[] keys={"Limit","Sync","Quality","Shadow","Scale","Counter"};
            int[] values={Limit,Sync,Quality,Shadow,Scale,Counter?1:0};
            for(int i=0;i<keys.Length;i++)PlayerPrefs.SetInt(Prefix+keys[i],values[i]);
            PlayerPrefs.Save();
        }
        public static void Reset()
        {
            Limit=defaultLimit;Sync=defaultSync;Resolution=defaultResolution;Mode=defaultMode;Quality=Shadow=Scale=0;Counter=false;
            SetSensitivity(1);ApplyWindow();PlayerPrefs.DeleteKey(Prefix+"Mode");PlayerPrefs.DeleteKey(Prefix+"Width");PlayerPrefs.DeleteKey(Prefix+"Height");Apply(true);
        }
    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // Some Windows presentation paths acknowledge vSyncCount but never throttle the player.
    // Leave hardware sync requested and pace the CPU only after measuring sustained overshoot.
    internal sealed class WindowsVSyncPacing : MonoBehaviour
    {
        double windowStart, deadline, interval;
        int observedFrames;
        bool fallback;

        void ResetMeasurement()
        {
            windowStart = 0;
            observedFrames = 0;
            fallback = false;
        }

        void OnApplicationFocus(bool focused) => ResetMeasurement();

        void LateUpdate()
        {
            int sync = QualitySettings.vSyncCount;
            if (sync == 0 || !Application.isFocused)
            {
                if (windowStart != 0) ResetMeasurement();
                return;
            }

            double now = Time.realtimeSinceStartupAsDouble;
            // Read display properties once per measurement window instead of once per frame.
            if (windowStart == 0 || now - windowStart >= 1)
            {
                double hz = Screen.currentResolution.refreshRateRatio.value;
                if (!(hz >= 20 && hz <= 1000)) { ResetMeasurement(); return; }
                double period = sync / hz;
                if (windowStart == 0 || Math.Abs(interval - period) > 0.000001)
                {
                    fallback = false;
                    interval = period;
                }
                else if (!fallback && observedFrames / (now - windowStart) > 1.2 / interval)
                {
                    fallback = true;
                    deadline = now;
                }
                windowStart = now;
                observedFrames = 0;
            }
            observedFrames++;
            if (!fallback) return;

            // Drop missed deadlines after a hitch. Never try to recover by emitting a burst.
            if (now - deadline >= interval) deadline = now;
            int waitMs = (int)((deadline - now) * 1000);
            if (waitMs > 0) System.Threading.Thread.Sleep(waitMs);
            deadline += interval;
        }
    }
#endif
    public sealed class FrameRateDisplay : MonoBehaviour
    {
        int frames;float elapsed;string label="";
        void Update(){
            
            elapsed+=Time.unscaledDeltaTime;frames++;
            if(elapsed>=.5f){label=Mathf.RoundToInt(frames/elapsed)+" FPS";frames=0;elapsed=0;}
        }
        void OnEnable(){frames=0;elapsed=0;label="";}
        void OnGUI(){GUI.Box(new Rect(Screen.width-94,8,86,28),label);}
    }
}
