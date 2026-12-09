using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InventoryGame.Services;
using Microsoft.Win32;

namespace InventoryGame.Pages
{
    public partial class AdminPage : Page
    {
        private sealed record AuditRow(
            int AuditId,
            string ActionDateText,
            string PlayerName,
            string ItemName,
            string ActionType,
            string Details);

        private readonly GameService _service = new();
        private CancellationTokenSource? _searchDebounceCts;
        private bool _isLoaded;

        public AdminPage()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                _isLoaded = true;
                await LoadAuditAsync();
            };
            Unloaded += (_, _) => _searchDebounceCts?.Cancel();
        }

        private string? SelectedActionType
        {
            get
            {
                string? tag = (CmbActionType.SelectedItem as ComboBoxItem)?.Tag as string;
                return string.IsNullOrWhiteSpace(tag) ? null : tag;
            }
        }

        /// <summary>Завантажує журнал аудиту з урахуванням фільтрів (перевіряє роль Admin).</summary>
        private async Task LoadAuditAsync()
        {
            if (!CurrentSession.IsAdmin)
            {
                AdminContentPanel.Visibility = Visibility.Collapsed;
                AccessDeniedPanel.Visibility = Visibility.Visible;
                return;
            }

            AdminContentPanel.Visibility = Visibility.Visible;
            AccessDeniedPanel.Visibility = Visibility.Collapsed;

            try
            {
                var entries = await _service.GetAuditLogAsync(
                    DpFrom.SelectedDate,
                    DpTo.SelectedDate,
                    SelectedActionType,
                    TxtSearch.Text);

                AuditGrid.ItemsSource = entries.Select(e => new AuditRow(
                    e.AuditId,
                    e.ActionDate.ToString("dd.MM.yyyy HH:mm:ss"),
                    e.PlayerName,
                    e.ItemName,
                    e.ActionType,
                    e.Details ?? "—")).ToList();

                TxtAuditSummary.Text = $"Записів знайдено: {entries.Count}";
                ShowStatus("Журнал аудиту оновлено.", isError: false);
            }
            catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException)
            {
                ShowStatus(ex.Message, isError: true);
            }
        }

        private async void DateFilter_Changed(object? sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded)
                await LoadAuditAsync();
        }

        private async void CmbActionType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded)
                await LoadAuditAsync();
        }

        /// <summary>Пошук із затримкою 250 мс (debounce), щоб не слати запит у БД на кожну літеру.</summary>
        private async void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isLoaded) return;

            _searchDebounceCts?.Cancel();
            _searchDebounceCts?.Dispose();
            _searchDebounceCts = new CancellationTokenSource();
            var token = _searchDebounceCts.Token;

            try
            {
                await Task.Delay(250, token);
                await LoadAuditAsync();
            }
            catch (TaskCanceledException)
            {
                // Користувач продовжив друкувати — попередній запит скасовано
            }
        }

        private async void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            _isLoaded = false;
            DpFrom.SelectedDate = null;
            DpTo.SelectedDate = null;
            CmbActionType.SelectedIndex = 0;
            TxtSearch.Text = string.Empty;
            _isLoaded = true;
            await LoadAuditAsync();
        }

        private async void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentSession.IsAdmin)
            {
                ShowStatus("Доступ лише для адміністратора.", isError: true);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Збереження звіту аудиту",
                Filter = "Текстовий файл (*.txt)|*.txt",
                DefaultExt = ".txt",
                FileName = $"InventoryDungeon_Audit_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            };

            if (dialog.ShowDialog() != true)
                return;

            BtnExport.IsEnabled = false;
            var result = await _service.ExportAuditReportAsync(
                dialog.FileName,
                DpFrom.SelectedDate,
                DpTo.SelectedDate,
                SelectedActionType,
                TxtSearch.Text);
            BtnExport.IsEnabled = true;

            ShowStatus(result.Message, isError: !result.Success);
        }

        private void ShowStatus(string text, bool isError)
        {
            TxtAdminStatus.Foreground = isError
                ? (Brush)FindResource("AccentRedBrush")
                : (Brush)FindResource("AccentGreenBrush");
            TxtAdminStatus.Text = text;
        }
    }
}
