# JTL SDK — документация

> Источник: https://meepifiev.github.io/com.jtlstudio.sdk/ (скачано и сконвертировано в Markdown).
> Это справочник по платформенному SDK проекта (WebGL / веб-площадки: Yandex Games, YouTube Playables и др.).
> Не угадывать сигнатуры API — сверяться с этим файлом. Все обращения к SDK изолировать в Infrastructure-адаптере.

---

## Для чего нужен JTL SDK

Пакет для Unity, который прячет различия между веб-площадками за одним набором вызовов.

У каждой площадки свой JS-SDK, свой формат сохранений, свои правила рекламы, паузы и сжатия сборки. JTL SDK описывает эти правила как конфигурации: вы делаете одну активной, окно SDK применяет к проекту нужные настройки WebGL и define-символ, а в сборку попадает только мост этой площадки. Код игры при этом не меняется.

Вызов проходит четыре слоя. Статический фасад `JTLSDK` отдаёт модуль, например `JTLSDK.Ads`. Модуль проверяет состояние и аргументы и держит общие правила: паузу на время рекламы и оплаты, сохранение перед списанием покупки, очередь `GameReady`. Провайдер из активной конфигурации переводит вызов в API площадки. Мост (`.jspre` площадки и общий `jtlsdk.jslib`) вызывает JS-SDK и возвращает ответ в колбэк на главном потоке Unity. В редакторе провайдеры заменяются симуляцией, её ответы задаются в разделе Simulation.

## Установка и настройка

Через Unity Package Manager по git-ссылке. Unity 2021.3.18f1 или новее, платформа WebGL.

### Перед установкой

- **В Console не должно быть ошибок компиляции.** Пока проект не компилируется, Unity не выполняет editor-код пакета: окно SDK не откроется, а разделы и провайдеры покажут не то, что есть на самом деле. Сначала почините существующие ошибки, потом ставьте пакет.
- **Другой копии JTL SDK в проекте быть не должно.** Пакет из Package Manager и его же копия, импортированная в `Assets`, дают дублирующиеся типы и ошибки компиляции. Держите одну версию.
- **Другие SDK площадок конфликтуют.** Плагины со своим WebGL-кодом (`.jslib` и `.jspre`), которые сами обращаются к API Яндекса или YouTube, инициализируют тот же JS-SDK второй раз. В браузере это видно как ошибки про повторную инициализацию, двойные паузы и повторные запросы рекламы.
- **Переезд со старого плагина.** Старый плагин можно временно оставить рядом и переносить код по частям, но WebGL-сборку с двумя SDK сразу выкладывать не стоит: пока в проекте два платформенных слоя, поведение непредсказуемо.

### Установка пакета

```csharp
https://github.com/meepifiev/com.jtlstudio.sdk.git#v1.7.2
```

```csharp
{
  "dependencies": {
    "com.jtlstudio.sdk": "https://github.com/meepifiev/com.jtlstudio.sdk.git#v1.7.2"
  }
}
```

В Package Manager: `Window › Package Manager › + › Add package from git URL`. После установки откройте `JTL SDK › Toolkit`. О новых версиях окно SDK сообщит само: плашкой в верхней панели и кнопкой обновления в разделе Package Manager.

## Инициализация

Четыре шага до первой сборки.
### Создайте конфигурацию

Configurations, New configuration, выберите площадку. На площадку создаётся одна конфигурация, первая созданная становится активной сама. Конфигурация хранится в `Assets/Settings/JTLSDK/Configurations` и содержит провайдеры модулей, языки площадки и пресет Player Settings.

Активация ставит для WebGL define-символ `JTLSDK_YANDEX_GAMES` или `JTLSDK_YOUTUBE_PLAYABLES` и применяет пресет. Яндекс: Compression Format Brotli, Managed Stripping Level Medium. YouTube: Compression Format Disabled, Managed Stripping Level High. Для обеих площадок WebGL Template `JTLSDK`, Data Caching и Run In Background включены, Decompression Fallback выключен, Debug Symbols Off. Порядок строк в карточке повторяет блок WebGL Settings в Player Settings. У Enable Exceptions и Name Files As Hashes галка Apply снята: значения в пресете лежат (Explicitly Thrown Exceptions Only и выключено), но пока галку не поставите, SDK эти поля Player Settings не трогает.
### Установите шаблон

Template, Install копирует шаблон загрузки в `Assets/WebGLTemplates/JTLSDK`. Логотип, фоны, прогресс-бар, пропорции холста и pixel ratio задаются в том же разделе и подставляются в `index.html` готовой сборки, файлы в `Assets` во время сборки не меняются. Если после обновления пакета шаблон устарел, он обновляется сам при загрузке редактора и перед сборкой из окна SDK. Фиксированные пропорции применяются только тогда, когда форма окна им противоречит: портретная игра 9/16 заполняет портретное окно целиком, а в ландшафтном зажимается по высоте и центрируется, и наоборот для 16/9. Поля вокруг холста красятся фоном страницы или, по галке Page as loading screen, тем же фоном, что и загрузочный экран.
### Запустите SDK

`JTLSDK.Create()` вызывается один раз в первой сцене. Он загружает `Assets/Resources/JTLSDK/JTLSDKSettings.asset`, создаёт провайдеры активной конфигурации, подключает мост площадки и запускает все модули одновременно. Повторный `Create()` бросает `InvalidOperationException`, поэтому проверяйте `JTLSDK.IsCreated`.

`JTLSDK.WhenReady` вызывает колбэк, когда ни один модуль не остался в `Pending`. Модуль, который не ответил за Initialization timeout (15 с по умолчанию), помечается `Failed`, так что колбэк приходит всегда. `GameReady()` вызывается один раз, когда игрок уже может играть.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (JTLSDK.IsCreated == false)
            {
                JTLSDK.Create();
            }

            JTLSDK.WhenReady(OnReady);
        }

        private void OnReady()
        {
            Debug.Log("Platform: " + JTLSDK.Platform.Current + ", language: " + JTLSDK.Language.Current);
            JTLSDK.GameEvents.GameReady();
        }
    }
}
```
 **Bootstrap.cs**Samples~/Examples 4
### Соберите

Раздел Build, кнопка Build Project.

## Модули SDK

Каждый модуль доступен как статическое свойство `JTLSDK` и реализует `IModule`. Любое обращение к модулю до `Create()` и после остановки SDK бросает `InvalidOperationException`: API работает только у запущенного SDK. Без исключений читаются только `JTLSDK.IsCreated`, `IsReady`, `Version` и `LogLevel`, поэтому отписки в `OnDisable` оборачиваются проверкой `IsCreated`.

```csharp
private void OnDisable()
{
    if (JTLSDK.IsCreated)
    {
        JTLSDK.Language.Changed -= OnLanguageChanged;
    }
}
```

|State |IsSupported |IsReady |Когда |
|Pending |true |false |Провайдер ещё запускается. |
|Ready |true |true |Провайдер ответил, модуль работает. |
|Failed |true |true |Провайдер вернул ошибку или не ответил за Initialization timeout. Вызовы не бросают исключений и возвращают безопасный результат. |
|Unsupported |false |true |Площадка этого не умеет, или в конфигурации выбран провайдер Unsupported. |
`WhenReady(callback)` модуля вызывает колбэк сразу, если модуль уже вышел из `Pending`, иначе при первом переходе в `Ready`, `Failed` или `Unsupported`. Колбэк приходит и при ошибке, поэтому что произошло, смотрите в `State`. Модули Pause, Device и Audio готовы сразу после `Create()`, Data становится Ready только после первой загрузки сейва.

### Настраиваемые и готовые к работе

Purchases, Saves, Languages, Leaderboards и Flags требуют данных из окна SDK: каталога товаров, досок, флагов, языков, лимитов сейва. Ads, Game events, Pause, Time, Audio, Player, Platform, Review и Game label работают без настройки: в конфигурации для них выбирается провайдер, а у рекламы Яндекса ещё интервалы и sticky banner.

### Логи в консоли

SDK пишет свой жизненный цикл в консоль Unity с префиксом `JTL SDK`: старт с версией и площадкой, состояние модулей, показ и результат рекламы, покупки, сейвы, язык, лидерборды. Уровень задаётся в Configurations, General settings, поле Logging level: **Выключено** (ни одной строки), **Только ошибки**, **Предупреждения и ошибки**, **Всё**.

Из кода тот же переключатель это `JTLSDK.LogLevel`. Значение из кода сильнее настройки в окне SDK, работает до `Create()` и меняется на ходу, поэтому в релизной сборке логи выключаются одной строкой, а на время отладки включаются обратно.

```csharp
JTLSDK.LogLevel = LogLevel.None;
JTLSDK.Create();

