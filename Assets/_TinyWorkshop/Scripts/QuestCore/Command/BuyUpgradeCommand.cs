namespace TinyWorkshop.QuestCore
{
    // [KALIP: Command] Rolü: ConcreteCommand (somut komut)
    // "Şu geliştirmeyi satın al" isteği. Alıcıyı (UpgradeLedger) ve geri alma için
    // gereken bilgiyi (ödenen fiyat) kendi içinde saklar.
    public sealed class BuyUpgradeCommand : IUpgradeCommand
    {
        readonly UpgradeLedger ledger;
        readonly UpgradeKind kind;
        int paid;
        bool executed;

        public BuyUpgradeCommand(UpgradeLedger ledger, UpgradeKind kind)
        {
            this.ledger = ledger;
            this.kind = kind;
        }

        public string Description => kind == UpgradeKind.BagCapacity ? "Çanta Kapasitesi" : "Üretim Hızı";

        public bool Execute()
        {
            if (executed) // Aynı komut iki kez çalıştırılıp iki kez ödenmesin
                return false;
            executed = ledger.TryRaise(kind, out paid);
            return executed;
        }

        public void Undo()
        {
            if (!executed) // Çalışmamış ya da zaten geri alınmış komut etkisizdir
                return;
            ledger.Lower(kind, paid);
            executed = false;
        }
    }
}
