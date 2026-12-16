# Geliştirme Sistemi (Command + Adapter) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 04_MainGame'e coin ile satın alınan, geri alınabilen ve kalıcı kaydedilen geliştirmeler eklemek (Command + Adapter).

**Architecture:** Saf C# çekirdek `TinyWorkshop.QuestCore` (noEngineReferences) içinde: Receiver `UpgradeLedger`, Command'lar, Invoker `CommandHistory`, Target `ISaveStore`. Unity/.NET API'lerine bağlanan adaptörler `TinyWorkshop.Runtime` içinde (`Scripts/Adapter/`). Sahne/UI `WorkshopSceneBuilder` üretir (sahne dosyası elle düzenlenmez).

**Tech Stack:** Unity 6, C#, NUnit EditMode testleri, JsonUtility.

**Spec:** `docs/superpowers/specs/2026-12-16-upgrade-command-adapter-design.md`

## Fazlar ve günler (kullanıcı kararı)
- **Gün 1 – 16.12:** Task 1 (Command Faz 1), Task 2 (Adapter Faz 1) → commit + push
- **Gün 2 – 17.12:** Task 3 (Command Faz 2), Task 4 (Adapter Faz 2), Task 5 (doküman + 1 sayfa) → commit + push
- **Gün 3 – 20.12 sonrası:** Proje Değişikliği 2 (Facade + Iterator) — ayrı plan. Sonunda rapor.

## Global Constraints
- Her kalıp dosyasının başında `// [KALIP: <ad>] Rolü: <rol>` yorumu (mevcut `git grep "\[KALIP:"` düzeni).
- Yorumlar ve oyuncuya görünen metinler Türkçe.
- Maks. seviye 3. Fiyat Sv.1→2: 30, Sv.2→3: 60. Çanta 3/4/5. Üretim eşiği 3/2/1.
- Sahne değişikliği yalnızca `WorkshopSceneBuilder*.cs` üzerinden.
- Derleme kontrolü: Unity açıkken MCP `refresh_unity` + `read_console`; testler MCP `run_tests` (EditMode).

## Review Focus
1. Bozuk / elle düzenlenmiş kayıt dosyası → oyun çökmez, sıfır ilerlemeyle açılır (Task 2: `CorruptJsonFileLoadsNothing`).
2. Kayıttaki seviye aralık dışı (0, 9) veya coin negatif → 1..3 ve ≥0'a kırpılır (Task 2: `FromSaveDataClampsOutOfRangeValues`).
3. Geçmiş boşken "Geri Al" → hiçbir şey değişmez, false döner (Task 1).
4. Aynı komutun iki kez geri alınması → ikinci Undo etkisiz (Task 1).
5. Maks. seviyede veya coin yetmezken satın alma → geçmişe yazılmaz (Task 1).

---

### Task 1: Command Faz 1 — çekirdek (Gün 1)

**Files:**
- Create: `Assets/_TinyWorkshop/Scripts/QuestCore/Command/UpgradeKind.cs`, `UpgradeLedger.cs`, `IUpgradeCommand.cs`, `BuyUpgradeCommand.cs`, `CommandHistory.cs`
- Test: `Assets/_TinyWorkshop/Tests/EditMode/UpgradeCommandTests.cs`

**Interfaces (Produces):**
- `enum UpgradeKind { BagCapacity, ProductionSpeed }`
- `UpgradeLedger(int coins = 0, int bagLevel = 1, int speedLevel = 1)`; `const int MaxLevel = 3`; `int Coins`; `int Level(UpgradeKind)`; `int NextCost(UpgradeKind)` (-1 maks.); `bool CanBuy(UpgradeKind)`; `void AddCoins(int)`; `bool TryRaise(UpgradeKind, out int paid)`; `void Lower(UpgradeKind, int refund)`; `int BagCapacity` (2+Sv); `int ProductionThreshold` (4−Sv); `event Action Changed`
- `interface IUpgradeCommand { string Description {get;} bool Execute(); void Undo(); }`
- `BuyUpgradeCommand(UpgradeLedger, UpgradeKind) : IUpgradeCommand`
- `CommandHistory { bool Run(IUpgradeCommand); bool UndoLast(); int Count; }`