// обратно на время отладки
JTLSDK.LogLevel = LogLevel.All;
```

### Константы

Generate constants в разделах Purchases, Leaderboards и Flags пишет `Assets/Scripts/Generated/JTLSDKIds.cs` с классами `ProductIds`, `LeaderboardIds` и `FlagKeys` в корневом namespace проекта (если он не задан, в `Game`). Имена строятся в PascalCase из букв и цифр id. Файл не обновляется сам: после правки каталога нажмите кнопку снова.

## Рекламная монетизация

Interstitial, rewarded и баннер. Пока реклама на экране, игра на паузе с источником `Advertisement`.

|API |Что делает |
|ShowInterstitial(onResult) |Полноэкранная реклама. Колбэк необязателен. |
|ShowRewarded(rewardId, onResult) |Реклама за награду. Пустой `rewardId` бросает `ArgumentException`, `null` вместо колбэка бросает `ArgumentNullException`. На YouTube `rewardId` уходит в `requestRewardedAd`, на Яндексе не используется. |
|ShowBanner() HideBanner() |Баннер Яндекса: `adv.showBannerAdv()` и `adv.hideBannerAdv()`, без колбэка. `IsBannerVisible` true, если Яндекс ответил, что sticky-баннер показан. |
|IsShowing Opened Closed |Реклама на экране и события начала и конца показа. |
|IsInterstitialSupported IsRewardedSupported IsBannerSupported |Какие форматы есть на площадке. |
### Порядок показа

Сначала проверки, без показа и без событий: модуль Pending даёт `NotReady`, формат не поддерживается даёт `NotSupported`, уже идёт показ даёт `NotShown`. Затем `IsShowing` становится true, ставится пауза `Advertisement`, геймплей останавливается, приходит `Opened`. После закрытия в обратном порядке: `IsShowing` false, геймплей возобновляется, пауза снимается, `Closed`, затем `onResult`. Колбэк приходит ровно один раз.

|AdResult |Yandex Games |YouTube Playables |
|Shown |`showFullscreenAdv`: `onClose(wasShown = true)` |`requestInterstitialAd()` выполнился |
|Rewarded |`showRewardedVideo`: `onRewarded`, затем `onClose` |`requestRewardedAd` вернул true |
|Closed |`showRewardedVideo`: `onClose` без `onRewarded` |`requestRewardedAd` вернул false |
|NotShown |`onClose(wasShown = false)`, `onOffline` или не выдержан интервал |не бывает |
|Failed |`onError` |ошибка вызова |
### Интервалы на Яндексе

В настройках провайдера рекламы Яндекса в конфигурации: минимальный интервал между interstitial (60 с после последнего показанного) и пропуск interstitial после rewarded (60 с после досмотренного). Внутри интервала interstitial возвращает `NotShown`, Яндекс не вызывается. Sticky banner показывает баннер сразу при старте. На YouTube интервалы ведёт сама площадка, баннера нет.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class RewardedDoubleCoins : MonoBehaviour
    {
        private const string CoinsKey = "Coins";
        private const string RewardId = "double_coins";

        public void OnDoubleCoinsClicked()
        {
            if (JTLSDK.Ads.IsRewardedSupported == false || JTLSDK.Ads.IsShowing)
            {
                return;
            }

            JTLSDK.Ads.ShowRewarded(RewardId, OnRewardedFinished);
        }

        private void OnRewardedFinished(AdResult result)
        {
            if (result != AdResult.Rewarded)
            {
                Debug.Log("No reward: " + result);
                return;
            }

            int coins = JTLSDK.Data.GetInt(CoinsKey);
            JTLSDK.Data.SetInt(CoinsKey, coins * 2);
            JTLSDK.Data.Save();
        }
    }
}
```

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class LevelTransitionAds : MonoBehaviour
    {
        public void OnLevelCompleted()
        {
            JTLSDK.Ads.ShowInterstitial(result => LoadNextLevel());
        }

        public void OnMainMenuOpened()
        {
            if (JTLSDK.Ads.IsBannerSupported)
            {
                JTLSDK.Ads.ShowBanner();
            }
        }

        public void OnMainMenuClosed()
        {
            JTLSDK.Ads.HideBanner();
        }

        private void LoadNextLevel()
        {
            Debug.Log("Load the next level here.");
        }
    }
}
```
 **RewardedDoubleCoins.cs**Samples~/Examples **LevelTransitionAds.cs**Samples~/Examples 
## Игровые события

Сигналы площадке о загрузке и активной игре.

|API |Что делает |
|GameReady() |Один раз, когда игрок может играть: главное меню или первый уровень. До готовности модуля вызов ждёт в очереди. Яндекс: `LoadingAPI.ready()`. YouTube: `ytgame.game.firstFrameReady()`, если шаблон его ещё не отправил, и `ytgame.game.gameReady()`. |
|GameplayStarted() |Игра активна, например идёт уровень. Яндекс: `GameplayAPI.start()`. На YouTube такого вызова нет, меняется только `IsGameplayActive`. |
|GameplayStopped() |Меню, экран конца уровня. Яндекс: `GameplayAPI.stop()`. |
|GameplayRestarted() |`GameplayStopped()` и `GameplayStarted()` подряд. |
|IsGameReady IsGameplayActive |Текущее состояние. Повторный вызов с тем же состоянием ничего не отправляет. |
Во время системной паузы и рекламы SDK сам вызывает `GameplayStopped`, а после неё `GameplayStarted`, если геймплей был активен. Вручную это делать не нужно.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class GameplayEvents : MonoBehaviour
    {
        public void OnLevelStarted()
        {
            JTLSDK.GameEvents.GameplayStarted();
        }

        public void OnPlayerDied()
        {
            JTLSDK.GameEvents.GameplayStopped();
        }

        public void OnRestartClicked()
        {
            JTLSDK.GameEvents.GameplayRestarted();
        }
    }
}
```
 **GameplayEvents.cs**Samples~/Examples 
