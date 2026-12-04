using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class Rarity
{
    public int RarityId { get; set; }

    public string Name { get; set; } = null!;

    public string ColorHex { get; set; } = null!;

    public decimal StatMultiplier { get; set; }

    public virtual ICollection<PlayerInventory> PlayerInventories { get; set; } = new List<PlayerInventory>();
}
