using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class PlayerDungeon
{
    public int PlayerId { get; set; }

    public int DungeonId { get; set; }

    public DateTime LastCompletedAt { get; set; }

    public virtual Dungeon Dungeon { get; set; } = null!;

    public virtual Player Player { get; set; } = null!;
}
