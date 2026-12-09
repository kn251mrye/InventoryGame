using System;
using System.Collections.Generic;

namespace InventoryGame.Models;

public partial class InventoryAudit
{
    public int AuditId { get; set; }

    public int PlayerId { get; set; }

    public int? ItemId { get; set; }

    public string ActionType { get; set; } = null!;

    public DateTime ActionDate { get; set; }

    public string? Details { get; set; }
}
