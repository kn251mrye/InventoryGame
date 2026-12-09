using System.Windows;
using System.Windows.Media;
using InventoryGame.Helpers;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class BattleLogWindow : Window
    {
        private sealed record BattleLogRow(string CompletedAtText, string DungeonName, string RewardText, string DropText, int GearScore);

        private readonly GameService _service = new();

        public BattleLogWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) => await LoadLogAsync();
        }

        private async Task LoadLogAsync()
        {
            try
            {
                var logs = await _service.GetBattleLogAsync(100);
                BattleLogGrid.ItemsSource = logs.Select(l => new BattleLogRow(
                    l.CompletedAt.ToString("dd.MM.yyyy HH:mm:ss"),
                    l.DungeonName,
                    CurrencyHelper.FormatWealth(l.Reward),
                    l.DroppedItemName != null ? $"{l.DroppedItemName} ({l.DroppedRarityName})" : "—",
                    l.GearScoreAtRun)).ToList();

                int drops = logs.Count(l => l.DroppedItemName != null);
                TxtLogSummary.Foreground = (Brush)FindResource("TextMutedBrush");
                TxtLogSummary.Text = $"Усього боїв: {logs.Count}  |  Знайдено предметів: {drops}";
            }
            catch (InvalidOperationException ex)
            {
                TxtLogSummary.Foreground = (Brush)FindResource("AccentRedBrush");
                TxtLogSummary.Text = ex.Message;
            }
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadLogAsync();

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
