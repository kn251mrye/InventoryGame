using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class PlayerInventory
{
    public long InventoryId { get; set; }

    public int PlayerId { get; set; }

    public int ItemId { get; set; }

    public int? GridIndex { get; set; }

    public bool IsEquipped { get; set; }

    public int RarityId { get; set; }

    public virtual Item Item { get; set; } = null!;

    public virtual Player Player { get; set; } = null!;

    public virtual Rarity Rarity { get; set; } = null!;
}
