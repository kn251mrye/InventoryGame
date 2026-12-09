using System.Windows;
using System.Windows.Threading;

namespace InventoryGame
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            // Глобальний захист UI-потоку від неочікуваних помилок (наприклад, обрив зв'язку з БД)
            DispatcherUnhandledException += OnUnhandledException;
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                $"Виникла непередбачена помилка:\n{e.Exception.GetBaseException().Message}",
                "InventoryDungeon — Помилка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true;
        }
    }
}
