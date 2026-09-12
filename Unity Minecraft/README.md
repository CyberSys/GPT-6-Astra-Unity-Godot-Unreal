# Unity Minecraft — Astra Blocklands

Играбельная voxel sandbox-игра, созданная в существующем Unity-проекте по заданию для сравнения GPT-6 Astra.

![Обычный мир](Documentation/Screenshots/overworld.png)

## Быстрый запуск

Unity и навыки разработки для запуска готовой игры не нужны.

| Платформа | Что скачать | Инструкция |
|---|---|---|
| Windows 10/11 x64 | [Astra-Blocklands-Windows-x64.zip](Play%20Builds/Windows/Astra-Blocklands-Windows-x64.zip) | [Пошаговый гайд](RUN_WINDOWS_RU.md) |
| macOS 12+ — Intel и Apple Silicon | [Astra-Blocklands-macOS-Universal.zip](Play%20Builds/macOS/Astra-Blocklands-macOS-Universal.zip) | [Пошаговый гайд](RUN_MAC_RU.md) |

После скачивания обязательно распакуйте архив. Запускать файл внутри окна архиватора нельзя. Контрольные суммы находятся в [SHA256SUMS.txt](Play%20Builds/SHA256SUMS.txt).

Windows-сборка прошла полный автоматизированный игровой прогон: 66 проверок, 0 ошибок. macOS-сборка создана тем же Unity 6000.6.0f1 в режиме Universal для Intel и Apple Silicon. Она не подписана сертификатом Apple и не могла быть запущена на этом Windows-компьютере; macOS может попросить отдельное подтверждение первого запуска.

## Что внутри

- Creative включён по умолчанию: каталог с поиском, бесконечные блоки, полёт и панель Director.
- Survival: добыча, прочность, крафт, печи, еда, здоровье, голод, броня, смерть и возрождение.
- Overworld, Nether и End, порталы, деревня, stronghold, fortress, bastion и End City.
- 911 определений блоков, 1249 предметов, 705 рецептов, 89 видов существ и End Crystal.
- Ender Dragon, Wither, TNT, жидкости, базовый redstone, земледелие, транспорт и сохранение мира.
- Оригинальные процедурные пиксельные текстуры, составные модели и синтезированные звуки.

Это самостоятельная Minecraft-подобная реализация, а не точная копия Java Edition. ИИ существ, генерация, redstone, жидкости, транспорт и ряд станций упрощены. Честный перечень находится в [FEATURE_MATRIX.md](FEATURE_MATRIX.md).

## Основное управление

| Клавиша | Действие |
|---|---|
| WASD / мышь | Движение / обзор |
| Space | Прыжок; двойное нажатие включает полёт в Creative |
| Left Ctrl / Left Shift | Бег / красться; опускаться в полёте |
| ЛКМ / ПКМ | Добыть или атаковать / поставить или использовать |
| 1–9 / колесо | Выбор слота |
| E | Инвентарь |
| F4 | Выбор Creative или Survival |
| F8 | Creative Director: существа, измерения и структуры |
| F3 / F2 | Отладочная информация / снимок |
| T или / | Команды; начните с `/help` |
| Esc | Закрыть окно или открыть паузу |

## Открытие исходников

1. Установите Unity Hub.
2. Через Hub установите Unity Editor **6000.6.0f1** с нужным Build Support.
3. В Hub нажмите **Add → Add project from disk** и выберите эту папку `Unity Minecraft`.
4. Откройте `Assets/_Game/Generated/Scenes/Blocklands.unity` и нажмите Play.

Первая загрузка исходников долгая: Unity заново создаёт локальную папку Library. Она специально не хранится в Git.

Меню **Tools → Astra Minecraft** умеет проверить проект, пересоздать ассеты и собрать Windows/macOS player. Полный исходный запрос сохранён без изменения в [GPT-6-Astra_Unity_Minecraft_Prompt.md](GPT-6-Astra_Unity_Minecraft_Prompt.md). Архитектура описана в [DEVELOPMENT.md](DEVELOPMENT.md).

## Сохранения

- Windows: `%USERPROFILE%\AppData\LocalLow\Astra Original Worlds\Astra Blocklands\Worlds\benchmark\world.json`
- macOS: `~/Library/Application Support/Astra Original Worlds/Astra Blocklands/Worlds/benchmark/world.json`

Игра автоматически сохраняется раз в минуту, при переходе между измерениями и при выходе. Рядом создаётся резервная копия `world.json.bak`.

## Проверка публичной версии

Перед публикацией исключены Library, Temp, Obj, Logs, UserSettings, локальные журналы автоматизации, тестовые сохранения, идентификаторы сессий и абсолютные пути пользователя. Исходники и документация дополнительно проверены на типовые ключи, токены и приватные ключи. Подробнее: [PUBLICATION_SECURITY.md](PUBLICATION_SECURITY.md).

![Creative-каталог](Documentation/Screenshots/creative-inventory.png)

![Nether](Documentation/Screenshots/nether.png)
