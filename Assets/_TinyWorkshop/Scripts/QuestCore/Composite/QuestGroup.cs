namespace TinyWorkshop.QuestCore
{
    // [KALIP: Composite] Rolü: Composite (bileşik düğüm)
    // Çocukları IQuestNode olduğu için hem hedef hem başka grup tutabilir.
    // Demoda: Vardiya( Üretim(Üret, Topla), Teslimat(Teslim Et) )
    // [KALIP: Iterator] Rolü: ConcreteAggregate (gezilebilen yapı)
    public sealed class QuestGroup : IQuestNode
    {
        readonly IQuestNode[] children;
        public QuestGroup(params IQuestNode[] children)
        {
            this.children = children;
        }
        // Çocuk dizisi dışarı açılmaz; istemci ağacı bu gezinici ile dolaşır.
        public IQuestIterator CreateIterator() => new QuestTreeIterator(this);
        // Yalnızca QuestCore içindeki geziniciler için.
        internal int ChildCount => children.Length;
        internal IQuestNode ChildAt(int index) => children[index];
        // Grup, ancak tüm çocukları tamamsa tamamdır.
        public bool IsComplete
        {
            get
            {
                if (children.Length == 0) // Boş grup bilerek "tamam" sayılmaz
                    return false;
                foreach (var child in children)
                    if (!child.IsComplete) // Soruyu çocuklara devreder
                        return false;
                return true;
            }
        }
    }
}