- [ ] Testler: `BuyingSpendsCoinsAndRaisesLevel` (60 coin, çanta al → coin 30, Sv 2, BagCapacity 4), `UndoRefundsAndLowersLevel`, `NotEnoughCoinsIsNotRecorded` (Count 0), `MaxLevelCannotBeBought` (Sv3 → NextCost -1, Run false), `UndoWithEmptyHistoryDoesNothing`, `UndoTwiceOnlyRefundsOnce`, `ProductionThresholdFollowsLevel` (3/2/1), `UndoIsLastInFirstOut` (iki alım, iki geri al → sıra).
- [ ] Testlerin derlenmediğini/kırıldığını gör, sonra kodu yaz, testler geçsin.
- [ ] `git add` + commit.

### Task 2: Adapter Faz 1 — hedef arayüz + JSON dosya adaptörü (Gün 1)

**Files:**
- Create: `Scripts/QuestCore/Adapter/SaveData.cs`, `ISaveStore.cs`, `InMemorySaveStore.cs`
- Create: `Scripts/Adapter/JsonFileSaveStore.cs` (Runtime assembly)
- Modify: `UpgradeLedger.cs` (+ `SaveData ToSaveData()`, `static UpgradeLedger FromSaveData(SaveData)`)
- Test: `Tests/EditMode/SaveAdapterTests.cs`

**Interfaces (Produces):**
- `[Serializable] class SaveData { public int coins; public int bagLevel = 1; public int speedLevel = 1; }`
- `interface ISaveStore { bool TryLoad(out SaveData data); void Save(SaveData data); void Clear(); }`
- `InMemorySaveStore : ISaveStore` (kopya saklar)
- `JsonFileSaveStore(string path) : ISaveStore` — adaptee `System.IO.File` + `UnityEngine.JsonUtility`; dosya yok / bozuk → `TryLoad` false.

- [ ] Testler: her iki store için `SaveThenLoadRoundTrips`, `EmptyStoreLoadsNothing`, `ClearRemovesSave`; `CorruptJsonFileLoadsNothing`; `FromSaveDataClampsOutOfRangeValues`; `LedgerSurvivesSaveLoad`.
- [ ] Kodu yaz, testler geçsin, commit, **push (Gün 1 sonu)**.

### Task 3: Command Faz 2 — oyuna bağlama + UI (Gün 2)
- `WorkshopSession`: `Coins` → `Ledger.Coins`; `BagCapacity` sabiti → `Ledger.BagCapacity`; `Machine` eşiği `Ledger.ProductionThreshold` (WorkshopMachine'e eşik override'ı); `CommandHistory History`; `BuyUpgrade(UpgradeKind)`, `UndoUpgrade()`.
- `WorkshopHud`: `BuyUpgrade(int)`, `UndoUpgrade()`, satır seviye/fiyat metinleri `Refresh`'te.
- `WorkshopSceneBuilder.MainGame.cs`: satır butonları → `hud.BuyUpgrade(i)`, "Geri Al" butonu, "yakında" notu kalkar.
- PlayMode/EditMode testi: çanta Sv2'de 4 dişli taşınabilir.

### Task 4: Adapter Faz 2 — PlayerPrefs adaptörü + kalıcılık (Gün 2)
- `Scripts/Adapter/PlayerPrefsSaveStore.cs` (adaptee `PlayerPrefs`, anahtar `TinyWorkshop.Save`).
- `WorkshopSession`: `enum SaveBackend { JsonFile, PlayerPrefs }` inspector alanı; Awake'te yükle, ledger `Changed` olunca kaydet; Ayarlar'a "İlerlemeyi sıfırla".
- Test: PlayerPrefs round-trip (test anahtarıyla, sonunda silinir).

### Task 5: Doküman (Gün 2)
- `docs/TASARIM_KALIPLARI.md`: Command + Adapter bölümleri (mermaid), README tablosu, 1 sayfalık açıklama (PDF) → commit + push.
