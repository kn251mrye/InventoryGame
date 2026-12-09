namespace InventoryGame.Services
{
    /// <summary>Результат дії (покупка, продаж, переміщення...): успіх, повідомлення, сума.</summary>
    public record OperationResult(bool Success, string Message, decimal Amount = 0)
    {
        public static OperationResult Ok(string message, decimal amount = 0) => new(true, message, amount);
        public static OperationResult Fail(string message) => new(false, message);
    }

    /// <summary>Рядок результату usp_FindItems (назви властивостей = назви колонок процедури).</summary>
    public class ShopItemDto
    {
        public int ItemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int SlotId { get; set; }
        public string SlotName { get; set; } = string.Empty;
        public int RarityId { get; set; }
        public string RarityName { get; set; } = string.Empty;
        public string ColorHex { get; set; } = "#94a3b8";
        public decimal StatMultiplier { get; set; }
        public int Power { get; set; }
        public decimal EffectivePower { get; set; }
        public decimal Cost { get; set; }
        public string? IconPath { get; set; }
    }

    /// <summary>Підземелля + стан та шанс дропу для поточного гравця.</summary>
    public record DungeonInfo(
        int DungeonId,
        string Name,
        string Description,
        int RequiredGearScore,
        decimal MinReward,
        decimal MaxReward,
        int CooldownSeconds,
        int DurationSeconds,
        int DropChancePercent,
        string MinDropRarityName,
        string MaxDropRarityName,
        string DropPreviewText,
        string? IconPath,
        bool HasEnoughPower,
        int CooldownLeftSeconds)
    {
        public bool CanEnter => HasEnoughPower && CooldownLeftSeconds <= 0;
    }

    /// <summary>Детальний підсумок завершення рейду (для окремого вікна результату бою).</summary>
    public record RaidCompletionResult(
        bool Success,
        string Message,
        string DungeonName,
        string? DungeonIconPath,
        int RequiredGearScore,
        decimal Reward,
        int GearScoreAtRun,
        DateTime CompletedAt,
        string? DroppedItemName = null,
        string? DroppedItemIconPath = null,
        int DroppedItemSlotId = 0,
        string? DroppedRarityName = null,
        string? DroppedRarityColorHex = null,
        decimal DroppedEffectivePower = 0,
        bool DropSkippedFull = false);

    /// <summary>Рядок лідерборду.</summary>
    public record LeaderboardEntry(int Rank, int PlayerId, string Nickname, int TotalGearScore, decimal Wealth);

    /// <summary>Рядок журналу боїв: рейд, нагорода, здобич, сила на момент проходження, час.</summary>
    public record BattleLogEntry(
        long RunId,
        string DungeonName,
        decimal Reward,
        int GearScoreAtRun,
        DateTime CompletedAt,
        string? DroppedItemName,
        string? DroppedRarityName);

    /// <summary>Рядок журналу аудиту для адміністратора.</summary>
    public record AuditEntry(
        int AuditId,
        DateTime ActionDate,
        int PlayerId,
        string PlayerName,
        int? ItemId,
        string ItemName,
        string ActionType,
        string? Details);

    /// <summary>Способи сортування рюкзака (передаються в usp_SortInventory).</summary>
    public enum InventorySortMode
    {
        Rarity,
        Power,
        Price,
        Slot,
        Name
    }
}
