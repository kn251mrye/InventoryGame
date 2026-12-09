using Microsoft.EntityFrameworkCore;
using InventoryGame.Helpers;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    // Підземелля (usp_CompleteDungeon), лідерборд і журнал боїв
    public partial class GameService
    {
        /// <summary>Список підземель зі станом, тривалістю та списком можливої здобичі.</summary>
        public async Task<List<DungeonInfo>> GetDungeonsAsync()
        {
            EnsureLoggedIn();
            int playerId = CurrentSession.PlayerId;

            return await QueryAsync(async db =>
            {
                int gearScore = await GetGearScoreAsync(db, playerId);

                // EF Core транслює DateTime.Now у SQL GETDATE(), тому різницю рахує SQL Server
                var secondsAgo = await db.PlayerDungeons
                    .Where(pd => pd.PlayerId == playerId)
                    .Select(pd => new { pd.DungeonId, Seconds = EF.Functions.DateDiffSecond(pd.LastCompletedAt, DateTime.Now) })
                    .ToDictionaryAsync(x => x.DungeonId, x => x.Seconds);

                var allItems = await db.Items
                    .AsNoTracking()
                    .Select(i => new { i.Name, i.RarityId })
                    .ToListAsync();

                var dungeons = await db.Dungeons
                    .AsNoTracking()
                    .Include(d => d.MinDropRarity)
                    .Include(d => d.MaxDropRarity)
                    .OrderBy(d => d.RequiredGearScore)
                    .ToListAsync();

                return dungeons.Select(d =>
                {
                    int left = secondsAgo.TryGetValue(d.DungeonId, out int ago)
                        ? Math.Max(0, d.CooldownSeconds - ago)
                        : 0;

                    var sampleDrops = allItems
                        .Where(i => i.RarityId >= d.MinDropRarityId && i.RarityId <= d.MaxDropRarityId)
                        .Select(i => i.Name)
                        .Take(3)
                        .ToList();

                    string dropPreview = sampleDrops.Count > 0
                        ? string.Join(", ", sampleDrops)
                        : "Спорядження відповідної рідкості";

                    return new DungeonInfo(
                        d.DungeonId,
                        d.Name,
                        d.Description,
                        d.RequiredGearScore,
                        d.MinReward,
                        d.MaxReward,
                        d.CooldownSeconds,
                        d.DurationSeconds,
                        d.DropChancePercent,
                        d.MinDropRarity?.Name ?? "Звичайний",
                        d.MaxDropRarity?.Name ?? "Рідкісний",
                        dropPreview,
                        d.IconPath,
                        gearScore >= d.RequiredGearScore,
                        left);
                }).ToList();
            }, "Не вдалося завантажити підземелля");
        }

        /// <summary>Завершення підземелля з нарахуванням нагороди та перевіркою випадіння предмета.</summary>
        public async Task<RaidCompletionResult> CompleteDungeonAsync(int dungeonId)
        {
            if (!CurrentSession.IsLoggedIn)
                return FailedRaid("Спочатку увійдіть у гру.");
            if (dungeonId <= 0)
                return FailedRaid("Некоректне підземелля.");

            int playerId = CurrentSession.PlayerId;

            try
            {
                await using var db = new InventoryDbContext();

                var returnCode = ReturnCodeParam();
                var reward = MoneyOutput("@RewardEarned");
                var secondsLeft = IntOutput("@SecondsLeft");
                var droppedItemIdParam = IntOutput("@DroppedItemId");
                var droppedRarityIdParam = IntOutput("@DroppedRarityId");
                var dropSkippedParam = BitOutput("@DropSkippedFull");

                await db.Database.ExecuteSqlRawAsync(
                    "EXEC @ReturnCode = dbo.usp_CompleteDungeon @PlayerId, @DungeonId, " +
                    "@RewardEarned OUTPUT, @SecondsLeft OUTPUT, @DroppedItemId OUTPUT, @DroppedRarityId OUTPUT, @DropSkippedFull OUTPUT",
                    returnCode,
                    Input("@PlayerId", playerId),
                    Input("@DungeonId", dungeonId),
                    reward, secondsLeft, droppedItemIdParam, droppedRarityIdParam, dropSkippedParam);

                int code = ReadInt(returnCode);
                var dungeon = await db.Dungeons.AsNoTracking().FirstOrDefaultAsync(d => d.DungeonId == dungeonId);
                string dungeonName = dungeon?.Name ?? $"Підземелля #{dungeonId}";

                if (code != 0)
                {
                    string reason = code switch
                    {
                        1 => "Недостатньо сили для цього підземелля.",
                        2 => $"Підземелля ще перезаряджається: {ReadInt(secondsLeft, 0)} с.",
                        _ => "Гравця або підземелля не знайдено."
                    };
                    return FailedRaid(reason, dungeonName, dungeon?.IconPath);
                }

                decimal amount = ReadMoney(reward);
                int gearScore = await GetGearScoreAsync(db, playerId);
                int? droppedItemId = ReadNullableInt(droppedItemIdParam);
                bool dropSkippedFull = ReadBool(dropSkippedParam);

                string? droppedName = null;
                string? droppedIcon = null;
                int droppedSlotId = 0;
                string? droppedRarity = null;
                string? droppedColor = null;
                decimal droppedPower = 0;

                if (droppedItemId != null)
                {
                    var droppedItem = await db.Items
                        .AsNoTracking()
                        .Include(i => i.Rarity)
                        .FirstOrDefaultAsync(i => i.ItemId == droppedItemId.Value);

                    if (droppedItem != null)
                    {
                        droppedName = droppedItem.Name;
                        droppedIcon = droppedItem.IconPath;
                        droppedSlotId = droppedItem.SlotId;
                        droppedRarity = droppedItem.Rarity?.Name;
                        droppedColor = droppedItem.Rarity?.ColorHex;
                        droppedPower = RarityHelper.GetEffectivePower(droppedItem.Power, droppedItem.Rarity?.StatMultiplier ?? 1m);
                    }
                }

                string msg = $"Рейд «{dungeonName}» успішно завершено! Нагорода: {CurrencyHelper.FormatWealth(amount)}.";
                if (droppedName != null)
                    msg += $" Здобич: {droppedName} ({droppedRarity}).";
                else if (dropSkippedFull)
                    msg += " Предмет випав, але рюкзак переповнений.";

                return new RaidCompletionResult(
                    true,
                    msg,
                    dungeonName,
                    dungeon?.IconPath,
                    dungeon?.RequiredGearScore ?? 0,
                    amount,
                    gearScore,
                    DateTime.Now,
                    droppedName,
                    droppedIcon,
                    droppedSlotId,
                    droppedRarity,
                    droppedColor,
                    droppedPower,
                    dropSkippedFull);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or DbUpdateException or InvalidOperationException)
            {
                return FailedRaid($"Не вдалося завершити підземелля: {ex.GetBaseException().Message}");
            }
        }

        private static RaidCompletionResult FailedRaid(string message, string dungeonName = "Підземелля", string? iconPath = null)
            => new(false, message, dungeonName, iconPath, 0, 0, 0, DateTime.Now);

        /// <summary>
        /// Рейтинг гравців із сортуванням на рівні БД до Take(top) (адміністратори не враховуються).
        /// sortBy: "Power" (за замовчуванням), "Wealth" або "Name".
        /// </summary>
        public async Task<List<LeaderboardEntry>> GetLeaderboardAsync(int top = 10, string sortBy = "Power")
        {
            top = Math.Clamp(top, 1, 100);

            return await QueryAsync(async db =>
            {
                var baseQuery = db.Players
                    .AsNoTracking()
                    .Where(p => p.RoleName == CurrentSession.PlayerRole);

                var ordered = sortBy switch
                {
                    "Wealth" => baseQuery.OrderByDescending(p => p.Wealth).ThenByDescending(p => p.TotalGearScore).ThenBy(p => p.Nickname),
                    "Name" => baseQuery.OrderBy(p => p.Nickname),
                    _ => baseQuery.OrderByDescending(p => p.TotalGearScore).ThenByDescending(p => p.Wealth).ThenBy(p => p.Nickname)
                };

                var players = await ordered
                    .Take(top)
                    .Select(p => new { p.PlayerId, p.Nickname, p.TotalGearScore, p.Wealth })
                    .ToListAsync();

                return players
                    .Select((p, index) => new LeaderboardEntry(index + 1, p.PlayerId, p.Nickname, p.TotalGearScore, p.Wealth))
                    .ToList();
            }, "Не вдалося завантажити лідерборд");
        }

        /// <summary>Журнал боїв поточного гравця: рейд, нагорода, здобич, сила на момент проходження, час.</summary>
        public async Task<List<BattleLogEntry>> GetBattleLogAsync(int top = 50)
        {
            EnsureLoggedIn();
            int playerId = CurrentSession.PlayerId;
            top = Math.Clamp(top, 1, 500);

            return await QueryAsync(db => db.DungeonRuns
                .AsNoTracking()
                .Where(r => r.PlayerId == playerId)
                .OrderByDescending(r => r.CompletedAt)
                .Take(top)
                .Select(r => new BattleLogEntry(
                    r.RunId,
                    r.Dungeon.Name,
                    r.Reward,
                    r.GearScoreAtRun,
                    r.CompletedAt,
                    r.DroppedItem != null ? r.DroppedItem.Name : null,
                    r.DroppedRarity != null ? r.DroppedRarity.Name : null))
                .ToListAsync(), "Не вдалося завантажити журнал боїв");
        }
    }
}
