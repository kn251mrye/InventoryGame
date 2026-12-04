using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventoryGame.Models;

namespace InventoryGame.Services
{
    public class GameService
    {
        public Player? LoginByNickname(string nickname)
        {
            using var db = new InventoryDbContext();

            if (string.IsNullOrWhiteSpace(nickname))
                return db.Players.FirstOrDefault();

            return db.Players.FirstOrDefault(p => p.Nickname == nickname);
        }

        public Player? GetPlayer(int playerId)
        {
            using var db = new InventoryDbContext();
            return db.Players.FirstOrDefault(p => p.PlayerId == playerId);
        }

        public List<PlayerInventory> GetPlayerInventory(int playerId)
        {
            using var db = new InventoryDbContext();
            return db.PlayerInventories
                .Include(pi => pi.Item)
                .Include(pi => pi.Rarity)
                .Where(pi => pi.PlayerId == playerId)
                .ToList();
        }

        public void SetItemEquipped(int inventoryId, bool isEquipped)
        {
            using var db = new InventoryDbContext();
            var invItem = db.PlayerInventories.FirstOrDefault(pi => pi.InventoryId == inventoryId);
            if (invItem != null)
            {
                invItem.IsEquipped = isEquipped;
                db.SaveChanges();
            }
        }

        public List<Item> GetShopItems()
        {
            using var db = new InventoryDbContext();
            return db.Items.Include(i => i.Slot).OrderBy(i => i.Cost).ToList();
        }

        public int BuyItem(int playerId, int itemId)
        {
            using var db = new InventoryDbContext();
            var returnCode = new Microsoft.Data.SqlClient.SqlParameter("@ReturnVal", System.Data.SqlDbType.Int)
            {
                Direction = System.Data.ParameterDirection.Output
            };

            db.Database.ExecuteSqlRaw(
                "EXEC @ReturnVal = dbo.usp_BuyItem @p0, @p1",
                returnCode, playerId, itemId);

            return returnCode.Value is int val ? val : 1;
        }

        public List<Dungeon> GetDungeons()
        {
            using var db = new InventoryDbContext();
            return db.Dungeons.OrderBy(d => d.RequiredGearScore).ToList();
        }
    }
}