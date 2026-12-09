using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class LoginPage : Page
    {
        private readonly MainWindow _main;
        private readonly GameService _service = new();

        public LoginPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            Loaded += (_, _) => TxtLogin.Focus();
        }

        private void BtnModeLogin_Click(object sender, RoutedEventArgs e) => SwitchMode(isLogin: true);

        private void BtnModeRegister_Click(object sender, RoutedEventArgs e) => SwitchMode(isLogin: false);

        private void SwitchMode(bool isLogin)
        {
            LoginPanel.Visibility = isLogin ? Visibility.Visible : Visibility.Collapsed;
            RegisterPanel.Visibility = isLogin ? Visibility.Collapsed : Visibility.Visible;

            var active = (Style)FindResource("AccentButtonStyle");
            var secondary = (Style)FindResource("SecondaryButtonStyle");
            BtnModeLogin.Style = isLogin ? active : secondary;
            BtnModeRegister.Style = isLogin ? secondary : active;

            TxtStatus.Text = string.Empty;
            if (isLogin) TxtLogin.Focus();
            else TxtRegLogin.Focus();
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e) => await PerformLoginAsync();

        private async void BtnRegister_Click(object sender, RoutedEventArgs e) => await PerformRegisterAsync();

        private async void LoginPanel_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && BtnLogin.IsEnabled)
                await PerformLoginAsync();
        }

        private async void RegisterPanel_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && BtnRegister.IsEnabled)
                await PerformRegisterAsync();
        }

        private async Task PerformLoginAsync()
        {
            SetBusy(true);
            var result = await _service.LoginAsync(TxtLogin.Text, TxtPassword.Password);
            SetBusy(false);

            if (result.Success)
            {
                _main.OnLoginSuccess();
            }
            else
            {
                ShowStatus(result.Message, isError: true);
            }
        }

        private async Task PerformRegisterAsync()
        {
            SetBusy(true);
            var result = await _service.RegisterAsync(
                TxtRegLogin.Text,
                TxtRegNickname.Text,
                TxtRegPassword.Password,
                TxtRegConfirm.Password);
            SetBusy(false);

            if (result.Success)
            {
                ShowStatus(result.Message, isError: false);
                _main.OnLoginSuccess();
            }
            else
            {
                ShowStatus(result.Message, isError: true);
            }
        }

        private void SetBusy(bool busy)
        {
            BtnLogin.IsEnabled = !busy;
            BtnRegister.IsEnabled = !busy;
            BtnModeLogin.IsEnabled = !busy;
            BtnModeRegister.IsEnabled = !busy;
            if (busy) TxtStatus.Text = string.Empty;
        }

        private void ShowStatus(string text, bool isError)
        {
            TxtStatus.Foreground = isError
                ? (Brush)FindResource("AccentRedBrush")
                : (Brush)FindResource("AccentGreenBrush");
            TxtStatus.Text = text;
        }
    }
}
