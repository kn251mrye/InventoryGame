using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

/// <summary>Один запис журналу боїв: який рейд, скільки приніс, що випало, яка була сила, коли.</summary>
public partial class DungeonRun
{
    public long RunId { get; set; }

    public int PlayerId { get; set; }

    public int DungeonId { get; set; }

    public decimal Reward { get; set; }

    public int GearScoreAtRun { get; set; }

    public DateTime CompletedAt { get; set; }

    public int? DroppedItemId { get; set; }

    public int? DroppedRarityId { get; set; }

    public virtual Item? DroppedItem { get; set; }

    public virtual Rarity? DroppedRarity { get; set; }

    public virtual Dungeon Dungeon { get; set; } = null!;

    public virtual Player Player { get; set; } = null!;
}
