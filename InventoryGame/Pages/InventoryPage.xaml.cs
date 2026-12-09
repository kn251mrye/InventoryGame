using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using InventoryGame.Helpers;
using InventoryGame.Models;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class InventoryPage : Page
    {
        private sealed record ItemTag(long InventoryId, Brush DefaultBorder);

        private readonly MainWindow _main;
        private readonly GameService _service = new();

        private List<EquipSlot> _slots = new();
        private List<PlayerInventory> _items = new();
        private long? _selectedInventoryId;
        private long? _draggingInventoryId;
        private Point _dragStartPoint;
        private string _activeCategory = "All";
        private double _cellSize = 80;
        private int _bagColumns = 6;
        private bool _isLoaded;

        // Плаваюча іконка предмета під курсором під час Drag-and-Drop
        private AdornerLayer? _adornerLayer;
        private DragIconAdorner? _dragAdorner;

        public InventoryPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            Loaded += InventoryPage_Loaded;
            Unloaded += InventoryPage_Unloaded;
        }

        private async void InventoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            CurrentSession.RaidStateChanged += OnRaidStateChanged;
            UpdateRaidLockUi();
            RecalculateCellSize();
            await LoadInventoryAsync();
            _isLoaded = true;
        }

        private void InventoryPage_Unloaded(object sender, RoutedEventArgs e)
        {
            RemoveDragAdorner();
            CurrentSession.RaidStateChanged -= OnRaidStateChanged;
        }

        /// <summary>Блокує або розблоковує інвентар, коли починається чи завершується рейд.</summary>
        private async void OnRaidStateChanged()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(OnRaidStateChanged);
                return;
            }

            UpdateRaidLockUi();
            if (!CurrentSession.IsInRaid)
                await LoadInventoryAsync();
        }

        private void UpdateRaidLockUi()
        {
            bool inRaid = CurrentSession.IsInRaid;
            RaidLockBanner.Visibility = inRaid ? Visibility.Visible : Visibility.Collapsed;
            CmbSortMode.IsEnabled = !inRaid;
            BtnResort.IsEnabled = !inRaid;

            var selected = _selectedInventoryId != null
                ? _items.FirstOrDefault(i => i.InventoryId == _selectedInventoryId.Value)
                : null;
            BtnEquipToggle.IsEnabled = !inRaid && selected != null;
            BtnSellSelected.IsEnabled = !inRaid && selected != null;
        }

        /// <summary>Динамічно підбирає розмір квадратних комірок рюкзака під ширину вікна/повного екрана.</summary>
        private void BagScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (RecalculateCellSize() && _isLoaded)
                RenderBagGrid();
        }

        /// <summary>
        /// Підбирає кількість колонок серед дільників 60 (6 або 5) і великий розмір клітинок (76..122 px),
        /// щоб рюкзак був рівним прямокутником без неповного останнього рядка і не здавався дрібним.
        /// </summary>
        private bool RecalculateCellSize()
        {
            double availWidth = BagScrollViewer.ActualWidth - 22;
            if (availWidth < 260) return false;

            int cols = availWidth >= 460 ? 6 : 5;
            double newSize = Math.Clamp(Math.Floor(availWidth / cols) - 8, 76, 122);

            bool changed = cols != _bagColumns || Math.Abs(newSize - _cellSize) >= 2;
            if (!changed)
                return false;

            _bagColumns = cols;
            _cellSize = newSize;
            BagGrid.Columns = _bagColumns;
            return true;
        }

        /// <summary>Завантажує слоти, інвентар, силу й вартість із БД та оновлює всі блоки сторінки.</summary>
        private async Task LoadInventoryAsync()
        {
            try
            {
                _slots = await _service.GetEquipSlotsAsync();
                _items = await _service.GetInventoryAsync();
                decimal totalValue = await _service.GetInventoryValueAsync();
                var player = await _service.GetCurrentPlayerAsync();

                int bagCount = _items.Count(i => !i.IsEquipped);
                var equippedItems = _items.Where(i => i.IsEquipped).ToList();
                int fillPercent = AppSettings.BagCapacity > 0
                    ? (int)Math.Round(bagCount * 100.0 / AppSettings.BagCapacity)
                    : 0;

                int gearScore = player?.TotalGearScore ?? RarityHelper.CalculateGearScore(_items);
                int equipBase = equippedItems.Sum(i => i.Item?.Power ?? 0);
                int equipBonus = Math.Max(0, gearScore - equipBase);

                TxtBagCount.Text = $"{bagCount} / {AppSettings.BagCapacity}";
                BagFillBar.Value = Math.Min(bagCount, AppSettings.BagCapacity);
                TxtBagFillPercent.Text = $"{fillPercent}%";
                TxtPlayerGearScore.Text = gearScore.ToString();
                TxtEquippedCount.Text = $"{equippedItems.Count} / {_slots.Count}";
                TxtInventoryValue.Text = CurrencyHelper.FormatWealth(totalValue);

                // Блок бойової моці під манекеном
                TxtHeroTitle.Text = GetHeroTitle(gearScore);
                TxtEquipBasePower.Text = equipBase.ToString();
                TxtEquipRarityBonus.Text = $"+{equipBonus}";
                TxtEquipTotalScore.Text = gearScore.ToString();

                var selected = _selectedInventoryId != null
                    ? _items.FirstOrDefault(i => i.InventoryId == _selectedInventoryId.Value)
                    : null;
                _selectedInventoryId = selected?.InventoryId;

                RenderMannequinSlots();
                RenderBagGrid();
                RenderRaritySummary();
                ShowSelectedDetails(selected);
            }
            catch (InvalidOperationException ex)
            {
                ShowStatus(ex.Message, isError: true);
            }
        }

        /// <summary>Заповнює 6 анатомічних слотів навколо силуету воїна на манекені.</summary>
        private void RenderMannequinSlots()
        {
            for (int i = MannequinCanvas.Children.Count - 1; i >= 0; i--)
            {
                if (MannequinCanvas.Children[i] is Border)
                    MannequinCanvas.Children.RemoveAt(i);
            }

            var equippedBySlot = _items
                .Where(i => i.IsEquipped && i.Item != null)
                .ToDictionary(i => i.Item.SlotId);

            foreach (var slot in _slots)
            {
                equippedBySlot.TryGetValue(slot.SlotId, out var equipped);
                bool isSelected = equipped != null && equipped.InventoryId == _selectedInventoryId;

                Brush rarityBrush = equipped != null
                    ? IconHelper.ParseBrush(equipped.Rarity?.ColorHex, Color.FromRgb(188, 168, 142))
                    : (Brush)FindResource("BorderSubtleBrush");

                var slotBorder = new Border
                {
                    Width = 96,
                    Height = 104,
                    Background = equipped != null
                        ? new SolidColorBrush(Color.FromArgb(242, 51, 37, 29))
                        : new SolidColorBrush(Color.FromArgb(215, 28, 20, 16)),
                    BorderBrush = isSelected ? (Brush)FindResource("AccentGoldBrush") : rarityBrush,
                    BorderThickness = new Thickness(isSelected ? 2.2 : 1.5),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(5),
                    AllowDrop = true,
                    Tag = equipped != null ? new ItemTag(equipped.InventoryId, rarityBrush) : null,
                    Cursor = equipped != null ? Cursors.Hand : Cursors.Arrow
                };

                var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

                stack.Children.Add(new TextBlock
                {
                    Text = slot.Name,
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 3)
                });

                var iconHost = new Grid { Width = 54, Height = 54, HorizontalAlignment = HorizontalAlignment.Center };
                iconHost.Children.Add(new Border
                {
                    Background = (Brush)FindResource("BgDarkBrush"),
                    BorderBrush = rarityBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(3),
                    Child = new Image
                    {
                        Source = equipped != null
                            ? IconHelper.GetItemIcon(equipped.Item?.IconPath, slot.SlotId, equipped.Rarity?.ColorHex)
                            : IconHelper.GetSlotIcon(slot.SlotId)
                    }
                });

                if (equipped != null)
                {
                    iconHost.Children.Add(new Border
                    {
                        Background = new SolidColorBrush(Color.FromArgb(225, 27, 20, 16)),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(4, 0, 4, 0),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Child = new TextBlock
                        {
                            Text = $"{equipped.EffectivePower:0.#}",
                            Foreground = (Brush)FindResource("AccentGoldBrush"),
                            FontSize = 10.5,
                            FontWeight = FontWeights.Bold
                        }
                    });
                }

                stack.Children.Add(iconHost);

                if (equipped != null)
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = equipped.Item?.Name ?? "Предмет",
                        Foreground = (Brush)FindResource("TextPrimaryBrush"),
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold,
                        TextAlignment = TextAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 3, 0, 0)
                    });
                    slotBorder.ToolTip = BuildItemTooltip(equipped);
                    AttachItemInteraction(slotBorder, equipped);
                }
                else
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = "Порожньо",
                        Foreground = new SolidColorBrush(Color.FromArgb(130, 188, 168, 142)),
                        FontStyle = FontStyles.Italic,
                        FontSize = 9.5,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 3, 0, 0)
                    });
                }

                slotBorder.Child = stack;

                slotBorder.DragOver += (_, e) =>
                {
                    if (CurrentSession.IsInRaid || !TryGetDraggedItem(e, out var dragged))
                    {
                        e.Effects = DragDropEffects.None;
                        e.Handled = true;
                        return;
                    }

                    bool validSlot = dragged.Item?.SlotId == slot.SlotId;
                    e.Effects = validSlot ? DragDropEffects.Move : DragDropEffects.None;
                    slotBorder.BorderBrush = validSlot
                        ? (Brush)FindResource("AccentGreenBrush")
                        : (Brush)FindResource("AccentRedBrush");
                    slotBorder.BorderThickness = new Thickness(2.4);
                    e.Handled = true;
                };

                slotBorder.DragLeave += (_, _) => UpdateSingleBorder(slotBorder, rarityBrush);

                slotBorder.Drop += async (_, e) =>
                {
                    UpdateSingleBorder(slotBorder, rarityBrush);
                    await HandleDropOnEquipSlotAsync(e, slot);
                };

                var (left, top) = GetMannequinCoordinates(slot.SlotId);
                Canvas.SetLeft(slotBorder, left);
                Canvas.SetTop(slotBorder, top);
                MannequinCanvas.Children.Add(slotBorder);
            }
        }

        private static (double Left, double Top) GetMannequinCoordinates(int slotId) => slotId switch
        {
            1 => (122, 8),    // Голова
            3 => (8, 144),    // Права рука
            2 => (122, 144),  // Тіло
            4 => (236, 144),  // Ліва рука
            5 => (236, 272),  // Аксесуар
            6 => (122, 376),  // Ноги
            _ => (8, 272)
        };

        /// <summary>Малює 60 адаптивних квадратних комірок рюкзака з урахуванням активного фільтра категорій.</summary>
        private void RenderBagGrid()
        {
            BagGrid.Children.Clear();
            BagGrid.Columns = _bagColumns;
            var byCell = _items
                .Where(i => !i.IsEquipped && i.GridIndex != null)
                .ToDictionary(i => i.GridIndex!.Value);

            var emptyBg = new SolidColorBrush(Color.FromRgb(29, 21, 16));
            emptyBg.Freeze();
            var emptyBorder = new SolidColorBrush(Color.FromRgb(74, 56, 40));
            emptyBorder.Freeze();
            var cellNumBrush = new SolidColorBrush(Color.FromArgb(70, 188, 168, 142));
            cellNumBrush.Freeze();

            double iconSize = Math.Round(_cellSize * 0.68);

            for (int cell = 0; cell < AppSettings.BagCapacity; cell++)
            {
                byCell.TryGetValue(cell, out var item);
                bool isSelected = item != null && item.InventoryId == _selectedInventoryId;
                bool matchesFilter = item == null || MatchesCategory(item);

                Brush defaultBorder = item != null
                    ? IconHelper.ParseBrush(item.Rarity?.ColorHex, Color.FromRgb(188, 168, 142))
                    : emptyBorder;

                var cellBorder = new Border
                {
                    Width = _cellSize,
                    Height = _cellSize,
                    Margin = new Thickness(4),
                    Padding = new Thickness(4),
                    CornerRadius = new CornerRadius(7),
                    Opacity = matchesFilter ? 1.0 : 0.28,
                    Background = item != null
                        ? (Brush)FindResource("BgCardBrush")
                        : emptyBg,
                    BorderBrush = isSelected ? (Brush)FindResource("AccentGoldBrush") : defaultBorder,
                    BorderThickness = new Thickness(isSelected ? 2.2 : (item != null ? 1.5 : 1)),
                    AllowDrop = true,
                    Tag = item != null ? new ItemTag(item.InventoryId, defaultBorder) : null,
                    Cursor = item != null ? Cursors.Hand : Cursors.Arrow
                };

                if (item != null)
                {
                    var cellContent = new Grid();

                    cellContent.Children.Add(new Image
                    {
                        Width = iconSize,
                        Height = iconSize,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Source = IconHelper.GetItemIcon(item.Item?.IconPath, item.Item?.SlotId ?? 0, item.Rarity?.ColorHex)
                    });

                    cellContent.Children.Add(new Border
                    {
                        Background = new SolidColorBrush(Color.FromArgb(225, 27, 20, 16)),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(5, 1, 5, 1),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Child = new TextBlock
                        {
                            Text = $"{item.EffectivePower:0.#}",
                            Foreground = (Brush)FindResource("AccentGoldBrush"),
                            FontSize = _cellSize >= 94 ? 11.5 : 10.5,
                            FontWeight = FontWeights.Bold
                        }
                    });

                    cellBorder.Child = cellContent;
                    cellBorder.ToolTip = BuildItemTooltip(item);
                    AttachItemInteraction(cellBorder, item);
                }
                else
                {
                    cellBorder.Child = new TextBlock
                    {
                        Text = (cell + 1).ToString(),
                        Foreground = cellNumBrush,
                        FontSize = 10,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(3, 1, 0, 0)
                    };
                }

                int targetCell = cell;
                cellBorder.DragOver += (_, e) =>
                {
                    if (CurrentSession.IsInRaid || !TryGetDraggedItem(e, out var _))
                    {
                        e.Effects = DragDropEffects.None;
                        e.Handled = true;
                        return;
                    }

                    e.Effects = DragDropEffects.Move;
                    cellBorder.BorderBrush = (Brush)FindResource("AccentGoldBrush");
                    cellBorder.BorderThickness = new Thickness(2.4);
                    e.Handled = true;
                };

                cellBorder.DragLeave += (_, _) => UpdateSingleBorder(cellBorder, defaultBorder);

                cellBorder.Drop += async (_, e) =>
                {
                    UpdateSingleBorder(cellBorder, defaultBorder);
                    await HandleDropOnBagCellAsync(e, targetCell);
                };

                BagGrid.Children.Add(cellBorder);
            }
        }

        /// <summary>Відображає підсумок предметів героя за кожною рідкістю внизу рюкзака.</summary>
        private void RenderRaritySummary()
        {
            RaritySummaryPanel.Children.Clear();

            var groups = _items
                .Where(i => i.Rarity != null)
                .GroupBy(i => new { i.RarityId, i.Rarity.Name, i.Rarity.ColorHex })
                .OrderBy(g => g.Key.RarityId)
                .ToList();

            if (groups.Count == 0)
            {
                RaritySummaryPanel.Children.Add(new TextBlock
                {
                    Text = "У героя поки немає предметів — завітайте до Крамниці або Підземелля.",
                    Foreground = (Brush)FindResource("TextMutedBrush"),
                    FontSize = 11.5
                });
                return;
            }

            foreach (var g in groups)
            {
                var brush = IconHelper.ParseBrush(g.Key.ColorHex, Color.FromRgb(188, 168, 142));
                var chip = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 14, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                chip.Children.Add(new Image
                {
                    Width = 13,
                    Height = 13,
                    Margin = new Thickness(0, 0, 4, 0),
                    Source = IconHelper.GetRarityIcon(g.Key.ColorHex)
                });
                chip.Children.Add(new TextBlock
                {
                    Text = $"{g.Key.Name}: {g.Count()}",
                    Foreground = brush,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold
                });
                RaritySummaryPanel.Children.Add(chip);
            }
        }

        private bool MatchesCategory(PlayerInventory inv) => _activeCategory switch
        {
            "Weapons" => inv.Item?.SlotId is 3 or 4,      // Права рука, Ліва рука
            "Armor" => inv.Item?.SlotId is 1 or 2 or 6,   // Голова, Тіло, Ноги
            "Accessories" => inv.Item?.SlotId == 5,       // Аксесуар
            _ => true
        };

        private void BagFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clicked || clicked.Tag is not string category)
                return;

            _activeCategory = category;

            var active = (Style)FindResource("AccentButtonStyle");
            var normal = (Style)FindResource("SecondaryButtonStyle");
            BtnFilterAll.Style = category == "All" ? active : normal;
            BtnFilterWeapon.Style = category == "Weapons" ? active : normal;
            BtnFilterArmor.Style = category == "Armor" ? active : normal;
            BtnFilterAccessory.Style = category == "Accessories" ? active : normal;

            RenderBagGrid();
        }

        private static string BuildItemTooltip(PlayerInventory item)
        {
            decimal sellPrice = RarityHelper.GetSellPrice(item.Item?.Cost ?? 0, AppSettings.SellRefundRate);
            string slotName = item.Item?.Slot?.Name ?? $"Слот #{item.Item?.SlotId}";
            string hint = item.IsEquipped ? "Подвійний клік — зняти в рюкзак" : "Подвійний клік — одягнути";
            return $"{item.Item?.Name} ({item.Rarity?.Name})\n" +
                   $"Слот: {slotName}\n" +
                   $"Сила: {item.EffectivePower:0.#} (база {item.Item?.Power ?? 0}, +{item.RarityBonus})\n" +
                   $"Ціна продажу: {CurrencyHelper.FormatWealth(sellPrice)}\n" +
                   hint;
        }

        private void AttachItemInteraction(FrameworkElement element, PlayerInventory item)
        {
            element.PreviewMouseLeftButtonDown += async (_, e) =>
            {
                _dragStartPoint = e.GetPosition(null);
                SelectItem(item);

                if (e.ClickCount == 2)
                {
                    e.Handled = true;
                    if (CurrentSession.IsInRaid)
                    {
                        ShowStatus("Під час рейду не можна змінювати спорядження.", isError: true);
                        return;
                    }

                    var op = item.IsEquipped
                        ? _service.UnequipItemAsync(item.InventoryId)
                        : _service.EquipItemAsync(item.InventoryId);
                    await ExecuteAndRefreshAsync(op);
                }
            };

            element.MouseMove += (_, e) =>
            {
                if (e.LeftButton != MouseButtonState.Pressed)
                    return;

                Vector diff = _dragStartPoint - e.GetPosition(null);
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    if (CurrentSession.IsInRaid)
                    {
                        ShowStatus("Під час рейду не можна переміщувати чи знімати предмети.", isError: true);
                        return;
                    }

                    StartVisualDrag(element, item, e.GetPosition(RootGrid));
                }
            };
        }

        /// <summary>Запускає Drag-and-Drop із плаваючою іконкою предмета на AdornerLayer.</summary>
        private void StartVisualDrag(FrameworkElement element, PlayerInventory item, Point startPos)
        {
            _draggingInventoryId = item.InventoryId;
            _adornerLayer = AdornerLayer.GetAdornerLayer(RootGrid);

            if (_adornerLayer != null)
            {
                var icon = IconHelper.GetItemIcon(item.Item?.IconPath, item.Item?.SlotId ?? 0, item.Rarity?.ColorHex);
                var borderBrush = IconHelper.ParseBrush(item.Rarity?.ColorHex, Color.FromRgb(212, 160, 55));

                _dragAdorner = new DragIconAdorner(RootGrid, icon, borderBrush);
                _dragAdorner.UpdatePosition(startPos);
                _adornerLayer.Add(_dragAdorner);
            }

            try
            {
                DragDrop.DoDragDrop(element, item.InventoryId.ToString(), DragDropEffects.Move);
            }
            finally
            {
                RemoveDragAdorner();
                _draggingInventoryId = null;
            }
        }

        private void RootGrid_PreviewDragOver(object sender, DragEventArgs e)
            => _dragAdorner?.UpdatePosition(e.GetPosition(RootGrid));

        private void RemoveDragAdorner()
        {
            if (_adornerLayer != null && _dragAdorner != null)
                _adornerLayer.Remove(_dragAdorner);

            _dragAdorner = null;
            _adornerLayer = null;
        }

        private bool TryGetDraggedItem(DragEventArgs e, out PlayerInventory item)
        {
            long id = _draggingInventoryId ?? 0;
            if (id <= 0 && long.TryParse(e.Data.GetData(DataFormats.StringFormat)?.ToString(), out long parsed))
                id = parsed;

            var found = _items.FirstOrDefault(i => i.InventoryId == id);
            item = found!;
            return found != null;
        }

        private async Task HandleDropOnEquipSlotAsync(DragEventArgs e, EquipSlot targetSlot)
        {
            if (CurrentSession.IsInRaid)
            {
                ShowStatus("Дія заблокована: ви зараз у рейді.", isError: true);
                return;
            }

            if (!TryGetDraggedItem(e, out var dragged))
                return;

            if (dragged.Item?.SlotId != targetSlot.SlotId)
            {
                ShowStatus($"Предмет «{dragged.Item?.Name}» не підходить для слота «{targetSlot.Name}».", isError: true);
                return;
            }

            await ExecuteAndRefreshAsync(_service.EquipItemAsync(dragged.InventoryId));
        }

        private async Task HandleDropOnBagCellAsync(DragEventArgs e, int targetCell)
        {
            if (CurrentSession.IsInRaid)
            {
                ShowStatus("Дія заблокована: ви зараз у рейді.", isError: true);
                return;
            }

            if (!TryGetDraggedItem(e, out var dragged))
                return;

            OperationResult result = dragged.IsEquipped
                ? await _service.UnequipItemAsync(dragged.InventoryId, targetCell)
                : await _service.MoveItemAsync(dragged.InventoryId, targetCell);

            ShowStatus(result.Message, isError: !result.Success);
            if (result.Success)
            {
                await LoadInventoryAsync();
                await _main.UpdateTopBarAsync();
            }
        }

        private void SelectItem(PlayerInventory? item)
        {
            _selectedInventoryId = item?.InventoryId;
            ShowSelectedDetails(item);
            UpdateSelectionBorders();
        }

        /// <summary>Показує деталі обраного предмета та порівнює його з уже екіпірованим у цьому слоті.</summary>
        private void ShowSelectedDetails(PlayerInventory? item)
        {
            bool inRaid = CurrentSession.IsInRaid;

            if (item == null || item.Item == null)
            {
                TxtNoSelection.Visibility = Visibility.Visible;
                SelectedItemPanel.Visibility = Visibility.Collapsed;
                BtnEquipToggle.IsEnabled = false;
                BtnSellSelected.IsEnabled = false;
                ImgSellCoin.Visibility = Visibility.Collapsed;
                TxtSellPrice.Text = "Оберіть предмет";
                return;
            }

            TxtNoSelection.Visibility = Visibility.Collapsed;
            SelectedItemPanel.Visibility = Visibility.Visible;

            string slotName = item.Item.Slot?.Name ?? $"Слот #{item.Item.SlotId}";
            decimal multiplier = item.Rarity?.StatMultiplier ?? 1m;
            decimal sellPrice = RarityHelper.GetSellPrice(item.Item.Cost, AppSettings.SellRefundRate);

            ImgSelectedItem.Source = IconHelper.GetItemIcon(item.Item.IconPath, item.Item.SlotId, item.Rarity?.ColorHex);
            TxtSelectedName.Text = item.Item.Name;
            TxtSelectedSlot.Text = item.IsEquipped
                ? $"{slotName} • на манекені"
                : $"{slotName} • комірка #{(item.GridIndex ?? 0) + 1}";

            ImgSelectedRarity.Source = IconHelper.GetRarityIcon(item.Rarity?.ColorHex);
            TxtSelectedRarity.Text = $"{item.Rarity?.Name ?? "Звичайний"} (×{multiplier:0.##})";
            TxtSelectedRarity.Foreground = IconHelper.ParseBrush(item.Rarity?.ColorHex, Color.FromRgb(188, 168, 142));

            TxtBasePower.Text = item.Item.Power.ToString();
            TxtRarityBonus.Text = $"+{item.RarityBonus}";
            TxtEffectivePower.Text = item.EffectivePower.ToString("0.#");
            TxtBaseCost.Text = CurrencyHelper.FormatWealth(item.Item.Cost);

            UpdateEquipmentComparison(item);

            BtnEquipToggle.Content = item.IsEquipped ? "Зняти в рюкзак" : "Одягнути";
            BtnEquipToggle.IsEnabled = !inRaid;

            ImgSellCoin.Source = IconHelper.GetCurrencyIcon(sellPrice);
            ImgSellCoin.Visibility = Visibility.Visible;
            TxtSellPrice.Text = CurrencyHelper.FormatWealth(sellPrice);
            BtnSellSelected.IsEnabled = !inRaid;
        }

        private void UpdateEquipmentComparison(PlayerInventory item)
        {
            if (item.IsEquipped || item.Item == null)
            {
                CompareBox.Visibility = Visibility.Collapsed;
                return;
            }

            CompareBox.Visibility = Visibility.Visible;
            var equippedInSlot = _items.FirstOrDefault(i => i.IsEquipped && i.Item?.SlotId == item.Item.SlotId);

            if (equippedInSlot == null)
            {
                TxtCompareInfo.Text = $"▲ Слот порожній — додасть +{item.EffectivePower:0.#} сили";
                TxtCompareInfo.Foreground = (Brush)FindResource("AccentGreenBrush");
                return;
            }

            decimal diff = item.EffectivePower - equippedInSlot.EffectivePower;
            if (diff > 0)
            {
                TxtCompareInfo.Text = $"▲ +{diff:0.#} сили проти «{equippedInSlot.Item?.Name}»";
                TxtCompareInfo.Foreground = (Brush)FindResource("AccentGreenBrush");
            }
            else if (diff < 0)
            {
                TxtCompareInfo.Text = $"▼ {diff:0.#} сили проти «{equippedInSlot.Item?.Name}»";
                TxtCompareInfo.Foreground = (Brush)FindResource("AccentRedBrush");
            }
            else
            {
                TxtCompareInfo.Text = $"= Така сама сила, як у «{equippedInSlot.Item?.Name}»";
                TxtCompareInfo.Foreground = (Brush)FindResource("TextMutedBrush");
            }
        }

        private void UpdateSelectionBorders()
        {
            foreach (var border in MannequinCanvas.Children.OfType<Border>())
            {
                if (border.Tag is ItemTag tag)
                    UpdateSingleBorder(border, tag.DefaultBorder);
            }

            foreach (var border in BagGrid.Children.OfType<Border>())
            {
                if (border.Tag is ItemTag tag)
                    UpdateSingleBorder(border, tag.DefaultBorder);
            }
        }

        private void UpdateSingleBorder(Border border, Brush defaultBorder)
        {
            bool selected = border.Tag is ItemTag tag && tag.InventoryId == _selectedInventoryId;
            border.BorderBrush = selected ? (Brush)FindResource("AccentGoldBrush") : defaultBorder;
            border.BorderThickness = new Thickness(selected ? 2.2 : (border.Tag is ItemTag ? 1.5 : 1));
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

        private async void CmbSortMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded || CurrentSession.IsInRaid)
                return;

            await ApplySelectedSortAsync();
        }

        private async void BtnResort_Click(object sender, RoutedEventArgs e)
            => await ApplySelectedSortAsync();

        private async Task ApplySelectedSortAsync()
        {
            string? tag = (CmbSortMode.SelectedItem as ComboBoxItem)?.Tag as string;
            if (!Enum.TryParse<InventorySortMode>(tag, out var mode))
                mode = InventorySortMode.Rarity;

            await ExecuteAndRefreshAsync(_service.SortInventoryAsync(mode));
        }

        private async void BtnEquipToggle_Click(object sender, RoutedEventArgs e)
        {
            var item = _selectedInventoryId != null
                ? _items.FirstOrDefault(i => i.InventoryId == _selectedInventoryId.Value)
                : null;
            if (item == null) return;

            var op = item.IsEquipped
                ? _service.UnequipItemAsync(item.InventoryId)
                : _service.EquipItemAsync(item.InventoryId);

            await ExecuteAndRefreshAsync(op);
        }

        private async void BtnSellSelected_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentSession.IsInRaid)
            {
                ShowStatus("Дія заблокована: ви зараз у рейді.", isError: true);
                return;
            }

            var item = _selectedInventoryId != null
                ? _items.FirstOrDefault(i => i.InventoryId == _selectedInventoryId.Value)
                : null;
            if (item?.Item == null) return;

            decimal sellPrice = RarityHelper.GetSellPrice(item.Item.Cost, AppSettings.SellRefundRate);
            var confirm = MessageBox.Show(
                $"Продати «{item.Item.Name}» ({item.Rarity?.Name}) за {CurrencyHelper.FormatWealth(sellPrice)}?",
                "Підтвердження продажу",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            _selectedInventoryId = null;
            await ExecuteAndRefreshAsync(_service.SellItemAsync(item.InventoryId));
        }

        private async Task ExecuteAndRefreshAsync(Task<OperationResult> operation)
        {
            var result = await operation;
            ShowStatus(result.Message, isError: !result.Success);

            await LoadInventoryAsync();
            await _main.UpdateTopBarAsync();
        }

        private void ShowStatus(string text, bool isError)
        {
            TxtInventoryStatus.Foreground = isError
                ? (Brush)FindResource("AccentRedBrush")
                : (Brush)FindResource("AccentGreenBrush");
            TxtInventoryStatus.Text = text;
        }
    }
}
