# Запуск на macOS

## Что установить

1. **Unreal Engine 5.8** для macOS через Epic Games Launcher.
2. **Xcode** из App Store. Откройте Xcode хотя бы один раз и примите лицензию.
3. При необходимости установите Command Line Tools командой `xcode-select --install`.

Исходный C++-проект не содержит Windows-зависимого игрового кода. При этом итоговая macOS-сборка должна создаваться на самом Mac: Unreal не поддерживает обычную упаковку Mac-версии с Windows.

## Самый простой запуск

1. На GitHub нажмите **Code → Download ZIP**, распакуйте архив и откройте Terminal в папке `Unreal Minecraft`. Можно также использовать `git clone`.
2. Один раз разрешите запуск скриптов:

```bash
chmod +x Launch_Astra.command Scripts/*.command
```

3. Дважды нажмите **Launch_Astra.command** в Finder или выполните:

```bash
./Launch_Astra.command
```

Скрипт найдёт Unreal Engine 5.8, соберёт Editor target и откроет карту напрямую в игровом окне. Первый запуск может занять несколько минут из-за C++ и shader compilation.

Если Gatekeeper блокирует локальный скрипт, щёлкните его правой кнопкой, выберите **Открыть**, затем подтвердите. Не отключайте Gatekeeper для всей системы.

## Если движок установлен нестандартно

Стандартный путь Epic Games Launcher проверяется автоматически. Для другого пути:

```bash
export UE_ROOT="/путь/к/UE_5.8"
./Launch_Astra.command
```

## Запуск через Editor

Откройте `Unreal_Minecraft.uproject` в Unreal Editor 5.8, дождитесь компиляции и нажмите **Play** на карте `AstraWorld`.

## Создание отдельного приложения

На Mac выполните:

```bash
./Scripts/Package_Mac.command
```

Результат появится в `Builds/macOS`. Для распространения другим пользователям macOS приложение потребуется подписать и notarize с Apple Developer ID; локальный запуск на своём Mac возможен без публикации в App Store.

## Статус проверки

Windows-пакет и игровой код проверены 40 интеграционными тестами. Скрипты macOS подготовлены по стандартному UnrealBuildTool/AutomationTool workflow, но физического Mac в среде разработки не было, поэтому macOS build/runtime отмечены как требующие проверки на устройстве.
