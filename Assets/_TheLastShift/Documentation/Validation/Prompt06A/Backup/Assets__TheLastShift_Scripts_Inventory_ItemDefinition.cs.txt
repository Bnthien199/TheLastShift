using UnityEngine;

namespace TheLastShift.Inventory
{
    [CreateAssetMenu(menuName = "The Last Shift/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        public string Id => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public bool IsValid => !string.IsNullOrWhiteSpace(itemId) &&
            !string.IsNullOrWhiteSpace(displayName) && !string.IsNullOrWhiteSpace(description);
    }
}
