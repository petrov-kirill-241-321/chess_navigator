using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ChessNavigator.Core;
using ChessNavigator.Infrastructure;

namespace ChessNavigator.Wpf;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly PgnLibrary library;
    private readonly ISettingsStore settingsStore;
    private readonly Dictionary<string, LibraryDocument> documents = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim importGate = new(1, 1);
    private GameItem[] catalog = [];
    private GameItem? selectedGame;
    private string query = "";
    private string status = "Загрузка библиотеки…";
    private bool updatingSelection;
    private Task? initialization;

    public MainWindowViewModel(PgnLibrary library, ISettingsStore settingsStore)
    {
        this.library = library;
        this.settingsStore = settingsStore;
        Settings = settingsStore.Load(out string? warning);
        if (warning is not null)
            Status = warning;
        First = new(Session.First, () => Session.PlyIndex > 0);
        Previous = new(Session.Previous, () => Session.PlyIndex > 0);
        Next = new(Session.Next, HasNext);
        Last = new(Session.Last, HasNext);
        Session.PositionChanged += (_, _) =>
        {
            Notify(nameof(SelectedMove));
            Notify(nameof(Comment));
            Notify(nameof(Progress));
            foreach (var command in new[] { First, Previous, Next, Last })
                command.Refresh();
        };
    }

    public NavigationSession Session { get; } = new();
    public ApplicationSettings Settings { get; }
    public IReadOnlyList<GameItem> Games { get; private set; } = [];
    public IReadOnlyList<MoveItem> Moves { get; private set; } = [];
    public string FileName { get; private set; } = "Файл не открыт";
    public string Status { get => status; private set { status = value; Notify(); } }
    public string Comment => Session.Current?.Comment ?? "";
    public string BoardHeading => selectedGame is { } item
        ? $"{item.Game.White} — {item.Game.Black}"
        : "Шахматная доска";
    public string BoardCaption => selectedGame?.Subtitle ?? "";
    public string Progress => Session.Game is { } game ? $"Полуход {Session.PlyIndex} из {game.Moves.Count}" : "Начальная расстановка";
    public string Details => selectedGame is null ? "Выберите партию из каталога." :
        string.Join(Environment.NewLine, selectedGame.Game.Headers.Select(tag => $"{tag.Key}: {tag.Value}"));
    public NavigationCommand First { get; }
    public NavigationCommand Previous { get; }
    public NavigationCommand Next { get; }
    public NavigationCommand Last { get; }
    private bool HasNext() => Session.PlyIndex < (Session.Game?.Moves.Count ?? 0);

    public string Query
    {
        get => query;
        set
        {
            query = value;
            Notify();
            RefreshCatalog();
        }
    }

    public GameItem? SelectedGame
    {
        get => selectedGame;
        set
        {
            if (!updatingSelection && value != selectedGame)
                Select(value, 0);
        }
    }

    public MoveItem? SelectedMove
    {
        get => Session.PlyIndex == 0 ? null : Moves.ElementAtOrDefault(Session.PlyIndex - 1);
        set
        {
            if (!updatingSelection && value is not null)
                Session.GoToPly(value.Move.PlyIndex);
        }
    }

    public Task InitializeAsync() => initialization ??= LoadLibraryAsync();

    private async Task LoadLibraryAsync()
    {
        var (scan, items) = await Task.Run(() =>
        {
            var scan = library.Scan();
            var items = BuildCatalog(scan.Documents);
            _ = items.FirstOrDefault()?.Game.Positions;
            return (scan, items);
        });
        foreach (var document in scan.Documents)
            documents.Add(document.Id, document);
        catalog = items;
        RefreshCatalog();
        Select(Games.FirstOrDefault(), 0);
        if (scan.Errors.Count > 0)
            Status = $"Не удалось прочитать файлов: {scan.Errors.Count}. {scan.Errors[0]}";
        else if (catalog.Length == 0)
            Status = "Библиотека пуста. Добавьте файл PGN.";
    }

    public async Task ImportAsync(IReadOnlyList<string> paths, int game = 1, int ply = 0)
    {
        await InitializeAsync();
        await importGate.WaitAsync();
        try
        {
            Status = "Добавление файлов PGN…";
            var knownDocuments = new Dictionary<string, LibraryDocument>(documents, StringComparer.Ordinal);
            var (first, errors) = await Task.Run(() =>
            {
                var ids = knownDocuments.Keys.ToHashSet(StringComparer.Ordinal);
                LibraryDocument? first = null;
                var errors = new List<string>();
                foreach (var path in paths)
                {
                    try
                    {
                        var imported = library.Import(path, ids);
                        if (ids.Add(imported.Id))
                            knownDocuments.Add(imported.Id, imported);
                        first ??= knownDocuments[imported.Id];
                    }
                    catch (Exception ex) when (PgnLibrary.IsFileError(ex))
                    {
                        errors.Add($"{Path.GetFileName(path)}: {ex.Message}");
                    }
                }

                var initial = first?.Document.Games.FirstOrDefault(g => g.Number == game)
                    ?? first?.Document.Games.FirstOrDefault();
                _ = initial?.Positions;
                return (first, errors);
            });
            foreach (var document in knownDocuments.Values)
                documents.TryAdd(document.Id, document);
            if (first is not null)
            {
                catalog = BuildCatalog(documents.Values);
                Query = "";
                var entry = catalog.FirstOrDefault(item => item.DocumentId == first.Id && item.Game.Number == game)
                    ?? catalog.First(item => item.DocumentId == first.Id);
                Select(entry, entry.Game.Number == game ? ply : 0);
                if (entry.Game.Number != game || (ply > entry.Game.Moves.Count && !entry.Game.IsCorrupted))
                    Status = "Запрошенная партия или полуход отсутствует. Показана доступная позиция.";
                var directory = Path.GetDirectoryName(Path.GetFullPath(paths[0]));
                if (directory is not null)
                {
                    Settings.LastOpenDirectory = directory;
                    SaveSettings();
                }
            }
            if (errors.Count > 0)
                Status = $"Не добавлено файлов: {errors.Count}. {errors[0]}";
        }
        finally
        {
            importGate.Release();
        }
    }

    private static GameItem[] BuildCatalog(IEnumerable<LibraryDocument> documents) =>
        documents.SelectMany(document => document.Document.Games.Select(game =>
                new GameItem(document.Id, document.FileName, game, game.StructuralError?.Message)))
            .OrderByDescending(item => item.Game.Date == "?" ? "" : item.Game.Date, StringComparer.Ordinal)
            .ThenBy(item => item.FileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Game.Number)
            .ToArray();

    public void SaveSettings()
    {
        try { settingsStore.Save(Settings); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"Настройки не сохранены: {ex.Message}";
        }
    }

    private void RefreshCatalog()
    {
        string filter = query.Trim();
        Games = catalog.Where(item => item.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            item.Game.Event.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            item.FileName.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
        updatingSelection = true;
        Notify(nameof(Games));
        Notify(nameof(SelectedGame));
        updatingSelection = false;
        if (catalog.Length > 0 && Games.Count == 0)
            Status = "По вашему запросу партии не найдены.";
        else if (selectedGame is not null)
            UpdateStatus(selectedGame);
    }

    private void Select(GameItem? item, int ply)
    {
        updatingSelection = true;
        selectedGame = item;
        FileName = item?.FileName ?? "Локальная библиотека PGN";
        Moves = item?.Game.Moves.Select(move => new MoveItem(move)).ToArray() ?? [];
        Notify(nameof(Moves));
        if (item is null)
            Session.Clear();
        else
            Session.Select(item.Game, ply <= Moves.Count ? ply : 0);
        Notify(nameof(SelectedGame));
        Notify(nameof(FileName));
        Notify(nameof(Details));
        Notify(nameof(BoardHeading));
        Notify(nameof(BoardCaption));
        updatingSelection = false;
        if (item is not null)
            UpdateStatus(item);
    }

    private void UpdateStatus(GameItem item) => Status = (item.Diagnostic ?? item.Game.ReplayError?.Message) is { } error
        ? $"Партия №{item.Game.Number}: {error}"
        : $"Партий: {catalog.Length} · Только основная линия";
}

public sealed record GameItem(string DocumentId, string FileName, PgnGame Game, string? Diagnostic)
{
    public string Title => $"{Game.White} — {Game.Black}";
    public string Subtitle => string.Join(" · ", new[]
    {
        Game.Date, Game.Event, Game.Round == "?" ? "" : $"Партия {Game.Round}",
        Game.Result == "1/2-1/2" ? "½–½" : Game.Result, Diagnostic is null ? "" : "Повреждена"
    }.Where(part => part is not ("" or "?" or "*")));
}

public sealed record MoveItem(MoveInfo Move)
{
    public string Label => $"{Move.FullMoveNumber}{(Move.IsWhite ? "." : "…")} {Move.San} {string.Join(" ", Move.Nags)}";
}

public sealed class NavigationCommand(Action action, Func<bool> enabled) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => enabled();
    public void Execute(object? parameter) => action();
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
