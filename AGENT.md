# AGENT.md

## Назначение

Этот файл — основной источник проектных правил для агента при работе с Unity-проектом `The Lord of the Bow`. Агент сверяется с ним перед любыми изменениями кода, ассетов, архитектуры, зависимостей и git-состояния.

Разделение документов:

- `AGENT.md` — правила проекта: архитектура, технологии, безопасность изменений.
- `CODE_STYLE.md` — стиль кода C#/Unity: naming, layout, локальные conventions.
- `GRILL_ME.md` — режим критического мышления агента.
- `JTLSDK.md` — документация JTL SDK (платформенный слой).
- `docs/Addressables.md` — настройка и группы Addressables.

Если правило из этого файла конфликтует с прямой задачей пользователя, агент обязан остановиться и уточнить намерение пользователя. Молчаливо обходить правила нельзя.

## Существующий код

Правила написаны после того, как большая часть кода уже была. Старый код им соответствует не везде: XML-комментарии, статические классы (`Saves`, `Loc`, `SdkBootstrap`), `if` в одну строку, `!flag`, `FindObjectOfType` в `GameLifetimeScope`, тексты через `Loc.Lang switch` в коде.

- Новый код пишется по правилам сразу.
- Изменяемый метод или класс приводится к правилам в пределах задачи.
- Массовый рефакторинг старого кода «заодно» не делать: только по прямому запросу.

## Источник геймдизайна

Дизайн не выдумывается на ходу. Источник механик — текущее поведение игры, конфиги в `Assets/Game/Configs` и прямые указания пользователя в чате. Отдельного GDD в проекте нет; если он появится, он ляжет в `docs/` и станет основным источником.

Игра оригинальная: чужие игры не копируются и не берутся за референс «один в один».

Жанр: экшен-рогалик со стрелком-лучником. Кампания из уровней (`LevelCatalog`, `LevelConfig`), волны врагов (`WaveSystem`, `EnemySpawner`), опыт и выбор улучшений по карточкам (`Experience`, `UpgradeChoicePanel`, `Upgrades`), монеты, магазин косметики (скины, шапки, снаряды), rewarded-награды, лидерборд.

Если нужной фичи нет ни в коде, ни в указаниях, агент не действует по догадкам: останавливается и просит уточнить дизайн. Разрешено и без этого: поддержка проектных файлов (`AGENT.md`, `CODE_STYLE.md`, `GRILL_ME.md`), настройка проекта и стека, инфраструктурные и организационные задачи по прямому запросу.

## Текущий проект

- Unity Editor: `2022.3.62f2` (LTS).
- Целевая платформа: `WebGL`, активная площадка — YouTube Playables через **JTL SDK** (раньше был Yandex Games через PluginYG2). Основной UX — mobile-first, управление джойстиком (Joystick Pack, `DynamicJoystick`).
- Render pipeline: URP 14 (`com.unity.render-pipelines.universal` 14.0.12), FlatKit, TransitionsPlus.
- Основная папка пользовательского проекта: `Assets/Game/`.
- Сцены в сборке: `Boot`, `Level_Tutorial`, `Level_Dust`, `Level_City` (`Assets/Game/Scenes`).
- Сторонний код и ассеты (JTL SDK, плагины, паки) не смешивать со своим кодом в `Assets/Game`.

## Работа с Unity через MCP

В проекте стоит пакет MCP for Unity (`com.coplaydev.unity-mcp`, локально `Packages/com.coplaydev.unity-mcp`); через него агент управляет живым редактором. Blender — через `blender-mcp` (`.mcp.json`).

Правила:

- изменения сцен, GameObject, компонентов, префабов и ассетов делать через живой редактор, а не ручной правкой YAML, когда редактор подключён;
- после создания или изменения скриптов проверять компиляцию (консоль редактора) до использования новых типов;
- пути указывать относительно `Assets/` с прямыми слэшами;
- временные editor-скрипты (разовые генераторы, дампы) удалять после использования;
- папочная структура и git-ограничения действуют и при работе через MCP.

## Git и безопасность изменений

