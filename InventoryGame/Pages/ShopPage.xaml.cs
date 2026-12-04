using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class ShopPage : Page
    {
        private readonly MainWindow _main;
        private readonly GameService _service = new();

        public ShopPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            LoadShop();
        }

        private void LoadShop()
        {
            ShopPanel.Children.Clear();
            foreach (var item in _service.GetShopItems())
            {
                var card = new Border
                {
                    Width = 180,
                    Margin = new Thickness(8),
                    Padding = new Thickness(12),
                    Background = new SolidColorBrush(Color.FromRgb(42, 42, 60)),
                    CornerRadius = new CornerRadius(8)
                };

                var stack = new StackPanel();
                stack.Children.Add(new TextBlock { Text = item.Name, Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 14 });
                stack.Children.Add(new TextBlock { Text = $"Сила: {item.Power}", Foreground = Brushes.Gold, Margin = new Thickness(0, 5, 0, 0) });
                stack.Children.Add(new TextBlock { Text = $"Ціна: {CurrencyHelper.FormatWealth(item.Cost)}", Foreground = Brushes.LightGreen, Margin = new Thickness(0, 2, 0, 10) });

                var btn = new Button { Content = "Купити", Height = 30 };
                btn.Click += (s, e) =>
                {
                    int status = _service.BuyItem(CurrentSession.PlayerId, item.ItemId);
                    if (status == 0)
                    {
                        MessageBox.Show($"Предмет «{item.Name}» куплено!");
                        _main.UpdateTopBar();
                    }
                    else
                    {
                        MessageBox.Show("Недостатньо ресурсів!");
                    }
                };

                stack.Children.Add(btn);
                card.Child = stack;
                ShopPanel.Children.Add(card);
            }
        }
    }
}