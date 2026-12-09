using System.ComponentModel.DataAnnotations.Schema;
using InventoryGame.Helpers;

namespace InventoryGame.Models;

// Окремий partial-файл: не затирається при повторному scaffold-і моделей.
public partial class PlayerInventory
{
    /// <summary>Сила з урахуванням рідкісності (для відображення в UI).</summary>
    [NotMapped]
    public decimal EffectivePower => RarityHelper.GetEffectivePower(this);

    /// <summary>Бонус від рідкісності понад базову силу.</summary>
    [NotMapped]
    public int RarityBonus => RarityHelper.GetRarityBonus(Item?.Power ?? 0, Rarity?.StatMultiplier ?? 1m);
}
