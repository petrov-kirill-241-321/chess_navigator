# Петров Кирилл Андреевич, группа 241-321

# Навигатор по шахматным партиям

Русскоязычный просмотрщик PGN для Windows. Откройте каталог партий, найдите игроков или турнир и просмотрите основную линию на доске. Ходы менять нельзя.

Мобильный клиент использует то же ядро. [Готовый APK](artifacts/publish/android/ChessNavigator.apk) · [Установка и сценарий показа на Android](docs/ANDROID.md).

## Запуск готового приложения

Запустите `artifacts/publish/win-x64/ChessNavigator.exe`. Оставьте рядом файлы из той же папки публикации. Сборка включает среду выполнения .NET, но требует совместимой Windows x64. Проверочная ОС: Windows 10 Pro 22H2 x64, сборка 19045.6456.

## Запуск из исходников

Установите [SDK .NET 10 для Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0): зафиксирована версия 10.0.116, подойдут и более поздние патчи линии 10.0.1xx. Перезапустите терминал, проверьте `dotnet --version` и выполните из корня проекта:

```powershell
dotnet restore ChessNavigator.slnx
dotnet build ChessNavigator.slnx -c Release --no-restore
dotnet run --project src/ChessNavigator.Wpf -c Release -- --file samples/tz_examples.pgn --game 2 --ply 8
```

При запуске библиотека автоматически показывает встроенные и ранее добавленные партии. Кнопка **Добавить PGN…** (Ctrl+O) принимает сразу несколько файлов. Приложение хранит копии в `%LocalAppData%\ChessNavigator\library`, поэтому оригиналы не нужно заново открывать или держать на прежнем месте. Повторный импорт файла с тем же содержимым не создаёт дубликат. Можно также положить PGN в эту папку вручную: они появятся при следующем запуске. Библиотека и оформление работают без интернета.

Все партии открываются в одном оформлении: имена, турнир, дата и результат над доской, справа — ходы и комментарии. Щелчок по ходу показывает позицию после него. Стрелки работают вне поля поиска, Home и End переходят к началу и концу. Ctrl+F фокусирует поиск, F1 открывает встроенную справку. **Развернуть** меняет ориентацию. Тема, цвета доски, подсветка и последний каталог сохраняются в `%LocalAppData%\ChessNavigator\settings.json`.

Во встроенной библиотеке только три партии: [шестая партия Фишера и Спасского](samples/fischer_spassky_1972_game6.pgn), Рейкьявик, 23 июля 1972 года, и [две партии Гукеша и Синдарова](samples/gukesh_sindarov_2026.pgn): победа Синдарова в 12-й партии 8 декабря 2026 года и ничья 10 декабря. Ничья в 13-й партии принесла Синдарову титул со счётом матча 7½–5½. [Отчёт ФИДЕ](https://worldchampionship.fide.com/news/javokhir-sindarov-is-the-new-world-champion-MCKH4C442N2JEGLJR22GGK6R3IJQ). Учебные PGN остаются в исходниках для тестов и не загружаются автоматически.

## CLI

```powershell
dotnet run --project src/ChessNavigator.Cli -- list samples/tz_examples.pgn
dotnet run --project src/ChessNavigator.Cli -- list samples/tz_examples.pgn --json
dotnet run --project src/ChessNavigator.Cli -- show samples/tz_examples.pgn --game 1 --ply 10 --format fen
dotnet run --project src/ChessNavigator.Cli -- validate samples/tz_examples.pgn --json
dotnet run --project src/ChessNavigator.Cli -- --help
```

Партии нумеруются с 1 в порядке файла; полуходы — с 0. Полуход 0 означает старт записи, а не обязательно стандартную позицию. Форматы `show`: `text`, `fen` (только FEN), `json`. Коды завершения: 0 — успех, 1 — ошибка файла/содержимого, 2 — неверные аргументы. `list` проверяет структуру, чтобы не воспроизводить весь каталог; `validate` дополнительно проверяет SAN и FEN каждой партии.

## Проверки и публикация

```powershell
dotnet test tests/ChessNavigator.Tests -c Release
dotnet publish src/ChessNavigator.Wpf -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o artifacts/publish/win-x64
```

Команды также доступны через [PowerShell-скрипты](scripts/). Фактические результаты — в [отчёте](docs/TEST_REPORT.md).

## Поддержка PGN

- Обычные шахматы, в том числе начальная позиция из FEN с заданной стороной и номером хода. Chess960 и другие варианты правил не поддерживаются.
- Несколько партий, стандартные и дополнительные теги, комментарии, NAG, текстовые оценки, заявленный результат PGN. Альтернативные ветки распознаются, но не воспроизводятся.
- UTF-8 с BOM или без него; LF и CRLF. Другие кодировки автоматически не преобразуются; ошибочная последовательность UTF-8 отклоняется.
- Неверный SAN останавливает воспроизведение конкретной партии на последней корректной позиции. После структурной ошибки чтение продолжается только при однозначной границе; незакрытый комментарий или вариант может скрыть оставшуюся часть файла.

## Структура

- [Core](src/ChessNavigator.Core/) — модели, лексер PGN и навигация.
- [Infrastructure](src/ChessNavigator.Infrastructure/) — шахматный адаптер, файлы и настройки.
- [WPF](src/ChessNavigator.Wpf/) и [CLI](src/ChessNavigator.Cli/) — два интерфейса к общей логике.
- [Тесты](tests/ChessNavigator.Tests/), [примеры PGN](samples/), [ноутбук CLI](notebooks/demo.ipynb).
- [Архитектура](docs/ARCHITECTURE.md), [соответствие требованиям](docs/REQUIREMENTS.md), [сценарий показа](docs/DEMO.md).
- [Материалы для защиты](docs/DEFENSE.md) — карта файлов, устройство программы, короткий рассказ и возможные вопросы преподавателя.
