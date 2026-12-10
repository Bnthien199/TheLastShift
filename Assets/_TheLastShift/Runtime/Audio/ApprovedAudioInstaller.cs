using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheLastShift.AI;
using TheLastShift.Environment;
using TheLastShift.Player;
using TheLastShift.UI;
namespace TheLastShift.Audio
{
    public static class ApprovedAudioInstaller
    {
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){SceneManager.sceneLoaded-=Install;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
        // One-time compatibility binding for the accepted controllers' private serialized slots.
        // No event duplication, per-frame reflection, or editor-time scene mutation.
        static void Set(object target,string name,object value)
        {
            var field=target.GetType().GetField(name,Fields);
            if(field==null)throw new MissingFieldException(target.GetType().FullName,name);
            field.SetValue(target,value);
        }
        static T Get<T>(object target,string name){return (T)target.GetType().GetField(name,Fields).GetValue(target);}
        static void Install(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!="HospitalLevel")return;
            var library=Resources.Load<HospitalAudioLibrary>("HospitalAudioLibrary");
            if(library==null){Debug.LogWarning("Approved audio library missing; existing null-safe audio remains available.");return;}
            foreach(var env in UnityEngine.Object.FindObjectsByType<EnvironmentAudioController>())
            {
                if(env.gameObject.scene!=scene)continue;
                string[] slots={"hospitalAmbience","generatorStart","doorOpen","doorClose","fuseInstall","keypadSuccess","keypadFailure","watcherAlert","watcherChase","gameOver"};
                foreach(var slot in slots)Set(env,slot,typeof(HospitalAudioLibrary).GetField(slot).GetValue(library));
                // Tiếng máy phát chạy: chỉ vang tại máy sau khi khởi động (EnvironmentAudioController.OnFlag).
                Set(env,"generatorRunning",library.generatorLoop);
                Set(env,"ambienceVolume",library.AmbienceVolume(.10f));
                Set(env,"fadePerSecond",Mathf.Max(.01f,.25f*library.ambienceGain));
                var zones=Get<EnvironmentAudioController.Zone[]>(env,"zones");
                for(int i=0;i<zones.Length;i++)if(zones[i]!=null)
                {
                    // Existing zone order: corridors, Engineering 104, Operating Theater 202.
                    // Phòng 104 không còn phát tiếng máy phát theo vùng: máy chưa bật thì phải im,
                    // khi bật thì tiếng chạy phát định vị tại máy (generatorRunning ở trên).
                    zones[i].clip=i==3?library.electrical:library.hospitalAmbience;
                    zones[i].volume=library.AmbienceVolume(i<2?.075f:.20f);
                }
                env.InitializeAudio();
                // Caught uses the global ambience source for its sting: preserve its accepted gain.
                env.gameObject.AddComponent<SharedAmbienceCueGain>().Initialize(env,Get<AudioSource>(env,"ambienceSource"),Get<WatcherAI>(env,"watcher"),.10f);
                if(env.GetComponent<EndingAudioPresentation>()==null)
                    env.gameObject.AddComponent<EndingAudioPresentation>().Initialize(library,Get<AudioSource>(env,"ambienceSource"),Get<AudioSource>(env,"watcherSource"));
            }
            foreach(var movement in UnityEngine.Object.FindObjectsByType<WatcherAudioController>())
            {
                if(movement.gameObject.scene!=scene)continue;
                // Bước chân nặng riêng của quái; bộ bê tông nhẹ để dành cho người chơi.
                Set(movement,"footsteps",library.watcherFootsteps!=null&&library.watcherFootsteps.Length>0?library.watcherFootsteps:library.footsteps);
                Set(movement,"patrolTexture",library.breath);
                // Chase-start belongs solely to EnvironmentAudioController; no duplicate tension loop.
                Set(movement,"chaseTexture",library.breath);
                Set(movement,"searchTexture",library.breath);
                movement.ConfigureSource();
            }
            foreach(var player in UnityEngine.Object.FindObjectsByType<FirstPersonController>())
            {
                if(player.gameObject.scene!=scene || player.GetComponent<PlayerAudioFeedback>()!=null)continue;
                player.gameObject.AddComponent<PlayerAudioFeedback>().Initialize(library);
            }
            foreach(var view in UnityEngine.Object.FindObjectsByType<LevelCompletionView>())
                if(view.gameObject.scene==scene && view.Sequence!=null)
                {
                    string text=Get<string>(view.Sequence,"creditsText");
                    Set(view.Sequence,"creditsText",text.Replace("Chưa tích hợp nội dung âm thanh được xác minh.",library.Credits));
                }
        }
    }
}

