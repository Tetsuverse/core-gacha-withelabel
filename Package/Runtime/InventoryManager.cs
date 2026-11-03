using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha
{
    public class InventoryManager
    {
        private readonly Dictionary<string, InventoryItem> items = new Dictionary<string, InventoryItem>();

        public event Action OnInventoryChanged;

        public void AddItem(string id, string name, Rarity rarity, ItemType type, int quantity)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Item id is required.", nameof(id));

            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

            if (items.TryGetValue(id, out InventoryItem existing))
            {
                existing.quantity += quantity;
            }
            else
            {
                items[id] = new InventoryItem(id, name, rarity, type, quantity);
            }

            OnInventoryChanged?.Invoke();
        }

        public bool RemoveItem(string id, int quantity)
        {
            if (string.IsNullOrEmpty(id) || quantity <= 0)
                return false;

            if (!items.TryGetValue(id, out InventoryItem existing))
                return false;

            existing.quantity -= quantity;

            if (existing.quantity <= 0)
                items.Remove(id);

            OnInventoryChanged?.Invoke();
            return true;
        }

        public InventoryItem GetItem(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            items.TryGetValue(id, out InventoryItem item);
            return item;
        }

        public IReadOnlyCollection<InventoryItem> GetAllItems()
        {
            return items.Values;
        }
    }
}
