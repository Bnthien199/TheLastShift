using UnityEngine;
using UnityEngine.InputSystem;
using TheLastShift.Inventory;

namespace TheLastShift.Player
{
    [DisallowMultipleComponent]
    public sealed class FlashlightController : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Light spotLight;
        [SerializeField, Min(0f)] private float intensity = 3f;
        [SerializeField, Min(0.1f)] private float range = 18f;
        [SerializeField, Range(1f, 179f)] private float spotAngle = 55f;
        [SerializeField] private bool castShadows;
        private InputAction toggleAction;
        public bool IsOn => spotLight != null && spotLight.enabled;

        private void Awake()
        {
            ApplyLightSettings();
            if (spotLight != null) spotLight.enabled = false;
            toggleAction = inputActions != null ? inputActions.FindAction("Gameplay/ToggleFlashlight")?.Clone() : null;
        }
        private void OnEnable() => toggleAction?.Enable();
        // Suspension stops input but preserves illumination and inventory state.
        private void OnDisable() => toggleAction?.Disable();
        private void OnDestroy() => toggleAction?.Dispose();
        private void Update()
        {
            if (firstPersonController != null && firstPersonController.isActiveAndEnabled &&
                firstPersonController.IsCursorCaptured && Application.isFocused &&
                toggleAction != null && toggleAction.WasPressedThisFrame()) TryToggle();
        }

        public bool TryToggle()
        {
            if (!isActiveAndEnabled || inventory == null || !inventory.HasItem("flashlight") ||
                spotLight == null) return false;
            ApplyLightSettings();
            spotLight.enabled = !spotLight.enabled;
            return true;
        }

        private void ApplyLightSettings()
        {
            if (spotLight == null) return;
            spotLight.type = LightType.Spot;
            spotLight.intensity = Mathf.Max(0f, intensity);
            spotLight.range = Mathf.Max(0.1f, range);
            spotLight.spotAngle = Mathf.Clamp(spotAngle, 1f, 179f);
            spotLight.innerSpotAngle = spotLight.spotAngle * 0.6f;
            spotLight.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
        }
        private void OnValidate() => ApplyLightSettings();
    }
}
