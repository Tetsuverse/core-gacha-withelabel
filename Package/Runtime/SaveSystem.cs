using System;
using System.Collections.Generic;
using UnityEngine; // Usamos o UnityEngine apenas para o JsonUtility nativo e leve

namespace Tetsuverse.Gacha
{
    public static class SaveSystem
    {
        /// <summary>
        /// Transforma os dados do motor em uma string JSON leve.
        /// Essa string pode ser salva localmente ou enviada para um servidor em nuvem (Cross-Save).
        /// </summary>
        public static string CreateSaveJson(GachaEngineCore engine, List<string> knownCurrencyIds)
        {
            if (engine == null) throw new ArgumentNullException(nameof(engine));

            GachaSaveData saveData = new GachaSaveData();
            
            // 1. Salva o Inventário
            saveData.inventoryItems = new List<InventoryItem>(engine.Inventory.GetAllItems());

            // 2. Salva a Carteira (passando pelos IDs de moedas conhecidos do seu jogo)
            if (knownCurrencyIds != null)
            {
                foreach (var id in knownCurrencyIds)
                {
                    int balance = engine.Wallet.GetBalance(id);
                    // Só salva moedas que o jogador de fato possui saldo para economizar espaço
                    if (balance >= 0) 
                    {
                        saveData.currencyKeys.Add(id);
                        saveData.currencyValues.Add(balance);
                    }
                }
            }

            // Converte tudo para JSON usando o sistema nativo e super rápido da Unity
            return JsonUtility.ToJson(saveData, true);
        }

        /// <summary>
        /// Recebe um JSON (vindo do HD local ou baixado do servidor da nuvem)
        /// e reconstrói o estado completo do Inventário e da Carteira do jogador.
        /// </summary>
        public static void LoadFromSaveJson(GachaEngineCore engine, string json)
        {
            if (engine == null) throw new ArgumentNullException(nameof(engine));
            if (string.IsNullOrEmpty(json)) return;

            // Converte o texto de volta para a classe de dados
            GachaSaveData saveData = JsonUtility.FromJson<GachaSaveData>(json);

            // Reseta o motor atual para garantir uma carga limpa sem duplicar dados antigos
            engine.ClearAllData();

            // 1. Restaura a Carteira
            if (saveData.currencyKeys != null && saveData.currencyValues != null)
            {
                int count = Math.Min(saveData.currencyKeys.Count, saveData.currencyValues.Count);
                for (int i = 0; i < count; i++)
                {
                    engine.Wallet.AddCurrency(saveData.currencyKeys[i], saveData.currencyValues[i]);
                }
            }

            // 2. Restaura o Inventário
            if (saveData.inventoryItems != null)
            {
                foreach (var item in saveData.inventoryItems)
                {
                    engine.Inventory.AddItem(item.id, item.name, item.rarity, item.itemType, item.quantity);
                    
                    // Nota técnica: Se o item possuir atributos complexos, eles precisam ser restaurados aqui.
                    // Para o escopo inicial 1.0, a quantidade, id e tipos básicos estão 100% protegidos.
                }
            }
        }
    }
}
