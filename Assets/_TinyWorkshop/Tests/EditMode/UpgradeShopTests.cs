using NUnit.Framework;
using TinyWorkshop.QuestCore;
namespace TinyWorkshop.Tests
{
    public sealed class UpgradeShopTests
    {
        static InMemorySaveStore StoreWith(int coins)
        {
            var store = new InMemorySaveStore();
            store.Save(new SaveData { coins = coins });
            return store;
        }
        [Test]
        public void StartsFreshWithoutSave()
        {
            var shop = new UpgradeShop(new InMemorySaveStore());
            Assert.AreEqual(0, shop.Coins);
            Assert.AreEqual(3, shop.BagCapacity);
            Assert.AreEqual(3, shop.ProductionThreshold);
            Assert.IsNull(shop.LastPurchase);
        }
        [Test]
        public void BuySavesWithoutHelpFromTheClient()
        {
            var store = StoreWith(50);
            Assert.IsTrue(new UpgradeShop(store).Buy(UpgradeKind.BagCapacity));
            var reopened = new UpgradeShop(store);
            Assert.AreEqual(20, reopened.Coins);
            Assert.AreEqual(4, reopened.BagCapacity);
        }
        [Test]
        public void UndoRefundsAndSaves()
        {
            var store = StoreWith(50);
            var shop = new UpgradeShop(store);
            shop.Buy(UpgradeKind.ProductionSpeed);
            Assert.IsTrue(shop.Undo());
            Assert.AreEqual(50, new UpgradeShop(store).Coins);
            Assert.AreEqual(1, new UpgradeShop(store).Level(UpgradeKind.ProductionSpeed));
            Assert.IsFalse(shop.Undo());
        }
        [Test]
        public void RejectedPurchaseChangesNothing()
        {
            var shop = new UpgradeShop(StoreWith(10));
            int changes = 0;
            shop.Changed += () => changes++;
            Assert.IsFalse(shop.Buy(UpgradeKind.BagCapacity));
            Assert.AreEqual(10, shop.Coins);
            Assert.AreEqual(0, changes);
            Assert.IsNull(shop.LastPurchase);
        }
        [Test]
        public void ResetClearsProgressSaveAndHistory()
        {
            var store = StoreWith(50);
            var shop = new UpgradeShop(store);
            shop.Buy(UpgradeKind.BagCapacity);
            shop.Reset();
            Assert.AreEqual(0, shop.Coins);
            Assert.AreEqual(3, shop.BagCapacity);
            Assert.IsFalse(shop.Undo(), "Old purchases must not refund coins after a reset");
            Assert.AreEqual(0, shop.Coins);
            Assert.IsFalse(store.TryLoad(out _));
        }
        [Test]
        public void EarnedCoinsAreSaved()
        {
            var store = new InMemorySaveStore();
            var shop = new UpgradeShop(store);
            shop.AddCoins(10);
            shop.AddCoins(-5);
            Assert.AreEqual(10, new UpgradeShop(store).Coins);
        }
    }
}
