namespace ChessNavigator.Core;

public sealed record PgnDiagnostic(int GameNumber, string Message, int? TokenIndex = null, bool IsError = true);
public sealed record MoveInfo(int PlyIndex, int FullMoveNumber, bool IsWhite, string San, string? Comment, IReadOnlyList<string> Nags, string From, string To, string? Promotion = null);
public sealed record PositionSnapshot(string Fen, int PlyIndex, string? Comment, string? LastMoveFrom, string? LastMoveTo);
public sealed class PgnGame
{
    internal PgnGame(Lazy<GameReplay> replay) => Replay = replay;
    public required int Number { get; init; }
    public required IReadOnlyDictionary<string,string> Headers { get; init; }
    private Lazy<GameReplay> Replay { get; }
    public IReadOnlyList<MoveInfo> Moves => Replay.Value.Moves;
    public IReadOnlyList<PositionSnapshot> Positions => Replay.Value.Positions;
    public required string Result { get; init; }
    public PgnDiagnostic? StructuralError { get; init; }
    public PgnDiagnostic? ReplayError => Replay.Value.Error;
    public bool IsCorrupted => StructuralError is not null || ReplayError is not null;
    public bool HasVariations { get; init; }
    public string Event => Headers.GetValueOrDefault("Event", "?");
    public string White => Headers.GetValueOrDefault("White", "?");
    public string Black => Headers.GetValueOrDefault("Black", "?");
    public string Date => Headers.GetValueOrDefault("Date", "?");
    public string Round => Headers.GetValueOrDefault("Round", "?");
}
public sealed class PgnDocument
{
    public required IReadOnlyList<PgnGame> Games { get; init; }
    public IReadOnlyList<PgnDiagnostic> StructuralDiagnostics => Games.Select(g => g.StructuralError).OfType<PgnDiagnostic>().ToArray();
    public IReadOnlyList<PgnDiagnostic> Diagnostics => Games.SelectMany(g => new[] { g.StructuralError, g.ReplayError })
        .OfType<PgnDiagnostic>().ToArray();
}
internal sealed record GameReplay(IReadOnlyList<MoveInfo> Moves, IReadOnlyList<PositionSnapshot> Positions, PgnDiagnostic? Error);
public sealed record AppliedMove(string From, string To);
public interface IChessPositionEngine { IChessReplay Start(string? fen); }
public interface IChessReplay
{
    string Fen { get; }
    AppliedMove Apply(string san);
}
public sealed class NavigationSession
{
    public event EventHandler? PositionChanged;
    public PgnGame? Game { get; private set; }
    public int PlyIndex { get; private set; }
    public PositionSnapshot? Current => Game?.Positions.ElementAtOrDefault(PlyIndex);
    public void Clear()
    {
        Game = null;
        PlyIndex = 0;
        PositionChanged?.Invoke(this, EventArgs.Empty);
    }
    public void Select(PgnGame game, int ply = 0) { Game = game; PlyIndex = Math.Clamp(ply, 0, game.Moves.Count); PositionChanged?.Invoke(this, EventArgs.Empty); }
    public void First() => GoToPly(0);
    public void Previous() => GoToPly(PlyIndex - 1);
    public void Next() => GoToPly(PlyIndex + 1);
    public void Last() => GoToPly(Game?.Moves.Count ?? 0);
    public void GoToPly(int ply) { if (Game is null) return; var n=Math.Clamp(ply,0,Game.Moves.Count); if(n!=PlyIndex){PlyIndex=n; PositionChanged?.Invoke(this,EventArgs.Empty);} }
}
public sealed class ApplicationSettings
{
    public string Theme { get; set; } = "Light";
    public string BoardScheme { get; set; } = "Classic";
    public bool BoardFromWhite { get; set; } = true;
    public bool HighlightLastMove { get; set; } = true;
    public string LastOpenDirectory { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
}
public interface IPgnReader { PgnDocument Read(string text); }
public interface ISettingsStore { ApplicationSettings Load(out string? warning); void Save(ApplicationSettings settings); }
