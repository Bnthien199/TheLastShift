using TheLastShift.Inventory;

namespace TheLastShift.Interaction
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        bool CanInteract(PlayerInventory inventory);
        bool TryInteract(PlayerInventory inventory);
    }
}