- Агент не делает `git commit` и `git push` без прямого запроса пользователя.
- Формат коммитов (когда пользователь просит закоммитить):
  - сообщение лаконичное, по сути, на русском языке;
  - одна строка-заголовок, без тела и описания;
  - без приписок об авторстве (никаких `Co-Authored-By`, `Generated with` и подобных).
- Агент не делает `git reset --hard`, `git checkout --`, массовые удаления или откаты без прямого запроса пользователя.
- Агент не правит чужие несвязанные изменения.
- Если worktree грязный, агент работает только с файлами задачи и сообщает о важных конфликтах.
- Перед изменениями, затрагивающими архитектуру, зависимости, build settings или структуру папок, агент сначала объясняет, что собирается менять.
- Git LFS в проекте не настроен: бинарники (`.png`, `.fbx`, `.wav`, `.pdf`) лежат в обычном git. Крупные бинарные ассеты не добавлять без согласования с пользователем; переход на LFS — отдельное решение.
- Сборки (`BildLOB`, `ServerData`), `*.csproj`, `*.sln`, логи и скриншоты в корне в git не попадают.

## Папочная архитектура

Весь пользовательский код и пользовательские ассеты лежат внутри `Assets/Game/`. Всё остальное под `Assets/` — импортированные пакеты и плагины (`Layer Lab`, `FlatKit`, `Epic Toon FX`, `PolygonWesternFrontier`, `Joystick Pack`, `Hyper_Casual_UI`, `TransitionsPlus`, `Plugins` и т.д.).

```text
Assets/Game/
  Scripts/
    <Фича>/        Audio, Characters, Levels, Shop, Upgrades, Wave, UI, Save, Sdk, ...
    DI/            LifetimeScope-ы
    Editor/        editor-инструменты
  Configs/
  Scenes/
  Prefabs/
  Art/  Models/  Materials/  Animations/  Fonts/  Sounds/
  Localization/
  Tests/
```

- Код раскладывается по папкам фич. Новая фича — новая папка в `Scripts`, пустые папки заранее не создаются.
- Asmdef у runtime-кода нет (кроме `AIAssetPipeline` в editor и тестах): весь runtime в `Assembly-CSharp`. Разбиение на сборки — отдельное решение пользователя.
- Сторонний пак не правится на месте. Если его ассет нужно изменить, копия кладётся в `Assets/Game`.

## Namespace

Namespace повторяет путь папки внутри `Assets/` (PascalCase, точка-разделитель):

```csharp
namespace Game.Scripts.Levels
namespace Game.Scripts.Characters.Player
namespace Game.Scripts.UI.Shop
namespace Game.Scripts.Editor
```

Исключение уже есть: `Assets/Game/Scripts/Addressables` использует `Game.Scripts.AddressablesContent`, чтобы не конфликтовать с `UnityEngine.AddressableAssets.Addressables`.

## Логические слои

Отдельных сборок нет, но зависимости всё равно держатся направленными:

- `DI` — composition roots, только wiring, без бизнес-логики.
- Контракты сервисов (`I*Service`) и чистые модели/правила (`CampaignRules`, `SaveData`) не знают о `MonoBehaviour`, UI и JTL SDK.
- Реализации платформы (сохранения, реклама, покупки, лидерборд, язык) — адаптеры над JTL SDK за интерфейсами.
- Gameplay (`Characters`, `Wave`, `Spawners`, `Upgrades`) не обращается к UI напрямую: через сервисы и события.
- UI (`Scripts/UI`, панели, HUD) отображает состояние и не является источником истины.

## Платформенный слой: держим урезанным

Из JTL SDK подключается только тот минимум, который реально нужен проекту. Сейчас используются:

