using UnityEngine;
using TheLastShift.UI;
namespace TheLastShift.Audio
{
    // Observes the presentation clock; never owns completion, progression, or input.
    [DefaultExecutionOrder(600),DisallowMultipleComponent]
    public sealed class EndingAudioPresentation : MonoBehaviour
    {
        HospitalAudioLibrary library;AudioSource source, cueSource;LevelCompletionView view;
        EndingPhase lastPhase=EndingPhase.Dormant;float previousElapsed=-1;bool ownsSource;
        public void Initialize(HospitalAudioLibrary data,AudioSource existingSource,AudioSource existingCueSource)
        {library=data;source=existingSource;cueSource=existingCueSource;view=FindAnyObjectByType<LevelCompletionView>();}
        void LateUpdate()
        {
            if(library==null||source==null||view==null||!view.IsCompleted)return;
            var sequence=view.Sequence;if(sequence==null)return;
            float elapsed=sequence.Elapsed;
            if(view.IsLoading||sequence.Phase==EndingPhase.Credits){StopOwned();lastPhase=sequence.Phase;previousElapsed=elapsed;return;}
            if(elapsed<previousElapsed){StopOwned();lastPhase=EndingPhase.Dormant;}
            previousElapsed=elapsed;
            // Completion boundary is silent; fade in only after gameplay sources have stopped.
            if(elapsed<.3f)return;
            if(!ownsSource)
            {
                ownsSource=true;source.Stop();source.clip=library.hospitalAmbience;
                source.loop=true;source.spatialBlend=0;source.dopplerLevel=0;source.volume=0;
                if(source.clip!=null)source.Play();
            }
            float target=.12f*Mathf.Clamp01((elapsed-.3f)/2f)*Mathf.Clamp01((70-elapsed)/3f);
            source.volume=Mathf.Clamp01(target*AudioPreferences.Ambience);
            if(cueSource!=null){cueSource.spatialBlend=0;cueSource.loop=false;cueSource.volume=Mathf.Clamp01(target*AudioPreferences.SFX);}
            if(sequence.Phase!=lastPhase)
            {
                // Jumping the test/presentation clock does not replay a backlog of cues.
                AudioClip cue=sequence.Phase==EndingPhase.MemoryLoop?library.memoryTransition:
                    sequence.Phase==EndingPhase.FinalTitle?library.endingTransition:null;
                if(cue!=null&&cueSource!=null)cueSource.PlayOneShot(cue,.65f);
                lastPhase=sequence.Phase;
            }
        }
        void StopOwned(){if(ownsSource&&source!=null){source.Stop();source.clip=null;if(cueSource!=null)cueSource.Stop();}ownsSource=false;}
        void OnDisable(){StopOwned();}
        void OnDestroy(){StopOwned();}
    }
}
