using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using InventoryGame.Helpers;
using InventoryGame.Pages;
using InventoryGame.Services;

namespace InventoryGame
{
    public partial class MainWindow : Window
    {
        private readonly GameService _service = new();
        private readonly DispatcherTimer _raidTimer = new() { Interval = TimeSpan.FromSeconds(1) };
        private bool _finishingRaid;

        public MainWindow()
        {
            InitializeComponent();
            _raidTimer.Tick += RaidTimer_Tick;
            Closed += (_, _) => _raidTimer.Stop();
            MainFrame.Navigate(new LoginPage(this));
        }

        /// <summary>Показує інтерфейс гри після успішного входу та відкриває інвентар.</summary>
        public async void OnLoginSuccess()
        {
            NavPanel.Visibility = Visibility.Visible;
            InfoPanel.Visibility = Visibility.Visible;
            BtnAdmin.Visibility = CurrentSession.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            RaidStatusBadge.Visibility = Visibility.Collapsed;

            await UpdateTopBarAsync();
            NavigateToInventory();
        }

        /// <summary>Оновлює верхню панель (нік, роль, силу, монету та баланс).</summary>
        public async void UpdateTopBar() => await UpdateTopBarAsync();

        /// <summary>Асинхронно завантажує поточного гравця й оновлює шапку вікна.</summary>
        public async Task UpdateTopBarAsync()
        {
            try
            {
                var player = await _service.GetCurrentPlayerAsync();
                if (player == null) return;

                TxtNickname.Text = player.Nickname;
                TxtRole.Text = CurrentSession.Role;
                RoleBadge.Background = CurrentSession.IsAdmin
                    ? new SolidColorBrush(Color.FromRgb(126, 35, 36))
                    : new SolidColorBrush(Color.FromRgb(61, 90, 128));

                TxtGearScore.Text = $"⚔ Сила: {player.TotalGearScore}";
                TxtWealth.Text = CurrencyHelper.FormatWealth(player.Wealth);
                WealthBorder.ToolTip = $"Скарбниця: {CurrencyHelper.FormatDetailed(player.Wealth)}";
                ImgWealthCoin.Source = IconHelper.GetCurrencyIcon(player.Wealth);
            }
            catch (InvalidOperationException ex)
            {
                TxtWealth.Text = ex.Message;
            }
        }

        /// <summary>Запускає активний рейд з глобальним таймером. Повертає false, якщо гравець уже в рейді.</summary>
        public bool StartRaid(DungeonInfo dungeon)
        {
            if (CurrentSession.IsInRaid || _finishingRaid)
                return false;

            DateTime now = DateTime.UtcNow;
            var raid = new ActiveRaid
            {
                DungeonId = dungeon.DungeonId,
                DungeonName = dungeon.Name,
                DungeonIconPath = dungeon.IconPath,
                RequiredGearScore = dungeon.RequiredGearScore,
                DurationSeconds = dungeon.DurationSeconds,
                StartedAtUtc = now,
                EndsAtUtc = now.AddSeconds(dungeon.DurationSeconds)
            };

            CurrentSession.StartRaid(raid);
            UpdateRaidBadge(raid);
            _raidTimer.Start();
            return true;
        }

        private async void RaidTimer_Tick(object? sender, EventArgs e)
        {
            var raid = CurrentSession.CurrentRaid;
            if (raid == null || _finishingRaid)
            {
                _raidTimer.Stop();
                RaidStatusBadge.Visibility = Visibility.Collapsed;
                return;
            }

            if (raid.RemainingSeconds > 0)
            {
                UpdateRaidBadge(raid);
                return;
            }

            _raidTimer.Stop();
            _finishingRaid = true;
            TxtRaidStatus.Text = $"⚔ Завершення: {raid.DungeonName}...";

            try
            {
                var result = await _service.CompleteDungeonAsync(raid.DungeonId);
                CurrentSession.EndRaid();
                RaidStatusBadge.Visibility = Visibility.Collapsed;

                await UpdateTopBarAsync();

                var resultWindow = new BattleResultWindow(result, this)
                {
                    Owner = this
                };
                resultWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                CurrentSession.EndRaid();
                RaidStatusBadge.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Помилка завершення рейду: {ex.GetBaseException().Message}",
                    "InventoryDungeon", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _finishingRaid = false;
            }
        }

        private void UpdateRaidBadge(ActiveRaid raid)
        {
            RaidStatusBadge.Visibility = Visibility.Visible;
            TxtRaidStatus.Text = $"⚔ Рейд: {raid.RemainingSeconds} с";
            RaidStatusBadge.ToolTip = $"Активний рейд: {raid.DungeonName} (залишилось {raid.RemainingSeconds} с)";
        }

        private void SetActiveNav(Button activeButton)
        {
            var navStyle = (Style)FindResource("NavButtonStyle");
            var activeStyle = (Style)FindResource("ActiveNavButtonStyle");

            BtnInventory.Style = navStyle;
            BtnShop.Style = navStyle;
            BtnDungeons.Style = navStyle;
            BtnLeaderboard.Style = navStyle;
            BtnAdmin.Style = navStyle;

            activeButton.Style = activeStyle;
        }

        private void NavigateToInventory()
        {
            SetActiveNav(BtnInventory);
            MainFrame.Navigate(new InventoryPage(this));
        }

        private void BtnInventory_Click(object sender, RoutedEventArgs e) => NavigateToInventory();

        private void BtnShop_Click(object sender, RoutedEventArgs e)
        {
            SetActiveNav(BtnShop);
            MainFrame.Navigate(new ShopPage(this));
        }

        private void BtnDungeons_Click(object sender, RoutedEventArgs e)
        {
            SetActiveNav(BtnDungeons);
            MainFrame.Navigate(new DungeonPage(this));
        }

        private void BtnLeaderboard_Click(object sender, RoutedEventArgs e)
        {
            SetActiveNav(BtnLeaderboard);
            MainFrame.Navigate(new LeaderboardPage());
        }

        private void BtnAdmin_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentSession.IsAdmin)
            {
                MessageBox.Show("Доступ дозволено лише адміністратору.", "Обмеження доступу", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetActiveNav(BtnAdmin);
            MainFrame.Navigate(new AdminPage());
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            _raidTimer.Stop();
            _finishingRaid = false;
            RaidStatusBadge.Visibility = Visibility.Collapsed;

            _service.Logout();
            NavPanel.Visibility = Visibility.Collapsed;
            InfoPanel.Visibility = Visibility.Collapsed;
            BtnAdmin.Visibility = Visibility.Collapsed;
            MainFrame.Navigate(new LoginPage(this));
        }
    }
}
