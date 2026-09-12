# Astra Blocklands — разработка и запуск

Это самостоятельная однопользовательская voxel-игра внутри существующего Unity-проекта. Ориентир задания — Minecraft: Java Edition 26.2, но проект не претендует на полное соответствие его механикам. Текстуры, модели, интерфейс и звуки созданы программно; исходники и игровые ресурсы Mojang не использовались. Проверенные возможности и ограничения перечислены в `FEATURE_MATRIX.md`.

## Как запустить

1. Откройте эту существующую папку в **Unity 6000.6.0f1**.
2. Откройте сцену `Assets/_Game/Generated/Scenes/Blocklands.unity` и нажмите **Play**. Сцена уже создана и добавлена в Build Settings.
3. Для игры без Editor скачайте готовый ZIP из `Play Builds`; отдельные гайды `RUN_WINDOWS_RU.md` и `RUN_MAC_RU.md` рассчитаны на зрителей без опыта Unity. Для локальной сборки Windows рядом с EXE должны оставаться Data, DLL и MonoBleedingEdge.

Настройка Inspector, материалов, префабов, управления или физики не требуется. При открытии другой сцены runtime bootstrap также создаст Game, если он отсутствует. Новый мир использует seed 260212 и начинает в Creative. Существующее сохранение восстанавливает свой режим. На стартовом экране можно выбрать **Fresh Survival start**: ресурсы очищаются, включаются обычные ограничения Survival. F4 открывает выбор режима; выбор Creative/Survival сохраняет накопленный инвентарь.

Исходный проект использовал URP; реализация сохраняет этот pipeline. Основные версии: Unity 6000.6.0f1 (f7f8ed4d1e24), Universal Render Pipeline 17.6.0, Input System 1.20.0, Test Framework 1.8.0. Для Windows используется 64-bit Mono release-сборка с .NET Standard API и `BuildOptions.None`. Рендер по умолчанию оконный 1600×900, runInBackground включён.

## Управление

| Действие | Управление |
|---|---|
| Движение и обзор | WASD и мышь |
| Прыжок | Space |
| Бег | Left Ctrl + движение вперёд |
| Красться; опускаться в полёте | Left Shift |
| Creative: включить/выключить полёт | Дважды Space |
| Подниматься в полёте или всплывать | Удерживать Space |
| Ломать блок; атаковать | Левая кнопка мыши |
| Использовать; поставить; открыть станцию; есть; взаимодействовать с мобом | Правая кнопка мыши |
| Поставить блок, игнорируя обычное взаимодействие со станцией | Shift + правая кнопка |
| Выбрать блок в Creative | Средняя кнопка |
| Слот панели |1–9 или колесо мыши |
| Инвентарь | E; если активен поиск, Esc закрывает окно |
| Выбросить один предмет | Q |
| Поменять основную и вторую руку | F |
| Натянуть/выстрелить из лука/арбалета | Удерживать/отпустить правую кнопку с соответствующим предметом |
| Блокировать щитом | Удерживать правую кнопку, щит в основной или второй руке |
| Открыть выбор Creative/Survival | F4 |
| Отладочная информация | F3 |
| Director: измерения, структуры, существа, время, дистанция | F8; игровые shortcuts доступны в Creative |
| Командная строка | T или /; Enter выполняет команду |
| Пауза/закрыть окно/освободить курсор | Esc |
| Снимок экрана | F2 |
| Сесть/выйти из лодки или вагонетки поблизости | R; WASD управляет движением |
| Оседланные животные и летающие ездовые мобы | Правая кнопка для взаимодействия; WASD, Space, Ctrl вниз; Shift слезть |
| Планирование на Elytra | Надеть в слот груди; в воздухе при падении удерживать Space; ракета в руке даёт импульс |

В слотах инвентаря: левая кнопка переносит/объединяет стопку, правая разделяет или кладёт один предмет, Shift-click быстро переносит. Creative-каталог содержит поиск и категории; щелчок по предмету даёт его для быстрого использования. Не все сложные сочетания drag/drop проходят полный набор UI edge-case проверок.

F8 позволяет быстро показать Nether/End и доступных мобов, включая Wither и Ender Dragon. Это дополнение к Creative-инвентарю; в Survival каталог и shortcuts отключены. В обычной игре пауза или потеря фокуса освобождает курсор.

## Команды