- создание SDK до первой сцены (`Scripts/Sdk/SdkBootstrap`, статический: `RuntimeInitializeOnLoadMethod`);
- сохранения (`Saves` поверх `JTLSDK.Data`, ключи `campaign` и `profile`);
- язык (`Loc`, `JtlLanguageService` за `ILanguageService`; список языков берётся из `JTLSDK.Language.Supported`);
- время и пауза (`IGameTimeService` → `JtlGameTimeService`: `JTLSDK.Time.Scale`, `JTLSDK.Audio.Paused`). Прямых записей в `Time.timeScale` и `AudioListener` в проекте нет и быть не должно;
- игровые события (`IGameplayEvents` → `JtlGameplayEvents`): `GameReady` с первого интерактивного экрана (`TapToStartZone`), `GameplayStarted` в `GameStateService.StartGame` и при снятии паузы, `GameplayStopped` при любой паузе (`PauseService`), включая меню, выбор прокачки, победу и поражение;
- rewarded-реклама (`JtlRewardedAdsService` за `IRewardedAdsService`, учитывает `JTLSDK.Ads.IsShowing`);
- лидерборд (`LeaderboardService` → `ILeaderboardGateway` → `JtlLeaderboardGateway`, отправка только при `Capability.Leaderboards`).

Контракты лежат в папках фич (`StateServices`, `Save`, `Reward`), адаптеры — в `Scripts/Sdk`. `using JTLStudio.SDK` допустим только в `Scripts/Sdk`, `Save/Saves`, `Save/SaveData`, `Reward/JtlRewardedAdsService` и `Localization/Loc`.

Покупок за реальные деньги в игре нет: всё продаётся за монеты (`ShopService` → `CosmeticInventoryService.TryBuyWithCoins`). Interstitial не подключён. Новые возможности SDK добавлять точечно, когда до фичи дойдёт дело: интерфейсом и адаптером. Не копировать платформенные сервисы «про запас».

## Технологии проекта

Этот раздел расширяется пользователем при добавлении новой технологии. Если агент видит в коде технологию, которой нет в списке, он обязан спросить пользователя, нужно ли внести её сюда.

### JTL SDK

- Пакет `com.jtlstudio.sdk` `v1.7.2`, git-ссылка в `Packages/manifest.json`. Документация — `JTLSDK.md`; не угадывать сигнатуры API.
- Конфигурация `Assets/Settings/JTLSDK/Configurations/YouTube_Playables` (активная, define `JTLSDK_YOUTUBE_PLAYABLES`). WebGL-шаблон — `Assets/WebGLTemplates/JTLSDK`, настройки — `Assets/Resources/JTLSDK`. Переключение площадки — через окно `JTL SDK › Toolkit`, не вручную.
- Пресет площадки применяется только когда активная платформа редактора — WebGL. После смены площадки проверять compression format и define.
- Все обращения к JTL SDK изолировать в адаптерах за интерфейсами, а не размазывать по UI и gameplay-классам.
- На YouTube: сжатие сборки Disabled, Managed Stripping High, пауза приходит только от площадки (`onPause`), покупок, авторизации и флагов нет, лидерборд — одна таблица, сейв только в облаке площадки. Код спрашивает возможность (`JTLSDK.Platform.Supports`, `IsSupported`), а не проверяет площадку через define.
- Скины стоят: Elf 0, Elf Maiden 25, Knight, Wizard, Dwarf по 110, Ninja (`skin_stub_01`) и Valkyrie по 250. Id товаров не менять: по ним хранятся покупки в сейве.
- `Time.timeScale`, `AudioListener` и курсор принадлежат SDK: игра меняет их только через `JTLSDK.Time.Scale`, `JTLSDK.Audio`, `JTLSDK.Device`.
- Managed Stripping High вырезает конструкторы, которые VContainer вызывает через рефлексию, и игра не стартует. `Assets/link.xml` сохраняет целиком `Assembly-CSharp` и `VContainer`; новую runtime-сборку проекта (asmdef) добавлять туда же.
- Лимиты YouTube: файл меньше 30 MiB, стартовая загрузка до `gameReady` меньше 30 MiB, загрузка до 5 секунд, не больше 8000 файлов.
- Тестовое сохранение в редакторе — PlayerPrefs, ключ `JTLSDK.Data`.

### VContainer

