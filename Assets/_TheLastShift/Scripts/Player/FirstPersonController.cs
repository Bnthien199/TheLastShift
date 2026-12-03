using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastShift.Player
{
    /// <summary>Prompt 01 locomotion and look only. Owns a private input clone, never game state.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform view;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField, Min(0.1f)] private float walkSpeed = 3f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 5f;
        [SerializeField, Range(0.01f, 2f)] private float mouseSensitivity = 0.1f;
        [SerializeField, Min(0.1f)] private float gravity = 20f;
        [SerializeField, Range(1f, 89f)] private float pitchLimit = 85f;

        private InputActionAsset runtimeInput;
        private InputAction move, look, sprint, releaseCursor, captureCursor;
        private float verticalSpeed, pitch;
        private bool captured;
        public bool IsCursorCaptured => captured;

        public bool GameplayInputEnabled { get; private set; } = true;
        private int resumeInputAfterFrame = -1;
        public void SetGameplayInputEnabled(bool value)
        {
            if (GameplayInputEnabled == value) return;
            GameplayInputEnabled = value;
            if (!value) ReleaseCursor();
            else
            {
                resumeInputAfterFrame = Time.frameCount;
                if (isActiveAndEnabled && Application.isFocused) CaptureCursor();
            }
        }

        private void Awake()
        {
            if (characterController == null || view == null || inputActions == null ||
                characterController.gameObject != gameObject || !view.IsChildOf(transform))
            {
                Debug.LogError("FirstPersonController requires its own CharacterController, child camera and InputActionAsset.", this);
                enabled = false;
                return;
            }
            runtimeInput = Instantiate(inputActions);
            move = runtimeInput.FindAction("Gameplay/Move", true);
            look = runtimeInput.FindAction("Gameplay/Look", true);
            sprint = runtimeInput.FindAction("Gameplay/Sprint", true);
            releaseCursor = runtimeInput.FindAction("Gameplay/ReleaseCursor", true);
            captureCursor = runtimeInput.FindAction("Gameplay/CaptureCursor", true);
            pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        }

        private void OnEnable()
        {
            if (runtimeInput == null) return;
            runtimeInput.Enable();
            if (GameplayInputEnabled && Application.isFocused) CaptureCursor();
        }

        private void Update()
        {
            if (runtimeInput == null) return;
            bool inputAvailable = GameplayInputEnabled && Time.frameCount > resumeInputAfterFrame;
            bool capturedThisFrame = false;
            if (inputAvailable && releaseCursor.WasPressedThisFrame()) ReleaseCursor();
            else if (inputAvailable && !captured && Application.isFocused && captureCursor.WasPressedThisFrame())
            {
                CaptureCursor();
                capturedThisFrame = true;
            }
            if (captured && Cursor.lockState != CursorLockMode.Locked) ReleaseCursor();
            if (inputAvailable && captured && !capturedThisFrame)
            {
                // Mouse delta already represents displacement; do not multiply it by deltaTime.
                Vector2 delta = look.ReadValue<Vector2>() * (mouseSensitivity * TheLastShift.UI.DisplayPreferences.Sensitivity);
                transform.Rotate(0f, delta.x, 0f, Space.Self);
                pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
                view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            Vector2 direction = inputAvailable && captured ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            float speed = sprint.IsPressed() ? sprintSpeed : walkSpeed;
            Vector3 velocity = (transform.right * direction.x + transform.forward * direction.y) * speed;
            if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed = Mathf.Max(verticalSpeed - gravity * Time.deltaTime, -50f);
            velocity.y = verticalSpeed;
            if (characterController.enabled)
            {
                CollisionFlags flags = characterController.Move(velocity * Time.deltaTime);
                if ((flags & CollisionFlags.Below) != 0 && verticalSpeed < 0f) verticalSpeed = -2f;
                if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            }
        }

        public void ReleaseCursor()
        {
            captured = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void CaptureCursor()
        {
            captured = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleaseCursor();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseCursor();
        }

        private void OnDisable()
        {
            if (runtimeInput != null) runtimeInput.Disable();
            ReleaseCursor();
            verticalSpeed = 0f;
        }

        private void OnDestroy()
        {
            if (runtimeInput != null) Destroy(runtimeInput);
        }

        private void OnValidate()
        {
            walkSpeed = Mathf.Max(0.1f, walkSpeed);
            sprintSpeed = Mathf.Max(walkSpeed, sprintSpeed);
            gravity = Mathf.Max(0.1f, gravity);
        }
    }
}
