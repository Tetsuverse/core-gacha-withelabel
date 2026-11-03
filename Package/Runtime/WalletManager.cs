using System;
using System.Collections.Generic;

namespace Tetsuverse.Gacha
{
    public class WalletManager
    {
        private readonly Dictionary<string, int> currencies = new Dictionary<string, int>();

        public event Action<string, int> OnCurrencyChanged;

        public void AddCurrency(string currencyId, int amount)
        {
            if (string.IsNullOrEmpty(currencyId))
                throw new ArgumentException("Currency id is required.", nameof(currencyId));

            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");

            currencies.TryGetValue(currencyId, out int balance);
            int updated = checked(balance + amount);
            currencies[currencyId] = updated;
            OnCurrencyChanged?.Invoke(currencyId, updated);
        }

        public bool SpendCurrency(string currencyId, int amount)
        {
            if (string.IsNullOrEmpty(currencyId) || amount <= 0 || !HasEnough(currencyId, amount))
                return false;

            int updated = currencies[currencyId] - amount;
            currencies[currencyId] = updated;
            OnCurrencyChanged?.Invoke(currencyId, updated);
            return true;
        }

        public bool HasEnough(string currencyId, int amount)
        {
            if (string.IsNullOrEmpty(currencyId))
                return false;

            return GetBalance(currencyId) >= amount;
        }

        public int GetBalance(string currencyId)
        {
            if (string.IsNullOrEmpty(currencyId))
                return 0;

            currencies.TryGetValue(currencyId, out int balance);
            return balance;
        }
    }
}
