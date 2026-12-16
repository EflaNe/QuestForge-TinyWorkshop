namespace TinyWorkshop.QuestCore
{
    // [KALIP: Adapter] Rolü: Target (hedef arayüz)
    // Oyunun (Client = WorkshopSession) tanıdığı tek kayıt arayüzü.
    // Unity'nin PlayerPrefs'i ve .NET'in File API'si bu arayüze uymaz;
    // her biri bir adaptörle buraya bağlanır, oyun hangisinin kullanıldığını bilmez.
    public interface ISaveStore
    {
        // Kayıt yoksa ya da okunamıyorsa false döner (data = null).
        bool TryLoad(out SaveData data);
        void Save(SaveData data);
        void Clear();
    }
}