## Внутриигровые покупки

Покупки за валюту площадки. Работают на Яндексе через `ysdk.getPayments()`, на YouTube модуль Unsupported.

Товар объявляется в разделе Purchases окна SDK: Product id (им пользуется код), Type (Non-consumable или Consumable), Yandex Games id (пустое поле значит тот же id) и Test price с валютой для редактора. При старте SDK запрашивает `getCatalog()` и `getPurchases()`.

|API |Что делает |
|Purchase(productId, onSuccess, onError) |Открывает оплату: `purchase({ id })`. До ответа игра на паузе с источником `Purchase`. Товар выдаётся в `onSuccess`. `onError` вызывается, если модуль ещё не готов, покупки не поддерживаются, id нет в каталоге, уже идёт другая покупка или игрок закрыл окно оплаты. Причина пишется в консоль. |
|GetProductData(productId) |`ProductData` из каталога площадки: `Id`, `Price` (decimal), `Currency` и `Formatted`, готовая строка для кнопки. У неизвестного товара и до готовности модуля `IsValid` равен false. |
|IsAlreadyPurchased(productId) |Есть ли товар в списке покупок площадки. Для Non-consumable это покупка навсегда. Consumable в списке только до списания. |
|RestorePurchases(onRestoreData) |Перечитывает покупки площадки и отдаёт `IRestoreData`. Если покупок нет на площадке, приходит `null`. |
### Что происходит после оплаты

1. Площадка подтверждает оплату, пауза снимается.
1. SDK вызывает `onSuccess`, игра начисляет товар через `JTLSDK.Data`.
1. SDK помечает покупку выданной и сохраняет сейв.
1. Если товар Consumable и сохранение прошло, SDK списывает покупку: `consumePurchase(token)`. Non-consumable не списывается никогда.

### Восстановление покупок

Оплата могла пройти, а товар не дойти до игрока: оборвалась связь, игрок закрыл вкладку или игра упала. Такая покупка остаётся у площадки, и вернуть её нужно вручную:

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class Shop : MonoBehaviour
    {
        private const string CoinsProduct = "coins_1000";
        private const string RemoveAdsProduct = "remove_ads";
        private const string CoinsKey = "Coins";

        private void Start()
        {
            JTLSDK.WhenReady(OnReady);
        }

        public void OnBuyCoinsClicked()
        {
            JTLSDK.Payments.Purchase(
                productId: CoinsProduct,
                onSuccess: () => GiveProduct(CoinsProduct),
                onError: () => Debug.Log("Coins were not bought"));
        }

        public void OnRemoveAdsClicked()
        {
            JTLSDK.Payments.Purchase(
                productId: RemoveAdsProduct,
                onSuccess: () => GiveProduct(RemoveAdsProduct),
                onError: () => Debug.Log("Remove ads was not bought"));
        }

        public bool AreAdsRemoved()
        {
            return JTLSDK.Payments.IsAlreadyPurchased(RemoveAdsProduct);
        }

        public string CoinsPriceText()
        {
            ProductData product = JTLSDK.Payments.GetProductData(CoinsProduct);
            return product.IsValid ? product.Formatted : "";
        }

        private void OnReady()
        {
            if (JTLSDK.Payments.IsSupported == false)
            {
                gameObject.SetActive(false);
                return;
            }

            JTLSDK.Payments.RestorePurchases(OnRestoreData);
        }

        private void OnRestoreData(IRestoreData restoreData)
        {
            if (restoreData == null)
            {
                return;
            }

            foreach (string productId in restoreData.PendingProducts)
            {
                restoreData.RestoreProduct(productId, () => GiveProduct(productId));
            }
        }

        private void GiveProduct(string productId)
        {
            if (productId == CoinsProduct)
            {
                JTLSDK.Data.SetInt(CoinsKey, JTLSDK.Data.GetInt(CoinsKey) + 1000);
            }
        }
    }
}
```
 **Shop.cs**Samples~/Examples 
`IRestoreData.AllPurchases` это все покупки игрока на площадке, `PendingProducts` только те товары, которые ещё не выданы. `RestoreProduct(productId, onProductRestore)` вызывает колбэк столько раз, сколько оплат этого товара не выдано, отмечает их выданными и списывает расходуемые. Повторный вызов ничего не выдаёт.

Выданные покупки SDK помечает в сейве игрока (ключ `jtlsdk.granted`), поэтому товар не выдаётся дважды, даже если списать покупку на площадке не удалось. Начисляйте товар только через `JTLSDK.Data`: тогда начисление и отметка о выдаче уходят на площадку одним документом.
 Вызывайте `RestorePurchases` один раз после `JTLSDK.WhenReady`. Если этого не сделать, SDK через несколько секунд напишет в консоль предупреждение о невыданных покупках. 
### В редакторе

Покупки симулируются и хранятся в PlayerPrefs (`JTLSDK.Prototype.Purchases`). В разделе Simulation, Purchases выбирается Ask every time (окно с вариантами ответа во вкладке Game) или Use selected result. Вариант **paid, restored on next launch** проверяет восстановление: покупка записывается как оплаченная, `onError` срабатывает, а товар приходит в `RestorePurchases` при следующем запуске Play Mode.

## Сохранение прогресса

Ключ-значение в облаке игрока. Все ключи хранятся одним JSON-документом, ключ появляется при первом `Set`.

|Площадка |Чтение и запись |Лимит |
|Yandex Games |`player.getData("jtlsdk")`, `player.setData({ jtlsdk }, true)` |200 KiB, предупреждение после 100 KiB |
|YouTube Playables |`ytgame.game.loadData()`, `ytgame.game.saveData()` |3 MiB, предупреждение после 500 KiB |
|Редактор |PlayerPrefs, ключ `JTLSDK.Data` |как у площадки активной конфигурации |
Размер считается в байтах UTF-8 всего документа. Документ больше лимита не отправляется, в консоли ошибка.

### Загрузка

SDK загружает сейв при старте, модуль становится Ready после первой загрузки. `LoadState`: `Loaded` (данные есть), `Empty` (первый запуск), `Failed` (ошибка площадки или повреждённый документ). При `Failed` запись блокируется, чтобы не затереть прогресс в облаке, а загрузка повторяется каждые 30 с. Удачный повтор заменяет значения в памяти и вызывает `Loaded`.

До готовности модуля чтение возвращает значение по умолчанию с предупреждением, а запись не выполняется, в консоли ошибка. Читайте сейв в `WhenReady`.

### Типы

`SetInt` хранит число как long, `SetFloat` как double, есть `SetBool` и `SetString`. `SetObject` пишет объект вложенным JSON через `JsonUtility`, поэтому сохраняются только поля, которые сериализует `JsonUtility`. `GetObject<T>` создаёт экземпляр конструктором без параметров и заполняет его. Если ключ хранит другой тип, `Get*` возвращает значение по умолчанию. Для удаления есть `DeleteKey` и `DeleteAll`, для проверки `HasKey`.

### Запись

`Set*` меняет значение в памяти и ставит `IsDirty`. Через Autosave delay после последнего важного изменения (2 с по умолчанию, по реальному времени, `Time.timeScale` не влияет) документ уходит на площадку целиком.

У всех `Set*` есть необязательный параметр `important`, по умолчанию `true`:

|Вызов |Что происходит |
|SetInt(key, value) |Значение меняется в памяти и запускает автосохранение. Так пишутся монеты, открытые уровни, покупки. |
|SetInt(key, value, important: false) |Значение меняется только в памяти, автосохранение не запускается. Уйдёт на площадку вместе со следующим важным изменением, при `Save()` или когда игрок скрыл вкладку. Так пишется то, что меняется часто: прогресс внутри уровня, позиция игрока, счётчик секунд. |
Смысл флага в том, чтобы не гонять сеть на каждое мелкое изменение: у площадок есть свои ограничения на частоту записи, а документ отправляется целиком.

`Save(onSaved)` отправляет немедленно, например после уровня, и пишет всё, включая неважные изменения. Колбэк получает `false`, если сейв ещё не загружен, загрузился с ошибкой или уже идёт другая запись: в последнем случае запись встанет в очередь и колбэк придёт после неё. Событие `Saved(bool)` сообщает результат каждой записи, которую SDK начал.

### Закрытие вкладки

В WebGL браузер не даёт игре времени на сеть: Unity вызывает только `OnApplicationFocus`, а `OnApplicationQuit` при закрытии вкладки не срабатывает вообще. Поэтому момент ловит мост SDK. На Яндексе это `visibilitychange` и `pagehide`: как только страница скрывается, изменённый сейв уходит на площадку. С 1.7.0 локальной копии в `localStorage` нет: сейв хранится только на площадке.

На YouTube пауза идёт только через `ytgame.system.onPause` и `onResume`. С 1.7.0 мост слушает `visibilitychange`, `pageshow` и `focus` только чтобы перечитать, включён ли звук (`ytgame.system.isAudioEnabled()`), паузой они не управляют; проверка сертификации YouTube из-за этого помечает Page Visibility API предупреждением. При сворачивании игры сейв уходит по платформенной паузе: изменённый документ сохраняется, когда площадка ставит игру на паузу. Это работает на обеих площадках, на Яндексе то же самое происходит на паузе во время рекламы.

Резервной копии в браузере с 1.7.0 нет (была до 1.6.x и падала с `setItem` в песочнице YouTube, где `localStorage` недоступен): при обрыве последней записи теряются изменения после последнего успешного сохранения на площадку.

### Вход игрока

После `Player.Authorize` на Яндексе сейв перечитывается уже с аккаунта. Если на аккаунте есть сейв, он заменяет значения в памяти. Если нет, текущий прогресс сохраняется в аккаунт.

Раздел Saves в окне SDK показывает сейв редактора: значения можно поправить руками, очистить, выгрузить и загрузить JSON. В Simulation есть Simulate load failure и Empty save on start.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class SaveProgress : MonoBehaviour
    {
        private const string LevelKey = "Level";
        private const string SoundKey = "Sound";
        private const string InventoryKey = "Inventory";

        private void Start()
        {
            JTLSDK.WhenReady(Load);
        }

        public void OnLevelCompleted(int level)
        {
            JTLSDK.Data.SetInt(LevelKey, level + 1);
            JTLSDK.Data.Save(success => Debug.Log("Saved to the cloud: " + success));
        }

        public void OnSoundToggled(bool enabled)
        {
            JTLSDK.Data.SetBool(SoundKey, enabled);
        }

        public void OnItemBought(string itemId)
        {
            Inventory inventory = JTLSDK.Data.GetObject(InventoryKey, new Inventory());
            inventory.Add(itemId);
            JTLSDK.Data.SetObject(InventoryKey, inventory);
        }

        private void Load()
        {
            int level = JTLSDK.Data.GetInt(LevelKey, 1);
            bool sound = JTLSDK.Data.GetBool(SoundKey, true);
            Debug.Log("Level " + level + ", sound " + sound + ", save state " + JTLSDK.Data.LoadState);
        }

        Serializable
        public class Inventory
        {
            SerializeField private List<string> _items = new List<string>();

            public IReadOnlyList<string> Items => _items;

            public void Add(string itemId)
            {
                _items.Add(itemId);
            }
        }
    }
}
```
 **SaveProgress.cs**Samples~/Examples 
