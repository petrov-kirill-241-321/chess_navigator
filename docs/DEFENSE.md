# Шахматный навигатор — материалы для защиты

## 1. Что это за проект

**Шахматный навигатор** — настольное приложение для Windows, в котором можно открыть запись шахматной партии и просмотреть её ход за ходом. Оно не играет за человека, не оценивает позиции и не редактирует партии. Его задача — прочитать запись, правильно восстановить положения фигур и удобно их показать.

В окне слева находится библиотека с поиском по игроку, турниру или имени файла. В центре — доска с координатами и подсветкой последнего хода, справа — сведения о партии, список ходов и комментарии. Можно переходить к началу, концу и любому полуходу, разворачивать доску и менять оформление. Добавленные PGN остаются в библиотеке после перезапуска.

У проекта два интерфейса: оконный **WPF** для просмотра и консольный **CLI** для проверки файлов, получения списка партий и экспорта выбранной позиции. Оба используют один разборщик и один адаптер шахматных правил.

Есть также отдельный [мобильный клиент](../src/ChessNavigator.Android/): на Android то же ядро отвечает за партии и позиции, а экран и доска рисуются средствами Android. [Инструкция для сборки APK и показа на телефоне или эмуляторе](ANDROID.md).

**Стек:** C# 14, .NET 10, WPF/XAML, Gera.Chess 1.2.0, xUnit и VSTest. Для готовой автономной сборки нужен Windows x64, но отдельно устанавливать .NET не надо. Для сборки исходников нужен .NET SDK 10.0.116 либо более поздний патч ветки 10.0.1xx.

## 2. Где что находится

### Проекты

| Компонент | Что в нём искать |
|---|---|
| [ChessNavigator.slnx](../ChessNavigator.slnx) | Объединяет все пять проектов: ядро, инфраструктуру, окно, консоль и тесты. |
| [ChessNavigator.Core](../src/ChessNavigator.Core/) | Предметная логика: модели PGN, разбор записи, воспроизведение ходов через интерфейс движка и навигация по позициям. Не зависит от WPF или Gera.Chess. |
| [ChessNavigator.Infrastructure](../src/ChessNavigator.Infrastructure/) | Читает файлы, сохраняет библиотеку и настройки, связывает Core с Gera.Chess. |
| [ChessNavigator.Wpf](../src/ChessNavigator.Wpf/) | Главное окно, библиотека на экране, доска, диалоги, настройки, команды и работа с клавиатурой. |
| [ChessNavigator.Cli](../src/ChessNavigator.Cli/) | Терминальные команды `list`, `show`, `validate` и их вывод. |
| [ChessNavigator.Tests](../tests/ChessNavigator.Tests/) | Автотесты ядра, файловых операций, библиотеки, CLI и исторических записей. |

### Карта кода

