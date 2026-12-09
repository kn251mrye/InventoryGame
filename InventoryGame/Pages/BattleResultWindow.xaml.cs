using System.Windows;
using System.Windows.Media;
using InventoryGame.Helpers;
using InventoryGame.Services;

namespace InventoryGame.Pages
{
    public partial class BattleResultWindow : Window
    {
        private readonly Window? _ownerWindow;

        public BattleResultWindow(RaidCompletionResult result, Window? ownerWindow = null)
        {
            InitializeComponent();
            _ownerWindow = ownerWindow;

            ImgDungeon.Source = IconHelper.GetDungeonIcon(result.DungeonIconPath, 0, result.RequiredGearScore);
            TxtDungeonName.Text = result.DungeonName;
            TxtCompletedAt.Text = $"Завершено: {result.CompletedAt:dd.MM.yyyy HH:mm:ss}";

            if (!result.Success)
            {
                Title = "Рейд не вдалося завершити";
                TxtTitle.Text = "✖ Похід зірвався";
                TxtTitle.Foreground = (Brush)FindResource("AccentRedBrush");
                ImgRewardCoin.Visibility = Visibility.Collapsed;
                TxtReward.Text = "0 міді";
                TxtGearScore.Text = result.GearScoreAtRun.ToString();
                TxtNoDrop.Text = "Без нагороди та здобичі.";
                TxtResultMessage.Text = result.Message;
                return;
            }

            ImgRewardCoin.Source = IconHelper.GetCurrencyIcon(result.Reward);
            TxtReward.Text = CurrencyHelper.FormatWealth(result.Reward);
            TxtGearScore.Text = result.GearScoreAtRun.ToString();
            TxtResultMessage.Text = "Нагороду зараховано в скарбницю, а запис додано до журналу боїв.";

            if (result.DroppedItemName != null)
            {
                TxtNoDrop.Visibility = Visibility.Collapsed;
                DroppedItemPanel.Visibility = Visibility.Visible;

                Brush rarityBrush = IconHelper.ParseBrush(result.DroppedRarityColorHex, Color.FromRgb(188, 168, 142));
                DropCard.BorderBrush = rarityBrush;

                ImgDroppedItem.Source = IconHelper.GetItemIcon(
                    result.DroppedItemIconPath,
                    result.DroppedItemSlotId,
                    result.DroppedRarityColorHex);
                TxtDroppedName.Text = result.DroppedItemName;
                TxtDroppedDetails.Text = $"{result.DroppedRarityName} • ⚔ Сила: {result.DroppedEffectivePower:0.#} (додано в рюкзак)";
                TxtDroppedDetails.Foreground = rarityBrush;
            }
            else if (result.DropSkippedFull)
            {
                TxtNoDrop.Text = $"Здобич випала, але рюкзак заповнений ({AppSettings.BagCapacity}/{AppSettings.BagCapacity}), тож герой не зміг її забрати.";
                TxtNoDrop.Foreground = (Brush)FindResource("AccentRedBrush");
            }
        }

        private void BtnHistory_Click(object sender, RoutedEventArgs e)
        {
            var logWindow = new BattleLogWindow { Owner = _ownerWindow ?? this };
            logWindow.ShowDialog();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