## Таблицы рекордов

Таблицы рекордов. В коде один id, id доски на Яндексе задаётся в разделе Leaderboards (пустое поле значит тот же id).

|API |Что делает |
|SetScore(id, score) |Отправляет счёт (`long`) без ответа. Яндекс: `leaderboards.setScore`. Если игрок на Яндексе не вошёл, последний счёт по каждой доске ждёт в памяти и уходит после `Player.Authorized`; перезагрузку страницы он не переживает. Пока модуль не Ready, счёт отбрасывается с предупреждением. |
|Load(id, top, around, onResult) |Яндекс: `getEntries` с `quantityTop` от 1 до 20, `quantityAround` от 1 до 10 и `includeUser`. `LeaderboardPage`: `Entries` и `CurrentPlayer` (запись игрока или `null`). Если `CanLoad` false, приходит пустая страница. |
|GetPlayerEntry(id, onResult) |Яндекс: `getPlayerEntry`. `null`, если у игрока нет записи или запрос не удался. |
|CanLoad |Можно ли загружать таблицы: true на Яндексе, false на YouTube. |
`LeaderboardEntry`: `Rank`, `Score`, `PlayerName`, `AvatarUrl`, `IsCurrentPlayer`. В редакторе счёт хранится в PlayerPrefs, а `Load` собирает таблицу вокруг игрока по разделу Simulation, карточка Leaderboards: сколько записей выше и ниже игрока и с каким шагом очков. По умолчанию это 3 и 3 с шагом 10, то есть 7 записей и игрок на 4 месте.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class LeaderboardExample : MonoBehaviour
    {
        private const string LevelsLeaderboard = "levels";
        private const int TopCount = 10;
        private const int AroundCount = 3;

        public void OnLevelCompleted(int level)
        {
            JTLSDK.Leaderboards.SetScore(LevelsLeaderboard, level);
        }

        public void OnLeaderboardOpened()
        {
            if (JTLSDK.Leaderboards.CanLoad == false)
            {
                return;
            }

            JTLSDK.Leaderboards.Load(LevelsLeaderboard, TopCount, AroundCount, ShowPage);
        }

        private void ShowPage(LeaderboardPage page)
        {
            foreach (LeaderboardEntry entry in page.Entries)
            {
                Debug.Log(entry.Rank + ". " + entry.PlayerName + ": " + entry.Score + (entry.IsCurrentPlayer ? " (you)" : ""));
            }
        }
    }
}
```
 **YouTube:** таблица одна, её показывает сама площадка. Любой `SetScore` уходит в `ytgame.engagement.sendScore({ value })` без id доски, поэтому отправляйте туда только главный счёт игры. **LeaderboardExample.cs**Samples~/Examples 
## Удалённые параметры

Удалённые параметры Яндекса: `ysdk.getFlags()`. На YouTube действуют значения по умолчанию.

Флаг объявляется в разделе Flags: Key, Type (bool, int, float, string) и Default value. Флаги запрашиваются один раз при старте, событий обновления нет, поэтому читайте их после `WhenReady`.

`GetBool`, `GetInt`, `GetFloat` и `GetString` ищут значение по порядку: значение площадки, если модуль Ready и оно пришло; затем Default value из окна SDK; затем `defaultValue` из аргумента вызова. Если строку не удалось разобрать как нужный тип, возвращается `defaultValue` из аргумента. bool принимает только `true` и `false`, числа разбираются с invariant culture. `HasKey` true для любого объявленного ключа.

В редакторе значение флага подменяется в разделе Simulation, карточка Flags: ключ и значение строкой, как их вернула бы площадка. Ключи без подмены отдают Default value.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class FlagsExample : MonoBehaviour
    {
        private const string InterstitialIntervalFlag = "interstitial_interval";
        private const string NewShopFlag = "new_shop";

        private void Start()
        {
            JTLSDK.WhenReady(Apply);
        }

        private void Apply()
        {
            int interval = JTLSDK.Flags.GetInt(InterstitialIntervalFlag, 90);
            bool newShop = JTLSDK.Flags.GetBool(NewShopFlag);
            Debug.Log("Interstitial every " + interval + " s, new shop " + newShop);
        }
    }
}
```
 **FlagsExample.cs**Samples~/Examples 