- `jp.hadashikick.vcontainer` `1.17.0`. Документация: `https://vcontainer.hadashikick.jp/`.
- Scopes: `RootLifetimeScope` (через `Assets/Settings/VContainerSettings.asset`) — сцены, конфиги, уровни, аудио, язык, магазин, сохранения; `BootLifetimeScope` — точка входа `Bootstrapper` в `Boot.unity`; `GameLifetimeScope` — сцена уровня: волны, игрок, спавнеры, эффекты, панели, награды, состояние игры.
- Зависимости регистрируются в `LifetimeScope`, а не создаются вручную внутри классов.
- Новый файл `*LifetimeScope.cs`, созданный вне редактора, VContainer при первом импорте может перезаписать пустым шаблоном: создавать через редактор или сразу после импорта проверить содержимое.

### Zenject

- В `.csproj` и `.sln` остались проекты Zenject, но в коде он не используется. Не использовать; DI только через VContainer.

### UniTask

- Основной async-инструмент: загрузки, ожидания, таймеры, SDK orchestration (`Assets/Plugins/UniTask`).
- Не смешивать без причины `Coroutine`, `async Task`, `Invoke` и `UniTask` в одном флоу.
- Для отмены использовать `CancellationToken`, особенно при уничтожении scope/view.

### UniRx

- `com.neuecc.unirx` используется точечно (реактивные свойства и подписки). Новые подписки освобождать (`AddTo`, `Dispose`). Не тянуть UniRx туда, где хватает C# event.

### DOTween

- Анимации UI и эффектов (`Assets/Plugins/Demigiant`). Твины привязывать к объекту (`SetLink`) или убивать при уничтожении, чтобы не было утечек между сценами.

### Addressables

- `com.unity.addressables` `1.22.3`, удалённый контент на Yandex Object Storage. Группы и настройка — `docs/Addressables.md`, меню `Game › Addressables`.
- Загрузка контента только через `IAddressablesContentService`; загруженное освобождать.
- Лимит YouTube на число файлов и размер стартовой загрузки учитывать при добавлении групп.

### URP, FlatKit, TransitionsPlus

- URP 14. FlatKit — мультяшные шейдеры и туман, TransitionsPlus — переходы между сценами (`TransitionProfile`).
- Лёгкость сборки приоритетнее эффектов: тени, полноэкранные проходы и лишние варианты шейдеров минимальны.

### UI-пак Layer Lab GUI Pro SuperCasual

- Лежит в `Assets/Layer Lab/GUI Pro-SuperCasual` (импортирован целиком, около 170 МБ, 6000+ файлов). Весь игровой UI собран из его спрайтов (`ResourcesData/Sprites/Components` и `Demo`).
- Пак не правится на месте. Наши префабы ссылаются на спрайты пака; префабы пака целиком в игру не вставляются.
- Демо-сцены, превью и неиспользуемые спрайты пака раздувают репозиторий; WebGL-сборка берёт только то, на что есть ссылки.
- Старые паки UI (`Hyper_Casual_UI`, `Game/Art/UI/KenneyRpg`, `Game/Art/UI/ElvenForge`) больше не используются в UI-префабах; новый UI делать только на GUI Pro SuperCasual.

### Устройство UI

- Весь UI уровня — один префаб `Assets/Game/Prefabs/UI/LevelHud.prefab`, его экземпляр стоит в `Level_Tutorial`, `Level_Dust` и `Level_City`. Править UI в префабе, а не в сцене. Внутри:
  - `Canvas`: HUD (полоса опыта `PlayerLVL`, волна и враги `WaveUI`, индикаторы выстрела `ShootIndicators`, джойстик), окна победы и поражения, выбор прокачки `UpgradePanel/UpgradeChoicePanel`;
  - `StartMenuCanvas`: экран «Нажми, чтобы играть» (`TapToStartZone`) и надпись уровня без подложки;
  - вложенные префабы `PauseUI.prefab` (пауза и настройки звука) и `ShopUI.prefab` (монеты, кнопки магазина и языка, окно магазина);
  - `Upgrade` (`UpgradeChoicePanel`) и `Level` (`LevelPanels`, `LeaderboardService`).
