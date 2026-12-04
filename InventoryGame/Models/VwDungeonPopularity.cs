using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class VwDungeonPopularity
{
    public string DungeonName { get; set; } = null!;

    public int Visits { get; set; }
}
