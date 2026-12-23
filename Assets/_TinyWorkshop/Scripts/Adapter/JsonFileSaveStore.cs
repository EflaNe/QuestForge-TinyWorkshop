using System;
using System.IO;
using TinyWorkshop.QuestCore;
using UnityEngine;
namespace TinyWorkshop
{
    // [KALIP: Adapter] Rolü: Adapter (nesne adaptörü)
    // Adaptee: .NET System.IO.File + UnityEngine.JsonUtility. Bunlar "dosyaya metin yaz / oku",
    // "nesne ↔ JSON" konuşur; oyun ise ISaveStore'un TryLoad / Save / Clear dilini bekler.
    // Bu sınıf aradaki çeviriyi yapar; hatalı dosya gibi API'ye özgü durumları da burada yutar.
    public sealed class JsonFileSaveStore : ISaveStore
    {
        readonly string path;
        public JsonFileSaveStore(string path)
        {
            this.path = path;
        }
        // Oyunda kullanılan varsayılan konum.
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "save.json");

        public bool TryLoad(out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(path))
                    return false;
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Kayıt dosyası okunamadı, sıfırdan başlanıyor: " + e.Message);
                data = null;
            }
            return data != null;
        }

        public void Save(SaveData data)
        {
            if (data == null)
                return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Önce geçici dosyaya yaz, sonra yerine koy: yazarken oyun kapanırsa eski kayıt bozulmasın.
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Kayıt dosyası yazılamadı: " + e.Message);
            }
        }

        public void Clear()
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
