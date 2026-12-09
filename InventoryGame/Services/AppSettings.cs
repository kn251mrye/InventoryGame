namespace InventoryGame.Services
{
    /// <summary>Загальні налаштування застосунку.</summary>
    public static class AppSettings
    {
        /// <summary>Рядок підключення до InventoryDB (Windows-автентифікація).</summary>
        public const string ConnectionString =
            "Server=127.0.0.1,1433;Database=InventoryDB;Trusted_Connection=True;TrustServerCertificate=True;";

        /// <summary>Місткість рюкзака — має збігатися з dbo.fn_GetBagCapacity().</summary>
        public const int BagCapacity = 60;

        /// <summary>Стартовий капітал нового гравця (у Дереві).</summary>
        public const decimal StartingWealth = 500;

        /// <summary>Частка ціни, яку гравець отримує при продажу.</summary>
        public const decimal SellRefundRate = 0.50m;
    }
}