## Локализация

Язык игрока от площадки. `Language` содержит 26 языков.

В разделе Languages задаются языки проекта, Default language и Replacements (замены для языков, которых нет в проекте), а в конфигурации те из них, что включены на площадке. `Supported` это языки проекта, включённые в активной конфигурации; если таких нет, только Default language.

### Какой язык выбирается при старте

SDK берёт код языка: на Яндексе `environment.i18n.lang`, на YouTube `ytgame.system.getLanguage()`. Код приводится к нижнему регистру, `_` меняется на `-`, сначала ищется точное совпадение, потом по основной части: `en-US` становится English. Если языка нет в `Supported`, берётся первая замена из Replacements, чей язык поддерживается, иначе Default language. В редакторе язык старта задаётся полем Start language в разделе Languages и меняется в оверлее вкладки Game.

|API |Что делает |
|Current |Текущий язык. Выбор при старте не вызывает `Changed`. |
|Supported |`IReadOnlyList<Language>` языков, которые можно выбрать. |
|Set(language) |Меняет язык и вызывает `Changed`. Язык вне `Supported` бросает `ArgumentOutOfRangeException`. Выбор не сохраняется: храните его в `JTLSDK.Data` и применяйте после `WhenReady`. |
|Changed |`event Action<Language>` после `Set`. |
```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class LanguageExample : MonoBehaviour
    {
        private void Start()
        {
            JTLSDK.WhenReady(OnReady);
        }

        private void OnDestroy()
        {
            if (JTLSDK.IsCreated)
            {
                JTLSDK.Language.Changed -= ApplyLanguage;
            }
        }

        public void OnRussianClicked()
        {
            JTLSDK.Language.Set(Language.Russian);
        }

        private void OnReady()
        {
            JTLSDK.Language.Changed += ApplyLanguage;
            ApplyLanguage(JTLSDK.Language.Current);
        }

        private void ApplyLanguage(Language language)
        {
            Debug.Log("Show texts in " + language);
        }
    }
}
```
 **LanguageExample.cs**Samples~/Examples 
## Настройки звука

Громкость игры, тишина в меню и звук, выключенный самим игроком на площадке.

### Как это работает

Как и со временем, `AudioListener` принадлежит SDK: игра задаёт свои значения, а два свойства Unity пересчитываются из них при каждом изменении громкости, паузы игры, системной паузы и звука площадки:

```csharp
AudioListener.pause  = системная пауза со звуком || JTLSDK.Audio.Paused;
AudioListener.volume = (системная пауза со звуком || звук выключен площадкой)
    ? 0f
    : JTLSDK.Audio.Volume;
```

«Системная пауза со звуком» это пауза площадки при включённом пункте «Ставить на паузу `AudioListener`» в разделе Pause. Ползунок громкости игрока хранится в `Audio.Volume` и возвращается сам, когда реклама закончилась или игрок вернулся во вкладку.

|API |Что делает |
|Audio.Volume |Громкость игры от 0 до 1, иначе исключение. Это значение для ползунка в настройках, его же сохраняйте в `JTLSDK.Data`. |
|Audio.Paused |Тишина по решению игры, например в своём меню паузы. На `IsPaused` и на площадку не влияет. |
|Audio.IsPlatformMuted, PlatformMuteChanged |Звук выключил игрок на самой площадке. YouTube: `ytgame.system.isAudioEnabled()` и `onAudioEnabledChange`. На Яндексе всегда false. Пока звук выключен площадкой, игра молчит при любой громкости. |
```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class VolumeSettings : MonoBehaviour
    {
        private const string VolumeKey = "Volume";

        private void Start()
        {
            JTLSDK.WhenReady(OnReady);
        }

        private void OnDestroy()
        {
            if (JTLSDK.IsCreated)
            {
                JTLSDK.Audio.PlatformMuteChanged -= OnPlatformMuteChanged;
            }
        }

        public void OnVolumeChanged(float volume)
        {
            JTLSDK.Audio.Volume = volume;
            JTLSDK.Data.SetFloat(VolumeKey, volume);
        }

        private void OnReady()
        {
            JTLSDK.Audio.Volume = JTLSDK.Data.GetFloat(VolumeKey, 1f);
            JTLSDK.Audio.PlatformMuteChanged += OnPlatformMuteChanged;
        }

        private void OnPlatformMuteChanged(bool muted)
        {
            Debug.Log(muted ? "The portal muted the game." : "The portal unmuted the game.");
        }
    }
}
```
 Прямая запись в `AudioListener.volume` или `AudioListener.pause` перезапишется при следующем пересчёте. Code Analyzer заменяет такие места на `JTLSDK.Audio.Volume` и `JTLSDK.Audio.Paused`. **VolumeSettings.cs**Samples~/Examples 
## Время

Масштаб времени игры и время площадки.

### Как это работает

`Time.timeScale` и `AudioListener` принадлежат SDK. Игра не пишет в них напрямую, потому что у площадки есть своя пауза: реклама, оплата, потеря фокуса, сигнал площадки. Если бы игра и SDK писали в одно и то же свойство, побеждал бы тот, кто записал последним, и после рекламы игра могла остаться замороженной или, наоборот, продолжить идти во время паузы.

Поэтому SDK хранит значение игры у себя, а `Time.timeScale` считает из двух величин каждый раз, когда любая из них меняется:

```csharp
Time.timeScale = (системная пауза и включен пункт Time.timeScale в разделе Pause)
    ? 0f
    : JTLSDK.Time.Scale;
```

