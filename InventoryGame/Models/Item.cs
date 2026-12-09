using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Item
{
    public int ItemId { get; set; }

    public string Name { get; set; } = null!;

    public int SlotId { get; set; }

    public int RarityId { get; set; }

    public int Power { get; set; }

    public decimal Cost { get; set; }

    public string? IconPath { get; set; }

    public virtual ICollection<DungeonRun> DungeonRuns { get; set; } = new List<DungeonRun>();

    public virtual ICollection<PlayerInventory> PlayerInventories { get; set; } = new List<PlayerInventory>();

    public virtual Rarity Rarity { get; set; } = null!;

    public virtual EquipSlot Slot { get; set; } = null!;
}