| Команда | Результат |
|---|---|
| `/gamemode creative`, `/gamemode survival` | Переключить режим |
| `/give diamond_pickaxe 1` | Получить предмет по ключу каталога |
| `/summon creeper`, `/summon ender_dragon` | Создать существо |
| `/time set day`, `/time set night`, `/time set 6000` | Время суток |
| `/weather clear`, `/weather rain` | Простая погода |
| `/tp 112 25 -76` | Телепортировать к XYZ с предварительной загрузкой соседних chunks |
| `/locate structure stronghold` | Показать координаты структуры |
| `/locate biome cherry_grove` | Найти биом и показать координаты |
| `/dimension Nether`, `/dimension End`, `/dimension Overworld` | Прямой переход для тестирования |
| `/difficulty peaceful`, `/difficulty normal`, `/difficulty 0`…`3` | Сложность |
| `/save` | Сохранить мир |
| `/kill` | Убить игрока; Creative сначала переключается в Survival |
| `/help` | Краткая справка |

Выдача предметов, summon, телепорты, погода/время и прямые измерения требуют Creative. Идентификаторы имеют формат `lowercase_snake_case`. Полные каталоги и рецепты экспортируются в `Assets/_Game/Generated/ITEMS_AND_RECIPES.md`.

## Сохранение

Используется `Application.persistentDataPath`. Для этой конфигурации Windows это обычно:

```text
%USERPROFILE%\AppData\LocalLow\Astra Original Worlds\Astra Blocklands\Worlds\benchmark\world.json
```

Сохраняются seed, текущее измерение/режим, позиция и обзор, инвентарь/броня/offhand, здоровье/еда/насыщение/XP, время, точка возрождения, контейнеры, изменения блоков всех трёх измерений и состояния мобов. Нетронутая геометрия восстанавливается из seed. Изменения Overworld/Nether/End независимы. Запись через временный файл; предыдущий save копируется в `world.json.bak`, который используется для попытки восстановления повреждённого основного файла.

Автосохранение — каждые 60 секунд, также при переходах, выходе и ручном Save. Снаряды, транспорт, погода и часть временных состояний механизмов не восстанавливаются полностью. Выпадения предметов ограничены по количеству; текущие сохраняемые drops не обеспечивают полноценную симуляцию удалённых измерений.

F2 сохраняет PNG в `Application.persistentDataPath/Screenshots`. Для отдельного benchmark-save можно запустить exe с `-astraSavePath <полный_путь_к_JSON>`. Перед ручной заменой/переносом своего мира сохраните его копию. Обновление процедурной генерации меняет нетронутые chunks при сохранении прежних записанных block edits.

## Архитектура и загрузка

| Каталог/модуль | Назначение |
|---|---|
| `Core/Game.cs` | Runtime bootstrap, единый игровой цикл, режимы, состояние, переходы и JSON save |
| `World/VoxelWorld.cs`, `World/TerrainGenerator.cs`, `World/WorldNoise.cs` | Chunk storage/streaming, seed, трёхмерные пещеры/руды, изменения блоков и safe spawn |
| `Voxels/VoxelMesher.cs` | Culled quad meshes, atlas UV, формы, прозрачная геометрия, solid-only MeshCollider, локальное освещение |
| `Biomes/BiomeRegistry.cs` | 29 surface + 4 underground + 5 Nether и End definitions |
| `Structures/StructureGenerator.cs` | Фиксированные кодовые шаблоны поселения, stronghold, шахты и сооружений измерений |
| `Portals/WorldPortals.cs` | Проверка обсидиановых рамок, заполнение/разрушение порталов, End eyes, безопасные платформы |
| `Blocks/Catalog.cs` | Стабильные block/item IDs, свойства, семейства и 705 рецептов |
| `Rendering/VisualAssets.cs`, `Rendering/PixelVoxel.shader` | Оригинальные 16×16 texture tiles, atlas, icons, extruded 3D items, UI assets, lightweight URP shader |
| `Player/PlayerController.cs` | CharacterController, mouse/keyboard, добыча/использование, бой, экипировка и survival vitals |
| `Inventory/Inventory.cs` | Стопки, инвентарь, shaped/shapeless matching и ingredient tags |
| `UI/GameUI.cs` | Масштабируемый IMGUI pixel-HUD, каталоги/станции, drag/split, pause/mode/director/console |
| `WorldSystems/WorldSimulation.cs` | Bounded fluids, crops/saplings, redstone/pistons, smelting, interactions, TNT and vehicles |
| `Mobs/MobDefinitions.cs`, `MobSystem.cs`, `MobEntity.cs`, `MobRig.cs` | 90 definitions, articulated rigs, общий scheduler AI/animations/projectiles/loot, boss logic, dimension snapshots |
| `Audio/Atmosphere.cs` | Сутки/туман/небо/дождь, оригинальный synthesis audio, pixel bursts/trails |
| `Editor/Automation.cs`, `Editor/MobAssetExporter.cs` | Экспорт ресурсов/сцены, проверки и Windows build |
| `Tests/Editor`, `Tests/RuntimeValidation.cs`, `Tests/MobGameplayValidation.cs` | Реальные Editor assertions и автоматические standalone сценарии |