Пересчёт происходит в двух случаях: игра присвоила `JTLSDK.Time.Scale` или изменилось состояние паузы. Значение игры при этом никуда не девается: оно лежит в `Time.Scale` и возвращается в Unity, как только пауза снялась.

|Что произошло |JTLSDK.Time.Scale |Time.timeScale |
|Игра идёт |1 |1 |
|Игра открыла своё меню: `Time.Scale = 0` |0 |0 |
|Замедление боя: `Time.Scale = 0.5` |0.5 |0.5 |
|Во время замедления началась реклама |0.5 |0 |
|Реклама закончилась |0.5 |0.5 |
|Игрок свернул вкладку и вернулся |0.5 |0.5 | Прямая запись в `Time.timeScale` живёт до следующего пересчёта: первая же пауза или первое присвоение `Time.Scale` её перезапишут. Раздел Code Analyzer в окне SDK находит такие места и заменяет их на `JTLSDK.Time.Scale`. 
### API

|API |Что делает |
|Time.Scale |Масштаб времени игры, не меньше 0 (отрицательный бросает исключение). По умолчанию 1. Пункт «Останавливать `Time.timeScale`» в разделе Pause включён по умолчанию; если его снять, во время системной паузы Unity получает `Scale` без изменений. |
|Time.Now, IsServerTime |`DateTimeOffset`. Яндекс: `ysdk.serverTime()` один раз при старте, дальше время идёт по часам устройства от этой точки, `IsServerTime` true. YouTube и редактор: время устройства, `IsServerTime` false. |
Серверное время нужно для ежедневных наград и таймеров: часы устройства игрок может перевести.

## Пауза

Системная пауза только автоматическая: игра не ставит её сама, а реагирует на неё.

|Источник |Когда ставится |
|Advertisement |Реклама на экране. |
|Purchase |Открыто окно оплаты. |
|Platform |Яндекс: `game_api_pause` и `game_api_resume`. YouTube: `ytgame.system.onPause` и `onResume`. |
|Focus |`OnApplicationFocus(false)`, если в конфигурации включена пауза при потере фокуса. Снимается, когда фокус вернулся. В редакторе не срабатывает. |
`IsPaused` true, пока есть хотя бы один источник, `Sources` перечисляет активные. `Changed(bool)` вызывается только при смене общего состояния, а не каждого источника.

### Что делает пауза

Настраивается в разделе Pause, по умолчанию всё включено: `Time.timeScale` становится 0; `AudioListener.pause` true и `AudioListener.volume` 0; рендеринг останавливается через `OnDemandRendering.renderFrameInterval`; ввод перестаёт доходить до игры; все включённые EventSystem выключаются, а после паузы включаются ровно они же; курсор становится видимым и свободным. При снятии паузы вызывается `Input.ResetInputAxes()`, чтобы нажатие, которым сняли паузу, не утекло в игру.

Ввод блокируется на странице: поверх холста поднимается прозрачный слой, поэтому события мыши и касаний не доходят до движка вовсе. Это важно, потому что `Time.timeScale = 0` останавливает физику и анимации, но `Update` продолжает вызываться, и игра, которая читает `UnityEngine.Input` напрямую, иначе продолжала бы работать на паузе. Слой живёт в шаблоне SDK: со своим шаблоном страницы нужен метод `window.JTLSDK_PAGE.blockInput(blocked)`, иначе блокировка просто не сработает. Клавиатура так не перехватывается, холст только теряет фокус.

После паузы SDK заново применяет свои значения: `JTLSDK.Time.Scale`, `Audio.Volume` и `Audio.Paused`, `Device.CursorVisible` и `Device.CursorLock`. Прямые записи в `Time.timeScale`, `AudioListener` и `Cursor` перезапишутся при следующей смене паузы, поэтому меняйте их только через SDK.

### Своё меню паузы

Меню игры ставит паузу через `JTLSDK.Time.Scale = 0` и `JTLSDK.Audio.Paused = true`. На `IsPaused` это не влияет, а после системной паузы значения игры вернутся.

### ShowContinuePrompt

`ShowContinuePrompt(onContinue)` показывает поверх страницы экран с просьбой нажать для продолжения (английский, русский, турецкий). Клик, Enter или Space убирают паузу по фокусу, возвращают фокус окну и вызывают `onContinue`. Остальные источники паузы остаются.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class PauseMenu : MonoBehaviour
    {
        SerializeField private GameObject _menu;

        private void Start()
        {
            JTLSDK.WhenReady(() => JTLSDK.Pause.Changed += OnSystemPauseChanged);
        }

        private void OnDestroy()
        {
            if (JTLSDK.IsCreated)
            {
                JTLSDK.Pause.Changed -= OnSystemPauseChanged;
            }
        }

        public void Open()
        {
            _menu.SetActive(true);
            JTLSDK.Time.Scale = 0f;
            JTLSDK.Audio.Paused = true;
            JTLSDK.GameEvents.GameplayStopped();
        }

        public void Close()
        {
            _menu.SetActive(false);
            JTLSDK.Time.Scale = 1f;
            JTLSDK.Audio.Paused = false;
            JTLSDK.GameEvents.GameplayStarted();
        }

        private void OnSystemPauseChanged(bool paused)
        {
            Debug.Log(paused ? "Paused by an ad, a purchase or the portal." : "Resumed.");
        }
    }
}
```
 **PauseMenu.cs**Samples~/Examples **YouTube:** пауза по потере фокуса выключена и включить её нельзя. Площадка требует вставать на паузу и продолжать игру только по `onPause` и `onResume`, без событий видимости страницы. 
## Игрок

Профиль и вход игрока. Есть только на Яндексе, на YouTube игрок анонимный и модуль Unsupported.

|API |Что делает |
|IsAuthorized Id Name AvatarUrl |Яндекс: `ysdk.getPlayer()`, затем `isAuthorized()`, `getUniqueID()`, `getName()`, `getPhoto("medium")`. Без входа и пока модуль не Ready: false и пустые строки. |
|Authorize(onResult) |Открывает `ysdk.auth.openAuthDialog()`. При успехе SDK перечитывает профиль и сейв (см. Saves), вызывает `Authorized`, затем `onResult(true)`. Отказ даёт false. Если игрок уже вошёл, сразу true без события. |
|Authorized |`event Action` после успешного входа. |
В редакторе профиль задаётся в Simulation: по умолчанию игрок не вошёл, `Authorize` всегда успешен.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class PlayerProfile : MonoBehaviour
    {
        private void Start()
        {
            JTLSDK.WhenReady(ShowProfile);
        }

        public void OnSignInClicked()
        {
            JTLSDK.Player.Authorize(success => ShowProfile());
        }

        private void ShowProfile()
        {
            if (JTLSDK.Player.IsAuthorized == false)
            {
                Debug.Log("Guest. Show the sign-in button.");
                return;
            }

            Debug.Log("Hello, " + JTLSDK.Player.Name + " (" + JTLSDK.Player.Id + ")");
        }
    }
}
```
 **PlayerProfile.cs**Samples~/Examples 
## Площадка

На какой площадке запущена игра и что на ней есть.

`Platform.Current`: `PlatformId` Editor, YandexGames или YouTubePlayables; в редакторе с симуляцией это площадка активной конфигурации. `Platform.AppId`: id игры на Яндексе (`environment.app.id`), на YouTube пустая строка.

