using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using InventoryGame.Helpers;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class DungeonPage : Page
    {
        private sealed class DungeonCardState
        {
            public required DungeonInfo Info { get; init; }
            public int SecondsLeft { get; set; }
            public required TextBlock StatusText { get; init; }
            public required Button ActionButton { get; init; }
        }

        private readonly MainWindow _main;
        private readonly GameService _service = new();
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
        private readonly List<DungeonCardState> _cards = new();
        private List<DungeonInfo> _dungeons = new();

        private double _cardWidth = 360;
        private double _cardHeight = 520;
        private bool _isLoaded;

        public DungeonPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;

            _timer.Tick += Timer_Tick;
            Loaded += DungeonPage_Loaded;
            Unloaded += DungeonPage_Unloaded;
        }

        private async void DungeonPage_Loaded(object sender, RoutedEventArgs e)
        {
            CurrentSession.RaidStateChanged += OnRaidStateChanged;
            RecalculateCardDimensions();
            await LoadDungeonsAsync();
            UpdateActiveRaidBanner();
            _timer.Start();
            _isLoaded = true;
        }

        private void DungeonPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            CurrentSession.RaidStateChanged -= OnRaidStateChanged;
        }

        /// <summary>Оновлює картки та банер рейду, коли активний рейд стартує або завершується.</summary>
        private async void OnRaidStateChanged()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(OnRaidStateChanged);
                return;
            }

            UpdateActiveRaidBanner();
            await LoadDungeonsAsync();
        }

        /// <summary>Адаптивно масштабує ширину й висоту карток під розмір вікна або повного екрана.</summary>
        private void DungeonScroller_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (RecalculateCardDimensions() && _isLoaded && _dungeons.Count > 0)
                RenderDungeonCards();
        }

        private bool RecalculateCardDimensions()
        {
            double availW = DungeonScroller.ActualWidth - 16;
            double availH = DungeonScroller.ActualHeight - 28;
            if (availW < 300 || availH < 300) return false;

            int visibleCount = availW >= 1450 ? 4 : (availW >= 980 ? 3 : 2);
            double newW = Math.Clamp(Math.Floor((availW - visibleCount * 16) / visibleCount), 285, 440);
            double newH = Math.Clamp(Math.Floor(availH - 12), 450, 700);

            if (Math.Abs(newW - _cardWidth) < 8 && Math.Abs(newH - _cardHeight) < 10)
                return false;

            _cardWidth = newW;
            _cardHeight = newH;
            return true;
        }

        private async Task LoadDungeonsAsync()
        {
            try
            {
                _dungeons = await _service.GetDungeonsAsync();
            }
            catch (InvalidOperationException ex)
            {
                ShowStatus(ex.Message, isError: true);
                return;
            }

            RenderDungeonCards();
        }

        /// <summary>Будує горизонтальну стрічку карток підземель із зірочками складності, описом та часом рейду.</summary>
        private void RenderDungeonCards()
        {
            // Зберігаємо актуальний залишок кулдауну, якщо картки просто перемальовуються при ресайзі
            var existingCooldowns = _cards.ToDictionary(c => c.Info.DungeonId, c => c.SecondsLeft);

            DungeonsPanel.Children.Clear();
            _cards.Clear();

            bool isLarge = _cardHeight >= 590;
            bool isMedium = _cardHeight >= 520;

            double iconSize = isLarge ? 88 : (isMedium ? 74 : 62);
            double titleFont = isLarge ? 19 : (isMedium ? 17 : 15.5);
            double descFont = isLarge ? 13 : (isMedium ? 12 : 11.2);
            double cardPad = isLarge ? 18 : 13;

            foreach (var d in _dungeons)
            {
                var (tierLabel, tierColor, stars) = GetDifficultyTier(d.RequiredGearScore);
                var tierBrush = new SolidColorBrush(tierColor);
                tierBrush.Freeze();

                var card = new Border
                {
                    Width = _cardWidth,
                    Height = _cardHeight,
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = (Brush)FindResource("BgCardBrush"),
                    BorderBrush = tierBrush,
                    BorderThickness = new Thickness(1.6),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(cardPad),
                    Margin = new Thickness(0, 0, 16, 0)
                };

                var layout = new DockPanel { LastChildFill = true };

                // Нижній блок: час рейду, нагорода, статус і кнопка бою (завжди прибиті до низу)
                var bottomStack = new StackPanel { Margin = new Thickness(0, isLarge ? 12 : 8, 0, 0) };
                DockPanel.SetDock(bottomStack, Dock.Bottom);

                // Блок часу рейду та перезарядки
                var timeBox = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(145, 22, 16, 12)),
                    BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, isLarge ? 8 : 6, 10, isLarge ? 8 : 6),
                    Margin = new Thickness(0, 0, 0, isLarge ? 10 : 7)
                };
                var timeGrid = new Grid();
                timeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                timeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var raidTimeStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                raidTimeStack.Children.Add(new TextBlock
                {
                    Text = "Час на рейд",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = isLarge ? 11 : 10,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                raidTimeStack.Children.Add(new TextBlock
                {
                    Text = $"⏱ {FormatSeconds(d.DurationSeconds)}",
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontSize = isLarge ? 13.5 : 12,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                Grid.SetColumn(raidTimeStack, 0);
                timeGrid.Children.Add(raidTimeStack);

                var cdStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                cdStack.Children.Add(new TextBlock
                {
                    Text = "Перезарядка",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = isLarge ? 11 : 10,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                cdStack.Children.Add(new TextBlock
                {
                    Text = $"⏳ {FormatSeconds(d.CooldownSeconds)}",
                    Foreground = (Brush)FindResource("TextPrimaryBrush"),
                    FontSize = isLarge ? 13.5 : 12,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                Grid.SetColumn(cdStack, 1);
                timeGrid.Children.Add(cdStack);
                timeBox.Child = timeGrid;
                bottomStack.Children.Add(timeBox);

                // Блок нагороди валютою
                var rewardBox = new Border
                {
                    Background = (Brush)FindResource("BgDarkBrush"),
                    BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, isLarge ? 8 : 6, 10, isLarge ? 8 : 6),
                    Margin = new Thickness(0, 0, 0, isLarge ? 10 : 7)
                };
                var rewardInner = new StackPanel();
                rewardInner.Children.Add(new TextBlock
                {
                    Text = "Нагорода за похід:",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = isLarge ? 11.5 : 10.5
                });
                var rewardRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
                rewardRow.Children.Add(new Image
                {
                    Width = isLarge ? 19 : 16,
                    Height = isLarge ? 19 : 16,
                    Margin = new Thickness(0, 0, 6, 0),
                    Source = IconHelper.GetCurrencyIcon(d.MaxReward)
                });
                rewardRow.Children.Add(new TextBlock
                {
                    Text = $"{CurrencyHelper.FormatWealth(d.MinReward)} – {CurrencyHelper.FormatWealth(d.MaxReward)}",
                    Foreground = (Brush)FindResource("AccentGreenBrush"),
                    FontSize = isLarge ? 14 : 12.5,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap
                });
                rewardInner.Children.Add(rewardRow);
                rewardBox.Child = rewardInner;
                bottomStack.Children.Add(rewardBox);

                var statusText = new TextBlock
                {
                    FontSize = isLarge ? 12.5 : 11.5,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, isLarge ? 8 : 6)
                };
                bottomStack.Children.Add(statusText);

                var btn = new Button
                {
                    Content = "У бій",
                    Style = (Style)FindResource("PrimaryButtonStyle"),
                    Height = isLarge ? 40 : 34,
                    FontSize = isLarge ? 14 : 13
                };
                bottomStack.Children.Add(btn);
                layout.Children.Add(bottomStack);

                // Верхній і середній блок: бейджі, зірочки складності, іконка, назва, розширений опис, трофеї
                var topStack = new StackPanel();

                var badges = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, isLarge ? 10 : 7) };
                var tierBadge = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(45, tierColor.R, tierColor.G, tierColor.B)),
                    BorderBrush = tierBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(8, 3, 8, 3)
                };
                tierBadge.Child = new TextBlock
                {
                    Text = tierLabel,
                    Foreground = tierBrush,
                    FontSize = isLarge ? 11.5 : 10.5,
                    FontWeight = FontWeights.Bold
                };
                badges.Children.Add(tierBadge);

                var powerBadge = new Border
                {
                    Background = (Brush)FindResource("BgDarkBrush"),
                    BorderBrush = d.HasEnoughPower
                        ? (Brush)FindResource("AccentGreenBrush")
                        : (Brush)FindResource("AccentRedBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(8, 3, 8, 3)
                };
                powerBadge.Child = new TextBlock
                {
                    Text = $"⚔ Сила {d.RequiredGearScore}",
                    Foreground = d.HasEnoughPower
                        ? (Brush)FindResource("AccentGreenBrush")
                        : (Brush)FindResource("AccentRedBrush"),
                    FontSize = isLarge ? 12 : 11,
                    FontWeight = FontWeights.Bold
                };
                DockPanel.SetDock(powerBadge, Dock.Right);
                badges.Children.Add(powerBadge);
                topStack.Children.Add(badges);

                // Іконка підземелля
                var iconFrame = new Border
                {
                    Width = iconSize,
                    Height = iconSize,
                    Background = (Brush)FindResource("BgDarkBrush"),
                    BorderBrush = tierBrush,
                    BorderThickness = new Thickness(1.6),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(7),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, isLarge ? 10 : 7)
                };
                iconFrame.Child = new Image { Source = IconHelper.GetDungeonIcon(d.IconPath, d.DungeonId, d.RequiredGearScore) };
                topStack.Children.Add(iconFrame);

                // Назва підземелля
                topStack.Children.Add(new TextBlock
                {
                    Text = d.Name,
                    FontFamily = new FontFamily("Georgia, Segoe UI"),
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontSize = titleFont,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 3)
                });

                // Зірочки складності (1..5)
                var starsPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, isLarge ? 10 : 7)
                };
                var emptyStarBrush = new SolidColorBrush(Color.FromRgb(95, 78, 62));
                emptyStarBrush.Freeze();
                for (int s = 1; s <= 5; s++)
                {
                    starsPanel.Children.Add(new TextBlock
                    {
                        Text = s <= stars ? "★" : "☆",
                        Foreground = s <= stars ? (Brush)FindResource("AccentGoldBrush") : emptyStarBrush,
                        FontSize = isLarge ? 16 : 13.5,
                        Margin = new Thickness(1.5, 0, 1.5, 0)
                    });
                }
                topStack.Children.Add(starsPanel);

                // Розширений опис підземелля
                topStack.Children.Add(new TextBlock
                {
                    Text = d.Description,
                    Foreground = (Brush)FindResource("TextPrimaryBrush"),
                    FontSize = descFont,
                    LineHeight = isLarge ? 19 : 16,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 0, 2, isLarge ? 12 : 8)
                });

                // Блок випадіння трофеїв
                string rarityRange = d.MinDropRarityName == d.MaxDropRarityName
                    ? d.MinDropRarityName
                    : $"{d.MinDropRarityName} – {d.MaxDropRarityName}";

                var dropBox = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(165, 27, 20, 16)),
                    BorderBrush = (Brush)FindResource("BorderSubtleBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, isLarge ? 9 : 7, 10, isLarge ? 9 : 7)
                };
                var dropStack = new StackPanel();
                dropStack.Children.Add(new TextBlock
                {
                    Text = $"🎁 Шанс трофею: {d.DropChancePercent}%",
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontSize = isLarge ? 12.5 : 11.5,
                    FontWeight = FontWeights.SemiBold
                });
                dropStack.Children.Add(new TextBlock
                {
                    Text = $"Рівень: {rarityRange}",
                    Foreground = tierBrush,
                    FontSize = isLarge ? 12 : 11,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 2, 0, 3)
                });
                dropStack.Children.Add(new TextBlock
                {
                    Text = $"Може випасти: {d.DropPreviewText}",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = isLarge ? 11.5 : 10.5,
                    TextWrapping = TextWrapping.Wrap
                });
                dropBox.Child = dropStack;
                topStack.Children.Add(dropBox);

                layout.Children.Add(topStack);
                card.Child = layout;

                int secondsLeft = existingCooldowns.TryGetValue(d.DungeonId, out int preserved)
                    ? preserved
                    : d.CooldownLeftSeconds;

                var state = new DungeonCardState
                {
                    Info = d,
                    SecondsLeft = secondsLeft,
                    StatusText = statusText,
                    ActionButton = btn
                };
                UpdateCardStateUi(state);
                _cards.Add(state);

                btn.Click += (_, _) =>
                {
                    if (CurrentSession.IsInRaid)
                    {
                        ShowStatus("Ви вже перебуваєте у рейді! Дочекайтеся завершення поточного бою.", isError: true);
                        return;
                    }

                    if (!state.Info.HasEnoughPower)
                    {
                        ShowStatus("Недостатньо сили спорядження для цього підземелля.", isError: true);
                        return;
                    }

                    if (state.SecondsLeft > 0)
                    {
                        ShowStatus($"Підземелля перезаряджається: залишилось {state.SecondsLeft} с.", isError: true);
                        return;
                    }

                    if (_main.StartRaid(state.Info))
                    {
                        ShowStatus($"Герой вирушив у підземелля «{state.Info.Name}» ({state.Info.DurationSeconds} с)!", isError: false);
                        UpdateActiveRaidBanner();
                        RefreshAllCardStates();
                    }
                };

                DungeonsPanel.Children.Add(card);
            }
        }

        private static string FormatSeconds(int sec)
        {
            if (sec < 60) return $"{sec} с";
            int m = sec / 60;
            int s = sec % 60;
            return s == 0 ? $"{m} хв" : $"{m} хв {s} с";
        }

        private static (string Label, Color Color, int Stars) GetDifficultyTier(int reqGearScore) => reqGearScore switch
        {
            < 10   => ("Новачок", Color.FromRgb(90, 154, 94), 1),
            < 50   => ("Новачок", Color.FromRgb(108, 174, 92), 2),
            < 100  => ("Шукач",   Color.FromRgb(78, 127, 168), 2),
            < 200  => ("Шукач",   Color.FromRgb(96, 145, 195), 3),
            < 400  => ("Ветеран", Color.FromRgb(150, 95, 225), 3),
            < 800  => ("Ветеран", Color.FromRgb(168, 85, 247), 4),
            < 1500 => ("Легенда", Color.FromRgb(212, 160, 55), 4),
            _      => ("Безодня", Color.FromRgb(201, 74, 56), 5)
        };

        private void DungeonScroller_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            double offset = DungeonScroller.HorizontalOffset - (e.Delta * 0.9);
            DungeonScroller.ScrollToHorizontalOffset(offset);
            e.Handled = true;
        }

        private void BtnScrollLeft_Click(object sender, RoutedEventArgs e)
            => DungeonScroller.ScrollToHorizontalOffset(DungeonScroller.HorizontalOffset - (_cardWidth + 16));

        private void BtnScrollRight_Click(object sender, RoutedEventArgs e)
            => DungeonScroller.ScrollToHorizontalOffset(DungeonScroller.HorizontalOffset + (_cardWidth + 16));

        private void Timer_Tick(object? sender, EventArgs e)
        {
            UpdateActiveRaidBanner();

            foreach (var c in _cards)
            {
                if (c.SecondsLeft > 0)
                    c.SecondsLeft--;
                UpdateCardStateUi(c);
            }
        }

        private void RefreshAllCardStates()
        {
            foreach (var c in _cards)
                UpdateCardStateUi(c);
        }

        private void UpdateActiveRaidBanner()
        {
            var raid = CurrentSession.CurrentRaid;
            if (raid == null)
            {
                RaidActiveBanner.Visibility = Visibility.Collapsed;
                return;
            }

            RaidActiveBanner.Visibility = Visibility.Visible;
            int left = raid.RemainingSeconds;
            double progress = raid.DurationSeconds > 0
                ? Math.Clamp((raid.DurationSeconds - left) * 100.0 / raid.DurationSeconds, 0, 100)
                : 100;
            TxtActiveRaidInfo.Text = $"⚔ Похід у «{raid.DungeonName}» — залишилось {left} с";
            ActiveRaidProgress.Value = progress;
        }

        private void UpdateCardStateUi(DungeonCardState state)
        {
            var raid = CurrentSession.CurrentRaid;
            if (raid != null)
            {
                if (raid.DungeonId == state.Info.DungeonId)
                {
                    state.StatusText.Text = $"⚔ Іде бій... залишилось {raid.RemainingSeconds} с";
                    state.StatusText.Foreground = (Brush)FindResource("AccentGoldBrush");
                    state.ActionButton.Content = $"У бою ({raid.RemainingSeconds} с)";
                }
                else
                {
                    state.StatusText.Text = "Герой зайнятий іншим походом";
                    state.StatusText.Foreground = (Brush)FindResource("TextMutedBrush");
                    state.ActionButton.Content = "Очікуйте";
                }
                state.ActionButton.IsEnabled = false;
                return;
            }

            if (!state.Info.HasEnoughPower)
            {
                state.StatusText.Text = $"Потрібна сила: {state.Info.RequiredGearScore}";
                state.StatusText.Foreground = (Brush)FindResource("AccentRedBrush");
                state.ActionButton.IsEnabled = false;
                state.ActionButton.Content = "Недостатньо сили";
            }
            else if (state.SecondsLeft > 0)
            {
                state.StatusText.Text = $"⏳ Перезарядка: {state.SecondsLeft} с";
                state.StatusText.Foreground = (Brush)FindResource("AccentGoldBrush");
                state.ActionButton.IsEnabled = false;
                state.ActionButton.Content = $"Зачекайте ({state.SecondsLeft} с)";
            }
            else
            {
                state.StatusText.Text = "✔ Готово до походу";
                state.StatusText.Foreground = (Brush)FindResource("AccentGreenBrush");
                state.ActionButton.IsEnabled = true;
                state.ActionButton.Content = "У бій";
            }
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            TxtDungeonStatus.Text = string.Empty;
            await LoadDungeonsAsync();
        }

        private void BtnBattleLog_Click(object sender, RoutedEventArgs e)
        {
            var win = new BattleLogWindow { Owner = Window.GetWindow(this) };
            win.ShowDialog();
        }

        private void ShowStatus(string message, bool isError)
        {
            TxtDungeonStatus.Text = message;
            TxtDungeonStatus.Foreground = isError
                ? (Brush)FindResource("AccentRedBrush")
                : (Brush)FindResource("AccentGreenBrush");
        }
    }
}
