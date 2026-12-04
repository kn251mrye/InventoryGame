using System.Windows;
using InventoryGame.Pages;
using InventoryGame.Services;

namespace InventoryGame
{
    public partial class MainWindow : Window
    {
        private readonly GameService _service = new();

        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new LoginPage(this));
        }

        public void OnLoginSuccess()
        {
            NavPanel.Visibility = Visibility.Visible;
            InfoPanel.Visibility = Visibility.Visible;
            UpdateTopBar();
            MainFrame.Navigate(new InventoryPage(this));
        }

        public void UpdateTopBar()
        {
            var player = _service.GetPlayer(CurrentSession.PlayerId);
            if (player != null)
            {
                string wealthText = CurrencyHelper.FormatWealth(player.Wealth);
                TxtPlayerInfo.Text = $"{player.Nickname} | Сила: {player.TotalGearScore} | {wealthText}";
            }
        }

        private void BtnInventory_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new InventoryPage(this));
        private void BtnShop_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new ShopPage(this));
        private void BtnDungeons_Click(object sender, RoutedEventArgs e) => MainFrame.Navigate(new DungeonPage(this));

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            CurrentSession.Clear();
            NavPanel.Visibility = Visibility.Collapsed;
            InfoPanel.Visibility = Visibility.Collapsed;
            MainFrame.Navigate(new LoginPage(this));
        }
    }
}