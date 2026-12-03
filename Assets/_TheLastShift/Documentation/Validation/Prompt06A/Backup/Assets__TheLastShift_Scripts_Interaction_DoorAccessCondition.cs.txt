using UnityEngine;
using TheLastShift.Inventory;

namespace TheLastShift.Interaction
{
    public enum DoorAccessMode { Unlocked, RequiresItem, RequiresGameFlag }

    [CreateAssetMenu(menuName = "The Last Shift/Door Access Condition")]
    public sealed class DoorAccessCondition : ScriptableObject
    {
        [SerializeField] private DoorAccessMode mode;
        [SerializeField] private ItemDefinition requiredItem;
        [SerializeField] private string requiredFlag;
        [SerializeField] private string lockedMessage;
        [SerializeField] private string unlockedMessage;
        public DoorAccessMode Mode => mode;
        public ItemDefinition RequiredItem => requiredItem;
        public string RequiredFlag => requiredFlag;
        public string UnlockedMessage => unlockedMessage;
        public bool IsValid
        {
            get
            {
                switch (mode)
                {
                    case DoorAccessMode.Unlocked: return true;
                    case DoorAccessMode.RequiresItem: return requiredItem != null && requiredItem.IsValid;
                    case DoorAccessMode.RequiresGameFlag: return !string.IsNullOrWhiteSpace(requiredFlag);
                    default: return false;
                }
            }
        }
        public bool Evaluate(PlayerInventory inventory, IGameFlagProvider flags, out string reason)
        {
            if (!IsValid) { reason = "Cấu hình điều kiện cửa chưa hợp lệ."; return false; }
            bool granted = mode == DoorAccessMode.Unlocked;
            if (mode == DoorAccessMode.RequiresItem)
                granted = inventory != null && inventory.HasItem(requiredItem.Id);
            else if (mode == DoorAccessMode.RequiresGameFlag)
            {
                bool alive = flags != null && (!(flags is Object) || (flags as Object) != null);
                granted = alive && flags.IsFlagSet(requiredFlag);
            }
            reason = granted ? string.Empty : !string.IsNullOrWhiteSpace(lockedMessage) ? lockedMessage :
                mode == DoorAccessMode.RequiresItem ? "Cần " + requiredItem.DisplayName + " để mở cửa." :
                "Cửa chưa được cấp quyền truy cập.";
            return granted;
        }
    }
}
