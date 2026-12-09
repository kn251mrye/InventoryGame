using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InventoryGame.Helpers;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class LeaderboardPage : Page
    {
        private readonly GameService _service = new();
        private bool _isLoaded;

        public LeaderboardPage()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                await LoadLeaderboardAsync();
                _isLoaded = true;
            };
        }

        /// <summary>Завантажує рейтинг із БД уже відсортованим до Take(top) і перемальовує п'єдестал і список.</summary>
        private async Task LoadLeaderboardAsync()
        {
            int top = 10;
            if ((CmbTopCount.SelectedItem as ComboBoxItem)?.Tag is string raw && int.TryParse(raw, out int parsed))
                top = parsed;

            string sortBy = (CmbSortBy.SelectedItem as ComboBoxItem)?.Tag as string ?? "Power";

            try
            {
                var ranked = await _service.GetLeaderboardAsync(top, sortBy);

                RenderPodium(ranked);
                RenderList(ranked);

                TxtLeaderboardStatus.Foreground = (Brush)FindResource("TextMutedBrush");
                TxtLeaderboardStatus.Text = $"У Залі Слави представлено героїв: {ranked.Count}";
            }
            catch (InvalidOperationException ex)
            {
                TxtLeaderboardStatus.Foreground = (Brush)FindResource("AccentRedBrush");
                TxtLeaderboardStatus.Text = ex.Message;
            }
        }

        private void RenderPodium(List<LeaderboardEntry> entries)
        {
            PodiumGrid.Children.Clear();
            if (entries.Count == 0)
            {
                PodiumGrid.Visibility = Visibility.Collapsed;
                return;
            }

            PodiumGrid.Visibility = Visibility.Visible;

            // 1 місце — по центру (Col 2), 2 місце — зліва (Col 0), 3 місце — справа (Col 4)
            if (entries.Count >= 2)
                AddPodiumCard(entries[1], col: 0, medal: "🥈 2 місце", accent: Color.FromRgb(203, 213, 225), isChampion: false);

            AddPodiumCard(entries[0], col: 2, medal: "👑 1 місце — Чемпіон", accent: Color.FromRgb(212, 160, 55), isChampion: true);

            if (entries.Count >= 3)
                AddPodiumCard(entries[2], col: 4, medal: "🥉 3 місце", accent: Color.FromRgb(205, 127, 50), isChampion: false);
        }

        private void AddPodiumCard(LeaderboardEntry entry, int col, string medal, Color accent, bool isChampion)
        {
            var accentBrush = new SolidColorBrush(accent);
            accentBrush.Freeze();
            bool isMe = entry.PlayerId == CurrentSession.PlayerId;

            var card = new Border
            {
                Background = isChampion
                    ? new SolidColorBrush(Color.FromRgb(56, 40, 26))
                    : (Brush)FindResource("BgCardBrush"),
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(isChampion ? 2 : 1.3),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(14, isChampion ? 14 : 11, 14, 12),
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, isChampion ? 0 : 12, 0, 0)
            };

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            stack.Children.Add(new TextBlock
            {
                Text = medal,
                Foreground = accentBrush,
                FontSize = isChampion ? 13 : 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            stack.Children.Add(new TextBlock
            {
                Text = isMe ? $"{entry.Nickname} (Ви)" : entry.Nickname,
                FontFamily = new FontFamily("Georgia, Segoe UI"),
                Foreground = (Brush)FindResource("TextPrimaryBrush"),
                FontSize = isChampion ? 18 : 15.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 4, 0, 2)
            });

            stack.Children.Add(new TextBlock
            {
                Text = GetHeroTitle(entry.TotalGearScore),
                Foreground = (Brush)FindResource("TextMutedBrush"),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });

            // Бейдж сили
            var powerPill = new Border
            {
                Background = (Brush)FindResource("BgDarkBrush"),
                BorderBrush = accentBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 4, 12, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6),
                Child = new TextBlock
                {
                    Text = $"⚔ Сила: {entry.TotalGearScore}",
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontSize = isChampion ? 14 : 13,
                    FontWeight = FontWeights.Bold
                }
            };
            stack.Children.Add(powerPill);

            // Багатство з іконкою монети
            var wealthRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                ToolTip = CurrencyHelper.FormatDetailed(entry.Wealth)
            };
            wealthRow.Children.Add(new Image
            {
                Width = 16,
                Height = 16,
                Margin = new Thickness(0, 0, 5, 0),
                Source = IconHelper.GetCurrencyIcon(entry.Wealth)
            });
            wealthRow.Children.Add(new TextBlock
            {
                Text = CurrencyHelper.FormatWealth(entry.Wealth),
                Foreground = (Brush)FindResource("AccentGreenBrush"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            });
            stack.Children.Add(wealthRow);

            card.Child = stack;
            Grid.SetColumn(card, col);
            PodiumGrid.Children.Add(card);
        }

        private void RenderList(List<LeaderboardEntry> entries)
        {
            LeaderboardList.Children.Clear();
            int maxPower = Math.Max(1, entries.Max(e => e.TotalGearScore));

            foreach (var entry in entries)
            {
                bool isMe = entry.PlayerId == CurrentSession.PlayerId;
                Color rankColor = entry.Rank switch
                {
                    1 => Color.FromRgb(212, 160, 55),
                    2 => Color.FromRgb(203, 213, 225),
                    3 => Color.FromRgb(205, 127, 50),
                    _ => Color.FromRgb(110, 84, 57)
                };
                var rankBrush = new SolidColorBrush(rankColor);
                rankBrush.Freeze();

                var rowBorder = new Border
                {
                    Background = isMe
                        ? new SolidColorBrush(Color.FromRgb(64, 46, 26))
                        : (entry.Rank % 2 == 0
                            ? (Brush)FindResource("BgPanelBrush")
                            : new SolidColorBrush(Color.FromRgb(33, 24, 19))),
                    BorderBrush = isMe ? (Brush)FindResource("AccentGoldBrush") : new SolidColorBrush(Color.FromArgb(90, 110, 84, 57)),
                    BorderThickness = new Thickness(isMe ? 1.4 : 1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 5)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });

                // Місце
                var rankBadge = new Border
                {
                    Width = 38,
                    Height = 26,
                    Background = new SolidColorBrush(Color.FromArgb(40, rankColor.R, rankColor.G, rankColor.B)),
                    BorderBrush = rankBrush,
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(5),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock
                    {
                        Text = $"#{entry.Rank}",
                        Foreground = rankBrush,
                        FontWeight = FontWeights.Bold,
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Grid.SetColumn(rankBadge, 0);

                // Ім'я та звання
                var heroStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var nameRow = new StackPanel { Orientation = Orientation.Horizontal };
                nameRow.Children.Add(new TextBlock
                {
                    Text = entry.Nickname,
                    Foreground = (Brush)FindResource("TextPrimaryBrush"),
                    FontWeight = isMe ? FontWeights.Bold : FontWeights.SemiBold,
                    FontSize = 13.5
                });
                if (isMe)
                {
                    nameRow.Children.Add(new Border
                    {
                        Background = new SolidColorBrush(Color.FromRgb(138, 97, 28)),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(6, 1, 6, 1),
                        Margin = new Thickness(8, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock
                        {
                            Text = "ВИ",
                            Foreground = Brushes.White,
                            FontSize = 9.5,
                            FontWeight = FontWeights.Bold
                        }
                    });
                }
                heroStack.Children.Add(nameRow);
                heroStack.Children.Add(new TextBlock
                {
                    Text = GetHeroTitle(entry.TotalGearScore),
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = 11
                });
                Grid.SetColumn(heroStack, 1);

                // Прогрес-бар рівня сили + цифра
                var powerGrid = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
                powerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                powerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });

                var bar = new ProgressBar
                {
                    Height = 10,
                    Minimum = 0,
                    Maximum = maxPower,
                    Value = entry.TotalGearScore,
                    Background = (Brush)FindResource("BgDarkBrush"),
                    Foreground = entry.Rank == 1
                        ? (Brush)FindResource("AccentGoldBrush")
                        : (Brush)FindResource("AccentGreenBrush"),
                    BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                    BorderThickness = new Thickness(1),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(bar, 0);

                var powerText = new TextBlock
                {
                    Text = $"⚔ {entry.TotalGearScore}",
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontWeight = FontWeights.Bold,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(powerText, 1);
                powerGrid.Children.Add(bar);
                powerGrid.Children.Add(powerText);
                Grid.SetColumn(powerGrid, 2);

                // Скарбниця з іконкою монети
                var wealthPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = CurrencyHelper.FormatDetailed(entry.Wealth)
                };
                wealthPanel.Children.Add(new Image
                {
                    Width = 17,
                    Height = 17,
                    Margin = new Thickness(0, 0, 6, 0),
                    Source = IconHelper.GetCurrencyIcon(entry.Wealth)
                });
                wealthPanel.Children.Add(new TextBlock
                {
                    Text = CurrencyHelper.FormatWealth(entry.Wealth),
                    Foreground = (Brush)FindResource("AccentGreenBrush"),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 12.5
                });
                Grid.SetColumn(wealthPanel, 3);

                grid.Children.Add(rankBadge);
                grid.Children.Add(heroStack);
                grid.Children.Add(powerGrid);
                grid.Children.Add(wealthPanel);
                rowBorder.Child = grid;
                LeaderboardList.Children.Add(rowBorder);
            }
        }

        private static string GetHeroTitle(int gearScore) => gearScore switch
        {
            >= 1500 => "Легенда Безодні",
            >= 800 => "Мисливець на драконів",
            >= 400 => "Магістр ордену",
            >= 150 => "Загартований лицар",
            >= 40 => "Шукач пригод",
            _ => "Новобранець гільдії"
        };

        private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded)
                await LoadLeaderboardAsync();
        }
    }
}
