using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha
{
    [Serializable]
    public class GachaSaveData
    {
        // Lista de itens do inventário compactada para o JSON
        public List<InventoryItem> inventoryItems;

        // Estrutura em listas para burlar a limitação de Dicionários do JsonUtility da Unity
        public List<string> currencyKeys;
        public List<int> currencyValues;

        // Construtor padrão necessário para serialização
        public GachaSaveData()
        {
            inventoryItems = new List<InventoryItem>();
            currencyKeys = new List<string>();
            currencyValues = new List<int>();
        }

        // Construtor que captura o estado atual da Engine para preparar o salvamento
        public GachaSaveData(GachaEngineCore engine)
        {
            if (engine == null) throw new ArgumentNullException(nameof(engine));

            // Copia os itens do inventário
            inventoryItems = new List<InventoryItem>(engine.Inventory.GetAllItems());

            // Converte o dicionário da carteira em duas listas paralelas
            currencyKeys = new List<string>();
            currencyValues = new List<int>();

            // Como não temos acesso direto ao dicionário privado, usamos as chaves conhecidas através do jogo,
            // ou criamos um método auxiliar. Para manter o motor puramente genérico,
            // o SaveSystem vai preencher isso de forma otimizada.
        }
    }
}
