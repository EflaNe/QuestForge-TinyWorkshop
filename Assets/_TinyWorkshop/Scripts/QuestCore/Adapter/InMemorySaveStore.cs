namespace TinyWorkshop.QuestCore
{
    // ISaveStore'un bellekte çalışan sürümü: testler ve kaydın kapalı olduğu lab sahneleri için.
    // (Bir dış API'yi uyarlamadığı için Adapter değil, hedef arayüzün basit bir uygulamasıdır.)
    public sealed class InMemorySaveStore : ISaveStore
    {
        SaveData saved;
        public bool TryLoad(out SaveData data)
        {
            data = saved?.Copy();
            return data != null;
        }
        public void Save(SaveData data) => saved = data?.Copy();
        public void Clear() => saved = null;
    }
}
