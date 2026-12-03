using System;
using UnityEngine;
using TheLastShift.Inventory;
using TheLastShift.UI;

namespace TheLastShift.Interaction
{
    public enum DoorState { Closed, Opening, Open, Closing }

    [DisallowMultipleComponent]
    public sealed class DoorController : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private BoxCollider leafCollider;
        [SerializeField] private DoorAccessCondition accessCondition;
        [SerializeField] private UIStateManager uiStateManager;
        [SerializeField] private GameplayHUD feedbackView;
        [SerializeField] private MonoBehaviour gameFlagSource;
        [SerializeField] private Vector3 closedLocalEuler;
        [SerializeField, Range(-170f,170f)] private float openingAngle = -90f;
        [SerializeField, Min(1f)] private float angularSpeed = 180f;
        [SerializeField] private bool startsOpen;
        private readonly Collider[] obstacles = new Collider[32];
        private IGameFlagProvider flags;
        private float currentAngle;
        public DoorState State { get; private set; } = DoorState.Closed;
        public bool IsInitialized { get; private set; }
        public bool IsUnlocked { get; private set; }
        public bool IsObstructed { get; private set; }
        public bool IsMoving => State == DoorState.Opening || State == DoorState.Closing;
        public float CurrentAngle => currentAngle;
        public DoorAccessCondition AccessCondition => accessCondition;
        public string LastFeedback { get; private set; } = string.Empty;
        public string InteractionPrompt => State == DoorState.Open ? "Đóng cửa" : "Mở cửa";
        public event Action<DoorState> StateChanged;
        public event Action<string> Feedback;

        public bool IsConfigurationValid => hinge != null && hinge != transform && hinge.IsChildOf(transform) &&
            leafCollider != null && leafCollider.transform.parent == hinge &&
            accessCondition != null && accessCondition.IsValid &&
            !float.IsNaN(openingAngle) && !float.IsInfinity(openingAngle) &&
            Mathf.Abs(openingAngle) >= 15f && Mathf.Abs(openingAngle) <= 170f &&
            angularSpeed > 0f && !float.IsNaN(angularSpeed) && !float.IsInfinity(angularSpeed) &&
            (gameFlagSource == null || gameFlagSource is IGameFlagProvider);

        private void Awake()
        {
            if (!Initialize())
            {
                Debug.LogError("DoorController requires a valid access condition and direct-child hinged leaf.", this);
                enabled = false;
            }
        }
        public bool Initialize()
        {
            if (IsInitialized) return true;
            if (!IsConfigurationValid) return false;
            flags = gameFlagSource as IGameFlagProvider;
            IsUnlocked = accessCondition.Mode == DoorAccessMode.Unlocked;
            currentAngle = startsOpen ? openingAngle : 0f;
            State = startsOpen ? DoorState.Open : DoorState.Closed;
            ApplyPose();
            IsInitialized = true;
            return true;
        }
        public void SetGameFlagProvider(IGameFlagProvider provider) => flags = provider;
        public bool CanInteract(PlayerInventory inventory) => isActiveAndEnabled && IsInitialized &&
            !IsMoving && (uiStateManager == null || uiStateManager.State == UIState.Gameplay);

        public bool TryInteract(PlayerInventory inventory)
        {
            if (!CanInteract(inventory)) return false;
            if (State == DoorState.Open) { SetState(DoorState.Closing); return true; }
            if (!IsUnlocked)
            {
                string reason;
                if (!accessCondition.Evaluate(inventory, flags, out reason))
                {
                    Notify(reason);
                    return false;
                }
                IsUnlocked = true;
                if (!string.IsNullOrWhiteSpace(accessCondition.UnlockedMessage))
                    Notify(accessCondition.UnlockedMessage);
            }
            SetState(DoorState.Opening);
            return true;
        }
        private void Update() => TickMotion(Time.deltaTime);

        // Bounded angular steps prevent a long frame from skipping over the player or a prop.
        public void TickMotion(float deltaTime)
        {
            if (!isActiveAndEnabled || !IsInitialized || !IsMoving || deltaTime <= 0 ||
                float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            float target = State == DoorState.Opening ? openingAngle : 0f;
            float budget = Mathf.Min(angularSpeed * Mathf.Min(deltaTime, .1f), 340f);
            while (budget > .0001f && !Mathf.Approximately(currentAngle, target))
            {
                float step = Mathf.Min(3f, budget);
                float next = Mathf.MoveTowards(currentAngle, target, step);
                if (PoseBlocked(next))
                {
                    if (!IsObstructed) Notify("Lối mở cửa đang bị chắn.");
                    IsObstructed = true;
                    return;
                }
                IsObstructed = false;
                currentAngle = next;
                ApplyPose();
                budget -= step;
            }
            if (Mathf.Approximately(currentAngle, target))
                SetState(State == DoorState.Opening ? DoorState.Open : DoorState.Closed);
        }
        private bool PoseBlocked(float angle)
        {
            Quaternion hingeRotation = hinge.parent.rotation * Quaternion.Euler(closedLocalEuler) *
                Quaternion.AngleAxis(angle, Vector3.up);
            Vector3 leafPosition = hinge.position + hingeRotation *
                Vector3.Scale(leafCollider.transform.localPosition, hinge.lossyScale);
            Quaternion leafRotation = hingeRotation * leafCollider.transform.localRotation;
            Vector3 center = leafPosition + leafRotation *
                Vector3.Scale(leafCollider.center, leafCollider.transform.lossyScale);
            Vector3 half = Vector3.Scale(leafCollider.size * .5f, leafCollider.transform.lossyScale);
            int count = Physics.OverlapBoxNonAlloc(center, half + Vector3.one * .12f, obstacles,
                leafRotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == obstacles.Length) return true;
            for (int i = 0; i < count; i++)
            {
                var other = obstacles[i];
                if (other == null || other.transform.IsChildOf(transform)) continue;
                // Stop before CharacterController skin/contact resolution can push the player.
                if (other is CharacterController) return true;
                Vector3 direction; float distance;
                if (Physics.ComputePenetration(leafCollider, leafPosition, leafRotation,
                    other, other.transform.position, other.transform.rotation, out direction, out distance) &&
                    distance > .001f) return true;
            }
            return false;
        }
        private void ApplyPose()
        {
            hinge.localRotation = Quaternion.Euler(closedLocalEuler) * Quaternion.AngleAxis(currentAngle, Vector3.up);
            Physics.SyncTransforms();
        }
        private void SetState(DoorState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
        private void Notify(string message)
        {
            LastFeedback = message;
            if (feedbackView != null) feedbackView.ShowNotification(message);
            Feedback?.Invoke(message);
        }
    }
}
