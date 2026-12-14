using UnityEngine;
namespace TheLastShift.Audio
{
    // Serialized clip references are kept in one Resources asset; authored world assets stay intact.
    [CreateAssetMenu(menuName="The Last Shift/Approved Audio Library")]
    public sealed class HospitalAudioLibrary : ScriptableObject
    {
        [Range(0,2), Tooltip("Hospital and room background gain only; excludes Watcher, one-shots and ending.")]
        public float ambienceGain=1.45f;
        public float AmbienceVolume(float baseline) => Mathf.Clamp01(baseline*ambienceGain);
        public AudioClip hospitalAmbience, electrical, generatorLoop;
        public AudioClip generatorStart, doorOpen, doorClose, fuseInstall, keypadSuccess, keypadFailure;
        public AudioClip watcherAlert, watcherChase, gameOver, breath, memoryTransition, endingTransition;
        public AudioClip[] footsteps;
        [Tooltip("Bước chân nặng của The Watcher. Bộ footsteps ở trên (bê tông, nhẹ) dùng cho người chơi.")]
        public AudioClip[] watcherFootsteps;
        public AudioClip flashlightOn, flashlightOff, itemPickup;
        public string Credits => "Âm thanh CC0: Kenney · qubodup · Ogrebane · congusbongus · YCbCr · TokyoGeisha · hiệu ứng tổng hợp bởi nhóm THE LAST SHIFT";
    }
}
