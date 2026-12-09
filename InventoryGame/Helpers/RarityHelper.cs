using System.Collections.Generic;
using System.Linq;
using InventoryGame.Models;

namespace InventoryGame.Helpers
{
    /// <summary>
    /// Логіка рідкісності (дзеркало SQL-функцій fn_GetEffectiveItemPower / fn_CalculateGearScore):
    ///   ефективна сила    = Power * StatMultiplier;
    ///   бонус рідкісності = ефективна сила - базова сила;
    ///   ціна продажу      = Cost * refundRate (ціна предмета в Items вже враховує його якість);
    ///   TotalGearScore    = округлена сума ефективної сили екіпірованих предметів.
    /// </summary>
    public static class RarityHelper
    {
        public static decimal GetEffectivePower(int basePower, decimal multiplier)
        {
            if (multiplier <= 0) multiplier = 1m;
            return basePower * multiplier;
        }

        public static int GetRarityBonus(int basePower, decimal multiplier)
            => RoundToInt(GetEffectivePower(basePower, multiplier) - basePower);

        public static decimal GetSellPrice(decimal cost, decimal refundRate)
            => Math.Round(Math.Max(0, cost) * refundRate, 0, MidpointRounding.AwayFromZero);

        /// <summary>Сила одного предмета інвентаря (Item та Rarity мають бути завантажені через Include).</summary>
        public static decimal GetEffectivePower(PlayerInventory? inv)
            => inv == null ? 0 : GetEffectivePower(inv.Item?.Power ?? 0, inv.Rarity?.StatMultiplier ?? 1m);

        public static int CalculateGearScore(IEnumerable<PlayerInventory>? items)
        {
            if (items == null) return 0;

            decimal total = items.Where(i => i.IsEquipped).Sum(i => GetEffectivePower(i));
            return RoundToInt(total);
        }

        private static int RoundToInt(decimal value)
            => (int)Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }
}
