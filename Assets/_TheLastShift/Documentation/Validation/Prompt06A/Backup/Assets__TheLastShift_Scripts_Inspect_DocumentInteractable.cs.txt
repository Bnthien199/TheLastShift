using System;
using UnityEngine;
using TheLastShift.Interaction;
using TheLastShift.Inventory;
using TheLastShift.UI;

namespace TheLastShift.Inspect
{
    public sealed class DocumentInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private DocumentDefinition document;
        [SerializeField] private UIStateManager uiStateManager;
        public DocumentDefinition Document => document;
        public bool HasBeenRead { get; private set; }
        public event Action<DocumentDefinition> FirstRead;
        public string InteractionPrompt => document != null && document.Type == DocumentType.Photograph ?
            "Xem bức ảnh cũ" : "Đọc tài liệu";
        public bool CanInteract(PlayerInventory inventory) =>
            isActiveAndEnabled && document != null && document.IsValid && uiStateManager != null &&
            uiStateManager.isActiveAndEnabled && uiStateManager.State == UIState.Gameplay;
        public bool TryInteract(PlayerInventory inventory)
        {
            if (!CanInteract(inventory) || !uiStateManager.TryOpenInspect(document)) return false;
            bool first = !HasBeenRead;
            HasBeenRead = true;
            if (inventory != null && document.RelatedItem != null && !inventory.HasItem(document.RelatedItem.Id))
                inventory.TryAdd(document.RelatedItem);
            if (first) FirstRead?.Invoke(document);
            return true;
        }
    }
}
