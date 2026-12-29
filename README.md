# PoE2HUD

Оценщик тайника Path of Exile 2. Два самостоятельных приложения для macOS и Windows x64. Обе версии распознают валюту, фрагменты и Бездну по кадру игры и используют цены poe.ninja.

## Где что лежит

| Путь | Назначение |
|---|---|
| `macos/PoE2.py` | Python-сервер, интерфейс HTML и JavaScript, шаблоны, загрузка курсов и распознавание |
| `macos/Overlay.m`, `macos/Menu.h` | Окна поверх игры, проверка фокуса и горячие клавиши |
| `macos/ReadStacks.m` | Чтение чисел через Apple Vision |
| `windows/PoE2HUD.csproj` | Настройки .NET, Windows Forms и упаковки в EXE |
| `windows/Program.cs`, `Desktop.cs` | Настройки, горячие клавиши, поиск игры, захват кадра и оверлей |
| `windows/Market.cs`, `Scanner.cs` | Загрузка цен и распознавание сеток |
| `windows/*.json` | Встроенные образцы значков и цифр. Нужны все шесть файлов |
| `scripts/` | Сборочные команды |
| `dist/` | Готовые программы. При переносе только исходников этот каталог можно собрать заново |

Редактируйте файлы в macos и windows. Скрипты обновляют копии в dist. Закройте запущенную версию перед пересборкой. Обе сборки выполняются из корня проекта.

## macOS на Apple Silicon и Intel

Нужны macOS 14+, Xcode Command Line Tools и Python 3.9+.

```bash
cd ~/Programming/PoE2HUD
bash scripts/build-mac.sh
open dist/macOS/PoE2HUD.app
```

Переносите PoE2HUD.app целиком. Для запуска нужен Python 3.9+. Подробности в macos/Инструкция.txt. Настройки открываются по правому клику на ромбе в строке меню. Данные хранятся в ~/Library/Application Support/PoE2HUD.

## Windows x64 с компьютера Windows

Нужен [Microsoft .NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) на компьютере сборки. Проверьте `dotnet --list-sdks`. При первом восстановлении пакетов нужен доступ к NuGet. Скопируйте папку проекта на Windows и откройте PowerShell в её корне.

```powershell
.\scripts\build-windows.ps1
.\dist\Windows\PoE2HUD.exe
```

Если выполнение скриптов ограничено, команду публикации можно выполнить напрямую без изменения политики PowerShell.

```powershell
dotnet publish .\windows\PoE2HUD.csproj -c Release -r win-x64 --self-contained true -o .\dist\Windows
```

## Сборка Windows EXE на Mac

Установите .NET SDK 10 для архитектуры Mac. Скрипт использует dotnet из PATH либо локальную установку в .tools/dotnet. Windows и Visual Studio для компиляции не требуются.

```bash
cd ~/Programming/PoE2HUD
./scripts/build-windows.sh
file dist/Windows/PoE2HUD.exe
```

Для этой версии проверен SDK 10.0.405. На выходе ожидается PE32+ GUI x86-64. Для запуска на Windows 10/11 x64 достаточно **dist/Windows/PoE2HUD.exe**. Приложение включает среду .NET. Настройки сохраняются в `%LOCALAPPDATA%\PoE2HUD\settings.json`.

## Проверка после сборки

1. Запустите только одну копию. Проверьте лигу и загрузку курсов. Сетевые запросы игры для доступа к аккаунту не требуются.
2. Откройте PoE 2 в режиме без рамок. Проверьте тестовую плашку и автоматическое скрытие ценников при переключении в другое приложение.
3. Откройте по очереди валюту, фрагменты и Бездну. Сверьте несколько количеств вручную. Неопознанные позиции с вопросительным знаком исключаются из суммы.
4. На Windows 1.5 для временной проверки сетки валюты нажмите Ctrl + Alt + F8. Подробности в windows/README.txt. Работа оверлея на ПК с двумя мониторами требует проверки в игре.

Скрипты не подписывают сборки сертификатом разработчика и не проводят нотариальное заверение Apple. При распространении возможны предупреждения операционной системы.
