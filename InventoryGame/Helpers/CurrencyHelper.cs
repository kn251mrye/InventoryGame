using System.Collections.Generic;
using System.Globalization;

namespace InventoryGame.Helpers
{
    /// <summary>
    /// Перерахунок валюти з кроком 100 (8 рівнів, щоб економіка не ламалась після 99 золота):
    ///   100 міді      = 1 залізо;
    ///   100 заліза    = 1 срібло;
    ///   100 срібла    = 1 золота;
    ///   100 золота    = 1 платини;
    ///   100 платини   = 1 міфрилу;
    ///   100 міфрилу   = 1 адаманту;
    ///   100 адаманту  = 1 драконіту.
    /// Суми менші за 1 старшу одиницю виводяться в молодшій одиниці без дробового сміття.
    /// Великі суми виводяться у старшій одиниці з точністю до сотих (напр. 1.73 срібла, 9.99 платини).
    /// </summary>
    public static class CurrencyHelper
    {
        public const int Rate = 100;

        private static readonly (decimal Divisor, string Label, string TierKey)[] Tiers =
        {
            (1m,                     "міді",      "copper"),
            (100m,                   "заліза",    "iron"),
            (10_000m,                "срібла",    "silver"),
            (1_000_000m,             "золота",    "gold"),
            (100_000_000m,           "платини",   "platinum"),
            (10_000_000_000m,        "міфрилу",   "mithril"),
            (1_000_000_000_000m,     "адаманту",  "adamant"),
            (100_000_000_000_000m,   "драконіту", "dragonite")
        };

        /// <summary>Форматує суму в міді у компактний середньовічний формат.</summary>
        public static string FormatWealth(decimal? totalWealth)
        {
            if (totalWealth == null || totalWealth <= 0)
                return "0 міді";

            decimal amount = decimal.Truncate(totalWealth.Value);
            if (amount < Rate)
                return $"{amount:0} {Tiers[0].Label}";

            int tier = GetTierIndex(amount);
            decimal value = Math.Round(amount / Tiers[tier].Divisor, 2, MidpointRounding.AwayFromZero);

            // Якщо округлення підняло значення до 100 і є вища валюта — переходимо на вищий рівень
            while (value >= Rate && tier < Tiers.Length - 1)
            {
                tier++;
                value = Math.Round(amount / Tiers[tier].Divisor, 2, MidpointRounding.AwayFromZero);
            }

            string format = tier == Tiers.Length - 1 ? "#,##0.##" : "0.##";
            return $"{value.ToString(format, CultureInfo.InvariantCulture)} {Tiers[tier].Label}";
        }

        /// <summary>Детальна розкладка за двома-трьома старшими валютами (для підказки ToolTip).</summary>
        public static string FormatDetailed(decimal? totalWealth)
        {
            if (totalWealth == null || totalWealth <= 0)
                return "0 міді";

            decimal remaining = decimal.Truncate(totalWealth.Value);
            var parts = new List<string>();

            for (int i = Tiers.Length - 1; i >= 0; i--)
            {
                decimal count = decimal.Truncate(remaining / Tiers[i].Divisor);
                if (count > 0)
                {
                    parts.Add($"{count.ToString("#,##0", CultureInfo.InvariantCulture)} {Tiers[i].Label}");
                    remaining -= count * Tiers[i].Divisor;
                }

                if (parts.Count >= 3)
                    break;
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "0 міді";
        }

        /// <summary>Повертає ключ монети (copper/iron/silver/gold/platinum/mithril/adamant/dragonite).</summary>
        public static string GetPrimaryTier(decimal? totalWealth)
        {
            if (totalWealth == null || totalWealth <= 0)
                return Tiers[0].TierKey;

            decimal amount = decimal.Truncate(totalWealth.Value);
            return Tiers[GetTierIndex(amount)].TierKey;
        }

        private static int GetTierIndex(decimal amount)
        {
            for (int i = Tiers.Length - 1; i >= 0; i--)
            {
                if (amount >= Tiers[i].Divisor)
                    return i;
            }
            return 0;
        }
    }
}
