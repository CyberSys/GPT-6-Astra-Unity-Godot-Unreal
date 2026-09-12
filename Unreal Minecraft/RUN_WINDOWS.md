# Запуск на Windows

## Что установить

1. **Unreal Engine 5.8** через Epic Games Launcher.
2. **Visual Studio 2022 Community** с workload **Game development with C++**.
3. В Visual Studio Installer отметьте Windows 11 SDK и рекомендуемые Unreal Engine tools.

Проект проверен на Windows с UE 5.8.2. Исходный код и ассеты уже находятся в репозитории; повторно генерировать их не требуется.

## Самый простой запуск

1. На GitHub нажмите **Code → Download ZIP** и распакуйте архив. Можно также использовать `git clone`.
2. Откройте папку `Unreal Minecraft`.
3. Дважды нажмите **Launch_Astra.bat**.
4. При первом запуске подождите завершения C++-сборки. Окно консоли покажет прогресс, после чего игра откроется автоматически.

Скрипт сначала ищет готовую сборку в `Builds/Windows`. Если её нет, он находит UE 5.8, компилирует Editor target и запускает карту напрямую в игровом окне — кнопки и окна редактора зрителю не показываются.

Если Windows показывает SmartScreen, выберите **Подробнее → Выполнить в любом случае** только для файла, скачанного из этого репозитория.

## Если движок установлен нестандартно

Скрипт проверяет Epic Games Launcher, зарегистрированные custom builds и стандартную папку `C:\Program Files\Epic Games\UE_5.8`. Для другого пути откройте PowerShell и выполните:

```powershell
$env:UE_ROOT = 'D:\Epic Games\UE_5.8'
& '.\Launch_Astra.bat'
```

## Запуск через Editor

Дважды нажмите `Unreal_Minecraft.uproject`, подтвердите сборку модулей, дождитесь карты `AstraWorld` и нажмите зелёную кнопку **Play**. При запросе версии выберите Unreal Engine 5.8.

## Возможные проблемы

- **Unreal Engine 5.8 was not found:** установите нужную версию или задайте `UE_ROOT`.
- **No Visual C++ toolchain:** добавьте workload Game development with C++ через Visual Studio Installer.
- **Modules are missing/out of date:** закройте Editor, запустите `Launch_Astra.bat` ещё раз и дождитесь завершения сборки.
- Первый запуск компилирует shaders и может временно зависать. Последующие запуски быстрее.

Сборка проверена командой `Scripts\Validate.ps1 -Packaged`: 40 проверок, 0 ошибок.
