using NUnit.Framework;
using TinyWorkshop.QuestCore;
namespace TinyWorkshop.Tests
{
    public sealed class UpgradeCommandTests
    {
        [Test]
        public void BuyingSpendsCoinsAndRaisesLevel()
        {
            var ledger = new UpgradeLedger(60);
            var history = new CommandHistory();
            Assert.IsTrue(history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity)));
            Assert.AreEqual(30, ledger.Coins);
            Assert.AreEqual(2, ledger.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(4, ledger.BagCapacity);
            Assert.AreEqual(1, history.Count);
        }
        [Test]
        public void UndoRefundsAndLowersLevel()
        {
            var ledger = new UpgradeLedger(60);
            var history = new CommandHistory();
            history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity));
            Assert.IsTrue(history.UndoLast());
            Assert.AreEqual(60, ledger.Coins);
            Assert.AreEqual(1, ledger.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(3, ledger.BagCapacity);
            Assert.AreEqual(0, history.Count);
        }
        [Test]
        public void NotEnoughCoinsIsNotRecorded()
        {
            var ledger = new UpgradeLedger(29);
            var history = new CommandHistory();
            Assert.IsFalse(history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.ProductionSpeed)));
            Assert.AreEqual(29, ledger.Coins);
            Assert.AreEqual(1, ledger.Level(UpgradeKind.ProductionSpeed));
            Assert.AreEqual(0, history.Count);
        }
        [Test]
        public void MaxLevelCannotBeBought()
        {
            var ledger = new UpgradeLedger(500, 3, 1);
            var history = new CommandHistory();
            Assert.AreEqual(-1, ledger.NextCost(UpgradeKind.BagCapacity));
            Assert.IsFalse(ledger.CanBuy(UpgradeKind.BagCapacity));
            Assert.IsFalse(history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity)));
            Assert.AreEqual(500, ledger.Coins);
            Assert.AreEqual(0, history.Count);
        }
        [Test]
        public void CostsFollowLevel()
        {
            var ledger = new UpgradeLedger(1000);
            Assert.AreEqual(30, ledger.NextCost(UpgradeKind.ProductionSpeed));
            new BuyUpgradeCommand(ledger, UpgradeKind.ProductionSpeed).Execute();
            Assert.AreEqual(60, ledger.NextCost(UpgradeKind.ProductionSpeed));
        }
        [Test]
        public void UndoWithEmptyHistoryDoesNothing()
        {
            var ledger = new UpgradeLedger(10);
            var history = new CommandHistory();
            Assert.IsFalse(history.UndoLast());
            Assert.AreEqual(10, ledger.Coins);
        }
        [Test]
        public void UndoTwiceOnlyRefundsOnce()
        {
            var ledger = new UpgradeLedger(30);
            var command = new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity);
            Assert.IsTrue(command.Execute());
            command.Undo();
            command.Undo();
            Assert.AreEqual(30, ledger.Coins);
            Assert.AreEqual(1, ledger.Level(UpgradeKind.BagCapacity));
        }
        [Test]
        public void ProductionThresholdFollowsLevel()
        {
            var ledger = new UpgradeLedger(90);
            Assert.AreEqual(3, ledger.ProductionThreshold);
            new BuyUpgradeCommand(ledger, UpgradeKind.ProductionSpeed).Execute();
            Assert.AreEqual(2, ledger.ProductionThreshold);
            new BuyUpgradeCommand(ledger, UpgradeKind.ProductionSpeed).Execute();
            Assert.AreEqual(1, ledger.ProductionThreshold);
            Assert.AreEqual(0, ledger.Coins);
        }
        [Test]
        public void UndoIsLastInFirstOut()
        {
            var ledger = new UpgradeLedger(60);
            var history = new CommandHistory();
            history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity));
            history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.ProductionSpeed));
            Assert.AreEqual(0, ledger.Coins);
            history.UndoLast();
            Assert.AreEqual(1, ledger.Level(UpgradeKind.ProductionSpeed));
            Assert.AreEqual(2, ledger.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(30, ledger.Coins);
            history.UndoLast();
            Assert.AreEqual(1, ledger.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(60, ledger.Coins);
        }
        [Test]
        public void ChangedFiresOnBuyAndUndo()
        {
            var ledger = new UpgradeLedger(30);
            var history = new CommandHistory();
            int changes = 0;
            ledger.Changed += () => changes++;
            history.Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity));
            history.UndoLast();
            Assert.AreEqual(2, changes);
        }
    }
}
