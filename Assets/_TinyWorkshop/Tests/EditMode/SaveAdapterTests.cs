using System.IO;
using NUnit.Framework;
using TinyWorkshop.QuestCore;
namespace TinyWorkshop.Tests
{
    public sealed class SaveAdapterTests
    {
        const string TestPrefix = "TinyWorkshop.Tests"; // Oyuncunun gerçek kaydına dokunma
        string path;
        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(), "TinyWorkshop_SaveTest_" + System.Guid.NewGuid().ToString("N") + ".json");
        [TearDown]
        public void TearDown()
        {
            if (File.Exists(path))
                File.Delete(path);
            new PlayerPrefsSaveStore(TestPrefix).Clear();
        }

        // Aynı sözleşme testleri her adaptörde çalışır: istemci hangisi olduğunu bilmez.
        ISaveStore[] Stores() => new ISaveStore[] { new InMemorySaveStore(), new JsonFileSaveStore(path), new PlayerPrefsSaveStore(TestPrefix) };

        [Test]
        public void SaveThenLoadRoundTrips()
        {
            foreach (var store in Stores())
            {
                store.Save(new SaveData { coins = 120, bagLevel = 2, speedLevel = 3 });
                Assert.IsTrue(store.TryLoad(out var data), store.GetType().Name);
                Assert.AreEqual(120, data.coins, store.GetType().Name);
                Assert.AreEqual(2, data.bagLevel, store.GetType().Name);
                Assert.AreEqual(3, data.speedLevel, store.GetType().Name);
                store.Clear();
            }
        }
        [Test]
        public void EmptyStoreLoadsNothing()
        {
            foreach (var store in Stores())
            {
                Assert.IsFalse(store.TryLoad(out var data), store.GetType().Name);
                Assert.IsNull(data, store.GetType().Name);
            }
        }
        [Test]
        public void ClearRemovesSave()
        {
            foreach (var store in Stores())
            {
                store.Save(new SaveData { coins = 5 });
                store.Clear();
                Assert.IsFalse(store.TryLoad(out _), store.GetType().Name);
            }
        }
        [Test]
        public void SavedDataIsACopy()
        {
            var store = new InMemorySaveStore();
            var original = new SaveData { coins = 10 };
            store.Save(original);
            original.coins = 999;
            store.TryLoad(out var loaded);
            Assert.AreEqual(10, loaded.coins);
        }
        [Test]
        public void CorruptJsonFileLoadsNothing()
        {
            File.WriteAllText(path, "{ bu geçerli json değil");
            Assert.IsFalse(new JsonFileSaveStore(path).TryLoad(out var data));
            Assert.IsNull(data);
        }
        [Test]
        public void JsonFileIsReadable()
        {
            new JsonFileSaveStore(path).Save(new SaveData { coins = 42, bagLevel = 3, speedLevel = 1 });
            StringAssert.Contains("\"coins\":42", File.ReadAllText(path));
        }
        [Test]
        public void FromSaveDataClampsOutOfRangeValues()
        {
            var ledger = UpgradeLedger.FromSaveData(new SaveData { coins = -50, bagLevel = 9, speedLevel = 0 });
            Assert.AreEqual(0, ledger.Coins);
            Assert.AreEqual(UpgradeLedger.MaxLevel, ledger.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(1, ledger.Level(UpgradeKind.ProductionSpeed));
        }
        [Test]
        public void FromNullSaveDataStartsFresh()
        {
            var ledger = UpgradeLedger.FromSaveData(null);
            Assert.AreEqual(0, ledger.Coins);
            Assert.AreEqual(1, ledger.Level(UpgradeKind.BagCapacity));
        }
        [Test]
        public void LedgerSurvivesSaveLoad()
        {
            ISaveStore store = new JsonFileSaveStore(path);
            var ledger = new UpgradeLedger(100);
            new CommandHistory().Run(new BuyUpgradeCommand(ledger, UpgradeKind.BagCapacity));
            store.Save(ledger.ToSaveData());

            Assert.IsTrue(store.TryLoad(out var data));
            var restored = UpgradeLedger.FromSaveData(data);
            Assert.AreEqual(70, restored.Coins);
            Assert.AreEqual(2, restored.Level(UpgradeKind.BagCapacity));
            Assert.AreEqual(1, restored.Level(UpgradeKind.ProductionSpeed));
        }
    }
}
