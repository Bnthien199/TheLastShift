using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TheLastShift.Inventory;

namespace TheLastShift.UI
{
    public sealed class InventoryPanel : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private InventorySlotView[] slots;
        [SerializeField] private Text detailName;
        [SerializeField] private Text detailDescription;
        [SerializeField] private Text itemCount;
        [SerializeField] private Button closeButton;
        private Image previewIcon;
        private Text previewSymbol;
        public void ConfigurePreview(Image icon, Text symbol)
        {
            previewIcon = icon;
            previewSymbol = symbol;
            UpdatePreview(SelectedIndex >= 0 && inventory != null && SelectedIndex < inventory.Items.Count ? inventory.Items[SelectedIndex] : null);
        }
        private void UpdatePreview(ItemDefinition item)
        {
            bool hasIcon = item != null && item.Icon != null;
            if (previewIcon != null) { previewIcon.sprite = item != null ? item.Icon : null; previewIcon.gameObject.SetActive(hasIcon); }
            if (previewSymbol != null) { previewSymbol.text = item != null ? InventorySlotView.Symbol(item.Id) : "—"; previewSymbol.gameObject.SetActive(!hasIcon); }
        }
        public Button CloseButton => closeButton;
        public bool IsVisible => root != null && root.activeSelf;
        public int DisplayedCount { get; private set; }
        public int SelectedIndex { get; private set; } = -1;
        public string SelectedName => detailName != null ? detailName.text : "";
        public string SelectedDescription => detailDescription != null ? detailDescription.text : "";

        private void OnEnable() { if (inventory != null) inventory.Changed += Refresh; Refresh(); }
        private void OnDisable() { if (inventory != null) inventory.Changed -= Refresh; }
        public void Show()
        {
            if (root != null) root.SetActive(true);
            Refresh();
        }
        public void Hide() { if (root != null) root.SetActive(false); }
        public void Refresh()
        {
            if (slots == null || inventory == null) return;
            DisplayedCount = Mathf.Min(inventory.Items.Count, slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                if (slots[i] != null) slots[i].Bind(i < DisplayedCount ? inventory.Items[i] : null, () => SelectItem(index));
            }
            if (closeButton != null)
            {
                var navigation = new List<Selectable>(DisplayedCount + 1) { closeButton };
                for (int i = 0; i < DisplayedCount; i++)
                    if (slots[i] != null && slots[i].Button != null && slots[i].Button.isActiveAndEnabled && slots[i].Button.IsInteractable())
                        navigation.Add(slots[i].Button);
                EchoDossierLayout.LinkVertical(navigation.ToArray());
            }
            if (emptyState != null) emptyState.SetActive(DisplayedCount == 0);
            if (itemCount != null) itemCount.text = DisplayedCount.ToString("00") + " / VẬT PHẨM";
            if (DisplayedCount == 0)
            {
                SelectedIndex = -1;
                UpdatePreview(null);
                if (detailName != null) detailName.text = "CHƯA CÓ VẬT PHẨM";
                if (detailDescription != null) detailDescription.text = "Vật phẩm thu thập trong bệnh viện sẽ xuất hiện tại đây.";
            }
            else SelectItem(Mathf.Clamp(SelectedIndex, 0, DisplayedCount - 1));
        }
        public bool SelectItem(int index)
        {
            if (inventory == null || index < 0 || index >= DisplayedCount) return false;
            SelectedIndex = index;
            for (int i = 0; i < slots.Length; i++) if (slots[i] != null) slots[i].SetSelected(i == index);
            var item = inventory.Items[index];
            UpdatePreview(item);
            if (detailName != null) detailName.text = item.DisplayName;
            if (detailDescription != null) detailDescription.text = item.Description;
            return true;
        }
    }
}
