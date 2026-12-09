using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Dungeon
{
    public int DungeonId { get; set; }

    public string Name { get; set; } = null!;

    public int RequiredGearScore { get; set; }

    public decimal MinReward { get; set; }

    public decimal MaxReward { get; set; }

    public int CooldownSeconds { get; set; }

    public string Description { get; set; } = string.Empty;

    public int DurationSeconds { get; set; }

    public int DropChancePercent { get; set; }

    public int MinDropRarityId { get; set; }

    public int MaxDropRarityId { get; set; }

    public string? IconPath { get; set; }

    public virtual Rarity MaxDropRarity { get; set; } = null!;

    public virtual Rarity MinDropRarity { get; set; } = null!;

    public virtual ICollection<DungeonRun> DungeonRuns { get; set; } = new List<DungeonRun>();

    public virtual ICollection<PlayerDungeon> PlayerDungeons { get; set; } = new List<PlayerDungeon>();
}
