# QuestForge · Tiny Workshop

**Dönem Projesi**
Arif Efe Ekinci · Öğrenci No: 20246000032 · Nişantaşı Üniversitesi

Modüler oyun görev ve ilerleme sistemi (**QuestForge**) ve onu kullanan Unity 6 demosu (**Tiny Workshop**).
Dil: C# · Motor: Unity 6000.3.23f1 (URP 2D, Input System)

![Görev aktif: dişli üretiliyor](docs/screenshots/02_active_produce.png)

| Doküman | İçerik |
| --- | --- |
| [docs/TASARIM_KALIPLARI.md](docs/TASARIM_KALIPLARI.md) | Sekiz kalıbın UML sınıf diyagramları, roller ve dosya yerleri, durum ve sıra diyagramları |
| [docs/KURULUM.md](docs/KURULUM.md) | Hazır Windows sürümü, Unity Editor ve .NET ile kurulum/çalıştırma |
| [docs/TEST.md](docs/TEST.md) | Test planı, her testin senaryosu ve son çalıştırma sonuçları (73/73 geçti) |
| [Releases](https://github.com/EflaNe/QuestForge-TinyWorkshop/releases/latest) | Oynanabilir Windows sürümü (`TinyWorkshop-Windows64.zip`) |

---

## 1. Problem

Oyunlarda görev mantığı genellikle tek bir sınıfta, olay türüne ve durum adına göre dallanan `if/else` blokları olarak birikir:

```csharp
// kalıpsız, tek sınıf
void OnEvent(string e, int id) {
  if (state == "Locked") return;
  if (e == "produce") produced++;
  else if (e == "collect") collected++;
  else if (e == "deliver") delivered++;
  if (state == "Active" && produced >= 3 && collected >= 3 && delivered >= 3)
    state = "Completed";
  // her yeni hedef = yeni else-if
}
```

Her yeni hedef türü ve her yeni durum bu metodu büyütür; oyun nesneleri görev sınıfını doğrudan çağırmak zorunda kalır ve görev mantığı motordan bağımsız test edilemez.

QuestForge bu işi dört ayrı sorumluluğa böler:

| Sorumluluk | Kalıp | Grup |
| --- | --- | --- |
| Hedef nesnelerini oluşturmak | **Factory Method** | Yaratımsal |
| Tek hedef ve hedef grubunu aynı şekilde ele almak | **Composite** | Yapısal |
| Oyun olaylarını görev sistemine duyurmak | **Observer** | Davranışsal |
| Görev durumunu ve geçiş kurallarını yönetmek | **State** | Davranışsal |

Dört kalıbın tamamı öğrenci tarafından yazılmıştır; dilin yerleşik `event`/`IObservable` yapısı, lambda ya da çerçeve DI'si kalıp yerine **kullanılmamıştır**. Her rol ayrı bir `interface` / `abstract class` ile tanımlıdır.

## 2. Kalıplar, roller ve koddaki yerleri

Tüm kalıplar `Assets/_TinyWorkshop/Scripts/QuestCore/` altında, kalıp adıyla klasörlenmiştir.
QuestCore saf C#'tır (`noEngineReferences: true`); Unity'ye hiç referans vermez.

### 2.1 Factory Method (Yaratımsal) · `QuestCore/FactoryMethod/`

| Rol | Tip |
| --- | --- |
| Creator | `ObjectiveCreator` (abstract, `Create(int target)`) |
| ConcreteCreator | `ProduceObjectiveCreator`, `CollectObjectiveCreator`, `DeliverObjectiveCreator` |
| Product | `Objective` (abstract) |
| ConcreteProduct | `ProduceObjective`, `CollectObjective`, `DeliverObjective` |
| Client | `WorkshopQuest` kurucusu |

**Neden:** Görev, hangi somut hedef sınıfının oluşturulacağını bilmeden hedef üretir. Yeni hedef türü = yeni `Objective` + yeni `Creator`; mevcut sınıflar değişmez (Açık/Kapalı ilkesi). Hedef ≥ 1 doğrulaması da oluşturucuda tek yerde yapılır.

### 2.2 Composite (Yapısal) · `QuestCore/Composite/`

| Rol | Tip |
| --- | --- |
| Component | `IQuestNode` (`IsComplete`) |
| Leaf | `Objective` ve alt sınıfları |
| Composite | `QuestGroup` (çocukları `IQuestNode[]`) |

**Neden:** "Görev tamam mı?" sorusu tek hedefe de, hedef grubuna da aynı şekilde sorulur. Grup, çocukları `IQuestNode` tuttuğu için başka grupları da içerebilir (iç içe alt görevler). Boş grup tamamlanmış sayılmaz.

### 2.3 Observer (Davranışsal) · `QuestCore/Observer/`

| Rol | Tip |
| --- | --- |
| Subject | `GameEventPublisher` (`Subscribe`, `Unsubscribe`, `Publish`) |
| Observer | `IGameEventObserver` (`OnGameEvent`) |
| ConcreteObserver | `WorkshopQuest`, `Objective` |
| Bildirim verisi | `GameEvent` (`Kind`, `PartId`) |

**Neden:** Oyun tarafı (`WorkshopSession`) yalnızca `publisher.Publish(new GameEvent(...))` çağırır; makine, dişli ve istasyon görevi hiç tanımaz. Görev de olayı üreten nesneyi tanımaz. Sahne kapanınca `WorkshopQuest.Dispose()` abonelikten çıkar (sızıntı yok).

| Oyun nesnesi | Oyuncu ne yapar | Yayınlayan metot | Olay |
| --- | --- | --- | --- |
| `WorkshopMachine` | Turuncu düğmeye 3 tık | `WorkshopSession.Produce` | `PartProduced` |
| `Gear` | Robot dişliye dokunur | `WorkshopSession.TryCollect` | `PartCollected` |
| `RepairStation` | İstasyonda **E** | `WorkshopSession.Deliver` | `PartDelivered` |

### 2.4 State (Davranışsal) · `QuestCore/State/`

| Rol | Tip |
| --- | --- |
| Context | `WorkshopQuest` (`Start`, `ClaimReward`, `OnGameEvent` → `state`'e devreder) |
| State | `IQuestState` + varsayılan davranışlı `QuestState` |
| ConcreteState | `LockedState`, `ActiveState`, `CompletedState`, `RewardClaimedState` |

```
Locked --Start()--> Active --(3/3 · 3/3 · 3/3)--> Completed --ClaimReward()--> RewardClaimed
```

| Durum | `Start()` | `OnEvent` | `ClaimReward()` |
| --- | --- | --- | --- |
| Locked | → Active | yok sayılır | false |
| Active | false | hedefleri ilerletir; hepsi tamamsa → Completed | false |
| Completed | false | yok sayılır | → RewardClaimed |
| RewardClaimed | false | yok sayılır | false |

**Neden:** Her durum yalnızca kendi geçişini yazar; `if (state == "...")` dallanması yoktur. Kilitliyken gelen olaylar ve ödülün iki kez alınması durum sınıfları tarafından engellenir. `Transition` `internal`'dır, yani durumu yalnızca durum sınıfları değiştirebilir.

### 2.5 Dört kalıp birlikte: bir dişli toplanınca

1. `Gear` → `WorkshopSession.TryCollect(gear)` (Unity tarafı)
2. `publisher.Publish(GameEvent(PartCollected, id))` → **Observer**
3. `WorkshopQuest.OnGameEvent` → `state.OnEvent` → **State**
4. `ActiveState` → `quest.AdvanceObjectives(e)`: **Factory** ile üretilen her `Objective` yalnızca kendi türünü sayar (aynı dişli iki kez sayılmaz)
5. `quest.IsComplete` → `QuestGroup.IsComplete` → **Composite**
6. Tamamsa `Transition(new CompletedState())`; HUD bir sonraki karede gösterir

## 3. Proje Değişikliği 1 · Geliştirme sistemi (Command + Adapter)

Hocanın istediği kapsam genişletmesi için Singleton / Factory / Command / Adapter listesinden **Command** ve **Adapter** seçildi. Factory Method ve Composite projede zaten bulunduğu için yeniden sayılmadı.

**Eklenen özellik:** Görevlerden kazanılan coin artık harcanabiliyor. Oyuncu Geliştirmeler penceresinden satın alma yapabiliyor, son satın almasını **geri alabiliyor** ve ilerlemesi oyun kapanınca **kaybolmuyor**.

| Geliştirme | Sv. 1 | Sv. 2 | Sv. 3 | Fiyat |
| --- | --- | --- | --- | --- |
| Üretim Hızı (bir dişli için gereken basış) | 3 | 2 | 1 | 30 → 60 coin |
| Çanta Kapasitesi (taşınan dişli) | 3 | 4 | 5 | 30 → 60 coin |

Çanta büyüdükçe vardiya da büyür: 5 dişlilik çantayla başlayan vardiyada 5 dişli üretilir, toplanır ve teslim edilir. Başlamış bir vardiyanın hedefi değişmez. Geri alma yalnızca o oturumda yapılan satın almalar için geçerlidir.

![Geliştirmeler penceresi](docs/screenshots/06_upgrades.png)

### 3.1 Command (Davranışsal) · `QuestCore/Command/`

| Rol | Tip |
| --- | --- |
| Command | `IUpgradeCommand` (`Execute`, `Undo`) |
| ConcreteCommand | `BuyUpgradeCommand` (alıcıyı ve ödenen fiyatı saklar) |
| Receiver | `UpgradeLedger` (coin, seviyeler, `TryRaise` / `Lower`) |
| Invoker | `CommandHistory` (başarılı komut yığını, `UndoLast`) |
| Client | Geliştirmeler penceresi (Proje Değişikliği 2'den sonra `UpgradeShop` üzerinden) |

**Neden:** Satın alma isteği nesneye çevrildiği için saklanabiliyor ve **geri alınabiliyor**. Çağıran taraf komutun ne yaptığını bilmiyor. Yeni bir geliştirme türü eklemek çağıranı değiştirmiyor. Başarısız satın alma (yetersiz coin, maksimum seviye) geçmişe yazılmıyor. Aynı komut iki kez geri alınırsa coin yalnızca bir kez iade ediliyor.

**Karıştırılan kalıplardan farkı:** *Strategy* aynı işi yapmanın farklı **yollarını** değiştirir; Command ise **bir isteği** nesne olarak taşır, saklar ve geri alır. *Memento* nesnenin tüm durumunun fotoğrafını tutar; burada her komut yalnızca kendi işlemini geri almak için gereken bilgiyi (ödenen fiyat) saklar.

### 3.2 Adapter (Yapısal) · `QuestCore/Adapter/` + `Scripts/Adapter/`

| Rol | Tip |
| --- | --- |
| Target | `ISaveStore` (`TryLoad`, `Save`, `Clear`) |
| Adapter | `JsonFileSaveStore`, `PlayerPrefsSaveStore` (`WorkshopSession` üzerindeki `saveBackend` alanından seçilir) |
| Adaptee | .NET `System.IO.File` + Unity `JsonUtility` · Unity `PlayerPrefs` |
| Client | `WorkshopSession` (hangi adaptörün kullanılacağını seçer) |
| Veri | `SaveData` (`coins`, `bagLevel`, `speedLevel`) |

**Neden:** Oyun yalnızca kendi `ISaveStore` arayüzünü tanıyor. Dosya API'si ve PlayerPrefs **değiştiremediğimiz** dış API'ler olduğu için her biri bir adaptörle bu arayüze bağlanıyor. Bozuk kayıt dosyası gibi API'ye özgü hatalar adaptörün içinde kalıyor: oyun çökmüyor, sıfırdan başlıyor. Kayıttaki aralık dışı değerler geçerli aralığa kırpılıyor. Testlerde bellekte çalışan `InMemorySaveStore` kullanılıyor.

**Karıştırılan kalıplardan farkı:** *Facade* karmaşık bir alt sistemin önüne **yeni ve daha basit** bir arayüz koyar; Adapter ise **mevcut bir arayüzü**, istemcinin beklediği başka bir arayüze çevirir. *Decorator* arayüzü aynı bırakıp davranış ekler; Adapter davranış eklemez, arayüzü dönüştürür. *Bridge* soyutlama ve uygulamayı baştan ayrı tasarlar; Adapter ise sonradan, uyumsuz iki tarafı birleştirir.

## 4. Proje Değişikliği 2 · Geliştirme mağazası ve görev listesi (Facade + Iterator)

Facade / Template / Iterator / Composite listesinden **Facade** ve **Iterator** seçildi. Composite projede zaten bulunduğu için yeniden sayılmadı.

**Eklenen özellikler:**
- **Geliştirme mağazası:** Geliştirmeler penceresi satın alma, geri alma, kaydetme ve sıfırlama işlerini tek bir `UpgradeShop` üzerinden yapar.
- **Alt görevler ve görev listesi:** Vardiya görevi artık iç içe gruplardan oluşur: `Vardiya( Üretim(Üret, Topla), Teslimat(Teslim Et) )`. Görevler penceresi hedefleri bu ağacı dolaşarak listeler ve toplam ilerlemeyi yüzde olarak gösterir. Yüzde, tamamlanan yaprak hedef sayısının toplam yaprak hedef sayısına oranıdır; gruplar sayılmaz.

![Görevler penceresi](docs/screenshots/07_missions.png)

### 4.1 Facade (Yapısal) · `QuestCore/Facade/`

| Rol | Tip |
| --- | --- |
| Facade | `UpgradeShop` (`Buy`, `Undo`, `Reset`) |
| Alt sistem | `UpgradeLedger`, `CommandHistory` + `BuyUpgradeCommand`, `ISaveStore` |
| Client | `WorkshopHud` (Geliştirmeler penceresi) |

**Neden:** Facade öncesinde istemci kod komutu kendisi oluşturuyor, geçmişi yönetiyor ve her değişiklikten sonra kaydı kendisi başlatıyordu. Şimdi yalnızca `Buy`, `Undo` ve `Reset` çağırıyor. Alt sistem sınıfları değişmedi ve Facade'i tanımıyor.

**Karıştırılan kalıplardan farkı:** *Adapter* var olan bir arayüzü başka bir arayüze çevirir; Facade birden fazla sınıfın önüne yeni ve basit bir arayüz koyar. *Mediator*'da alt sistem nesneleri aracıyı tanır; Facade'de ilişki tek yönlüdür. *Singleton* tek örneği garanti eder; `UpgradeShop` her sahnede ayrı oluşturulur.

### 4.2 Iterator (Davranışsal) · `QuestCore/Iterator/`

| Rol | Tip |
| --- | --- |
| Iterator | `IQuestIterator` (`HasNext`, `Next`) |
| ConcreteIterator | `QuestTreeIterator` (derinlik öncelikli, yalnızca yapraklar) |
| Aggregate | `QuestGroup` (`CreateIterator`) |
| Client | `WorkshopHud` (Görevler penceresi), `WorkshopQuest` (ilerleme yüzdesi, olayların hedeflere iletilmesi) |

**Neden:** Görevler penceresi, grubun gizli çocuk dizisini görmeden hedefleri sırayla alır. Kalıbın rolleri açıkça görünsün diye C#'ın hazır `IEnumerable` yapısı kullanılmamıştır.

**Karıştırılan kalıplardan farkı:** *Composite* yapıyı kurar, Iterator bu yapıda gezinmeyi sağlar. *Visitor* her eleman türüne farklı bir işlem uygular; Iterator işlem yapmaz, sadece sıradaki elemanı verir.

## 5. Mimari

```
Assets/_TinyWorkshop/Scripts
├── QuestCore/      Saf C# çekirdek, kalıpların tamamı (Unity referansı yok)
│   ├── FactoryMethod/  Composite/  Observer/  State/
│   ├── Command/        Geliştirme satın alma / geri alma
│   ├── Adapter/        ISaveStore (hedef arayüz), SaveData
│   ├── Facade/         UpgradeShop (geliştirme mağazası)
│   ├── Iterator/       Görev ağacını dolaşan gezinici
│   └── WorkshopQuest.cs   (kalıpları birleştiren görev / State Context)
├── Adapter/        Unity / .NET API'lerine bağlanan kayıt adaptörleri
├── Gameplay/       WorkshopSession, WorkshopMachine, Gear, RepairStation, RobotController2D
├── Presentation/   WorkshopHud, WorkshopFeedback (arayüz, ses, efekt)
└── Editor/         Sahne/prefab oluşturucu, sprite içe aktarma ayarları
```

Bağımlılık tek yönlüdür: **Gameplay → QuestCore**. QuestCore hiçbir Unity tipini bilmediği için Unity olmadan da derlenip test edilebilir.

## 6. Ekran görüntüleri (Unity, `04_MainGame` sahnesi)

| Durum | Görüntü |
| --- | --- |
| **Locked**: vardiya başlamadı, "E · Vardiyayı başlat" | ![Locked](docs/screenshots/01_locked.png) |
| **Active**: makinede dişli üretiliyor, *Üret 2/3* (`PartProduced`) | ![Active](docs/screenshots/02_active_produce.png) |
| **Active**: 3 dişli toplandı, robot istasyonda, *Teslim 0/3* (`PartCollected`) | ![Toplandı](docs/screenshots/03_collected.png) |
| **Completed**: üç hedef tamam (`QuestGroup.IsComplete`), ödül bekliyor | ![Completed](docs/screenshots/04_completed.png) |
| **RewardClaimed**: ödül alındı, atölye uyandı | ![RewardClaimed](docs/screenshots/05_reward_claimed.png) |

## 7. Çalıştırma

Ayrıntılı kurulum: **[docs/KURULUM.md](docs/KURULUM.md)**. En hızlı yol: [Releases](https://github.com/EflaNe/QuestForge-TinyWorkshop/releases/latest) sayfasından `TinyWorkshop-Windows64.zip` indirip `TinyWorkshop.exe` çalıştırın, **F4** ile ana sahneye geçin.

Editor'den:

1. Projeyi Unity **6000.3.23f1** ile açın.
2. `Assets/_TinyWorkshop/Scenes/04_MainGame.unity` sahnesini açıp **Play**'e basın.
3. **E** ile vardiyayı başlatın → makinenin turuncu düğmesine 3 kez tıklayın → **Space** ile zıplayıp dişlilere dokunun → sağdaki istasyonda **E** ile teslim edin → tekrar **E** ile ödülü alın.

Kontroller: **A/D** veya oklar hareket · **Space** zıpla · **E** etkileşim · **R** yeniden başlat · **Tab** menü · **F1–F4** sahne değiştir.

## 8. Testler

Ayrıntılı test dokümanı: **[docs/TEST.md](docs/TEST.md)**.
Son çalıştırma (23.12.2026): EditMode **41/41** · PlayMode **15/15** · .NET **17/17**.

| Paket | İçerik |
| --- | --- |
| `Tests/EditMode/QuestCoreTests.cs` (7 test) + `SceneIntegrityTests.cs` (4 sahne) | `FactoriesCreateMatchingObjectiveKinds`, `InvalidTargetIsRejected` (Factory) · `EmptyCompositeIsNotACompletedQuest` (Composite) · `RepeatedEventsAdvanceEachObjectiveOnlyOnce`, `DisposeRemovesObserverAndDisablesQuest` (Observer) · `LockedQuestIgnoresEventsAndRejectsReward`, `AllObjectivesRequiredAndRewardClaimedExactlyOnce` (State) |
| `Tests/EditMode/UpgradeCommandTests.cs` (10 test) | Command: satın al / geri al, yetersiz coin, maksimum seviye, boş geçmişte geri al, çift geri al, son giren ilk çıkar |
| `Tests/EditMode/SaveAdapterTests.cs` (9 test) | Adapter: her adaptörde kaydet → yükle, boş kayıt, silme, bozuk JSON dosyası, aralık dışı değerler, ilerlemenin kayıttan geri gelmesi |
| `Tests/EditMode/UpgradeShopTests.cs` (6 test) | Facade: satın alma, geri alma ve coin kazanmanın kendiliğinden kaydedilmesi, reddedilen satın alma, sıfırlama |
| `Tests/EditMode/QuestIteratorTests.cs` (5 test) | Iterator: derinlik öncelikli sıra, boş gruplar, liste sonu, bağımsız geziniciler, ilerleme yüzdesi |
| `Tests/PlayMode/GameplayTests.cs` (15 test) | Girdi, fizik ve gerçek üretim → toplama → teslim → ödül akışıyla oyunu baştan sona bitiren entegrasyon testleri |
| `Tools/QuestCore.Checks` | Aynı QuestCore kaynağını Unity olmadan .NET 8 ile derleyip çalıştırır |

Unity'de: **Window › General › Test Runner** → EditMode ve PlayMode. Unity'siz:

```powershell
dotnet run --project Tools/QuestCore.Checks
```

## 9. Notlar

- Görseller ve sesler projeye özgüdür (`Tools/generate_assets.py`, `Tools/redesign_assets.py`); harici ücretli varlık kullanılmamıştır.
- `Packages/` altında gömülü MCP for Unity (MIT lisanslı) yalnızca geliştirme aracıdır; kalıp sayısına dâhil değildir.
- Kapsam: tek oda, tek dişli türü, çanta kapasitesine göre 3 ile 5 dişlilik tek görev, iki geliştirme.
