using System.Collections.Generic;

namespace InventoryGame.Services
{
    public static class CurrencyHelper
    {
        public static string FormatWealth(decimal? totalWealth)
        {
            if (totalWealth == null || totalWealth <= 0) return "0 Дерева";

            long amount = (long)totalWealth.Value;
            long wood = amount % 100;
            long copper = (amount / 100) % 100;
            long iron = (amount / 10000) % 100;
            long gold = amount / 1000000;

            var parts = new List<string>();
            if (gold > 0) parts.Add($"{gold} Золота");
            if (iron > 0) parts.Add($"{iron} Заліза");
            if (copper > 0) parts.Add($"{copper} Міді");
            if (wood > 0) parts.Add($"{wood} Дерева");

            return string.Join(", ", parts);
        }
    }
}