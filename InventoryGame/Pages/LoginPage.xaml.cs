using System.Windows;
using System.Windows.Controls;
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
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string inputNick = TxtNickname.Text.Trim();
            var player = _service.LoginByNickname(inputNick);

            // Заглушка: якщо в базі ще немає гравців, пускаємо з тестовим ID = 1 і роллю Player
            if (player != null)
            {
                CurrentSession.PlayerId = player.PlayerId;
                CurrentSession.Nickname = player.Nickname ?? "TestPlayer";
                CurrentSession.Role = "Player";
                _main.OnLoginSuccess();
            }
            else if (string.IsNullOrEmpty(inputNick))
            {
                CurrentSession.PlayerId = 1;
                CurrentSession.Nickname = "TestPlayer";
                CurrentSession.Role = "Player";
                _main.OnLoginSuccess();
            }
            else
            {
                TxtError.Text = $"Гравця «{inputNick}» не знайдено в базі.";
            }
        }
    }
}