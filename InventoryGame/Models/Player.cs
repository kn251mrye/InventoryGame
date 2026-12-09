using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Player
{
    public int PlayerId { get; set; }

    public string Nickname { get; set; } = null!;

    public decimal Wealth { get; set; }

    public int TotalGearScore { get; set; }

    public string LoginName { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string RoleName { get; set; } = null!;

    public virtual ICollection<DungeonRun> DungeonRuns { get; set; } = new List<DungeonRun>();

    public virtual ICollection<PlayerDungeon> PlayerDungeons { get; set; } = new List<PlayerDungeon>();

    public virtual ICollection<PlayerInventory> PlayerInventories { get; set; } = new List<PlayerInventory>();
}
