# Astra Minecraft — Unreal Engine 5.8

Играбельный voxel-проект на C++ в Unreal Engine 5.8. Creative включён по умолчанию; доступны Survival, Overworld, Nether, End, строительство, базовый крафт, мобы, боссы, транспорт, сохранения и собственные ассеты.

![Overworld](Docs/Screenshots/Overworld.png)

## Быстрый запуск

- **Windows:** прочитайте [RUN_WINDOWS.md](RUN_WINDOWS.md), затем дважды нажмите `Launch_Astra.bat`.
- **macOS:** прочитайте [RUN_MACOS.md](RUN_MACOS.md), затем откройте `Launch_Astra.command`.

Первый запуск исходного C++-проекта компилирует игру и может занять несколько минут. Нужны Unreal Engine **5.8** и платформенные C++-инструменты. Готовые Windows/macOS-сборки, если они добавлены в GitHub Releases, запускаются без движка; большие бинарные сборки в Git не хранятся.

## Что лежит в папке

- `Unreal_Minecraft.uproject` — существующий проект Unreal;
- `Source/` — игровой C++-код;
- `Content/AstraMinecraft/` — карта, материалы, текстуры и аудио;
- `Launch_Astra.bat` / `Launch_Astra.command` — запуск Windows/macOS;
- `GPT-6-Astra_Unreal_Minecraft_Prompt.md` — полный исходный промпт задания;
- `FEATURE_MATRIX.md` — честный статус каждой крупной функции;
- `ASTRA_FINAL_REPORT.md` — результаты сборки и проверок;
- `Docs/Screenshots/` — реальные кадры игры.

Windows Development-пакет прошёл 40/40 автоматических интеграционных проверок. macOS-скрипты и кроссплатформенный C++ подготовлены, однако финальная сборка на физическом Mac в этой сессии не выполнялась.

Полное управление описано в [START_HERE_RU.md](START_HERE_RU.md).
