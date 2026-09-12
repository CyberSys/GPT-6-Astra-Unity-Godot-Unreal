# Запуск на macOS

Сборка предназначена для macOS 12 и новее и содержит код для Intel 64-bit и Apple Silicon. Устанавливать Unity не требуется.

1. Откройте файл [Astra-Blocklands-macOS-Universal.zip](Play%20Builds/macOS/Astra-Blocklands-macOS-Universal.zip).
2. На странице GitHub нажмите **Download raw file**.
3. Дважды щёлкните ZIP в Finder и дождитесь появления `Astra Blocklands.app`.
4. Перетащите приложение в **Applications**.
5. При первом запуске щёлкните приложение правой кнопкой, выберите **Open**, затем ещё раз **Open**.

Приложение собрано из опубликованных исходников, но не подписано и не нотарифицировано Apple. Поэтому обычный двойной щелчок может показать предупреждение разработчика.

Если macOS сообщает, что приложение повреждено или не может проверить разработчика:

1. Откройте **System Settings → Privacy & Security** и разрешите запуск в нижней части окна, если такая кнопка появилась.
2. Если кнопки нет, откройте Terminal и выполните команду только для этого приложения:

```bash
xattr -dr com.apple.quarantine "/Applications/Astra Blocklands.app"
chmod +x "/Applications/Astra Blocklands.app/Contents/MacOS/Astra Blocklands"
```

После этого снова откройте приложение правой кнопкой через **Open**.

macOS-пакет создан официальным Unity 6000.6.0f1 Mac Build Support на Windows и проверен как полный `.app` bundle. Запустить его на настоящем Mac в этой сессии было невозможно, поэтому готовая Windows-версия имеет более сильную runtime-проверку. Если macOS-сборка не стартует, проект можно открыть в Unity 6000.6.0f1 на Mac и выполнить **Tools → Astra Minecraft → Build macOS Player**.
