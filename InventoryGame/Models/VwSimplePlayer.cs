using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class VwSimplePlayer
{
    public int PlayerId { get; set; }

    public string Nickname { get; set; } = null!;

    public decimal Wealth { get; set; }
}
