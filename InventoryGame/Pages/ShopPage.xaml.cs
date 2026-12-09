using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InventoryGame.Helpers;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class ShopPage : Page
    {
        private readonly MainWindow _main;
        private readonly GameService _service = new();

        private List<ShopItemDto> _catalog = new();
        private CancellationTokenSource? _costDebounceCts;
        private decimal _playerWealth;
        private bool _isInitializing = true;

        public ShopPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            Loaded += ShopPage_Loaded;
            Unloaded += ShopPage_Unloaded;
        }

        private async void ShopPage_Loaded(object sender, RoutedEventArgs e)
        {
            CurrentSession.RaidStateChanged += OnRaidStateChanged;
            UpdateRaidLockUi();
            await InitializeAsync();
        }

        private void ShopPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _costDebounceCts?.Cancel();
            CurrentSession.RaidStateChanged -= OnRaidStateChanged;
        }

        /// <summary>Реагує на старт/завершення рейду: блокує або розблоковує покупки й продажі.</summary>
        private async void OnRaidStateChanged()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(OnRaidStateChanged);
                return;
            }

            UpdateRaidLockUi();
            RenderShopCards();
            await LoadPlayerInventoryAsync();
        }

        private void UpdateRaidLockUi()
            => RaidLockBanner.Visibility = CurrentSession.IsInRaid ? Visibility.Visible : Visibility.Collapsed;

        private async Task InitializeAsync()
        {
            try
            {
                _isInitializing = true;

                var slots = await _service.GetEquipSlotsAsync();
                CmbSlotFilter.Items.Clear();
                CmbSlotFilter.Items.Add(new ComboBoxItem { Content = "Усі слоти", Tag = 0, IsSelected = true });
                foreach (var s in slots)
                    CmbSlotFilter.Items.Add(new ComboBoxItem { Content = s.Name, Tag = s.SlotId });

                var rarities = await _service.GetRaritiesAsync();
                CmbRarityFilter.Items.Clear();
                CmbRarityFilter.Items.Add(new ComboBoxItem { Content = "Усі рідкості", Tag = 0, IsSelected = true });
                foreach (var r in rarities)
                {
                    CmbRarityFilter.Items.Add(new ComboBoxItem
                    {
                        Content = r.Name,
                        Tag = r.RarityId,
                        Foreground = IconHelper.ParseBrush(r.ColorHex, Color.FromRgb(245, 234, 214))
                    });
                }

                _isInitializing = false;

                await LoadCatalogAsync();
                await LoadPlayerInventoryAsync();
            }
            catch (InvalidOperationException ex)
            {
                _isInitializing = false;
                ShowStatus(ex.Message, isError: true);
            }
        }

        private async Task LoadCatalogAsync()
        {
            int? slotId = (CmbSlotFilter.SelectedItem as ComboBoxItem)?.Tag is int sid && sid > 0 ? sid : null;
            int? rarityId = (CmbRarityFilter.SelectedItem as ComboBoxItem)?.Tag is int rid && rid > 0 ? rid : null;

            decimal? maxCost = null;
            string rawCost = TxtMaxCost.Text.Trim();
            if (!string.IsNullOrEmpty(rawCost))
            {
                if (!decimal.TryParse(rawCost, out decimal parsed) || parsed < 0)
                {
                    ShowStatus("Макс. ціна має бути невід'ємним числом.", isError: true);
                    return;
                }
                maxCost = parsed;
            }

            try
            {
                var player = await _service.GetCurrentPlayerAsync();
                _playerWealth = player?.Wealth ?? 0;

                _catalog = await _service.GetShopItemsAsync(slotId, rarityId, maxCost);
                RenderShopCards();
            }
            catch (InvalidOperationException ex)
            {
                ShowStatus(ex.Message, isError: true);
            }
        }

        private void RenderShopCards()
        {
            ShopPanel.Children.Clear();
            bool inRaid = CurrentSession.IsInRaid;

            string search = TxtSearch.Text.Trim();
            IEnumerable<ShopItemDto> query = string.IsNullOrEmpty(search)
                ? _catalog
                : _catalog.Where(i => i.Name.Contains(search, StringComparison.OrdinalIgnoreCase));

            string sortTag = (CmbShopSort.SelectedItem as ComboBoxItem)?.Tag as string ?? "Rarity";
            var filtered = (sortTag switch
            {
                "PriceAsc" => query.OrderBy(i => i.Cost).ThenBy(i => i.Name),
                "PriceDesc" => query.OrderByDescending(i => i.Cost).ThenBy(i => i.Name),
                "PowerDesc" => query.OrderByDescending(i => i.EffectivePower).ThenBy(i => i.Cost),
                "NameAsc" => query.OrderBy(i => i.Name),
                _ => query.OrderBy(i => i.RarityId).ThenBy(i => i.Cost)
            }).ToList();

            if (filtered.Count == 0)
            {
                ShopPanel.Children.Add(new TextBlock
                {
                    Text = "За цими фільтрами товарів не знайдено.",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    Margin = new Thickness(6)
                });
                return;
            }

            foreach (var item in filtered)
            {
                Brush rarityBrush = IconHelper.ParseBrush(item.ColorHex, Color.FromRgb(188, 168, 142));

                var card = new Border
                {
                    Width = 215,
                    Margin = new Thickness(6),
                    Padding = new Thickness(12),
                    Background = (Brush)FindResource("BgCardBrush"),
                    BorderBrush = rarityBrush,
                    BorderThickness = new Thickness(1.3),
                    CornerRadius = new CornerRadius(8)
                };

                var stack = new StackPanel();

                // Іконка, назва та слот
                var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var iconBox = new Border
                {
                    Width = 46,
                    Height = 46,
                    Background = (Brush)FindResource("BgDarkBrush"),
                    BorderBrush = rarityBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(4),
                    Margin = new Thickness(0, 0, 10, 0)
                };
                iconBox.Child = new Image { Source = IconHelper.GetItemIcon(item.IconPath, item.SlotId, item.ColorHex) };
                DockPanel.SetDock(iconBox, Dock.Left);
                header.Children.Add(iconBox);

                var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                titleStack.Children.Add(new TextBlock
                {
                    Text = item.Name,
                    Foreground = (Brush)FindResource("TextPrimaryBrush"),
                    FontWeight = FontWeights.Bold,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap
                });
                titleStack.Children.Add(new TextBlock
                {
                    Text = item.SlotName,
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = 11
                });
                header.Children.Add(titleStack);
                stack.Children.Add(header);

                // Фіксована логічна рідкість товару
                var rarityRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 5) };
                rarityRow.Children.Add(new Image
                {
                    Width = 14,
                    Height = 14,
                    Margin = new Thickness(0, 0, 5, 0),
                    Source = IconHelper.GetRarityIcon(item.ColorHex)
                });
                rarityRow.Children.Add(new TextBlock
                {
                    Text = $"{item.RarityName} (×{item.StatMultiplier:0.##})",
                    Foreground = rarityBrush,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold
                });
                stack.Children.Add(rarityRow);

                string powerText = item.StatMultiplier > 1m
                    ? $"⚔ Сила: {item.EffectivePower:0.#} (база {item.Power})"
                    : $"⚔ Сила: {item.Power}";
                stack.Children.Add(new TextBlock
                {
                    Text = powerText,
                    Foreground = (Brush)FindResource("AccentGoldBrush"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 4)
                });

                // Ціна з іконкою монети (зелена, якщо вистачає коштів; червона — якщо ні)
                bool canAfford = _playerWealth >= item.Cost;
                var priceRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
                priceRow.Children.Add(new Image
                {
                    Width = 16,
                    Height = 16,
                    Margin = new Thickness(0, 0, 5, 0),
                    Source = IconHelper.GetCurrencyIcon(item.Cost)
                });
                priceRow.Children.Add(new TextBlock
                {
                    Text = CurrencyHelper.FormatWealth(item.Cost),
                    Foreground = canAfford
                        ? (Brush)FindResource("AccentGreenBrush")
                        : (Brush)FindResource("AccentRedBrush"),
                    FontSize = 12.5,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    ToolTip = canAfford ? null : "Недостатньо коштів у скарбниці"
                });
                stack.Children.Add(priceRow);

                var btn = new Button
                {
                    Content = inRaid ? "У рейді..." : (canAfford ? "Купити" : "Замало коштів"),
                    Style = (Style)FindResource("PrimaryButtonStyle"),
                    Height = 30,
                    IsEnabled = !inRaid && canAfford
                };

                int itemId = item.ItemId;
                btn.Click += async (_, _) =>
                {
                    btn.IsEnabled = false;
                    var result = await _service.BuyItemAsync(itemId);

                    ShowStatus(result.Message, isError: !result.Success);
                    if (result.Success)
                    {
                        await _main.UpdateTopBarAsync();
                        var p = await _service.GetCurrentPlayerAsync();
                        _playerWealth = p?.Wealth ?? 0;
                        RenderShopCards();
                        await LoadPlayerInventoryAsync();
                    }
                    else
                    {
                        btn.IsEnabled = !CurrentSession.IsInRaid && _playerWealth >= item.Cost;
                    }
                };

                stack.Children.Add(btn);
                card.Child = stack;
                ShopPanel.Children.Add(card);
            }
        }

        private async Task LoadPlayerInventoryAsync()
        {
            SellInventoryPanel.Children.Clear();
            bool inRaid = CurrentSession.IsInRaid;

            try
            {
                var items = await _service.GetInventoryAsync();
                decimal totalValue = await _service.GetInventoryValueAsync();
                TxtSellSummary.Text = $"Предметів: {items.Count} | Загальна вартість: {CurrencyHelper.FormatWealth(totalValue)}";

                if (items.Count == 0)
                {
                    SellInventoryPanel.Children.Add(new TextBlock
                    {
                        Text = "Ваш рюкзак порожній.",
                        Foreground = (Brush)FindResource("TextMutedBrush"),
                        FontStyle = FontStyles.Italic
                    });
                    return;
                }

                foreach (var inv in items)
                {
                    decimal sellPrice = RarityHelper.GetSellPrice(inv.Item?.Cost ?? 0, AppSettings.SellRefundRate);
                    Brush rarityBrush = IconHelper.ParseBrush(inv.Rarity?.ColorHex, Color.FromRgb(188, 168, 142));

                    var row = new Border
                    {
                        Background = (Brush)FindResource("BgCardBrush"),
                        BorderBrush = rarityBrush,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(7),
                        Padding = new Thickness(8),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var dock = new DockPanel();

                    var btnSell = new Button
                    {
                        Content = "Продати",
                        Style = (Style)FindResource("DangerButtonStyle"),
                        Padding = new Thickness(10, 4, 10, 4),
                        FontSize = 11,
                        VerticalAlignment = VerticalAlignment.Center,
                        IsEnabled = !inRaid
                    };
                    DockPanel.SetDock(btnSell, Dock.Right);

                    var img = new Image
                    {
                        Width = 32,
                        Height = 32,
                        Margin = new Thickness(0, 0, 8, 0),
                        Source = IconHelper.GetItemIcon(inv.Item?.IconPath, inv.Item?.SlotId ?? 0, inv.Rarity?.ColorHex)
                    };
                    DockPanel.SetDock(img, Dock.Left);

                    var info = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
                    string equippedTag = inv.IsEquipped ? " [Манекен]" : string.Empty;
                    info.Children.Add(new TextBlock
                    {
                        Text = $"{inv.Item?.Name}{equippedTag}",
                        Foreground = (Brush)FindResource("TextPrimaryBrush"),
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 12,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    info.Children.Add(new TextBlock
                    {
                        Text = $"{inv.Rarity?.Name} • +{CurrencyHelper.FormatWealth(sellPrice)}",
                        Foreground = rarityBrush,
                        FontSize = 11,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });

                    btnSell.Click += async (_, _) =>
                    {
                        var confirm = MessageBox.Show(
                            $"Продати «{inv.Item?.Name}» ({inv.Rarity?.Name}) за {CurrencyHelper.FormatWealth(sellPrice)}?",
                            "Підтвердження продажу",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (confirm != MessageBoxResult.Yes) return;

                        btnSell.IsEnabled = false;
                        var result = await _service.SellItemAsync(inv.InventoryId);
                        ShowStatus(result.Message, isError: !result.Success);

                        if (result.Success)
                        {
                            await _main.UpdateTopBarAsync();
                            var p = await _service.GetCurrentPlayerAsync();
                            _playerWealth = p?.Wealth ?? 0;
                            RenderShopCards();
                            await LoadPlayerInventoryAsync();
                        }
                        else
                        {
                            btnSell.IsEnabled = !CurrentSession.IsInRaid;
                        }
                    };

                    dock.Children.Add(btnSell);
                    dock.Children.Add(img);
                    dock.Children.Add(info);
                    row.Child = dock;
                    SellInventoryPanel.Children.Add(row);
                }
            }
            catch (InvalidOperationException ex)
            {
                ShowStatus(ex.Message, isError: true);
            }
        }

        private async void FilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitializing)
                await LoadCatalogAsync();
        }

        private void CmbShopSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitializing)
                RenderShopCards();
        }

        /// <summary>Фільтр за максимальною ціною із затримкою 250 мс (debounce).</summary>
        private async void TxtMaxCost_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;

            string raw = TxtMaxCost.Text.Trim();
            if (!string.IsNullOrEmpty(raw) && (!decimal.TryParse(raw, out decimal val) || val < 0))
            {
                ShowStatus("Макс. ціна має бути невід'ємним числом.", isError: true);
                return;
            }

            TxtShopStatus.Text = string.Empty;
            _costDebounceCts?.Cancel();
            _costDebounceCts?.Dispose();
            _costDebounceCts = new CancellationTokenSource();
            var token = _costDebounceCts.Token;

            try
            {
                await Task.Delay(250, token);
                await LoadCatalogAsync();
            }
            catch (TaskCanceledException)
            {
                // Користувач продовжив ввід ціни
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitializing)
                RenderShopCards();
        }

        private async void BtnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            CmbSlotFilter.SelectedIndex = 0;
            CmbRarityFilter.SelectedIndex = 0;
            CmbShopSort.SelectedIndex = 0;
            TxtMaxCost.Text = string.Empty;
            TxtSearch.Text = string.Empty;
            _isInitializing = false;

            await LoadCatalogAsync();
        }

        private void ShowStatus(string text, bool isError)
        {
            TxtShopStatus.Foreground = isError
                ? (Brush)FindResource("AccentRedBrush")
                : (Brush)FindResource("AccentGreenBrush");
            TxtShopStatus.Text = text;
        }
    }
}
