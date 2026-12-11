# EveHalper

## О проекте

EveHalper — Windows-приложение для управления несколькими клиентами EVE Online.

Возможности:

- поиск запущенных клиентов EVE Online по окнам `EVE - <Имя персонажа>`;
- выбор персонажей, для которых будут применяться сценарии;
- изменение порядка персонажей кнопками `↑`/`↓`;
- создание сценариев из последовательностей клавиш `F1-F8`, `Alt-F1..Alt-F8`, `Ctrl-F1..Ctrl-F8`;
- выполнение сценариев в фоне через `PostMessage`, модификаторы `Alt/Ctrl` отправляются через `SendInput`;
- оверлей со статусом выполнения сценария;
- настройка масштаба главного окна и оверлея;
- настройка случайных задержек между нажатиями клавиш и переключениями окон.

Технологии:

- .NET 9;
- C# с `Nullable` и `ImplicitUsings`;
- Avalonia 11.0.10;
- Windows-only приложение.

Основные файлы:

- `EveHalper.Host/Views/MainWindow.*` — главное окно, персонажи, сценарии, запуск;
- `EveHalper.Host/Views/OverlayWindow.*` — оверлей и статус выполнения;
- `EveHalper.Host/Views/SettingsWindow.*` — настройки масштаба и задержек;
- `EveHalper.Host/ViewModels/MainWindowViewModel.cs` — состояние и команды главного окна;
- `EveHalper.Host/Services/AppServices.cs` — сборка зависимостей приложения;
- `EveHalper.Host/Services/EveWindowService.cs` — поиск окон EVE Online;
- `EveHalper.Host/Services/KeyCatalog.cs` — допустимые клавиши и их разбор;
- `EveHalper.Host/Services/KeySender.cs` — отправка клавиш в окна;
- `EveHalper.Host/Services/ScenarioRunner.cs` — последовательное выполнение сценариев;
- `EveHalper.Host/Persistence/AppPaths.cs` — пути данных относительно `.exe`;
- `EveHalper.Host/Persistence/ScenarioStore.cs` — хранение сценариев в JSON;
- `EveHalper.Host/Persistence/WindowStateStore.cs` — положение/размер окон, масштаб и задержки;
- `EveHalper.Host/Interop/NativeMethods.cs` — вызовы Windows API.

Данные приложения:

- сценарии хранятся по одному JSON-файлу в каталоге `Scenarios` рядом с `.exe`;
- состояние окон и настройки хранятся в `WindowState/window-state.json` рядом с `.exe`.

## Сборка и проверка

Debug-сборка:

```powershell
dotnet build EveHalper.sln -c Debug --nologo
```

Тесты:

```powershell
dotnet test EveHalper.sln -c Debug --nologo
```

Запуск:

```powershell
dotnet run --project EveHalper.Host/EveHalper.Host.csproj
```

Релизная сборка:

```powershell
.\build-release.ps1
```

Результат — один self-contained `EveHelper.exe` в `artifacts/release-win-x64`. Установка .NET или другого ПО на целевой машине не требуется.

Полезные параметры релизной сборки:

```powershell
.\build-release.ps1 -Version 1.0.0
.\build-release.ps1 -NoTrim
.\build-release.ps1 -MultiFile
.\build-release.ps1 -FrameworkDependent
```

После изменений обязательно:

1. Собрать проект без ошибок.
2. Запустить тесты.
3. Проверить запуск приложения.
4. Для релизных изменений проверить, что публикуется один `.exe`.

## CI

- workflow: `.github/workflows/ci.yml`;
- запуск: каждый Pull Request и каждый `push` в `main`;
- проверки: restore, build и `dotnet test` на `windows-latest`.

## Релизы

Релизы автоматизированы через GitHub Actions:

- workflow: `.github/workflows/release.yml`;
- запуск: каждый `push` в `main`, включая merge PR, а также вручную через `workflow_dispatch`;
- версия: `v1.0.<github.run_number>`;
- в GitHub Release прикладывается один self-contained `EveHelper.exe`;
- вручную создавать теги и релизы не нужно.

Требования к релизу:

- релиз должен оставаться одним `EveHelper.exe`;
- сборка должна быть self-contained, чтобы не требовалась установка .NET;
- не добавлять в релиз `.pdb`, zip-архивы и лишние файлы;
- не отключать trimming/сжатие без причины — это заметно увеличивает размер.

## Правила работы с Git

Все изменения должны попадать в `main` только через Pull Request.

- Не пушить напрямую в `main`.
- Для изменений создавать отдельную ветку, например `feature/...` или `fix/...`.
- Коммитить только исходники и конфигурацию, без `bin/`, `obj/`, `artifacts/`, `.vs/`, `.idea/`.
- После пуша ветки создавать PR.
- Не мержить PR без проверки сборки и просмотра изменений.
- Не коммитить и не пушить без явной просьбы пользователя.
- Если пользователь просит push, сначала проверить `git status`, закоммитить только относящиеся к задаче файлы и пушить в текущую рабочую ветку, а не в `main`.

## Стиль кода

- Следовать существующему стилю C# и XAML.
- UI-тексты писать на русском языке.
- Не добавлять комментарии без необходимости.
- Сохранять обратную совместимость с уже сохранёнными JSON-файлами сценариев и состояния окон.
- Для JSON использовать source-generated `JsonSerializerContext`: trimming отключает reflection-based `System.Text.Json`.
- В XAML включать compiled bindings через `x:CompileBindings="True"` и `x:DataType`, чтобы не тянуть reflection bindings в trimmed-сборку.
- Для Windows API использовать существующий подход через `DllImport` и `PostMessage`/`SendInput`.
