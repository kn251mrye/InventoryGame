using Microsoft.EntityFrameworkCore;
using InventoryGame.Helpers;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    // Магазин: пошук (usp_FindItems), покупка (usp_BuyItem), продаж (usp_SellItem)
    public partial class GameService
    {
        /// <summary>Каталог магазину з фільтрами за слотом, рідкістю та максимальною ціною.</summary>
        public async Task<List<ShopItemDto>> GetShopItemsAsync(int? slotId = null, int? rarityId = null, decimal? maxCost = null)
        {
            if (slotId is <= 0) slotId = null;
            if (rarityId is <= 0) rarityId = null;
            if (maxCost is < 0) maxCost = null;

            return await QueryAsync(db => db.Database
                .SqlQueryRaw<ShopItemDto>(
                    "EXEC dbo.usp_FindItems @SlotId, @RarityId, @MaxCost",
                    Input("@SlotId", slotId), Input("@RarityId", rarityId), Input("@MaxCost", maxCost))
                .ToListAsync(), "Не вдалося завантажити магазин");
        }

        public async Task<List<Rarity>> GetRaritiesAsync()
            => await QueryAsync(db => db.Rarities.AsNoTracking().OrderBy(r => r.RarityId).ToListAsync(),
                                "Не вдалося завантажити рідкісності");

        public async Task<List<EquipSlot>> GetEquipSlotsAsync()
            => await QueryAsync(db => db.EquipSlots.AsNoTracking().OrderBy(s => s.SlotId).ToListAsync(),
                                "Не вдалося завантажити слоти");

        /// <summary>Купівля предмета з його власною логічною рідкістю та ціною.</summary>
        public async Task<OperationResult> BuyItemAsync(int itemId)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            if (itemId <= 0) return OperationResult.Fail("Некоректний предмет.");

            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var returnCode = ReturnCodeParam();
                var pricePaid = MoneyOutput("@PricePaid");

                await db.Database.ExecuteSqlRawAsync(
                    "EXEC @ReturnCode = dbo.usp_BuyItem @PlayerId, @ItemId, @PricePaid OUTPUT",
                    returnCode, Input("@PlayerId", playerId), Input("@ItemId", itemId), pricePaid);

                decimal price = ReadMoney(pricePaid);
                return ReadInt(returnCode) switch
                {
                    0 => OperationResult.Ok($"Куплено за {CurrencyHelper.FormatWealth(price)}.", price),
                    1 => OperationResult.Fail("Недостатньо коштів."),
                    2 => OperationResult.Fail("Рюкзак повний — звільніть місце."),
                    _ => OperationResult.Fail("Предмет або гравця не знайдено.")
                };
            }, "Не вдалося купити предмет");
        }

        /// <summary>Продаж власного предмета за 50% його вартості.</summary>
        public async Task<OperationResult> SellItemAsync(long inventoryId)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            if (inventoryId <= 0) return OperationResult.Fail("Некоректний предмет.");

            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var returnCode = ReturnCodeParam();
                var refund = MoneyOutput("@RefundAmount");

                await db.Database.ExecuteSqlRawAsync(
                    "EXEC @ReturnCode = dbo.usp_SellItem @PlayerId = @PlayerId, @InventoryId = @InventoryId, " +
                    "@RefundRate = @RefundRate, @RefundAmount = @RefundAmount OUTPUT",
                    returnCode, Input("@PlayerId", playerId), Input("@InventoryId", inventoryId),
                    Input("@RefundRate", AppSettings.SellRefundRate), refund);

                decimal amount = ReadMoney(refund);
                return ReadInt(returnCode) == 0
                    ? OperationResult.Ok($"Продано за {CurrencyHelper.FormatWealth(amount)}.", amount)
                    : OperationResult.Fail("Предмет не знайдено у вашому інвентарі.");
            }, "Не вдалося продати предмет");
        }

        /// <summary>Загальна вартість інвентаря поточного гравця (usp_CalculateInventoryValue).</summary>
        public async Task<decimal> GetInventoryValueAsync()
        {
            EnsureLoggedIn();
            int playerId = CurrentSession.PlayerId;

            return await QueryAsync(async db =>
            {
                var total = MoneyOutput("@TotalValue");
                await db.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.usp_CalculateInventoryValue @PlayerId, @TotalValue OUTPUT",
                    Input("@PlayerId", playerId), total);
                return ReadMoney(total);
            }, "Не вдалося порахувати вартість інвентаря");
        }
    }
}
