# Geliştirme Sistemi · Command + Adapter (Proje Değişikliği 1)

Tarih: 16.12.2026 · Durum: onay bekliyor

## Amaç
Hoca kapsamı büyütmeyi istedi (Singleton / Factory / Command / Adapter'dan 2 tanesi). Factory Method ve Composite projede zaten var; yeniden saymak yerine **Command** ve **Adapter** yeni bir özellik üzerinden eklenir. 04_MainGame'deki boş "Geliştirmeler" penceresi ve harcanmayan coin bu özelliğin yeri.

- Hedef: oyuncu coin ile geliştirme satın alır, son satın almayı geri alabilir, ilerleme oyun kapanınca kaybolmaz.
- Hedef değil: görev durumunu kaydetmek, yeni sanat, lab sahnelerini değiştirmek.
- Başarısızlık sayılır: kalıp "zorla takılmış" görünürse (ör. adaptee'si bizim sınıfımız olan Adapter).

## Yaklaşımlar
- **A — Kayıt sistemi Adapter'ı (seçildi):** `ISaveStore` hedef arayüz; Unity `PlayerPrefs` ve .NET `File`+JSON değiştiremediğimiz iki dış API, adaptörle bağlanır. Ders kitabı örneği, savunması güçlü, oyuncuya görünür özellik (kalıcı ilerleme).
- B — Etki adaptörleri: `WorkshopMachine`/çanta kapasitesini ortak arayüze uydurmak. Daha küçük ama adaptee'ler bizim sınıflarımız; "arayüzü direkt uygula" itirazına açık. Seçilmedi.

## Tasarım
**Command** (`QuestCore/Command/`, saf C#)
- `IUpgradeCommand { bool Execute(); void Undo(); }` — Command
- `BuyUpgradeCommand` — ConcreteCommand: coin düşer, seviye +1; Undo coin'i iade eder, seviyeyi geri alır. Yetersiz coin / maksimum seviyede `Execute` false döner, geçmişe girmez.
- `UpgradeLedger` — Receiver: coin + seviyeler (`Coins` artık `WorkshopSession` yerine burada; session sadece okur).
- `CommandHistory` — Invoker: başarılı komutları yığında tutar, `UndoLast()`.
- Geliştirmeler (maks. Sv. 3): **Çanta Kapasitesi** 3→4→5, **Üretim Hızı** üretim eşiği 3→2→1 basış. Fiyat: 30 / 60 coin.

**Adapter** (hedef `QuestCore/Adapter/`, adaptörler `Scripts/Adapter/`)
- `ISaveStore { bool TryLoad(out SaveData); void Save(SaveData); void Clear(); }` — Target
- `PlayerPrefsSaveStore` — Adapter, adaptee `UnityEngine.PlayerPrefs`
- `JsonFileSaveStore` — Adapter, adaptee `System.IO.File` + `JsonUtility` (`persistentDataPath/save.json`)
- `InMemorySaveStore` — testler için
- `SaveData { coins, bagLevel, speedLevel }`; satın alma, geri alma ve coin kazanınca kaydedilir, sahne açılınca yüklenir. Hangi adaptörün kullanılacağı `WorkshopSession` inspector'ında seçilir (varsayılan JSON). Ayarlar penceresine "İlerlemeyi sıfırla".

**UI** (`WorkshopSceneBuilder.MainGame.cs` + `WorkshopHud`): satırlarda seviye ve fiyat, "+" butonu satın alır, pencereye "Geri Al" butonu; "yakında" notu kalkar.

**Test:** EditMode — satın al/geri al/yetersiz coin/maks. seviye; üç adaptörde kaydet→yükle aynı veriyi verir.

**Commit planı:** 16.12 Command + UI + testler → push. 17.12 Adapter + testler + `TASARIM_KALIPLARI.md`/README + 1 sayfalık açıklama → push.

## Builder'a kalan
Fiyat/etki değerlerinin ince ayarı, buton yerleşiminin piksel detayı.
