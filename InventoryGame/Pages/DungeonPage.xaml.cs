using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class DungeonPage : Page
    {
        private readonly MainWindow _main;
        private readonly GameService _service = new();

        public DungeonPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            LoadDungeons();
        }

        private void LoadDungeons()
        {
            DungeonsPanel.Children.Clear();
            var player = _service.GetPlayer(CurrentSession.PlayerId);

            foreach (var d in _service.GetDungeons())
            {
                var row = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(42, 42, 60)),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(15),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var dock = new DockPanel();
                var info = new StackPanel();

                string minRewardText = CurrencyHelper.FormatWealth(d.MinReward);
                string maxRewardText = CurrencyHelper.FormatWealth(d.MaxReward);

                info.Children.Add(new TextBlock
                {
                    Text = d.Name,
                    Foreground = Brushes.White,
                    FontSize = 16,
                    FontWeight = FontWeights.Bold
                });

                info.Children.Add(new TextBlock
                {
                    Text = $"Потрібна сила: {d.RequiredGearScore} | Нагорода: {minRewardText} – {maxRewardText} | КД: {d.CooldownSeconds} с",
                    Foreground = Brushes.LightGray
                });

                var btn = new Button
                {
                    Content = "У бій",
                    Width = 100,
                    Height = 32
                };
                DockPanel.SetDock(btn, Dock.Right);

                btn.IsEnabled = player != null && player.TotalGearScore >= d.RequiredGearScore;
                btn.Click += (s, e) =>
                {
                    MessageBox.Show($"Рейд «{d.Name}» розпочато! (Тут викликатиметься процедура usp_CompleteDungeon)");
                    _main.UpdateTopBar();
                };

                dock.Children.Add(btn);
                dock.Children.Add(info);
                row.Child = dock;
                DungeonsPanel.Children.Add(row);
            }
        }
    }
}