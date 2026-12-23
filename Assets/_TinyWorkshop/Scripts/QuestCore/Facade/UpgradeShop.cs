using System;
namespace TinyWorkshop.QuestCore
{
    // [KALIP: Facade] Rolü: Facade
    // Geliştirme alt sisteminin (UpgradeLedger + CommandHistory + ISaveStore) tek giriş noktası.
    // Arayüz yalnızca Buy / Undo / Reset çağırır; komut oluşturmayı, geçmişi ve kaydı bilmez.
    // Alt sistem sınıfları bu sınıfı tanımaz. Global değildir, her sahne kendi mağazasını oluşturur.
    public sealed class UpgradeShop
    {
        readonly ISaveStore store;
        readonly CommandHistory history = new CommandHistory();
        UpgradeLedger ledger;
        // Coin veya seviye değişip kaydedildikten sonra.
        public event Action Changed;

        // Kayıtlı ilerleme varsa onunla, yoksa sıfırdan başlar.
        public UpgradeShop(ISaveStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            store.TryLoad(out var data);
            ledger = UpgradeLedger.FromSaveData(data);
        }

        public int Coins => ledger.Coins;
        public int BagCapacity => ledger.BagCapacity;
        public int ProductionThreshold => ledger.ProductionThreshold;
        public int Level(UpgradeKind kind) => ledger.Level(kind);
        public int NextCost(UpgradeKind kind) => ledger.NextCost(kind); // -1: en üst seviye
        public bool CanBuy(UpgradeKind kind) => ledger.CanBuy(kind);
        public string LastPurchase => history.Last?.Description; // null: geri alınacak işlem yok

        public bool Buy(UpgradeKind kind)
        {
            if (!history.Run(new BuyUpgradeCommand(ledger, kind)))
                return false;
            SaveAndNotify();
            return true;
        }

        public bool Undo()
        {
            if (!history.UndoLast())
                return false;
            SaveAndNotify();
            return true;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;
            ledger.AddCoins(amount);
            SaveAndNotify();
        }

        // Kaydı siler ve sıfırdan başlar; eski komutlar yeni deftere uygulanamayacağı için geçmiş de temizlenir.
        public void Reset()
        {
            history.Clear();
            ledger = new UpgradeLedger();
            store.Clear();
            Changed?.Invoke();
        }

        void SaveAndNotify()
        {
            store.Save(ledger.ToSaveData());
            Changed?.Invoke();
        }
    }
}
