using UnityEngine;
using TheLastShift.AI;
using TheLastShift.Environment;
namespace TheLastShift.Audio
{
    // EnvironmentAudioController shares the hospital loop source with its Caught sting.
    // Bound before that owner's Start subscription, so the sting keeps its original gain.
    [DisallowMultipleComponent]
    public sealed class SharedAmbienceCueGain : MonoBehaviour
    {
        EnvironmentAudioController owner;AudioSource source;WatcherAI watcher;float cueSourceVolume;
        public void Initialize(EnvironmentAudioController controller,AudioSource sharedSource,WatcherAI actor,float baseline)
        {owner=controller;source=sharedSource;watcher=actor;cueSourceVolume=Mathf.Clamp01(baseline);if(watcher!=null)watcher.StateChanged+=OnState;}
        void OnState(WatcherState state)
        {if(state==WatcherState.Caught&&owner!=null&&owner.enabled&&source!=null)source.volume=cueSourceVolume*AudioPreferences.Ambience;}
        void OnDestroy(){if(watcher!=null)watcher.StateChanged-=OnState;}
    }
}
