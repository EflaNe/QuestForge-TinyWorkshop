namespace TinyWorkshop.QuestCore
{
    // [KALIP: Iterator] Rolü: Iterator (gezinme arayüzü)
    // İstemci, görev ağacının nasıl saklandığını bilmeden hedefleri sırayla alır.
    // Kalıbın rolleri açıkça görünsün diye C#'ın hazır IEnumerable yapısı kullanılmadı.
    public interface IQuestIterator
    {
        bool HasNext();
        // Sıradaki yaprak hedef; hedef kalmadıysa InvalidOperationException.
        Objective Next();
    }
}