- У экземпляра в сцене override только у ссылок `TapToStartZone` (камеры, спавнер) и `WaveUI._waveSystem`: это объекты сцены. Других override у `LevelHud` в сценах быть не должно.
- Выбор прокачки: контейнер `Cards` с `VerticalLayoutGroup`, карточка `UpgradeCard.prefab` — горизонтальная строка 940×250: иконка в рамке слева, название и описание справа, нажимается вся строка. Цвет карточки (`UpgradeCard.CardColor`) красит рамку иконки (`UpgradeCardUI._cardBackground`). Иконки прокачки и иконки скинов не менять.
- Окна (пауза, магазин, победа, поражение, выбор прокачки) затемняют фон собственным `Dim`. Панели победы, поражения и паузы держат `CanvasGroup` для `UIPanelAnimator`.
- Спрайты, которые задаёт код: вкладки магазина (`ShopPanel._tabSelectedSprite/_tabIdleSprite`), заглушки карточек магазина (`ShopItemView._*Placeholder`), иконки звука и музыки (`AudioSettingsUI._*OnSprite/_*OffSprite`). Цвет полоски здоровья задаёт `HealthBar._healthGradient`, заполнение перезарядки — `ShootView` через `fillAmount`.
- Canvas Scaler у всех экранных canvas: 1080×1920, match по ширине 0.
- Порядок canvas: HUD уровня 0, пауза (`PauseUI`) 1000, магазин (`ShopUI`) 1100. Кнопка паузы синяя круглая, как кнопки магазина и языка, видна всё время игры; в `ShopPanel._hideWhileOpen` её не добавлять: этот список прячется и при старте забега.
- Плашки волны и врагов (`WaveUI`) показывают только текст из кода (он уже на нужном языке), статичных подписей «Wave:»/«Enemies:» нет.

### TextMeshPro

- Весь игровой UI-текст через TMP. Стандартный Unity Font для релизного UI не использовать.
- Шрифты должны поддерживать кириллицу и латиницу (`Assets/Game/Fonts`). Символ, которого нет в атласе, рисуется квадратом: перед новым символом проверять атлас.
- Шрифт UI — `Kabel Ult BT Cyrillic Ultra SDF`. Светлый текст на кнопках, лентах и поверх мира — материал `Kabel Ult BT Cyrillic Ultra SDF Outline` (тёмная обводка и тень), описания на тёмных панелях — материал шрифта по умолчанию. Шрифты пака Layer Lab (Cairo, Sen) кириллицы не содержат, в UI их не использовать.

### Локализация

- Языки игры: только русский (по умолчанию) и английский. Они заданы в `Resources/JTLSDK/JTLSDKSettings` (`_supportedLanguages`) и в конфигурации `YouTube_Playables` (`_languages`); кнопка языка (`LanguageCycleButton`) перебирает `JTLSDK.Language.Supported`.
- Пакет `com.jtlstudio.sdk.localization` v1.1.0 (git-ссылка в `Packages/manifest.json`). Таблица `Assets/Game/Localization/GameTexts.asset` (RU и EN), список таблиц — `Assets/Resources/JTLSDK/JTLSDKLocalization.asset` (путь требует пакет). Правка текстов — окно `JTL SDK › Localization`.
- Статичная надпись получает компонент `LocalizedText` (таблица `GameTexts`, ключ, `Apply font` выключен: шрифт задаёт префаб). Ключи `snake_case`. Сейчас так переведены заголовки победы и поражения, кнопки окон, «Пропустить», экран старта и окно паузы.
- Тексты, которые собирает код (волна, карточки прокачки, магазин, переброс), пока переводятся через `Game.Localization.Loc` и `Loc.Lang switch`. Новые тексты из кода писать через `JTLStudio.SDK.Localization.Localization.Translate(key)`, а не через `switch`.
- Выбранный язык не сохраняется между запусками: при старте его выбирает площадка.

### ScriptableObject

- Authoring-time конфиги (`Assets/Game/Configs`): уровни, улучшения, магазин, награды, опыт.
- Не хранить в ScriptableObject runtime-состояние, которое должно сбрасываться или синхронизироваться.

## VContainer: Root LifetimeScope и обычный LifetimeScope

Обычный `LifetimeScope`:

- живёт в сцене или prefab scope, создаёт свой container, может иметь parent;
- подходит для конкретной сцены, окна, gameplay-сессии;
- уничтожается вместе со scope, после чего scoped-зависимости освобождаются.