`Game.Awake` готовит registry/art/UI. `Game.Start` читает save, создаёт VoxelWorld, находит старт, синхронно строит окрестные collision chunks, создаёт игрока, мобов, world simulation и атмосферу. Остальные системы обновляются из одного игрового scheduler, а не отдельным Update на каждом блоке. Текстуры/модели при необходимости воспроизводятся в runtime, поэтому не требуется вручную соединять экспортированные assets.

Chunk занимает 16×16 блоков. Диапазон Y [-32,160), высота 192, уровень моря 48. Terrain представлен `ushort[]`, не тысячами GameObjects. Separate opaque/fluid meshes; у воды/лавы/портала отсутствует solid collision. Генерация детерминирована и не зависит от порядка посещения. Один новый chunk и до двух dirty-mesh builds выполняются за Tick. Дальность по умолчанию 5 chunks, UI позволяет 2–10. Число мобов/снарядов ограничено.

`EnsureAround` синхронно готовит меши/коллизии для телепорта; `FindSpawn` сам по себе гарантирует только данные и место, а вызывающий телепорт обязан затем вызвать `EnsureAround`. `BlockChanged` связывает voxel edits с симуляцией. `ExplodedTNT` даёт корректные цепные детонации без автоматического взрыва обычной добычи TNT.

## Измерения, ориентиры и прогрессия

Overworld использует климатические шумы, горы/берега/реки, пещеры и руды. Для повторяемой демонстрации все 29 surface biomes дополнительно гарантированы в дальних провинциях X640…1540/Z-450…270. Это целенаправленная демонстрационная схема, не алгоритм Java. Вокруг старта расположен плавный луг/лес радиусом 190 блоков с постепенным переходом к дальним высотам. Повторный видимый запуск подтвердил зелёную долину и деревню без прежнего ледяного горного обода.

| Структура/биом | Примерные координаты |
|---|---|
| Village |28,66,28 |
| Stronghold portal room |112,25,-76; центр End frame ring112,24,-80 |
| Ruined portal |48,поверхность+2,-24; рамку нужно починить |
| Mineshaft |-64,17,-48 |
| Desert pyramid |256,поверхность+2,192 |
| Pillager outpost |-224,поверхность+2,-160 |
| Lush cave / Dripstone cave |112,19,80 / -112,19,80 |
| Sulfur cave / Deep Dark |176,19,80 / -176,-9,80 |
| Nether fortress / Blaze spawner |72,57,20 /72,56,-10 |
| Bastion |-96,51,56 |
| End arrival feet |70.5,58.08,0.5 на обсидиановой платформе |
| End exit portal center |0,57,0; центральная колонна мешает прямому телепорту поверх центра |
| End gateway center |52,62,0; для осмотра встаньте сбоку |
| End City / ship chest |320,68,0 /344,91,10 |

Nether: обсидиановая рамка минимум 4×5 снаружи и 2×3 внутри, corners optional, правой кнопкой flint-and-steel по рамке. Присутствуют обе ориентации, dwell и примерно 8:1 X/Z. Destination portal ищется в пределах 128 горизонтальных blocks или создаётся с платформой. При удалении edge-obsidian поверхность гаснет. Имеются пять Nether biomes, лава, кварц/золото/ancient debris, fortress/bastion и мобы. Вода испаряется; кровати взрываются.

End: Ender Pearls + Blaze Powder → Eyes of Ender. Использование Eye показывает направление/координаты stronghold; вставьте недостающие Eyes в 12 frames. В исходном stronghold уже установлены 2 Eyes. Полная рамка создаёт 3×3 portal. В End есть десять pillars/crystals, dragon, exit fountain и gateway. Повторные runtime-проверки подтвердили урон дракону, лечение от кристалла, прекращение лечения после разрушения кристалла и callback победы. Полный ручной путь Survival до победы и дальнейшего исследования не пройден; итог проверки: 66 runtime PASS / 0 FAIL и 4 separate-process reload PASS / 0 FAIL; сводка опубликована в `README.md`.

