using Microsoft.EntityFrameworkCore;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    // Інвентар поточного гравця. PlayerId береться ТІЛЬКИ з CurrentSession,
    // тому гравець не може змінити чужі предмети, навіть знаючи їх InventoryId.
    public partial class GameService
    {
        /// <summary>Усі предмети гравця: спершу екіпіровані, потім рюкзак за GridIndex.</summary>
        public async Task<List<PlayerInventory>> GetInventoryAsync()
        {
            EnsureLoggedIn();
            int playerId = CurrentSession.PlayerId;

            return await QueryAsync(db => db.PlayerInventories
                .AsNoTracking()
                .Include(pi => pi.Item).ThenInclude(i => i.Slot)
                .Include(pi => pi.Rarity)
                .Where(pi => pi.PlayerId == playerId)
                .OrderByDescending(pi => pi.IsEquipped)
                .ThenBy(pi => pi.GridIndex)
                .ToListAsync(), "Не вдалося завантажити інвентар");
        }

        /// <summary>Переміщення предмета рюкзака в клітинку. Якщо вона зайнята — предмети міняються місцями.</summary>
        public async Task<OperationResult> MoveItemAsync(long inventoryId, int targetIndex)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            if (targetIndex < 0 || targetIndex >= AppSettings.BagCapacity)
                return OperationResult.Fail($"Клітинка має бути в межах 0..{AppSettings.BagCapacity - 1}.");

            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var item = await FindOwnItemAsync(db, playerId, inventoryId);
                if (item == null) return OperationResult.Fail("Предмет не знайдено у вашому інвентарі.");
                if (item.IsEquipped) return OperationResult.Fail("Спершу зніміть предмет.");
                if (item.GridIndex == targetIndex) return OperationResult.Ok("Предмет уже в цій клітинці.");

                var occupant = await db.PlayerInventories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(pi => pi.PlayerId == playerId && pi.GridIndex == targetIndex);

                int? oldIndex = item.GridIndex;
                long occupantId = occupant?.InventoryId ?? 0;

                // Один UPDATE змінює обидва рядки одночасно, тому унікальний
                // індекс (PlayerId, GridIndex) не порушується під час обміну.
                await db.PlayerInventories
                    .Where(pi => pi.PlayerId == playerId
                              && (pi.InventoryId == inventoryId || pi.InventoryId == occupantId))
                    .ExecuteUpdateAsync(s => s.SetProperty(
                        pi => pi.GridIndex,
                        pi => pi.InventoryId == inventoryId ? (int?)targetIndex : oldIndex));

                return OperationResult.Ok(occupant == null ? "Предмет переміщено." : "Предмети помінялися місцями.");
            }, "Не вдалося перемістити предмет");
        }

        /// <summary>
        /// Екіпірування. Якщо слот уже зайнятий, старий предмет повертається
        /// в клітинку, яку звільнив новий (обмін одним UPDATE).
        /// </summary>
        public async Task<OperationResult> EquipItemAsync(long inventoryId)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var item = await FindOwnItemAsync(db, playerId, inventoryId);
                if (item == null) return OperationResult.Fail("Предмет не знайдено у вашому інвентарі.");
                if (item.IsEquipped) return OperationResult.Ok("Предмет уже екіпіровано.");

                int slotId = item.Item.SlotId;
                var current = await db.PlayerInventories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(pi => pi.PlayerId == playerId && pi.IsEquipped && pi.Item.SlotId == slotId);

                int? freedCell = item.GridIndex;
                long currentId = current?.InventoryId ?? 0;

                await db.PlayerInventories
                    .Where(pi => pi.PlayerId == playerId
                              && (pi.InventoryId == inventoryId || pi.InventoryId == currentId))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(pi => pi.IsEquipped, pi => pi.InventoryId == inventoryId)
                        .SetProperty(pi => pi.GridIndex, pi => pi.InventoryId == inventoryId ? null : freedCell));

                // TotalGearScore уже перерахував тригер trg_UpdateGearScore
                int gearScore = await GetGearScoreAsync(db, playerId);
                return OperationResult.Ok($"Екіпіровано «{item.Item.Name}». Сила: {gearScore}.", gearScore);
            }, "Не вдалося екіпірувати предмет");
        }

        /// <summary>Зняття предмета в задану клітинку або в першу вільну.</summary>
        public async Task<OperationResult> UnequipItemAsync(long inventoryId, int? targetIndex = null)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            if (targetIndex is < 0 || targetIndex >= AppSettings.BagCapacity)
                return OperationResult.Fail($"Клітинка має бути в межах 0..{AppSettings.BagCapacity - 1}.");

            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var item = await FindOwnItemAsync(db, playerId, inventoryId);
                if (item == null) return OperationResult.Fail("Предмет не знайдено у вашому інвентарі.");
                if (!item.IsEquipped) return OperationResult.Ok("Предмет уже в рюкзаку.");

                var usedCells = await db.PlayerInventories
                    .Where(pi => pi.PlayerId == playerId && pi.GridIndex != null)
                    .Select(pi => pi.GridIndex!.Value)
                    .ToListAsync();

                if (targetIndex != null && usedCells.Contains(targetIndex.Value))
                    return OperationResult.Fail("Ця клітинка зайнята.");

                int? cell = targetIndex ?? FindFreeCell(usedCells);
                if (cell == null)
                    return OperationResult.Fail("Рюкзак повний — звільніть місце.");

                await db.PlayerInventories
                    .Where(pi => pi.PlayerId == playerId && pi.InventoryId == inventoryId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(pi => pi.IsEquipped, false)
                        .SetProperty(pi => pi.GridIndex, cell));

                int gearScore = await GetGearScoreAsync(db, playerId);
                return OperationResult.Ok($"Знято «{item.Item.Name}». Сила: {gearScore}.", gearScore);
            }, "Не вдалося зняти предмет");
        }

        /// <summary>Сортування рюкзака процедурою usp_SortInventory (клітинки 0..N-1).</summary>
        public async Task<OperationResult> SortInventoryAsync(InventorySortMode mode = InventorySortMode.Rarity)
        {
            if (!CurrentSession.IsLoggedIn) return NotLoggedIn;
            if (CurrentSession.IsInRaid) return BlockedByRaid;
            int playerId = CurrentSession.PlayerId;

            return await ActionAsync(async db =>
            {
                var returnCode = ReturnCodeParam();
                await db.Database.ExecuteSqlRawAsync(
                    "EXEC @ReturnCode = dbo.usp_SortInventory @PlayerId, @SortBy",
                    returnCode, Input("@PlayerId", playerId), Input("@SortBy", mode.ToString()));

                return ReadInt(returnCode) == 0
                    ? OperationResult.Ok("Рюкзак відсортовано.")
                    : OperationResult.Fail("Гравця не знайдено.");
            }, "Не вдалося відсортувати рюкзак");
        }

        // ---------- Допоміжні методи ----------

        /// <summary>Шукає предмет лише серед предметів вказаного гравця.</summary>
        private static Task<PlayerInventory?> FindOwnItemAsync(InventoryDbContext db, int playerId, long inventoryId)
            => db.PlayerInventories
                .AsNoTracking()
                .Include(pi => pi.Item)
                .FirstOrDefaultAsync(pi => pi.InventoryId == inventoryId && pi.PlayerId == playerId);

        private static Task<int> GetGearScoreAsync(InventoryDbContext db, int playerId)
            => db.Players
                .Where(p => p.PlayerId == playerId)
                .Select(p => p.TotalGearScore)
                .FirstOrDefaultAsync();

        private static int? FindFreeCell(IEnumerable<int> usedCells)
        {
            var used = new HashSet<int>(usedCells);
            for (int i = 0; i < AppSettings.BagCapacity; i++)
            {
                if (!used.Contains(i))
                    return i;
            }
            return null;
        }
    }
}
