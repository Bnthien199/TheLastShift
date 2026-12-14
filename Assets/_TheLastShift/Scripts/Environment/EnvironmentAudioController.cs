using System;
using TheLastShift.Audio;
using System.Collections.Generic;
using UnityEngine;
using TheLastShift.AI;
using TheLastShift.Interaction;
using TheLastShift.Progression;
using UnityEngine.UI;
namespace TheLastShift.Environment
{
    [DisallowMultipleComponent]
    public sealed class EnvironmentAudioController : MonoBehaviour
    {
        [Serializable] public sealed class Zone
        {
            public string name;
            public Bounds bounds;
            public int priority;
            public AudioSource source;
            public AudioClip clip;
            [Range(0,1)] public float volume=.22f;
        }
        [SerializeField] private Transform listener;
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioClip hospitalAmbience;
        [SerializeField,Range(0,1)] private float ambienceVolume=.16f;
        [SerializeField,Min(.01f)] private float fadePerSecond=.25f;
        [SerializeField] private Zone[] zones=Array.Empty<Zone>();
        [SerializeField] private AudioSource generatorSource, fuseSource, keypadSource, watcherSource;
        [SerializeField] private AudioClip generatorStart, doorOpen, doorClose, fuseInstall, keypadSuccess, keypadFailure, watcherAlert, watcherChase, gameOver;
        // Tiếng máy phát chạy liên tục tại máy (phòng 104) sau khi khởi động. ApprovedAudioInstaller gán clip.
        [SerializeField] private AudioClip generatorRunning;
        [SerializeField] private GameProgressionManager progression;
        [SerializeField] private FuseBoxController fuseBox;
        [SerializeField] private KeypadController keypad;
        [SerializeField] private Button keypadConfirm;
        [SerializeField] private WatcherAI watcher;
        [SerializeField] private DoorController[] doors=Array.Empty<DoorController>();
        [SerializeField] private AudioSource[] doorSources=Array.Empty<AudioSource>();
        private readonly List<Action<DoorState>> doorHandlers=new List<Action<DoorState>>();
        private bool subscribed, started, sharedCaughtCue;
        public int SelectedZone {get;private set;}=-1;
        public int PlayedOneShots {get;private set;}
        public int ZoneCount => zones.Length;
        public bool GeneratorRunning => generatorSource!=null && generatorSource.isPlaying && generatorSource.clip==generatorRunning && generatorRunning!=null;
        private float generatorLoopAt=-1;
        private void OnEnable(){InitializeAudio();AudioPreferences.Changed+=ApplyPreferences;if(started)Subscribe();}
        private void Start(){started=true;Subscribe();}
        // Subscribe after all puzzle Awake handlers, so Confirm reads the completed submission.
        private void Subscribe()
        {
            if(subscribed)return;subscribed=true;
            if(progression!=null)progression.FlagChanged+=OnFlag;
            if(fuseBox!=null)fuseBox.Changed+=OnFuse;
            if(watcher!=null)watcher.StateChanged+=OnWatcher;
            if(keypadConfirm!=null)keypadConfirm.onClick.AddListener(OnKeypadConfirmed);
            for(int i=0;i<doors.Length;i++)
            {
                int index=i;
                Action<DoorState> handler=state=>OnDoor(index,state);
                doorHandlers.Add(handler);
                if(doors[i]!=null)doors[i].StateChanged+=handler;
            }
        }
        private void OnDisable()
        {
            AudioPreferences.Changed-=ApplyPreferences;
            if(subscribed)
            {
                if(progression!=null)progression.FlagChanged-=OnFlag;
                if(fuseBox!=null)fuseBox.Changed-=OnFuse;
                if(watcher!=null)watcher.StateChanged-=OnWatcher;
                if(keypadConfirm!=null)keypadConfirm.onClick.RemoveListener(OnKeypadConfirmed);
                for(int i=0;i<doors.Length && i<doorHandlers.Count;i++)if(doors[i]!=null)doors[i].StateChanged-=doorHandlers[i];
                doorHandlers.Clear();subscribed=false;
            }
            if(ambienceSource!=null)ambienceSource.Stop();
            StopGenerator();
            foreach(var zone in zones)if(zone!=null && zone.source!=null)zone.source.Stop();
        }
        public void InitializeAudio()
        {
            SelectedZone=-1;
            SetupLoop(ambienceSource,hospitalAmbience,false,ambienceVolume*AudioPreferences.Ambience);
            ApplyPreferences();
            foreach(var zone in zones)if(zone!=null)SetupLoop(zone.source,zone.clip,true,0);

        }
        private void ApplyPreferences()
        {
            bool caught=sharedCaughtCue||(watcher!=null&&watcher.State==WatcherState.Caught);
            if(ambienceSource!=null)ambienceSource.volume=Mathf.Clamp01((caught?.10f:ambienceVolume)*AudioPreferences.Ambience);
            for(int i=0;i<zones.Length;i++)if(zones[i]!=null&&zones[i].source!=null)zones[i].source.volume=Mathf.Clamp01(i==SelectedZone?zones[i].volume*AudioPreferences.Ambience:0);
            foreach(var source in new[]{generatorSource,fuseSource,keypadSource,watcherSource})AudioPreferences.ApplySFX(source);
            foreach(var source in doorSources)AudioPreferences.ApplySFX(source);
            if(caught&&watcherSource!=null)watcherSource.volume=.10f*AudioPreferences.SFX;
        }
        private static void SetupLoop(AudioSource source,AudioClip clip,bool spatial,float volume)
        {
            if(source==null)return;
            source.playOnAwake=false;source.loop=true;source.spatialBlend=spatial?1:0;
            source.rolloffMode=AudioRolloffMode.Logarithmic;source.minDistance=2;source.maxDistance=15;source.dopplerLevel=0;
            source.clip=clip;source.volume=Mathf.Clamp01(volume);
            if(clip==null){source.Stop();return;}
            if(Application.isPlaying && !source.isPlaying)source.Play();
        }
        private void Update()
        {
            if(listener!=null)TickAudio(listener.position,Time.unscaledDeltaTime);
            if(generatorLoopAt>=0 && Time.time>=generatorLoopAt){generatorLoopAt=-1;StartGeneratorLoop();}
        }
        // Tiếng khởi động phát trước, vòng lặp vào khi tiếng khởi động gần hết để nối liền.
        private void ScheduleGeneratorLoop()
        {
            if(generatorRunning==null || generatorSource==null)return;
            generatorLoopAt=Time.time+(generatorStart!=null?generatorStart.length*.8f:0);
        }
        public void StartGeneratorLoop()
        {
            if(generatorSource==null || generatorRunning==null || !Application.isPlaying || !isActiveAndEnabled)return;
            generatorSource.clip=generatorRunning;generatorSource.loop=true;
            generatorSource.spatialBlend=1;generatorSource.rolloffMode=AudioRolloffMode.Logarithmic;
            generatorSource.minDistance=2.5f;generatorSource.maxDistance=20;generatorSource.dopplerLevel=0;
            // Âm lượng giữ theo AudioPreferences.ApplySFX (mức gốc của nguồn × SFX), không đặt riêng.
            if(!generatorSource.isPlaying)generatorSource.Play();
        }
        private void StopGenerator()
        {
            generatorLoopAt=-1;
            if(generatorSource!=null && generatorSource.clip!=null && generatorSource.clip==generatorRunning){generatorSource.Stop();generatorSource.clip=null;generatorSource.loop=false;}
        }
        public void TickAudio(Vector3 observer,float deltaTime)
        {
            int selected=-1;int priority=int.MinValue;
            for(int i=0;i<zones.Length;i++)
                if(zones[i]!=null && zones[i].bounds.Contains(observer) && zones[i].priority>priority)
                {selected=i;priority=zones[i].priority;}
            SelectedZone=selected;
            for(int i=0;i<zones.Length;i++)
            {
                var zone=zones[i];if(zone==null || zone.source==null)continue;
                float target=i==selected && zone.clip!=null?zone.volume*AudioPreferences.Ambience:0;
                zone.source.volume=Mathf.MoveTowards(zone.source.volume,target,Mathf.Max(0,deltaTime)*fadePerSecond*AudioPreferences.Ambience);
                if(zone.clip==null || zone.source.volume<=0){if(zone.source.isPlaying)zone.source.Stop();}
                else if(Application.isPlaying && !zone.source.isPlaying)zone.source.Play();
            }
        }
        public bool PlayOptional(AudioSource source,AudioClip clip,float volume=1)
        {
            if(source==null || clip==null || !source.isActiveAndEnabled || !Application.isPlaying)return false;
            source.PlayOneShot(clip,Mathf.Clamp01(volume));PlayedOneShots++;return true;
        }
        internal void PlayDistantWardSound(bool relay)
        {
            // Both emitters are already spatialized and governed by SFX preferences.
            PlayOptional(relay ? generatorSource : fuseSource,relay ? fuseInstall : doorClose,relay ? .25f : .18f);
        }
        internal void PlayBenchResult(bool success) => PlayOptional(keypadSource,success ? keypadSuccess : keypadFailure,.4f);
        private void OnFlag(string flag)
        {
            if(flag==GameProgressionManager.PowerRestored){PlayOptional(generatorSource,generatorStart,.65f);ScheduleGeneratorLoop();}
            if(flag==GameProgressionManager.KeypadSolved)PlayOptional(keypadSource,keypadSuccess,.5f);
        }
        private void OnFuse(){PlayOptional(fuseSource,fuseInstall,.45f);}
        private void OnKeypadConfirmed()
        {
            if(keypad!=null && keypad.LastFeedback!="MÃ ĐÚNG. Đã mở khóa phòng điều khiển 204.")
                PlayOptional(keypadSource,keypadFailure,.4f);
        }
        private void OnDoor(int index,DoorState state)
        {
            if(index>=doorSources.Length)return;
            if(state==DoorState.Opening)PlayOptional(doorSources[index],doorOpen,.45f);
            else if(state==DoorState.Closing)PlayOptional(doorSources[index],doorClose,.45f);
        }
        public void PresentSharedCaughtCue()
        {
            if(sharedCaughtCue||watcherSource==null)return;StopGenerator();sharedCaughtCue=true;watcherSource.Stop();watcherSource.spatialBlend=0;ApplyPreferences();watcherSource.volume=.10f*AudioPreferences.SFX;PlayOptional(watcherSource,gameOver,.5f);
        }
        private void OnWatcher(WatcherState state)
        {
            if(state==WatcherState.Alert)PlayOptional(watcherSource,watcherAlert,.5f);
            else if(state==WatcherState.Chase)PlayOptional(watcherSource,watcherChase,.5f);
            else if(state==WatcherState.Caught)PresentSharedCaughtCue();
        }
    }
}