|Capability |Yandex Games |YouTube Playables |
|Interstitial, Rewarded |да |да |
|Banner |да |нет |
|Purchases |да |нет |
|Leaderboards |да |да, одна таблица |
|LeaderboardsLoad |да |нет |
|Authorization |да |нет |
|Flags |да |нет |
|ServerTime |да, если `serverTime()` ответил |нет |
|Review, GameLabel |да |нет |
|PlatformMute |нет |да |
`Platform.Supports(capability)` смотрит на модули активной конфигурации: например Purchases false, если модуль Unsupported, а ServerTime true только после ответа `serverTime()`.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class PlatformChecks : MonoBehaviour
    {
        SerializeField private GameObject _shopButton;
        SerializeField private GameObject _leaderboardButton;
        SerializeField private GameObject _touchControls;

        private void Start()
        {
            JTLSDK.WhenReady(OnReady);
        }

        private void OnReady()
        {
            _shopButton.SetActive(JTLSDK.Platform.Supports(Capability.Purchases));
            _leaderboardButton.SetActive(JTLSDK.Platform.Supports(Capability.LeaderboardsLoad));
            _touchControls.SetActive(JTLSDK.Device.IsMobile);
        }
    }
}
```
 **PlatformChecks.cs**Samples~/Examples Не проверяйте площадку через define-символы. Спрашивайте возможность: так код останется рабочим, когда появится новая площадка. 
## Устройство

Тип устройства игрока и курсор.

|API |Что делает |
|Device.Type, IsMobile |`Desktop`, `Mobile`, `Tablet` или `TV`; `IsMobile` true для Mobile и Tablet. Яндекс: `ysdk.deviceInfo.type`. YouTube: по user agent (ipad и tablet дают Tablet; mobile, android и iphone дают Mobile; иначе Desktop). Пока модуль Platform не готов, Desktop. |
|Device.CursorVisible, CursorLock |Замена `Cursor.visible` и `Cursor.lockState`. Значения возвращаются после системной паузы, которая показывает курсор. |
В редакторе устройство переключается в оверлее вкладки Game, в том числе вне Play Mode.

## Отзыв и ярлык

Просьба оценить игру и ярлык на рабочем столе. Есть только на Яндексе, на YouTube модули Unsupported.

|API |Что делает |
|Review.CanRequest Request(onResult) |При старте `feedback.canReview()`. `Request` вызывает `feedback.requestReview()`, результат `feedbackSent`. После запроса `CanRequest` становится false. |
|GameLabel.CanShow ShowDialog(onResult) |При старте `shortcut.canShowPrompt()`. `ShowDialog` вызывает `shortcut.showPrompt()`, true если `outcome` равен `accepted`. После показа `CanShow` становится false. |
Если `CanRequest` или `CanShow` false, колбэк сразу получает false.

```csharp
using UnityEngine;

namespace JTLStudio.SDK.Samples.Examples
{
    public class ReviewAndGameLabel : MonoBehaviour
    {
        public void OnThirdLevelCompleted()
        {
            if (JTLSDK.Review.CanRequest)
            {
                JTLSDK.Review.Request(left => Debug.Log("Review left: " + left));
            }
        }

        public void OnAddToDesktopClicked()
        {
            if (JTLSDK.GameLabel.CanShow)
            {
                JTLSDK.GameLabel.ShowDialog(added => Debug.Log("Game label added: " + added));
            }
        }
    }
}
```
 **ReviewAndGameLabel.cs**Samples~/Examples 
## Ссылки

Переход на страницу разработчика, на другую свою игру или на любой адрес. Есть только на Яндексе, на YouTube модуль Unsupported.

Домен площадки приходит при инициализации (`environment.i18n.tld`): у одной и той же игры это `ru`, `com`, `com.tr` и так далее. Поэтому ссылки на Яндекс собираются из домена игрока, а не зашиваются в код. Имя разработчика задаётся в конфигурации, в поле Developer name провайдера ссылок.

|API |Что делает |
|Links.Domain |Домен площадки. Пустая строка, пока модуль не Ready. |
|Open(url) |Открывает адрес в новой вкладке: `window.open(url, "_blank")`. Пустой адрес бросает `ArgumentException`; если модуль не Ready, пишется предупреждение и ничего не открывается. |
|OpenOnPlatformDomain(url) |Подставляет домен вместо `{domain}` и открывает результат: `https://yandex.{domain}/games` станет `https://yandex.ru/games`. Если домена нет, адрес открывается как есть. |
|OpenDeveloperPage() |`https://yandex.<домен>/games/developer?name=<имя>`. Если Developer name пустой, пишется предупреждение и ничего не открывается. |
|OpenGamePage(gameId) |`https://yandex.<домен>/games/app/<gameId>`. Пустой id бросает `ArgumentException`. |
В редакторе домен равен `ru`, а ссылка открывается в системном браузере через `Application.OpenURL` и печатается в консоль. Поддержка проверяется как у остальных модулей: `JTLSDK.Platform.Supports(Capability.Links)`.

## Локализация текстов

Отдельный пакет `com.jtlstudio.sdk.localization`. Переводы статичных текстов лежат в таблице с ключами, а не в самих компонентах.

Ставится из окна SDK, раздел Package Manager, кнопкой Install, либо по git-ссылке `https://github.com/meepifiev/com.jtlstudio.sdk.localization.git`. Языки проекта, язык по умолчанию и язык старта берутся из настроек SDK, отдельного списка языков у пакета нет.

### Из чего состоит

|Что |Зачем |
|LocalizationTable |Ассет с ключами: на каждый ключ строка для каждого языка проекта. Таблиц может быть несколько, например по экранам. |
|Localized Text |Компонент на объект с `TMP_Text`: поля Table, Key, Translate text, Apply font, Font slot. Подставляет перевод при включении и при каждой смене языка. С обычным `UnityEngine.UI.Text` не работает. |
|LocalizationFonts |Ассет со слотами шрифтов: на слот и язык задаётся шрифт и поправка размера (`Size delta`), потому что кириллица и иероглифы редко живут в одном шрифте. |
|JTLSDKLocalization |Ассет настроек в `Resources/JTLSDK`: список таблиц, ссылка на шрифты и поведение при отсутствии перевода. |
### Какой перевод подставляется

Язык берётся из `JTLSDK.Language.Current`: служебный объект пакета следит за SDK и переносит язык в `Localization`. Пока SDK не создан, язык равен Default language из настроек SDK, поэтому сцена без запущенного SDK показывает тексты языка по умолчанию, а не ключи.

Поиск идёт по порядку: таблица, указанная в компоненте; остальные таблицы из настроек; тот же круг на языке по умолчанию. Если перевода нет нигде, поведение задаётся полем Missing translation: `ShowKey` покажет сам ключ, `ShowEmpty` пустую строку, `ShowMarker` ключ в решётках.

```csharp
using JTLStudio.SDK.Localization;

string title = Localization.Translate("menu.play");
bool found = Localization.TryTranslate("menu.play", out string text);

Localization.Changed += Redraw;   // язык сменился, перерисовать своё
```

