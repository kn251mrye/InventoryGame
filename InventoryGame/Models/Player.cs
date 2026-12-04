using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Player
{
    public int PlayerId { get; set; }

    public string Nickname { get; set; } = null!;

    public decimal Wealth { get; set; }

    public int TotalGearScore { get; set; }

    public virtual ICollection<PlayerDungeon> PlayerDungeons { get; set; } = new List<PlayerDungeon>();

    public virtual ICollection<PlayerInventory> PlayerInventories { get; set; } = new List<PlayerInventory>();
}