| Файл | Что объяснить преподавателю |
|---|---|
| [Core/Models.cs](../src/ChessNavigator.Core/Models.cs) | `PgnDocument` содержит партии, `PgnGame` — заголовки и основную линию, `MoveInfo` — сведения о полуходе, `PositionSnapshot` — позицию и данные для подсветки. `NavigationSession` хранит выбранную партию и текущий индекс. Здесь же объявлены интерфейсы и модель настроек. |
| [Core/PgnReader.cs](../src/ChessNavigator.Core/PgnReader.cs) | `Read` выделяет теги, ходы, результаты, комментарии и оценки. `Replay` восстанавливает основную линию: берёт стартовую позицию, применяет SAN-ходы и сохраняет FEN после каждого. |
| [Infrastructure/Services.cs](../src/ChessNavigator.Infrastructure/Services.cs) | `FilePgnReader` открывает файл как UTF-8. `JsonSettingsStore` читает и сохраняет настройки, а при повреждении JSON возвращает настройки по умолчанию. |
| [Infrastructure/GeraPositionEngine.cs](../src/ChessNavigator.Infrastructure/GeraPositionEngine.cs) | Реализация `IChessPositionEngine`. Передаёт ходы библиотеке шахматных правил и возвращает простые данные Core: строку FEN и координаты хода. |
| [Infrastructure/PgnLibrary.cs](../src/ChessNavigator.Infrastructure/PgnLibrary.cs) | `Scan` находит встроенные и пользовательские записи. `Import` проверяет, что в файле есть партии, сохраняет копию и не добавляет повторно документ с тем же содержимым. |
| [Wpf/App.xaml](../src/ChessNavigator.Wpf/App.xaml) и [App.xaml.cs](../src/ChessNavigator.Wpf/App.xaml.cs) | Ресурсы приложения и точка запуска: создаёт окно, загружает библиотеку и обрабатывает необязательные аргументы `--file`, `--game`, `--ply`. |
| [Wpf/MainWindow.xaml](../src/ChessNavigator.Wpf/MainWindow.xaml) | Разметка и стили окна. Привязки WPF связывают списки, текст, поле поиска и кнопки со свойствами и командами модели представления. |
| [Wpf/MainWindow.xaml.cs](../src/ChessNavigator.Wpf/MainWindow.xaml.cs) | Связывает окно с библиотекой и настройками, открывает диалоги, обрабатывает клавиши, рисует доску по текущей позиции. Не определяет, легален ли шахматный ход. |
| [Wpf/MainWindowViewModel.cs](../src/ChessNavigator.Wpf/MainWindowViewModel.cs) | Загружает и фильтрует каталог, выбирает партию или ход, хранит данные для экрана. `ViewModelBase` реализует `INotifyPropertyChanged`, а `NavigationCommand` связывает кнопки с навигацией. |
| [Wpf/PieceDrawing.cs](../src/ChessNavigator.Wpf/PieceDrawing.cs) | Локальные векторные контуры фигур. Для отображения не нужны изображения из интернета или шахматный шрифт. |
| [Cli/Program.cs](../src/ChessNavigator.Cli/Program.cs) и [CliApplication.cs](../src/ChessNavigator.Cli/CliApplication.cs) | Точка входа CLI и обработчик команд: проверяет аргументы, открывает указанный PGN, печатает текст, JSON или FEN и возвращает код завершения. |
| [CoreTests.cs](../tests/ChessNavigator.Tests/CoreTests.cs), [IntegrationTests.cs](../tests/ChessNavigator.Tests/IntegrationTests.cs), [LibraryTests.cs](../tests/ChessNavigator.Tests/LibraryTests.cs) | Соответственно: шахматные правила и разбор; CLI, файлы и настройки; сохранение библиотеки и воспроизведение партий Гукеша и Синдарова. |

### Файлы вокруг кода

- [global.json](../global.json) задаёт версию SDK; [Directory.Build.props](../Directory.Build.props) включает общие параметры C#, проверку nullable и строгую обработку предупреждений.
- [samples/](../samples/) — исходные PGN. В готовую библиотеку попадают только [Фишер — Спасский](../samples/fischer_spassky_1972_game6.pgn) и [Гукеш — Синдаров](../samples/gukesh_sindarov_2026.pgn), то есть три партии из двух файлов. Их список явно указан в [проекте WPF](../src/ChessNavigator.Wpf/ChessNavigator.Wpf.csproj). Остальные PGN — материалы задания и тестов, автоматически не показываются.
- [scripts/](../scripts/) — PowerShell-скрипты сборки, тестирования и публикации. [demo.ipynb](../notebooks/demo.ipynb) вызывает CLI из ноутбука; Python не участвует в работе самого приложения.
- [README.md](../README.md) — запуск и основные команды; [ARCHITECTURE.md](ARCHITECTURE.md) — архитектура; [REQUIREMENTS.md](REQUIREMENTS.md) — связь с заданием; [DEMO.md](DEMO.md) — расширенный сценарий показа; [TEST_REPORT.md](TEST_REPORT.md) — фактически выполненные проверки. [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) перечисляет зависимости и лицензии.
- [CI](../.github/workflows/ci.yml) описывает сборку и тесты на Windows в GitHub Actions. Это настройка для репозитория, а не утверждение, что удалённый запуск уже выполнялся.

## 3. Где искать логику каждой кнопки и экрана

### Windows: кнопка → обработчик → результат

