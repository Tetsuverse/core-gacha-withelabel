using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha
{
    [Serializable]
    public class GachaDropOption
    {
        public string itemId;
        public string itemName;
        public Rarity rarity;
        public ItemType type;
        public int weight;

        public GachaDropOption()
        {
            itemId = string.Empty;
            itemName = string.Empty;
        }

        public GachaDropOption(string itemId, string itemName, Rarity rarity, ItemType type, int weight)
        {
            this.itemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            this.itemName = itemName ?? throw new ArgumentNullException(nameof(itemName));
            this.rarity = rarity;
            this.type = type;
            this.weight = weight;
        }
    }

    [Serializable]
    public class GachaBanner
    {
        public string bannerId;
        public string costCurrencyId;
        public int costAmount;
        public List<GachaDropOption> possibleDrops;

        public GachaBanner()
        {
            bannerId = string.Empty;
            costCurrencyId = string.Empty;
            possibleDrops = new List<GachaDropOption>();
        }

        public GachaBanner(string bannerId, string costCurrencyId, int costAmount, List<GachaDropOption> possibleDrops)
        {
            this.bannerId = bannerId ?? throw new ArgumentNullException(nameof(bannerId));
            this.costCurrencyId = costCurrencyId ?? throw new ArgumentNullException(nameof(costCurrencyId));
            this.costAmount = costAmount;
            this.possibleDrops = possibleDrops ?? throw new ArgumentNullException(nameof(possibleDrops));
        }
    }

    public class GachaSystem
    {
        private readonly InventoryManager inventory;
        private readonly WalletManager wallet;
        private readonly Random random;

        public GachaSystem(InventoryManager inventory, WalletManager wallet)
        {
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            random = new Random();
        }

        public InventoryItem ExecutePull(GachaBanner banner)
        {
            int totalWeight = ValidateBanner(banner);

            if (!wallet.HasEnough(banner.costCurrencyId, banner.costAmount))
                return null;

            if (!wallet.SpendCurrency(banner.costCurrencyId, banner.costAmount))
                return null;

            GachaDropOption selected = Roll(banner.possibleDrops, totalWeight);
            inventory.AddItem(selected.itemId, selected.itemName, selected.rarity, selected.type, 1);
            return inventory.GetItem(selected.itemId);
        }

        private int ValidateBanner(GachaBanner banner)
        {
            if (banner == null)
                throw new ArgumentNullException(nameof(banner));

            if (string.IsNullOrEmpty(banner.costCurrencyId))
                throw new InvalidOperationException("Banner cost currency is required.");

            if (banner.costAmount <= 0)
                throw new InvalidOperationException("Banner cost must be greater than zero.");

            if (banner.possibleDrops == null || banner.possibleDrops.Count == 0)
                throw new InvalidOperationException("Banner has no drops.");

            int totalWeight = 0;

            for (int i = 0; i < banner.possibleDrops.Count; i++)
            {
                GachaDropOption drop = banner.possibleDrops[i];

                if (drop == null)
                    throw new InvalidOperationException("Banner contains a null drop.");

                if (string.IsNullOrEmpty(drop.itemId))
                    throw new InvalidOperationException("Drop item id is required.");

                if (drop.weight < 0)
                    throw new InvalidOperationException("Drop weight cannot be negative.");

                totalWeight = checked(totalWeight + drop.weight);
            }

            if (totalWeight <= 0)
                throw new InvalidOperationException("Banner weights must sum to a positive value.");

            return totalWeight;
        }

        private GachaDropOption Roll(List<GachaDropOption> drops, int totalWeight)
        {
            int roll = random.Next(totalWeight);
            int cumulative = 0;

            for (int i = 0; i < drops.Count; i++)
            {
                GachaDropOption drop = drops[i];

                if (drop.weight <= 0)
                    continue;

                cumulative += drop.weight;

                if (roll < cumulative)
                    return drop;
            }

            throw new InvalidOperationException("Weighted roll did not select a drop.");
        }
    }
}
