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

    public virtual ICollection<PlayerDungeon> PlayerDungeons { get; set; } = new List<PlayerDungeon>();
}
