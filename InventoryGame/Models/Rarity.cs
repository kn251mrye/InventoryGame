using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Rarity
{
    public int RarityId { get; set; }

    public string Name { get; set; } = null!;

    public string ColorHex { get; set; } = null!;

    public decimal StatMultiplier { get; set; }

    public virtual ICollection<Dungeon> DungeonMaxDropRarities { get; set; } = new List<Dungeon>();

    public virtual ICollection<Dungeon> DungeonMinDropRarities { get; set; } = new List<Dungeon>();

    public virtual ICollection<DungeonRun> DungeonRuns { get; set; } = new List<DungeonRun>();

    public virtual ICollection<Item> Items { get; set; } = new List<Item>();

    public virtual ICollection<PlayerInventory> PlayerInventories { get; set; } = new List<PlayerInventory>();
}
