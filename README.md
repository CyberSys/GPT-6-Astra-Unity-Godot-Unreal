# GPT-6 Astra — Minecraft projects

Публичный репозиторий эксперимента: одна Minecraft-подобная игра, реализованная в нескольких движках.

| Папка | Состояние | Быстрый старт |
| --- | --- | --- |
| [`Godot Minecraft`](./Godot%20Minecraft/) | Готовый проект Godot 4.7.2 | Windows: `PLAY_WINDOWS.bat`; macOS: `PLAY_MAC.command` |
| [`Unreal Minecraft`](./Unreal%20Minecraft/) | Готовый C++-проект Unreal Engine 5.8 | Windows: `Launch_Astra.bat`; macOS: `Launch_Astra.command` |
| [`Unity Minecraft`](./Unity%20Minecraft/) | Готовый проект Unity 6000.6.0f1 | Готовые ZIP-сборки для Windows и macOS |

## Как скачать

Нажмите **Code → Download ZIP**, полностью распакуйте архив и откройте папку нужного движка. Каждый проект изолирован, содержит собственный исходный benchmark-промпт и подробную инструкцию.

### Unity

- [Обзор, управление и быстрый старт](./Unity%20Minecraft/README.md)
- [Запуск на Windows](./Unity%20Minecraft/RUN_WINDOWS_RU.md)
- [Запуск на macOS](./Unity%20Minecraft/RUN_MAC_RU.md)
- [Исходный промпт](./Unity%20Minecraft/GPT-6-Astra_Unity_Minecraft_Prompt.md)

Готовые архивы находятся в [Unity Minecraft/Play Builds](./Unity%20Minecraft/Play%20Builds/): распакуйте архив для своей платформы и следуйте инструкции. Unity Editor для обычного запуска не нужен.
### Godot

- [Инструкция на русском](./Godot%20Minecraft/START_HERE_RU.md)
- [English guide](./Godot%20Minecraft/START_HERE_EN.md)
- [Исходный промпт](./Godot%20Minecraft/GPT-6-Astra_Godot_Minecraft_Prompt.md)

Сценарии Godot сами скачивают официальный Godot 4.7.2 в пользовательский кэш и проверяют SHA-512.

### Unreal Engine

- [Обзор и управление](./Unreal%20Minecraft/README.md)
- [Запуск на Windows](./Unreal%20Minecraft/RUN_WINDOWS.md)
- [Запуск на macOS](./Unreal%20Minecraft/RUN_MACOS.md)
- [Исходный промпт](./Unreal%20Minecraft/GPT-6-Astra_Unreal_Minecraft_Prompt.md)

Для запуска Unreal-версии из исходников нужны Unreal Engine 5.8 и платформенные C++-инструменты. Сценарии находят установленный движок, компилируют проект и открывают игру. Готовые большие сборки следует размещать в GitHub Releases.

Minecraft является товарным знаком Microsoft. Эти фанатские технические демонстрации не связаны с Microsoft или Mojang Studios и не одобрены ими.
