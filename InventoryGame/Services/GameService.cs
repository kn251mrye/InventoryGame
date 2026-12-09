using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    /// <summary>
    /// Сервісний шар гри. Уся робота з БД — тут, сторінки XAML лише викликають методи.
    /// Клас розбитий на partial-файли за темами:
    ///   GameService.Auth.cs      — вхід, реєстрація, вихід;
    ///   GameService.Inventory.cs — інвентар поточного гравця;
    ///   GameService.Shop.cs      — магазин (usp_FindItems, usp_BuyItem, usp_SellItem);
    ///   GameService.Dungeons.cs  — рейди, лідерборд, журнал боїв;
    ///   GameService.Admin.cs     — журнал аудиту та експорт звіту.
    /// </summary>
    public partial class GameService
    {
        private static readonly OperationResult NotLoggedIn = OperationResult.Fail("Спочатку увійдіть у гру.");
        private static readonly OperationResult BlockedByRaid = OperationResult.Fail("Дія заблокована: ви зараз перебуваєте у рейді.");

        /// <summary>Виконує запит на читання. Помилку БД перетворює на зрозуміле повідомлення.</summary>
        private static async Task<T> QueryAsync<T>(Func<InventoryDbContext, Task<T>> query, string errorText)
        {
            try
            {
                await using var db = new InventoryDbContext();
                return await query(db);
            }
            catch (Exception ex) when (ex is SqlException or DbUpdateException or InvalidOperationException)
            {
                throw new InvalidOperationException($"{errorText}: {ex.GetBaseException().Message}", ex);
            }
        }

        /// <summary>Виконує дію, що змінює дані. Завжди повертає OperationResult.</summary>
        private static async Task<OperationResult> ActionAsync(Func<InventoryDbContext, Task<OperationResult>> action, string errorText)
        {
            try
            {
                await using var db = new InventoryDbContext();
                return await action(db);
            }
            catch (Exception ex) when (ex is SqlException or DbUpdateException or InvalidOperationException)
            {
                return OperationResult.Fail($"{errorText}: {ex.GetBaseException().Message}");
            }
        }

        private static void EnsureLoggedIn()
        {
            if (!CurrentSession.IsLoggedIn)
                throw new InvalidOperationException("Спочатку увійдіть у гру.");
        }

        private static void EnsureAdmin()
        {
            if (!CurrentSession.IsAdmin)
                throw new UnauthorizedAccessException("Доступ лише для адміністратора.");
        }

        // ---------- Параметри для виклику збережених процедур ----------

        private static SqlParameter Input(string name, object? value)
            => new(name, value ?? DBNull.Value);

        private static SqlParameter ReturnCodeParam()
            => new("@ReturnCode", SqlDbType.Int) { Direction = ParameterDirection.Output };

        private static SqlParameter IntOutput(string name)
            => new(name, SqlDbType.Int) { Direction = ParameterDirection.Output };

        private static SqlParameter BitOutput(string name)
            => new(name, SqlDbType.Bit) { Direction = ParameterDirection.Output };

        private static SqlParameter MoneyOutput(string name)
            => new(name, SqlDbType.Decimal) { Precision = 38, Scale = 0, Direction = ParameterDirection.Output };

        private static int ReadInt(SqlParameter parameter, int fallback = -1)
            => parameter.Value is int value ? value : fallback;

        private static int? ReadNullableInt(SqlParameter parameter)
            => parameter.Value is int value ? value : null;

        private static bool ReadBool(SqlParameter parameter)
            => parameter.Value is bool value && value;

        private static decimal ReadMoney(SqlParameter parameter)
            => parameter.Value is decimal value ? value : 0m;
    }
}
