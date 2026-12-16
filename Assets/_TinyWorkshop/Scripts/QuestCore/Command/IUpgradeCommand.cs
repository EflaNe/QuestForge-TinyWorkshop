namespace TinyWorkshop.QuestCore
{
    // [KALIP: Command] Rolü: Command (komut arayüzü)
    // Bir isteği (ör. "çantayı geliştir") nesneye çevirir: çalıştırılabilir,
    // geçmişte saklanabilir ve geri alınabilir.
    public interface IUpgradeCommand
    {
        string Description
        {
            get;
        }
        // İstek yerine getirildiyse true; false dönen komut geçmişe yazılmaz.
        bool Execute();
        void Undo();
    }
}
