using System;
using System.Collections.Generic;

namespace TestUverse.Gacha
{
    public enum Rarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3,
        Mythic = 4
    }

    public enum ItemType
    {
        Card = 0,
        Equipment = 1,
        Character = 2
    }

    [Serializable]
    public class InventoryItem
    {
        // Mudamos para variáveis normais para garantir a compatibilidade com a Unity e Redes
        public string id;
        public string name;
        public Rarity rarity;
        public ItemType itemType;
        public int quantity; // Adicionamos a quantidade para você poder acumular itens repetidos!
        
        // Atributos agora guardam números inteiros (Performance e Determinismo)
        public Dictionary<string, int> attributes;

        public InventoryItem()
        {
            id = string.Empty;
            name = string.Empty;
            quantity = 1;
            attributes = new Dictionary<string, int>();
        }

        public InventoryItem(string id, string name, Rarity rarity, ItemType itemType, int quantity = 1)
        {
            this.id = id ?? throw new ArgumentNullException(nameof(id));
            this.name = name ?? throw new ArgumentNullException(nameof(name));
            this.rarity = rarity;
            this.itemType = itemType;
            this.quantity = quantity;
            this.attributes = new Dictionary<string, int>();
        }
    }
}
