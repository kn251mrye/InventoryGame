using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using InventoryGame.Models;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class InventoryPage : Page
    {
        private readonly MainWindow _main;
        private readonly GameService _service = new();

        public InventoryPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            LoadInventory();
        }

        private void LoadInventory()
        {
            EquippedPanel.Children.Clear();
            BagPanel.Children.Clear();

            var items = _service.GetPlayerInventory(CurrentSession.PlayerId);
            foreach (var inv in items)
            {
                var card = CreateItemCard(inv);
                if (inv.IsEquipped)
                    EquippedPanel.Children.Add(card);
                else
                    BagPanel.Children.Add(card);
            }
        }

        private Border CreateItemCard(PlayerInventory inv)
        {
            var card = new Border
            {
                Width = 120,
                Height = 90,
                Margin = new Thickness(5),
                Padding = new Thickness(8),
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromRgb(60, 60, 85)),
                Tag = inv.InventoryId,
                Cursor = Cursors.Hand
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = inv.Item.Name, Foreground = Brushes.White, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
            stack.Children.Add(new TextBlock { Text = $"Рідкісність: {inv.Rarity.Name}", Foreground = Brushes.LightGray, FontSize = 11 });
            stack.Children.Add(new TextBlock { Text = $"Сила: {inv.Item.Power}", Foreground = Brushes.Gold, FontSize = 12 });

            card.Child = stack;

            card.MouseMove += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    DragDrop.DoDragDrop(card, inv.InventoryId.ToString(), DragDropEffects.Move);
                }
            };

            return card;
        }

        private void EquippedZone_Drop(object sender, DragEventArgs e)
        {
            if (int.TryParse(e.Data.GetData(DataFormats.StringFormat)?.ToString(), out int invId))
            {
                _service.SetItemEquipped(invId, true);
                LoadInventory();
                _main.UpdateTopBar();
            }
        }

        private void BagZone_Drop(object sender, DragEventArgs e)
        {
            if (int.TryParse(e.Data.GetData(DataFormats.StringFormat)?.ToString(), out int invId))
            {
                _service.SetItemEquipped(invId, false);
                LoadInventory();
                _main.UpdateTopBar();
            }
        }
    }
}