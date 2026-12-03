using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastShift.Inventory;

namespace TheLastShift.UI
{
    public sealed class InventorySlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Outline selectionOutline;
        [SerializeField] private Image icon;
        [SerializeField] private Text fallback;
        [SerializeField] private Text itemName;
        internal Button Button => button;
        public ItemDefinition Item { get; private set; }
        public bool UsesFallback => fallback != null && fallback.gameObject.activeSelf;
        public bool IsSelected => selectionOutline != null && selectionOutline.enabled;

        public void Bind(ItemDefinition item, Action select)
        {
            Item = item;
            gameObject.SetActive(item != null);
            if (item == null) return;
            itemName.text = item.DisplayName;
            bool hasIcon = item.Icon != null;
            icon.sprite = item.Icon; icon.gameObject.SetActive(hasIcon);
            fallback.gameObject.SetActive(!hasIcon);
            fallback.text = Symbol(item.Id);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => select());
        }
        public void SetSelected(bool selected)
        {
            selectionOutline.enabled = selected;
            background.color = selected ? EchoModernUI.Selection : EchoModernUI.Surface;
        }
        internal static string Symbol(string id)
        {
            switch (id)
            {
                case "flashlight": return "FL";
                case "security_keycard": return "ID";
                case "fuse_01": return "F1";
                case "fuse_02": return "F2";
                case "patient_record_017": return "017";
                case "escape_key": return "KEY";
                default: return "+";
            }
        }
    }
}
