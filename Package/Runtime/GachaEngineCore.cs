namespace Tetsuverse.Gacha
{
    public class GachaEngineCore
    {
        public InventoryManager Inventory { get; private set; }
        public WalletManager Wallet { get; private set; }
        public GachaSystem Gacha { get; private set; }

        public GachaEngineCore()
        {
            ClearAllData();
        }

        public void ClearAllData()
        {
            Inventory = new InventoryManager();
            Wallet = new WalletManager();
            Gacha = new GachaSystem(Inventory, Wallet);
        }
    }
}
