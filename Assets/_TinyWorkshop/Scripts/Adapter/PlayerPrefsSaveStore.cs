using TinyWorkshop.QuestCore;
using UnityEngine;
namespace TinyWorkshop
{
    // [KALIP: Adapter] Rolü: Adapter (nesne adaptörü)
    // Adaptee: UnityEngine.PlayerPrefs. PlayerPrefs tek tek anahtar / değer çiftleriyle çalışır;
    // bu sınıf bir SaveData nesnesini üç anahtara böler ve okurken tekrar birleştirir.
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        public const string DefaultPrefix = "TinyWorkshop.Save";
        readonly string coinsKey, bagKey, speedKey;
        public PlayerPrefsSaveStore(string prefix = DefaultPrefix)
        {
            coinsKey = prefix + ".coins";
            bagKey = prefix + ".bagLevel";
            speedKey = prefix + ".speedLevel";
        }

        public bool TryLoad(out SaveData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey(coinsKey))
                return false;
            data = new SaveData
            {
                coins = PlayerPrefs.GetInt(coinsKey),
                bagLevel = PlayerPrefs.GetInt(bagKey, 1),
                speedLevel = PlayerPrefs.GetInt(speedKey, 1)
            };
            return true;
        }

        public void Save(SaveData data)
        {
            if (data == null)
                return;
            PlayerPrefs.SetInt(coinsKey, data.coins);
            PlayerPrefs.SetInt(bagKey, data.bagLevel);
            PlayerPrefs.SetInt(speedKey, data.speedLevel);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(coinsKey);
            PlayerPrefs.DeleteKey(bagKey);
            PlayerPrefs.DeleteKey(speedKey);
            PlayerPrefs.Save();
        }
    }
}
