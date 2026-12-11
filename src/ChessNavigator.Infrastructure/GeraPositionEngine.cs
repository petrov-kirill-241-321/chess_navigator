using Chess;
using ChessNavigator.Core;

namespace ChessNavigator.Infrastructure;

public sealed class GeraPositionEngine : IChessPositionEngine
{
    public IChessReplay Start(string? fen)
    {
        try
        {
            return new Replay(fen is null ? new ChessBoard { AutoEndgameRules = default }
                : ChessBoard.LoadFromFen(fen, default));
        }
        catch (Exception ex) when (IsInputError(ex))
        {
            throw new FormatException("Некорректная начальная позиция FEN.", ex);
        }
    }

    private static bool IsInputError(Exception ex) =>
        ex is ArgumentException or FormatException or InvalidOperationException or IndexOutOfRangeException ||
        ex.GetType().Namespace == "Chess";

    private sealed class Replay(ChessBoard board) : IChessReplay
    {
        public string Fen => board.ToFen();

        public AppliedMove Apply(string san)
        {
            try
            {
                var previous = board.ExecutedMoves.Count();
                board.Move(san.StartsWith("0-0", StringComparison.Ordinal) ? san.Replace('0', 'O') : san);
                if (board.ExecutedMoves.Count() == previous)
                    throw new FormatException("Ход не выполнен.");
                var move = board.ExecutedMoves.Last();
                return new(move.OriginalPosition.ToString(), move.NewPosition.ToString());
            }
            catch (Exception ex) when (IsInputError(ex))
            {
                throw new FormatException("Недопустимый ход в этой позиции.", ex);
            }
        }
    }
}
