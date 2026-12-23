using System;
namespace TinyWorkshop.QuestCore
{
    // Görevin kendisi. Beş kalıbı bir araya getirir:
    //  - Factory Method: hedefleri oluşturucularla üretir (kurucu)
    //  - Composite: hedefleri iç içe QuestGroup'larda toplar (IsComplete)
    //  - Iterator: hedef ağacını QuestTreeIterator ile dolaşır (ilerleme, olay iletme)
    //  - Observer: yayıncıya abone olur (OnGameEvent)
    //  - State: State kalıbındaki Context; istekleri o anki duruma devreder
    public sealed class WorkshopQuest : IGameEventObserver, IDisposable
    {
        readonly GameEventPublisher publisher;
        readonly Objective produce, collect, deliver;
        readonly QuestGroup group;
        IQuestState state = new LockedState(); // Başlangıç durumu: Kilitli
        bool disposed;
        public event Action Changed;
        public int Target => produce.Target; // Her hedefte istenen dişli sayısı
        public int Produced => produce.Count;
        public int Collected => collect.Count;
        public int Delivered => deliver.Count;
        public bool IsComplete => group.IsComplete; // Composite: gruba sorulur
        public string StateName => state.Name;
        // Iterator: görev penceresi hedefleri ağacı tanımadan listeler.
        public IQuestIterator CreateIterator() => group.CreateIterator();
        // Tamamlanan yaprak hedef / toplam yaprak hedef; gruplar sayılmaz.
        public int ProgressPercent
        {
            get
            {
                int done = 0, total = 0;
                for (var it = CreateIterator(); it.HasNext();)
                {
                    total++;
                    if (it.Next().IsComplete)
                        done++;
                }
                return total == 0 ? 0 : (int)Math.Round(100.0 * done / total);
            }
        }
        public WorkshopQuest(GameEventPublisher publisher, int target)
        {
            this.publisher = publisher;
            // Factory Method: somut hedefleri oluşturucular üretir.
            produce = new ProduceObjectiveCreator().Create(target);
            collect = new CollectObjectiveCreator().Create(target);
            deliver = new DeliverObjectiveCreator().Create(target);
            // Composite: vardiya görevi, üretim ve teslimat alt görevlerinden oluşur.
            var production = new QuestGroup(produce, collect);
            var delivery = new QuestGroup(deliver);
            group = new QuestGroup(production, delivery);
            // Observer: oyun olaylarını dinlemek için abone ol.
            publisher.Subscribe(this);
        }
        // State: kararı görev değil, o anki durum nesnesi verir.
        public bool Start() => !disposed && state.Start(this);
        public bool ClaimReward() => !disposed && state.ClaimReward(this);
        // Observer: yayıncı bir olay bildirdiğinde çağrılır.
        public void OnGameEvent(GameEvent value)
        {
            if (!disposed)
            {
                state.OnEvent(this, value); // State: olayı duruma devret
                Changed?.Invoke();
            }
        }
        // Sadece ActiveState çağırır: olayı her hedefe iletir,
        // her hedef yalnızca kendi türündeki olayı sayar.
        internal void AdvanceObjectives(GameEvent value)
        {
            for (var it = CreateIterator(); it.HasNext();)
                it.Next().OnGameEvent(value);
        }
        // State: durum geçişi. internal = sadece durum sınıfları çağırabilir.
        internal void Transition(IQuestState next)
        {
            state = next;
            Changed?.Invoke();
        }
        // Sahne kapanınca abonelikten çık (Observer'da sızıntıyı önler).
        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            publisher.Unsubscribe(this);
            Changed = null;
        }
    }
}
