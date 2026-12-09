using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using InventoryGame.Helpers;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    // Вхід, реєстрація, вихід
    public partial class GameService
    {
        // Логін: 3–50 символів — літери (зокрема кирилиця), цифри та '_'
        private static readonly Regex LoginRegex = new(@"^[\p{L}\p{N}_]{3,50}$");

        private const int MinPasswordLength = 6;

        /// <summary>
        /// Вхід за логіном і паролем. Роль (Player або Admin) визначається автоматично з БД.
        /// </summary>
        public async Task<OperationResult> LoginAsync(string? login, string? password)
        {
            login = login?.Trim();
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
                return OperationResult.Fail("Введіть логін і пароль.");

            return await ActionAsync(async db =>
            {
                var player = await db.Players
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.LoginName == login);

                // Однакове повідомлення, щоб не підказувати, чи існує логін у системі
                if (player == null || !PasswordHasher.Verify(password, player.PasswordHash))
                    return OperationResult.Fail("Невірний логін або пароль.");

                CurrentSession.Start(player);
                return OperationResult.Ok($"Вітаємо, {player.Nickname}!");
            }, "Помилка входу");
        }

        /// <summary>Реєстрація нового гравця (завжди з роллю Player) та автоматичний вхід.</summary>
        public async Task<OperationResult> RegisterAsync(string? login, string? nickname, string? password, string? confirmPassword)
        {
            login = login?.Trim() ?? string.Empty;
            nickname = nickname?.Trim() ?? string.Empty;

            if (!LoginRegex.IsMatch(login))
                return OperationResult.Fail("Логін: 3–50 символів (літери, цифри, «_»).");
            if (nickname.Length is < 3 or > 50)
                return OperationResult.Fail("Нікнейм: від 3 до 50 символів.");
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                return OperationResult.Fail($"Пароль має містити щонайменше {MinPasswordLength} символів.");
            if (password != confirmPassword)
                return OperationResult.Fail("Паролі не збігаються.");

            return await ActionAsync(async db =>
            {
                if (await db.Players.AnyAsync(p => p.LoginName == login))
                    return OperationResult.Fail("Такий логін уже зайнятий.");

                var player = new Player
                {
                    LoginName = login,
                    Nickname = nickname,
                    PasswordHash = PasswordHasher.Hash(password),
                    RoleName = CurrentSession.PlayerRole,
                    Wealth = AppSettings.StartingWealth,
                    TotalGearScore = 0
                };

                db.Players.Add(player);
                try
                {
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
                {
                    // Хтось зареєстрував цей логін між перевіркою та збереженням (UQ_Players_LoginName)
                    return OperationResult.Fail("Такий логін уже зайнятий.");
                }

                CurrentSession.Start(player);
                return OperationResult.Ok($"Реєстрація успішна. Вітаємо, {player.Nickname}!");
            }, "Помилка реєстрації");
        }

        public void Logout() => CurrentSession.Clear();

        /// <summary>Актуальні дані поточного гравця (гроші, сила) або null.</summary>
        public async Task<Player?> GetCurrentPlayerAsync()
        {
            if (!CurrentSession.IsLoggedIn)
                return null;

            int playerId = CurrentSession.PlayerId;
            return await QueryAsync(db => db.Players
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PlayerId == playerId), "Не вдалося завантажити гравця");
        }
    }
}
