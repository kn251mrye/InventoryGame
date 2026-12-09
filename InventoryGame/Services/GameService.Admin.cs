using System.IO;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace InventoryGame.Services
{
    // Функції адміністратора: розширений журнал аудиту (Inventory_Audit) та текстовий звіт
    public partial class GameService
    {
        /// <summary>Журнал аудиту з фільтром за датами, типом дії та пошуком. Лише для Admin.</summary>
        public async Task<List<AuditEntry>> GetAuditLogAsync(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? actionType = null,
            string? search = null,
            int top = 500)
        {
            EnsureAdmin();
            top = Math.Clamp(top, 1, 10000);

            if (fromDate > toDate)
                (fromDate, toDate) = (toDate, fromDate);

            DateTime? start = fromDate?.Date;
            DateTime? endExclusive = toDate?.Date.AddDays(1);
            actionType = string.IsNullOrWhiteSpace(actionType) ? null : actionType.Trim();
            search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

            return await QueryAsync(async db =>
            {
                var audits = db.InventoryAudits.AsNoTracking();
                if (start != null) audits = audits.Where(a => a.ActionDate >= start);
                if (endExclusive != null) audits = audits.Where(a => a.ActionDate < endExclusive);
                if (actionType != null) audits = audits.Where(a => a.ActionType == actionType);

                var query = from a in audits
                            join p in db.Players on a.PlayerId equals p.PlayerId into players
                            from p in players.DefaultIfEmpty()
                            join i in db.Items on a.ItemId equals i.ItemId into items
                            from i in items.DefaultIfEmpty()
                            orderby a.ActionDate descending
                            select new
                            {
                                a.AuditId,
                                a.ActionDate,
                                a.PlayerId,
                                PlayerName = p != null ? p.Nickname : null,
                                a.ItemId,
                                ItemName = i != null ? i.Name : null,
                                a.ActionType,
                                a.Details
                            };

                if (search != null)
                {
                    query = query.Where(r =>
                        (r.PlayerName != null && r.PlayerName.Contains(search)) ||
                        (r.ItemName != null && r.ItemName.Contains(search)) ||
                        (r.Details != null && r.Details.Contains(search)) ||
                        r.ActionType.Contains(search));
                }

                var rows = await query.Take(top).ToListAsync();

                return rows.Select(r => new AuditEntry(
                        r.AuditId,
                        r.ActionDate,
                        r.PlayerId,
                        r.PlayerName ?? $"#{r.PlayerId} (видалено)",
                        r.ItemId,
                        r.ItemId == null ? "—" : (r.ItemName ?? $"#{r.ItemId} (видалено)"),
                        r.ActionType,
                        r.Details))
                    .ToList();
            }, "Не вдалося завантажити журнал аудиту");
        }

        /// <summary>Експорт журналу аудиту в текстовий файл (.txt, UTF-8) із поточними фільтрами.</summary>
        public async Task<OperationResult> ExportAuditReportAsync(
            string? filePath,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? actionType = null,
            string? search = null)
        {
            if (!CurrentSession.IsAdmin)
                return OperationResult.Fail("Доступ лише для адміністратора.");
            if (string.IsNullOrWhiteSpace(filePath))
                return OperationResult.Fail("Не вказано шлях до файлу.");
            if (!string.Equals(Path.GetExtension(filePath), ".txt", StringComparison.OrdinalIgnoreCase))
                return OperationResult.Fail("Звіт зберігається лише у форматі .txt.");

            try
            {
                string fullPath = Path.GetFullPath(filePath);
                string? folder = Path.GetDirectoryName(fullPath);
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    return OperationResult.Fail("Папку для збереження не знайдено.");

                var entries = await GetAuditLogAsync(fromDate, toDate, actionType, search, 10000);
                string report = BuildAuditReport(entries, fromDate, toDate, actionType, search);

                await File.WriteAllTextAsync(fullPath, report, Encoding.UTF8);
                return OperationResult.Ok($"Звіт збережено ({entries.Count} записів): {fullPath}", entries.Count);
            }
            catch (InvalidOperationException ex)
            {
                return OperationResult.Fail(ex.Message);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                          or ArgumentException or NotSupportedException)
            {
                return OperationResult.Fail($"Не вдалося записати файл: {ex.Message}");
            }
        }

        private static string BuildAuditReport(
            List<AuditEntry> entries,
            DateTime? fromDate,
            DateTime? toDate,
            string? actionType,
            string? search)
        {
            var sb = new StringBuilder();
            string line = new('-', 125);

            sb.AppendLine("ЗВІТ ЖУРНАЛУ АУДИТУ — InventoryDungeon (InventoryDB)");
            sb.AppendLine($"Сформовано: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            sb.AppendLine($"Адміністратор: {CurrentSession.Nickname} ({CurrentSession.LoginName})");
            sb.AppendLine($"Період: {fromDate?.ToString("dd.MM.yyyy") ?? "з початку"} – {toDate?.ToString("dd.MM.yyyy") ?? "до сьогодні"}");
            if (!string.IsNullOrWhiteSpace(actionType))
                sb.AppendLine($"Фільтр дії: {actionType}");
            if (!string.IsNullOrWhiteSpace(search))
                sb.AppendLine($"Пошуковий запит: {search}");
            sb.AppendLine(line);
            sb.AppendLine($"{"Дата",-20} {"Гравець",-18} {"Предмет",-24} {"Дія",-16} Деталі");
            sb.AppendLine(line);

            foreach (var e in entries)
            {
                sb.AppendLine(
                    $"{e.ActionDate,-20:dd.MM.yyyy HH:mm:ss} " +
                    $"{Cut(e.PlayerName, 18),-18} " +
                    $"{Cut(e.ItemName, 24),-24} " +
                    $"{Cut(e.ActionType, 16),-16} " +
                    $"{e.Details ?? "—"}");
            }

            sb.AppendLine(line);
            sb.AppendLine("Підсумок за типами дій:");
            foreach (var group in entries.GroupBy(e => e.ActionType).OrderBy(g => g.Key))
                sb.AppendLine($"  {group.Key}: {group.Count()}");
            sb.AppendLine($"Усього записів: {entries.Count}");

            return sb.ToString();
        }

        private static string Cut(string text, int maxLength)
            => text.Length <= maxLength ? text : text[..(maxLength - 1)] + "…";
    }
}