Root LifetimeScope:

- задаётся через `VContainerSettings`, создаётся как prefab root scope;
- становится родителем для всех `LifetimeScope`;
- используется для сервисов, живущих между сценами;
- не должен превращаться в свалку глобальных manager-классов.

В root можно класть: scene loading, platform service (JTL SDK facade), audio service, global config service, analytics facade, persistent save facade, кошелёк и инвентарь косметики.

В scene/level scope нужно класть: флоу уровня, состояние уровня, presenters экранов, временные подписки.

Правило: если зависимость нужна только на уровне, она не должна жить в root.

## Что регистрировать в DI, а что создавать руками

Правило одной фразой: **в DI — то, что пересекает границу владельца** (шарится, живёт дольше, подменяется); **руками (`new`) — то, что целиком внутри одного владельца**.

В контейнер (DI):

- границы и контракты (интерфейсы со сменной реализацией): JTL-адаптеры, `IAudioService`, `ISceneLoader`;
- объект шарится многими потребителями или живёт дольше одного владельца (реестры, кошелёк, конфиги-ассеты);
- точки входа с жизненным циклом (`IStartable`/`IDisposable`);
- узел, который удобнее собрать графом.

Руками (`new`):

- внутренний помощник одного владельца;
- короткоживущее состояние/value: контексты, DTO, временные списки;
- чистая stateless-логика и стратегии, которые владелец сам обходит;
- нет жизненного цикла, нет `Dispose`, нет шеринга.

## DI-правила

- MonoBehaviour, который является зависимостью, регистрируется в scope: `RegisterComponent` (ссылка на поле scope) или `RegisterComponentInHierarchy`.
- MonoBehaviour, который не является зависимостью, но сам нуждается в сервисах, получает их через `[Inject]`-метод и автоинъекцию (`autoInjectGameObjects`).
- MonoBehaviour получает зависимости только методом `[Inject] public void Construct(...)`.
- В scope не пишем фабрики выбора реализаций через `IObjectResolver` (`Register<T>(resolver => ...)`): выбор делает отдельный компонент.
- Компонент, создаваемый в рантайме, создаётся через фабрику с `IObjectResolver.Instantiate` (`IObjectFactory`), а не `Object.Instantiate`.
- Constructor injection для plain C# классов; MonoBehaviour — view/adapter, а не место бизнес-логики.
- `FindObjectOfType`, `GameObject.Find`, статические singleton-ы и service locator — не стандартный путь.
- `Lifetime.Singleton` — только для реально глобальных сервисов; `Lifetime.Scoped` — для сцены, уровня, окна; `Lifetime.Transient` — для лёгких stateless объектов.
- Регистрации держать рядом с owning scope.

## Unity-правила

- Один prefab/scene не должен знать о лишних внутренних деталях других сцен.
- UI state не является источником истины для gameplay state.
- Serialized поля — только для ссылок на view, prefab, config, visual assets.
- Runtime state хранится в моделях/сервисах, а не в public полях MonoBehaviour.
- `Update` использовать только там, где нужен frame-based input/rendering.
- Для async lifecycle учитывать уничтожение объекта/scope.
- Врагов, снаряды и эффекты брать из пулов (`ObjectPool`, `EffectsPool`), а не создавать и уничтожать каждый раз.

## JTL SDK / WebGL

- Все platform calls идут через адаптер поверх JTL SDK.
- Сохранения, локализация, определение площадки — только через модули SDK, не через прямые JS-вызовы.
- Всё, что лежит в `Resources`, попадает в сборку, даже если не используется: не складывать туда лишнее.

## Работа с новыми технологиями

Перед добавлением новой технологии агент должен:

- проверить, есть ли она в разделе «Технологии проекта»;
- объяснить, зачем она нужна, и назвать альтернативу без новой зависимости;
- спросить пользователя, добавляем ли её в список;
- после подтверждения обновить этот документ.

## Перед финальным ответом

Агент должен:

- сказать, какие файлы были изменены и какие проверки выполнены;
- явно отметить, если проверки не запускались;
- не утверждать, что всё протестировано, если это не так;
- не предлагать commit, если пользователь не просил.
