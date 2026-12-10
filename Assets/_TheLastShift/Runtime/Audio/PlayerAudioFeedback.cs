using TheLastShift.Inventory;
using TheLastShift.Player;
using UnityEngine;

namespace TheLastShift.Audio
{
    // Âm thanh của chính người chơi: bước chân, bật/tắt đèn pin, nhặt đồ.
    // ApprovedAudioInstaller gắn lúc vào HospitalLevel; không sửa scene, prefab hay các controller có sẵn.
    [DisallowMultipleComponent, DefaultExecutionOrder(120)]
    public sealed class PlayerAudioFeedback : MonoBehaviour
    {
        public const float SourceVolume = .8f;
        const float StepGain = .38f, ClickGain = .6f, PickupGain = .55f;

        AudioSource source;
        FirstPersonController controller;
        CharacterController body;
        FlashlightController flashlight;
        PlayerInventory inventory;
        AudioClip[] steps = System.Array.Empty<AudioClip>();
        AudioClip lightOn, lightOff, pickup;
        readonly FootstepCadence cadence = new FootstepCadence();
        bool lastLight;
        int stepIndex;

        public int PlayedSteps { get; private set; }
        public int PlayedClicks { get; private set; }
        public int PlayedPickups { get; private set; }
        public AudioSource Source => source;

        public void Initialize(HospitalAudioLibrary library)
        {
            controller = GetComponent<FirstPersonController>();
            body = GetComponent<CharacterController>();
            flashlight = GetComponent<FlashlightController>();
            inventory = GetComponent<PlayerInventory>();
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            steps = library.footsteps ?? System.Array.Empty<AudioClip>();
            lightOn = library.flashlightOn; lightOff = library.flashlightOff; pickup = library.itemPickup;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false;
            source.spatialBlend = 0; // âm của chính người chơi: không định vị
            source.dopplerLevel = 0; source.priority = 96;
            source.volume = SourceVolume;
            AudioPreferences.ApplySFX(source);
            lastLight = flashlight != null && flashlight.IsOn;
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            AudioPreferences.Changed += OnPreferences;
        }

        void OnPreferences() => AudioPreferences.ApplySFX(source);

        bool Live => source != null && source.isActiveAndEnabled && Application.isPlaying && Time.timeScale > 0 &&
                     controller != null && controller.isActiveAndEnabled && controller.GameplayInputEnabled;

        void Update()
        {
            if (source == null) return;
            if (flashlight != null && flashlight.IsOn != lastLight)
            {
                lastLight = flashlight.IsOn;
                if (Live) Play(lastLight ? lightOn : lightOff, ClickGain, () => PlayedClicks++);
            }
            if (!Live || body == null) { cadence.Reset(); return; }
            var v = body.velocity; v.y = 0;
            if (cadence.Advance(v.magnitude, Time.deltaTime, body.isGrounded) && steps.Length > 0)
            {
                // Không lặp lại clip vừa phát, đổi nhẹ âm lượng để bước chân không đơn điệu.
                // (Không đổi pitch của nguồn: sẽ làm méo tiếng nhặt đồ hay đèn pin đang phát cùng lúc.)
                stepIndex = (stepIndex + 1 + Random.Range(0, steps.Length - 1)) % steps.Length;
                Play(steps[stepIndex], StepGain * Random.Range(.85f, 1f), () => PlayedSteps++);
            }
        }

        void OnItemAdded(ItemDefinition item)
        {
            if (item != null && source != null && Application.isPlaying)
                Play(pickup, PickupGain, () => PlayedPickups++);
        }

        void Play(AudioClip clip, float gain, System.Action counted)
        {
            if (clip == null) return;
            source.PlayOneShot(clip, gain);
            counted();
        }

        void OnDisable() { if (source != null) source.Stop(); cadence.Reset(); }

        void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
            AudioPreferences.Changed -= OnPreferences;
        }
    }
}