### Окно JTL SDK › Localization

Вкладка **Table**: правка ключей и переводов, поиск сразу по ключу и по всем переводам ключа, Export CSV и Import CSV, кнопка Translate empty. Перевод заполняет только пустые строки, существующие не трогает, идёт пачками по 40 и отменяется. С ключом Cloud Translation API запросы уходят в него, без ключа в бесплатную точку Google; ключ хранится в EditorPrefs и в проект не попадает.

Вкладка **Scene**: проход по открытым сценам собирает все `TextMeshPro` и предлагает ключи. Пока не нажата кнопка, ничего не меняется: по нажатию ключи добавляются в выбранную таблицу, текущий текст кладётся в язык по умолчанию, а на объект вешается Localized Text.

Вкладка **Settings**: таблицы, шрифты и поведение при отсутствии перевода. У самого компонента есть кнопка, которая открывает окно на его ключе и подсвечивает строку.

## Скриншоты и ролики

Отдельный пакет `com.jtlstudio.sdk.capture`. Снимает кадры и видео сразу на всех языках активной конфигурации, за один заход и с одного момента игры.

Ставится из окна SDK, раздел Package Manager, либо по git-ссылке `https://github.com/meepifiev/com.jtlstudio.sdk.capture.git`. Пакет целиком editor-only: в сборку игры не попадает ничего.

### Как снимать

Окно `JTL SDK › Capture`. В блоке Capture галками выбирается, что снимать: Screenshots, Video или то и другое. Кнопка Start запускает съёмку и, если вы не в Play Mode, сама входит в него; та же кнопка становится Stop. Горячая клавиша из блока Scene делает то же самое.

Скриншот снимается по одному кадру на язык: время останавливается (`Time.timeScale = 0`), поэтому все языки показывают один и тот же момент. Серию изображений покадрово пакет не пишет.

Видео пишется встроенным `MediaEncoder` в MP4 (H.264) по файлу на язык, со звуком, если включено Record audio. Чтобы ролики совпадали покадрово, `Time.captureDeltaTime` делится на число языков. Режим Manual пишет, пока не нажмёшь Stop, режим Duration заданное число секунд. Галка Exit Play Mode after выводит редактор из Play Mode, когда файлы записаны.

### Что настраивается

|Поле |Что делает |
|Capture from |Game View вместе с интерфейсом или рендер конкретной камеры сцены. У камеры есть Include overlay UI: на время кадра Screen Space Overlay канвасы переводятся на неё и возвращаются обратно, поэтому интерфейс попадает и в съёмку с камеры. |
|Frame size |Разрешение из списка или Custom со своими шириной и высотой. Game View переключается в этот размер, то есть соотношение сторон настоящее, а не растянутое. Если подменить разрешение не вышло, кадр обрезается по центру, о чём говорит статус. |
|Languages |Все языки активной конфигурации или отмеченные вручную. |
|Output |Папка, кнопка Browse для выбора и Open, чтобы открыть её. Имена файлов вида `game_1080x1920_ru_0924_1230.png`. Сама папка после съёмки не открывается. |
|Scene |Слои, которые скрыть на время съёмки, и объекты по имени, например отладочный интерфейс. | Язык переключается через SDK. Если в сцене нет `JTLSDK.Create()`, а языков выбрано больше одного, съёмка не стартует и пишет причину: иначе получились бы одинаковые файлы с разными языками в имени. Свой способ переключения задаётся через `CaptureLanguages.Switch`. 
## Аналитика

Отдельный пакет `com.jtlstudio.sdk.analytics`. Произвольные события игры уходят целями в Яндекс Метрику.

Ставится из окна SDK, раздел Package Manager, либо по git-ссылке `https://github.com/meepifiev/com.jtlstudio.sdk.analytics.git`. Требует JTL SDK 1.2.0 или новее.

### Счётчик

Номер счётчика вводится в окне SDK: раздел Configurations, открыть конфигурацию, карточка Analytics, поле Yandex Metrica counter. Он лежит в конфигурации, потому что для разных площадок и сборок счётчик разный. Скрипт Метрики поднимается сам при старте игры, класть что-либо в сцену не нужно. Пустое поле означает, что цели не отправляются: об этом один раз пишется предупреждение в консоль.

### Как слать события

|API |Что делает |
|Analytics.Send(name) |Цель без параметров: `ym(counter, "reachGoal", name)`. |
|Analytics.Send(name, data) |Цель с параметрами: словарь уходит в Метрику объектом, значения строками. |
|Analytics.Send(analyticsEvent) |Событие-объект: у него вызывается `Report(reporter)`, и уже он решает, что отправить. |
|Analytics.Reporter |Подменяется своим `IAnalyticsReporter`, например в тестах, чтобы проверить события без сети. |
|Analytics.IsReady |true, если счётчик задан и Метрика инициализирована. |
Имя цели и её параметры удобно держать внутри класса события, а не разбрасывать строками по коду:

```csharp
using System.Collections.Generic;
using JTLStudio.SDK.Analytics;

public class LevelCompletedEvent : IAnalyticsEvent
{
    private readonly int _level;

    public LevelCompletedEvent(int level)
    {
        _level = level;
    }

    public void Report(IAnalyticsReporter reporter)
    {
        reporter.Send("level_complete", new Dictionary<string, string>
        {
            "level" = _level.ToString()
        });
    }
}

// в игре
Analytics.Send(new LevelCompletedEvent(7));
Analytics.Send("shop_opened");
```

Вне web-сборки цели никуда не уходят, а пишутся в консоль с префиксом `JTL SDK Analytics`, если уровень логов SDK равен «Всё». Так видно и имя цели, и её параметры.
 Состояние геймплея этот пакет не трогает. `GameReady`, старт и остановку геймплея площадка ждёт от `JTLSDK.GameEvents`, и они нужны даже без аналитики. 
## Возможности площадок

Модуль, которого нет на площадке, отвечает безопасно: `NotSupported`, значение по умолчанию или пустой список.

|Возможность |Yandex Games |YouTube Playables |
|Interstitial и rewarded |Да |Да |
|Баннер |Да |Нет |
|Покупки |Да, в YAN |Нет |
|Сохранения |Облако, до 200 KiB |Облако, до 3 MiB |
|Лидерборды |Несколько досок, таблица |Одна таблица, только счёт |
|Авторизация игрока |Да |Анонимно |
|Удалённые флаги |Да |Значения по умолчанию |
|Время сервера |Да |Время устройства |
|Отзыв и ярлык |Да |Нет |
|Ссылки |Да, домен площадки |Нет |
|Пауза от площадки |game_api_pause |onPause, обязательно |
|Звук, выключенный площадкой |Нет |Да |
|Сжатие сборки |Gzip или Brotli |Только Disabled |
## Для ИИ

Отдайте документацию ассистенту, чтобы он писал код под настоящий API.

Кнопка **Для ИИ** в шапке скачивает [llms.txt](https://meepifiev.github.io/com.jtlstudio.sdk/llms.txt): вся документация, правила для ассистента и справочник API одним файлом, как у крупных SDK. Там же можно скачать страницу в Markdown или скопировать готовый промпт.