В [MainWindow.xaml](../src/ChessNavigator.Wpf/MainWindow.xaml) находится **разметка кнопок**. Запись `Click="OpenClick"` означает вызов метода в [MainWindow.xaml.cs](../src/ChessNavigator.Wpf/MainWindow.xaml.cs), а `Command="{Binding Next}"` — вызов команды из [MainWindowViewModel.cs](../src/ChessNavigator.Wpf/MainWindowViewModel.cs). Сами переходы по партии выполняет общий класс [NavigationSession](../src/ChessNavigator.Core/Models.cs#L40).

| Что нажимаем | Где искать код | Что происходит |
|---|---|---|
| **Добавить PGN…** / Ctrl+O | [Разметка](../src/ChessNavigator.Wpf/MainWindow.xaml#L89) → [OpenClick](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L35) → [ImportAsync](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L124) → [PgnLibrary.Import](../src/ChessNavigator.Infrastructure/PgnLibrary.cs#L56) | Открывается диалог выбора файлов. Библиотека читает PGN, сохраняет локальную копию нового документа и обновляет список партий. |
| **Настройки** | [Разметка](../src/ChessNavigator.Wpf/MainWindow.xaml#L91) → [SettingsClick](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L54) | Код создаёт диалог с флажками темы, схемы доски, ориентации и подсветки. |
| **Сохранить** в настройках | [SettingsClick](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L54) → [SaveSettings](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L192) → [JsonSettingsStore.Save](../src/ChessNavigator.Infrastructure/Services.cs#L54) | Диалог возвращает подтверждение. Программа применяет выбранные значения, записывает их в JSON и вызывает [ApplyAppearance](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L133), чтобы обновить цвета и доску. При закрытии без сохранения изменения не применяются. |
| **Справка · F1** | [Разметка](../src/ChessNavigator.Wpf/MainWindow.xaml#L92) → [HelpClick](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L83) | Показывает окно с правилами управления и примерами запуска. |
| **В начало** / Home | [Привязка `First`](../src/ChessNavigator.Wpf/MainWindow.xaml#L137) → [команда `First`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L37) → [NavigationSession.First](../src/ChessNavigator.Core/Models.cs#L53) | Переходит к полуходу 0: расстановка до первого хода из записи. |
| **Назад** / ← | [Привязка `Previous`](../src/ChessNavigator.Wpf/MainWindow.xaml#L138) → [команда `Previous`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L38) → [NavigationSession.Previous](../src/ChessNavigator.Core/Models.cs#L54) | Уменьшает текущий индекс на один. Фигуры возвращаются к предыдущей позиции из сохранённого снимка. |
| **Далее** / → | [Привязка `Next`](../src/ChessNavigator.Wpf/MainWindow.xaml#L139) → [команда `Next`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L39) → [NavigationSession.Next](../src/ChessNavigator.Core/Models.cs#L55) | Увеличивает индекс на один: применяется результат одного хода белых **или** чёрных. |
| **В конец** / End | [Привязка `Last`](../src/ChessNavigator.Wpf/MainWindow.xaml#L140) → [команда `Last`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L40) → [NavigationSession.Last](../src/ChessNavigator.Core/Models.cs#L56) | Сразу показывает позицию после последнего полухода. |
| **Развернуть** | [Разметка](../src/ChessNavigator.Wpf/MainWindow.xaml#L141) → [FlipClick](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L47) | Переключает `BoardFromWhite`, сохраняет настройку и перерисовывает доску. Позиция и индекс не меняются. |

[HandleKey](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L102) направляет клавиши в те же обработчики и команды, что и кнопки. Ctrl+F ставит курсор в поиск; стрелки, Home и End не перехватываются, когда пользователь редактирует текст.

### Где рисуется библиотека и что происходит при выборе

1. **Откуда берутся партии:** при запуске [App.OnStartup](../src/ChessNavigator.Wpf/App.xaml.cs#L6) запускает загрузку. [LoadLibraryAsync](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L104) вызывает [PgnLibrary.Scan](../src/ChessNavigator.Infrastructure/PgnLibrary.cs#L12), а [BuildCatalog](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L184) превращает документы с несколькими партиями в единый отсортированный список.
2. **Где рисуются строки:** слева в [MainWindow.xaml](../src/ChessNavigator.Wpf/MainWindow.xaml#L117) находится `ListBox` с `ItemsSource="{Binding Games}"`. WPF сам создаёт строку на каждую запись по `DataTemplate`: заголовок берётся из `GameItem.Title`, подпись — из `GameItem.Subtitle`. [GameItem](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L243) формирует подпись из даты, турнира, номера тура и результата.
3. **Поиск:** [поле поиска](../src/ChessNavigator.Wpf/MainWindow.xaml#L114) обновляет `Query` при вводе. [RefreshCatalog](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L201) фильтрует партии по игрокам, турниру и имени файла, не меняя сохранённые PGN.
4. **Выбор партии:** привязка [`SelectedGame`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L82) вызывает [Select](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L217). Этот метод обновляет сведения о партии и список ходов, затем открывает позицию 0 в `NavigationSession`.
5. **Выбор хода:** правый [MovesList](../src/ChessNavigator.Wpf/MainWindow.xaml#L166) отображает `Moves`. Когда пользователь нажимает строку, [`SelectedMove`](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L92) передаёт её индекс в `GoToPly`. [ScrollToMove](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L127) прокручивает список до выбранной строки.

### Где рисуется доска и почему кнопки отключаются

Все четыре перехода сходятся в [GoToPly](../src/ChessNavigator.Core/Models.cs#L57). Он ограничивает индекс диапазоном от 0 до числа полуходов и посылает `PositionChanged`, только если позиция действительно изменилась. Например, на полуходе 10 кнопка **Далее** запрашивает индекс 11.

У события два подписчика:

- [Главное окно](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L28) вызывает [RenderBoard](../src/ChessNavigator.Wpf/MainWindow.xaml.cs#L149). Метод берёт из текущего FEN расположение фигур, заполняет `BoardGrid` клетками и отмечает две клетки последнего хода. Контуры фигур создаёт [PieceDrawing.Create](../src/ChessNavigator.Wpf/PieceDrawing.cs#L19).
- [Модель представления](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L41) уведомляет WPF, что изменились текущий ход, комментарий и счётчик. Она также обновляет доступность команд через [NavigationCommand](../src/ChessNavigator.Wpf/MainWindowViewModel.cs#L258): в начале выключены **В начало** и **Назад**, в конце — **Далее** и **В конец**.

### Android: где находятся аналогичные действия

В мобильной версии кнопки и списки создаются в C#, без XAML. Это карта реализации; статус сборки и запуска APK указан в [ANDROID.md](ANDROID.md).

| Действие | Где находится реализация |
|---|---|
| Показ библиотеки, поиск, нажатие на партию | [ShowLibrary](../src/ChessNavigator.Android/MainActivity.cs#L96) создаёт экран; [FillRows](../src/ChessNavigator.Android/MainActivity.cs#L146) добавляет строки и применяет поиск. Нажатие вызывает [ShowGame](../src/ChessNavigator.Android/MainActivity.cs#L174). |
| **Добавить PGN** | [ChooseFile](../src/ChessNavigator.Android/MainActivity.cs#L284) открывает системный выбор файла. [OnActivityResult](../src/ChessNavigator.Android/MainActivity.cs#L293) получает документ, а [MobileLibrary.Import](../src/ChessNavigator.Android/MobileLibrary.cs#L34) передаёт его общему хранилищу. |
| **⏮ / ‹ / › / ⏭** | [Создание кнопок](../src/ChessNavigator.Android/MainActivity.cs#L203) в `ShowGame`. Каждая напрямую вызывает тот же метод `NavigationSession`, что и соответствующая кнопка Windows. |
| Ползунок и нажатие на ход | [Обработчик ползунка](../src/ChessNavigator.Android/MainActivity.cs#L220) передаёт выбранное значение в `GoToPly`; [кнопки ходов](../src/ChessNavigator.Android/MainActivity.cs#L228) передают индекс своей строки. |
| **↻** и **‹ Библиотека** | [Flip](../src/ChessNavigator.Android/MainActivity.cs#L277) сохраняет ориентацию и обновляет доску. [Кнопка «Библиотека»](../src/ChessNavigator.Android/MainActivity.cs#L183) возвращает к списку. |
| Обновление доски и подсветки хода | [RenderPosition](../src/ChessNavigator.Android/MainActivity.cs#L249) обновляет счётчик, комментарий, выделение и кнопки. [BoardView.OnDraw](../src/ChessNavigator.Android/BoardView.cs#L45) рисует позицию через Android Canvas. |

## 4. Как данные доходят до доски

```mermaid
flowchart LR
    PGN["Файл PGN"] --> Reader["FilePgnReader: чтение UTF-8"]
    Reader --> Parser["PgnReader: теги и основная линия"]
    Parser --> Game["PgnGame: запись партии"]
    Game --> Replay["Воспроизведение SAN через GeraPositionEngine"]
    Replay --> Snapshots["Снимки FEN"]
    Snapshots --> Navigation["NavigationSession"]
    Navigation --> Board["WPF: доска, ходы, подсветка"]
    Snapshots --> CLI["CLI: позиция и диагностика"]
```

1. **Чтение.** В одном PGN может быть несколько партий. Разборщик читает теги наподобие `[White "Имя"]`, отделяет основной список ходов от комментариев и альтернативных веток, сохраняет числовые оценки NAG и пометки вроде `!` или `?!`.
2. **Воспроизведение.** PGN — весь документ, **SAN** — запись отдельного хода (например, `Qf4`), **FEN** — состояние доски в конкретный момент. Адаптер выполняет каждый SAN-ход из текущей позиции. Если у партии указан начальный FEN, игра начинается с него, а не обязательно со стандартной расстановки.
3. **Сохранение позиций в памяти.** Для партии из N полуходов получается N+1 снимок: позиция 0 до первого хода и позиции 1…N после ходов. Снимки строятся при первом обращении к ходам или позициям партии и затем переиспользуются; каталог не воспроизводит все партии заранее. Компактный FEN хранит размещение фигур, сторону хода, права рокировки и другие данные позиции.
4. **Навигация.** Щелчок по ходу или клавиша меняют `PlyIndex`. Событие `PositionChanged` запускает обновление доски и связанных свойств. Для движения назад не нужно отменять ход в движке: программа показывает уже сохранённый снимок. Исходная и конечная клетки берутся из данных выполненного хода.
5. **Ошибки.** Структурные проблемы PGN и незаконные ходы различаются. При неправильном SAN воспроизведение конкретной партии останавливается; корректный префикс остаётся доступен в окне. CLI `validate` сообщает о проблемах, а не выдаёт повреждённую запись за полностью корректную.

## 5. Что сохраняется между запусками

| Где | Что находится |
|---|---|
| `featured` рядом с опубликованным EXE | Два поставляемых файла с тремя историческими партиями. |
| `%LocalAppData%\ChessNavigator\library` | Копии пользовательских PGN. При запуске приложение читает их вместе со встроенными. Исходный файл можно перенести после импорта. |
| `%LocalAppData%\ChessNavigator\settings.json` | Тема, схема и ориентация доски, подсветка и последний открытый каталог. |

Дубликат определяется по **SHA-256 байтов всего файла**, а не по его имени. Один и тот же файл с новым именем не дублируется; два разных файла с одинаковым именем сохраняются отдельно. Это не сравнение партий по ходам: одна партия из двух разных по содержимому PGN может появиться дважды. Базы данных, учётной записи и сетевой синхронизации нет.

## 6. Как показать на защите

Из корня проекта в PowerShell:

```powershell
.\artifacts\publish\win-x64\ChessNavigator.exe
```

Если папки публикации ещё нет, при установленном SDK можно запустить исходный проект командой:

```powershell
dotnet run --project src/ChessNavigator.Wpf -c Release
```

1. **Библиотека.** Покажите, что три встроенные партии появились без открытия файла. В поиске введите «Фишер» и выберите партию. Пользовательских записей может быть больше, если вы уже импортировали файлы.
2. **Корректное воспроизведение.** Нажмите End: появится позиция после `41.Qf4`, полуход 81 из 81, подсвечены e4 и f4. Нажмите ← и покажите предыдущую позицию, затем вернитесь к старту через Home.
3. **Другая запись.** Найдите Синдарова и откройте 13-ю партию. На последнем полуходе справа виден комментарий: партия завершилась вничью, а матч Синдаров выиграл 7½–5½.
4. **Импорт и сохранение.** Добавьте [учебный PGN из задания](../samples/tz_examples.pgn): появятся две дополнительные записи. Перезапустите приложение, чтобы показать, что они остались. Если файл уже в библиотеке, его повторное добавление не создаст копий.
5. **CLI.** Выполните команды ниже. Объясните, что у консольной утилиты нет окна и собственной реализации правил: она использует те же Core и Infrastructure.

```powershell
dotnet run --project src/ChessNavigator.Cli -- list samples/gukesh_sindarov_2026.pgn
dotnet run --project src/ChessNavigator.Cli -- validate samples/gukesh_sindarov_2026.pgn --json
dotnet run --project src/ChessNavigator.Cli -- show samples/fischer_spassky_1972_game6.pgn --game 1 --ply 81 --format fen
```

`--game 1` — первая партия **в файле**, а не номер тура матча; в этом файле она соответствует шестой партии матча. `--ply 81` — позиция после 81 полухода. Результат проверки файла Гукеша и Синдарова: `{"games":2,"diagnostics":[]}`. Коды выхода CLI: 0 — успех, 1 — проблема файла или его содержимого, 2 — неверные аргументы.

Команды сборки и проверок из корня проекта:

```powershell
dotnet restore ChessNavigator.slnx
dotnet build ChessNavigator.slnx -c Release --no-restore
dotnet test tests/ChessNavigator.Tests -c Release --no-build
dotnet publish src/ChessNavigator.Wpf -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o artifacts/publish/win-x64
```

Последний полный прогон тестов: **17 пройдено**. После сокращения встроенной подборки отдельно пересобрали выпуск и проверили CLI все три оставшиеся записи. Не нужно говорить, что тесты проверили внешний вид каждого окна на всех версиях Windows: детальный объём проверок указан в [отчёте](TEST_REPORT.md).

## 7. Короткий рассказ преподавателю

> Мой проект — навигатор по шахматным партиям для Windows. Он открывает PGN, показывает библиотеку и позволяет двигаться по ходам. Я разделил программу на ядро, инфраструктуру и два интерфейса — графический и консольный. В ядре находится разбор записи и навигация. Инфраструктура читает файлы, сохраняет настройки и подключает библиотеку шахматных правил. Для выбранной партии приложение воспроизводит ходы и сохраняет позицию после каждого полухода, поэтому движение вперёд и назад просто выбирает нужную позицию. Главное окно через привязки WPF отображает данные модели. Сейчас я покажу последнюю позицию партии Фишера и Спасского, а затем проверю PGN через консольную утилиту.

### Возможные вопросы

| Вопрос | Короткий ответ |
|---|---|
| Что вы реализовали сами, а что делает сторонняя библиотека? | В проекте реализованы разбор PGN, библиотека записей, сохранение, навигация, интерфейсы и тесты. Gera.Chess применяет шахматные ходы к позиции по правилам. |
| Где ООП? | `NavigationSession` инкапсулирует состояние, `MainWindowViewModel` наследуется от `ViewModelBase`, движок и настройки подключаются через интерфейсы, изменение позиции передаётся событием. |
| Зачем нужен интерфейс движка? | Core не знает конкретный тип Gera.Chess. В тесте можно подставить другой объект, например счётчик запусков движка. |
| Чем отличается полуход от хода? | Полуход — действие одной стороны. В стандартной партии после пары «белые, чёрные» номер полного хода увеличивается. В PGN с начальным FEN первая сторона может быть чёрной. |
| Почему PGN и FEN — не одно и то же? | PGN описывает историю партии, а FEN — одно состояние. Оба нужны: PGN — для хранения записи, FEN — для быстрого просмотра позиции. |
| Можно играть или смотреть варианты? | Нет: окно воспроизводит только основную линию обычных шахмат. Варианты в скобках пропускаются. Оценка позиции движком и поиск лучшего хода не реализованы. |
| Что будет с чужим или повреждённым файлом? | При ошибке кодировки, чтения или отсутствии партий импорт сообщает о проблеме. При ошибке конкретного хода доступна корректная часть партии, а `validate` возвращает диагностику. |
