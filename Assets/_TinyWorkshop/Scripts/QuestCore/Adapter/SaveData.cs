using System;
namespace TinyWorkshop.QuestCore
{
    // Kaydedilen ilerleme. Alanlar public: JsonUtility ve PlayerPrefs adaptörleri doğrudan serileştirir.
    [Serializable]
    public sealed class SaveData
    {
        public int coins;
        public int bagLevel = 1;
        public int speedLevel = 1;

        public SaveData Copy() => new SaveData { coins = coins, bagLevel = bagLevel, speedLevel = speedLevel };
    }
}
