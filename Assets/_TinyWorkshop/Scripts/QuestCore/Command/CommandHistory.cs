using System.Collections.Generic;
namespace TinyWorkshop.QuestCore
{
    // [KALIP: Command] Rolü: Invoker (çağıran)
    // Komutların ne yaptığını bilmez; sadece çalıştırır ve başarılı olanları
    // yığında tutar. "Geri Al" en son komutu geri alır (son giren ilk çıkar).
    public sealed class CommandHistory
    {
        readonly Stack<IUpgradeCommand> done = new Stack<IUpgradeCommand>();
        public int Count => done.Count;
        public IUpgradeCommand Last => done.Count > 0 ? done.Peek() : null;

        public bool Run(IUpgradeCommand command)
        {
            if (command == null || !command.Execute())
                return false;
            done.Push(command);
            return true;
        }

        public bool UndoLast()
        {
            if (done.Count == 0)
                return false;
            done.Pop().Undo();
            return true;
        }

        public void Clear() => done.Clear();
    }
}
