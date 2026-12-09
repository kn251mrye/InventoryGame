using InventoryGame.Models;

namespace InventoryGame.Services
{
    /// <summary>Стан активного рейду поточного гравця.</summary>
    public sealed class ActiveRaid
    {
        public int DungeonId { get; init; }
        public string DungeonName { get; init; } = string.Empty;
        public string? DungeonIconPath { get; init; }
        public int RequiredGearScore { get; init; }
        public int DurationSeconds { get; init; }
        public DateTime StartedAtUtc { get; init; }
        public DateTime EndsAtUtc { get; init; }

        public int RemainingSeconds => Math.Max(0, (int)Math.Ceiling((EndsAtUtc - DateTime.UtcNow).TotalSeconds));
    }

    /// <summary>Дані користувача, який зараз увійшов у гру, та стан поточного рейду.</summary>
    public static class CurrentSession
    {
        public const string PlayerRole = "Player";
        public const string AdminRole = "Admin";

        public static int PlayerId { get; private set; }
        public static string LoginName { get; private set; } = string.Empty;
        public static string Nickname { get; private set; } = string.Empty;
        public static string Role { get; private set; } = PlayerRole;

        public static ActiveRaid? CurrentRaid { get; private set; }
        public static bool IsInRaid => CurrentRaid != null;

        public static event Action? RaidStateChanged;

        public static bool IsLoggedIn => PlayerId > 0;
        public static bool IsAdmin => IsLoggedIn && Role == AdminRole;

        public static void Start(Player player)
        {
            ArgumentNullException.ThrowIfNull(player);

            PlayerId = player.PlayerId;
            LoginName = player.LoginName;
            Nickname = player.Nickname;
            Role = player.RoleName == AdminRole ? AdminRole : PlayerRole;
            CurrentRaid = null;
        }

        public static void StartRaid(ActiveRaid raid)
        {
            ArgumentNullException.ThrowIfNull(raid);
            CurrentRaid = raid;
            RaidStateChanged?.Invoke();
        }

        public static void EndRaid()
        {
            if (CurrentRaid == null)
                return;

            CurrentRaid = null;
            RaidStateChanged?.Invoke();
        }

        public static void Clear()
        {
            PlayerId = 0;
            LoginName = string.Empty;
            Nickname = string.Empty;
            Role = PlayerRole;
            EndRaid();
        }
    }
}
