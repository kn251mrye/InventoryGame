namespace InventoryGame.Services
{
    public static class CurrentSession
    {
        public static int PlayerId { get; set; }
        public static string Nickname { get; set; } = string.Empty;
        public static string Role { get; set; } = "Player";
        public static bool IsLoggedIn => PlayerId > 0;

        public static void Clear()
        {
            PlayerId = 0;
            Nickname = string.Empty;
            Role = "Player";
        }
    }
}