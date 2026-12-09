using System.Security.Cryptography;
using System.Text;

namespace InventoryGame.Helpers
{
    /// <summary>
    /// Хешування паролів SHA-256.
    /// Результат — 64 HEX-символи у ВЕЛИКОМУ регістрі, як і в SQL:
    /// CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'пароль'), 2).
    /// </summary>
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            ArgumentNullException.ThrowIfNull(password);

            byte[] bytes = Encoding.UTF8.GetBytes(password);
            byte[] hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }

        public static bool Verify(string? password, string? storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            // Регістр HEX не важливий: "ab12" == "AB12"
            return string.Equals(Hash(password), storedHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
