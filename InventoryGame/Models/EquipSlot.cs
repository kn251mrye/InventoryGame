using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class EquipSlot
{
    public int SlotId { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Item> Items { get; set; } = new List<Item>();
}