## Editor-автоматизация и проверки

Меню **Tools → Astra Minecraft**:

- **Prepare Project and Validate**: создать/переэкспортировать art, mob prefabs, launch scene и настройки, затем выполнить проверки.
- **Run Validation**: проверить catalog/recipes/inventory и world/portals/collisions без запуска обычной игры.
- **Build Windows Player**: проверить проект и собрать `Builds/Windows/AstraBlocklands.exe`.
- **Rebuild Generated Assets**: переэкспортировать original atlas, UI/icons и equipment.
- **Rebuild Mob Rigs**: экспортировать 90 generated mob rigs.

Основная batch-точка: `Astra.Editor.Automation.Batch` — Prepare, Validate, BuildWindows и выход. Для повторной сборки без длительного повторного экспорта: `-executeMethod Astra.Editor.Automation.BuildWindows -quit`. Используйте установленный executable `C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe`, указывая `-projectPath` на этот проект, `-batchmode` и отдельный `-logFile`. Не запускайте второй Editor на той же папке одновременно с уже открытым.

Editor validation использует действительные Unity API и Physics.Raycast. World-тесты проверяют три seeds, порядок генерации, negative coordinates, 29 + 5 biomes, X/Z Nether-рамки, неполные рамки, разрушение портала, 12 Eyes, spawn/collision/fluid noncollision, roundtrip edits и safe platforms. Проверки вызываются через статические методы Editor. Отдельных полноценных наборов NUnit EditMode/PlayMode нет.

Standalone automation: `-astraSmoke` или `-astraVisual`, `-astraOutputPath <папка_отчёта>`, `-astraSavePath <отдельный_test_save.json>`. Сценарий запускается автоматически после загрузки; пишет PNG/runtime-validation.txt и выходит с кодом 2 при FAIL. С тестовыми flags звук приглушён. Hidden Windows player дал чёрные ScreenCapture PNG; для настоящей визуальной QA использован видимый игровой запуск. Нельзя считать чёрный screenshot доказательством корректного рендера.

Локальная автоматизация пишет результаты в `.astra-run`, но эта папка исключена из публичного репозитория, поскольку содержит машинные пути и тестовые сохранения. Проверенная сводка опубликована в `README.md`. Автоматические проверки механик и визуальная оценка — разные источники доказательств.

## Честные отличия и ограничения

Это широкая recreation, а не точный Minecraft port. Декоративные блоки и внутренние state variants включены в 911/1249 catalog counts. Из 90 entity definitions 89 — существа, одна — End Crystal; большая часть общего roster использует переиспользуемые rig/AI archetypes. У многих species отсутствует полный специализированный цикл поведения.

Генерация имеет уменьшенный вертикальный диапазон, fixed landmarks, упрощённые biome edges/lighting, culled quad meshing без Jobs/Burst/greedy и возможные main-thread streaming spikes. Форма/направление stairs/doors/fences упрощены. Повторные видимые кадры подтвердили исправленный стартовый луг/лес и безопасный наземный вход в Nether; это не означает визуальной проверки всех биомов.

Fluids имеют короткое ограниченное распространение; redstone — базовую цепь сигналов, лампы и поршни фиксированного направления, двигающие один блок. Нет точных repeater timings, comparator/observer networks, полной логики hopper, полноценного маршрутизации rails. Стадии роста/hydration, brewing, enchantment tables и smithing progression упрощены. Bed — slab approximation. Loom/signtext/music workstations, fishing, опадение листвы, окисление меди со временем, расширенная погода, полные рейды/экология, полная видимая броня игрока от третьего лица отсутствуют. Список предметов сам по себе не обещает эти механики.

Броня/щит, spear, Elytra и vehicles имеют реальные упрощённые handlers; не заявляется точное Java балансовое/физическое поведение. Звук синтезирован и общий для ряда действий. VFX и animations переиспользуют процедурные primitives/meshes; полного visual audit каждой отдельной разновидности нет. Полный маршрут Survival от пустого инвентаря до победы в End не был полностью пройден человеком.

## Публичная документация

`README.md` содержит быстрый запуск и итог проверок; `FEATURE_MATRIX.md` — конкретные статусы и ограничения; `PUBLICATION_SECURITY.md` — перечень удалённых локальных данных. Внутренние логи, test saves и token/session telemetry не публикуются.
