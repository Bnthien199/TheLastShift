using UnityEngine;
using UnityEngine.InputSystem;
using TheLastShift.Inventory;
using TheLastShift.Player;
using TheLastShift.UI;

namespace TheLastShift.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        public const float MaximumDistance = 2.5f;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private InteractionPromptView promptView;
        [SerializeField, Range(0.1f, MaximumDistance)] private float interactionDistance = MaximumDistance;
        private InputAction interactAction;
        private readonly RaycastHit[] selfFilterHits = new RaycastHit[16];
        private IInteractable target;
        private Object targetObject;
        public IInteractable CurrentTarget => targetObject != null ? target : null;

        private void Awake()
        {
            interactAction = inputActions != null ? inputActions.FindAction("Gameplay/Interact")?.Clone() : null;
        }
        private void OnEnable() => interactAction?.Enable();
        private void OnDisable()
        {
            interactAction?.Disable();
            ClearTarget();
        }
        private void OnDestroy() => interactAction?.Dispose();

        private void Update()
        {
            if (firstPersonController == null || !firstPersonController.isActiveAndEnabled ||
                !firstPersonController.IsCursorCaptured || !Application.isFocused)
            {
                ClearTarget();
                return;
            }
            RefreshTarget();
            if (interactAction != null && interactAction.WasPressedThisFrame()) TryInteract();
        }

        public bool RefreshTarget()
        {
            if (!isActiveAndEnabled || playerCamera == null || inventory == null)
            {
                ClearTarget();
                return false;
            }
            RaycastHit hit;
            // Only the nearest solid hit is eligible. Never skip a wall to find an item behind it.
            if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                out hit, Mathf.Clamp(interactionDistance, 0.1f, MaximumDistance),
                Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                ClearTarget();
                return false;
            }
            // A downward camera ray can enter the player's capsule. Ignore only owned colliders,
            // then keep the nearest remaining solid hit so walls still block interaction.
            if (hit.collider.transform.IsChildOf(transform))
            {
                int count = Physics.RaycastNonAlloc(playerCamera.transform.position, playerCamera.transform.forward,
                    selfFilterHits, Mathf.Clamp(interactionDistance, 0.1f, MaximumDistance),
                    Physics.AllLayers, QueryTriggerInteraction.Ignore);
                float closest = float.PositiveInfinity;
                bool found = false;
                // NonAlloc hits are unordered; fail closed if the buffer could have omitted a wall.
                if (count < selfFilterHits.Length)
                    for (int i = 0; i < count; i++)
                    {
                        var candidateHit = selfFilterHits[i];
                        if (candidateHit.collider != null && !candidateHit.collider.transform.IsChildOf(transform) &&
                            candidateHit.distance < closest)
                        {
                            hit = candidateHit;
                            closest = candidateHit.distance;
                            found = true;
                        }
                    }
                if (!found)
                {
                    ClearTarget();
                    return false;
                }
            }
            var candidate = hit.collider.GetComponentInParent<IInteractable>();
            var component = candidate as Behaviour;
            if (component == null || !component.isActiveAndEnabled || !candidate.CanInteract(inventory))
            {
                ClearTarget();
                return false;
            }
            target = candidate;
            targetObject = component;
            if (promptView != null) promptView.Show(candidate.InteractionPrompt);
            return true;
        }

        public bool TryInteract()
        {
            // Recast at the moment of interaction: cached targets cannot bypass range/occlusion.
            if (!RefreshTarget() || targetObject == null) return false;
            bool result = target.TryInteract(inventory);
            ClearTarget();
            return result;
        }
        private void ClearTarget()
        {
            target = null;
            targetObject = null;
            if (promptView != null) promptView.Hide();
        }
    }
}
