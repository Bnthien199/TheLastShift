using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace TheLastShift.Inventory
{
    /// <summary>State belongs to this gameplay session; disabling input or UI never clears it.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        private readonly List<ItemDefinition> items = new List<ItemDefinition>();
        private readonly HashSet<string> ownedIds = new HashSet<string>(StringComparer.Ordinal);
        private ReadOnlyCollection<ItemDefinition> readOnlyItems;
        public IReadOnlyList<ItemDefinition> Items => readOnlyItems ?? (readOnlyItems = items.AsReadOnly());
        public event Action<ItemDefinition> ItemAdded;
        public event Action Changed;

        public bool HasItem(string id) => !string.IsNullOrWhiteSpace(id) && ownedIds.Contains(id);

        public bool TryAdd(ItemDefinition item)
        {
            if (item == null || !item.IsValid || !ownedIds.Add(item.Id)) return false;
            items.Add(item);
            ItemAdded?.Invoke(item);
            Changed?.Invoke();
            return true;
        }
    }
}
