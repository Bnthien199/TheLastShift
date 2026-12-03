using UnityEngine;
using TheLastShift.Inventory;

namespace TheLastShift.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PickupItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private string interactionPrompt;
        public ItemDefinition Item => item;
        public bool IsConsumed { get; private set; }
        public string InteractionPrompt => interactionPrompt;

        public bool CanInteract(PlayerInventory inventory) =>
            isActiveAndEnabled && !IsConsumed && item != null && item.IsValid &&
            inventory != null && !inventory.HasItem(item.Id);

        public bool TryInteract(PlayerInventory inventory)
        {
            if (!CanInteract(inventory) || !inventory.TryAdd(item)) return false;
            IsConsumed = true;
            gameObject.SetActive(false);
            return true;
        }
    }
}
