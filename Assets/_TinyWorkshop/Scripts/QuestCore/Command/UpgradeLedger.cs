using System;
namespace TinyWorkshop.QuestCore
{
    // [KALIP: Command] Rolü: Receiver (alıcı)
    // Coin ve geliştirme seviyelerini tutar; işi asıl yapan taraf budur.
    // Komutlar (BuyUpgradeCommand) yalnızca bu sınıfın TryRaise / Lower işlemlerini çağırır.
    public sealed class UpgradeLedger
    {
        public const int MaxLevel = 3;
        public const int MaxBagCapacity = 2 + MaxLevel;
        static readonly int[] Costs = { 30, 60 }; // Sv.1→2, Sv.2→3

        readonly int[] levels = new int[2];
        public int Coins { get; private set; }
        // Coin veya seviye her değiştiğinde (HUD yenilemesi, kayıt için).
        public event Action Changed;

        public UpgradeLedger(int coins = 0, int bagLevel = 1, int speedLevel = 1)
        {
            Coins = Math.Max(0, coins);
            levels[(int)UpgradeKind.BagCapacity] = ClampLevel(bagLevel);
            levels[(int)UpgradeKind.ProductionSpeed] = ClampLevel(speedLevel);
        }

        public int Level(UpgradeKind kind) => levels[(int)kind];
        // Bir sonraki seviyenin fiyatı; maksimum seviyedeyse -1.
        public int NextCost(UpgradeKind kind)
        {
            int level = Level(kind);
            return level >= MaxLevel ? -1 : Costs[level - 1];
        }
        public bool CanBuy(UpgradeKind kind)
        {
            int cost = NextCost(kind);
            return cost >= 0 && Coins >= cost;
        }

        // Oyunun okuduğu etkiler.
        public int BagCapacity => 2 + Level(UpgradeKind.BagCapacity);
        public int ProductionThreshold => 4 - Level(UpgradeKind.ProductionSpeed);

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;
            Coins += amount;
            Changed?.Invoke();
        }

        // Seviyeyi bir artırır ve fiyatı öder; yapılamıyorsa hiçbir şeyi değiştirmez.
        public bool TryRaise(UpgradeKind kind, out int paid)
        {
            paid = 0;
            if (!CanBuy(kind))
                return false;
            paid = NextCost(kind);
            Coins -= paid;
            levels[(int)kind]++;
            Changed?.Invoke();
            return true;
        }
        // TryRaise'in tersi: seviyeyi bir düşürür, ödenen coin'i iade eder.
        public void Lower(UpgradeKind kind, int refund)
        {
            if (Level(kind) <= 1)
                return;
            levels[(int)kind]--;
            Coins += Math.Max(0, refund);
            Changed?.Invoke();
        }

        // Kayıt sistemi (ISaveStore) ile ilerleme arasındaki dönüşüm.
        public SaveData ToSaveData() => new SaveData
        {
            coins = Coins,
            bagLevel = Level(UpgradeKind.BagCapacity),
            speedLevel = Level(UpgradeKind.ProductionSpeed)
        };
        // Elle düzenlenmiş / eski kayıtlar için değerler geçerli aralığa kırpılır.
        public static UpgradeLedger FromSaveData(SaveData data) =>
            data == null ? new UpgradeLedger() : new UpgradeLedger(data.coins, data.bagLevel, data.speedLevel);

        static int ClampLevel(int level) => Math.Max(1, Math.Min(MaxLevel, level));
    }
}
