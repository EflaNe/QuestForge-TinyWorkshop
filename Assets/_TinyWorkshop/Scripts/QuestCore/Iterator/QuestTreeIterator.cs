using System;
using System.Collections.Generic;
namespace TinyWorkshop.QuestCore
{
    // [KALIP: Iterator] Rolü: ConcreteIterator (somut gezinici)
    // Görev ağacını derinlik öncelikli dolaşır ve yalnızca yaprakları (Objective) verir;
    // gruplar kendileri dönmez. Gezinme konumu burada tutulur, QuestGroup değişmez.
    public sealed class QuestTreeIterator : IQuestIterator
    {
        // Ziyaret edilecek düğümler; yığının tepesi sıradaki düğümdür.
        readonly Stack<IQuestNode> pending = new Stack<IQuestNode>();
        public QuestTreeIterator(QuestGroup root)
        {
            PushChildren(root ?? throw new ArgumentNullException(nameof(root)));
        }

        public bool HasNext()
        {
            // Tepedeki grupları aç: boş gruplar atlanır, tepede ya yaprak kalır ya da yığın biter.
            while (pending.Count > 0 && pending.Peek() is QuestGroup group)
            {
                pending.Pop();
                PushChildren(group);
            }
            return pending.Count > 0;
        }

        public Objective Next()
        {
            if (!HasNext())
                throw new InvalidOperationException("Gezilecek hedef kalmadı.");
            return (Objective)pending.Pop();
        }

        // Ters sırayla eklenir ki ilk çocuk tepede kalsın.
        void PushChildren(QuestGroup group)
        {
            for (int i = group.ChildCount - 1; i >= 0; i--)
                pending.Push(group.ChildAt(i));
        }
    }
}
