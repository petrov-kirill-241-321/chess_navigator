using ChessNavigator.Core;
using ChessNavigator.Infrastructure;
using Xunit;

namespace ChessNavigator.Tests;

public sealed class CoreTests
{
    private readonly PgnReader reader = new(new GeraPositionEngine());

    [Fact]
    public void ReplaysBothAssignedGames()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "tz_examples.pgn");
        var doc = new FilePgnReader(reader).ReadFile(path);
        Assert.Empty(doc.Diagnostics);
        Assert.Equal(new[] { 43, 39 }, doc.Games.Select(g => g.Moves.Count));
        Assert.Equal("Rf3#", doc.Games[0].Moves[^1].San);
        Assert.Equal("1-0", doc.Games[1].Result);
    }

    [Fact]
    public void NavigationRestoresCapturedPawnAndCanJump()
    {
        var game = Assert.Single(reader.Read("1.e4 d5 2.exd5 *").Games);
        var session = new NavigationSession();
        int events = 0;
        session.PositionChanged += (_, _) => events++;
        session.Select(game);
        Assert.Equal("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", session.Current!.Fen);
        session.Next();
        session.Last();
        Assert.Equal("rnbqkbnr/ppp1pppp/8/3P4/8/8/PPPP1PPP/RNBQKBNR b KQkq - 0 2", session.Current!.Fen);
        session.Previous();
        Assert.StartsWith("rnbqkbnr/ppp1pppp/8/3p4/4P3/", session.Current!.Fen);
        session.GoToPly(1);
        Assert.Equal("e2", session.Current!.LastMoveFrom);
        session.First();
        Assert.Equal(0, session.PlyIndex);
        Assert.Equal(6, events);
    }

    [Theory]
    [InlineData("17...O-O *", "r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 17", "r4rk1/8/8/8/8/8/8/R3K2R", "e8", "g8")]
    [InlineData("17...O-O-O *", "r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 17", "2kr3r/8/8/8/8/8/8/R3K2R", "e8", "c8")]
    [InlineData("17...dxe3 *", "4k3/8/8/8/3pP3/8/8/4K3 b - e3 0 17", "4k3/8/8/8/8/4p3/8/4K3", "d4", "e3")]
    [InlineData("17...a1=Q+ *", "4k3/8/8/8/8/8/p7/4K3 b - - 0 17", "4k3/8/8/8/8/8/8/q3K3", "a2", "a1")]
    [InlineData("17...a1=R+ *", "4k3/8/8/8/8/8/p7/4K3 b - - 0 17", "4k3/8/8/8/8/8/8/r3K3", "a2", "a1")]
    [InlineData("17...a1=B *", "4k3/8/8/8/8/8/p7/4K3 b - - 0 17", "4k3/8/8/8/8/8/8/b3K3", "a2", "a1")]
    [InlineData("17...a1=N *", "4k3/8/8/8/8/8/p7/4K3 b - - 0 17", "4k3/8/8/8/8/8/8/n3K3", "a2", "a1")]
    [InlineData("17...Nbd7 *", "1n2k3/8/5n2/8/8/8/8/4K3 b - - 0 17", "4k3/3n4/5n2/8/8/8/8/4K3", "b8", "d7")]
    public void ReplaysSpecialMovesFromFen(string pgn, string fen, string placement, string from, string to)
    {
        var doc = reader.Read($"[SetUp \"1\"]\n[FEN \"{fen}\"]\n{pgn}");
        Assert.Empty(doc.Diagnostics);
        var game = Assert.Single(doc.Games);
        var move = Assert.Single(game.Moves);
        Assert.Equal(17, move.FullMoveNumber);
        Assert.False(move.IsWhite);
        Assert.Equal(from, move.From);
        Assert.Equal(to, move.To);
        Assert.Equal(placement, game.Positions[^1].Fen.Split(' ')[0]);
        Assert.EndsWith(" 18", game.Positions[^1].Fen);
    }

    [Fact]
    public void ParsesEscapesCommentsNagsAndNestedVariations()
    {
        var doc = reader.Read("\uFEFF[Custom \"a\\\"b\\\\c\"]\r\n[Date \"2015.??.??\"]\r\n[White \"?\"]\r\n" +
            "{линия 1\nлиния 2} 1.e4!?$1 (1.d4 (1.c4) d5) 1...e5 ;ответ\n*");
        Assert.Empty(doc.Diagnostics);
        var game = Assert.Single(doc.Games);
        Assert.Equal("a\"b\\c", game.Headers["Custom"]);
        Assert.Equal("?", game.White);
        Assert.Equal("2015.??.??", game.Date);
        Assert.True(game.HasVariations);
        Assert.Equal("линия 1\nлиния 2", game.Positions[0].Comment);
        Assert.Equal("ответ", game.Positions[2].Comment);
        Assert.Equal(new[] { "!?", "$1" }, game.Moves[0].Nags);
    }

    [Fact]
    public void RecoversAtResultButNotInsideUnclosedComment()
    {
        Assert.Empty(reader.Read(" \r\n").Games);
        var doc = reader.Read("1.e5 e6 *\n[White \"Valid\"]\n1.d4 *\n1.e4 { [Event \"not a boundary\"]");
        Assert.Equal(3, doc.Games.Count);
        Assert.Empty(doc.Games[0].Moves);
        Assert.Contains("e5", doc.Diagnostics[0].Message);
        Assert.False(doc.Games[1].IsCorrupted);
        Assert.True(doc.Games[2].IsCorrupted);
        Assert.True(Assert.Single(reader.Read("[Result \"0-1\"] 1.e4 1-0").Games).IsCorrupted);
        Assert.True(Assert.Single(reader.Read("[Variant \"Chess960\"] *").Games).IsCorrupted);
    }

    [Fact]
    public void LoadsAThousandGamesWithoutReplayingTheCatalog()
    {
        var engine = new CountingEngine();
        var doc = new PgnReader(engine).Read(string.Concat(Enumerable.Repeat("[White \"Алексей\"]\n1.e4 e5 *\n", 1000)));
        Assert.Equal(1000, doc.Games.Count);
        Assert.Equal(0, engine.Starts);
        Assert.Equal(2, doc.Games[999].Moves.Count);
        Assert.Equal(1, engine.Starts);
    }

    private sealed class CountingEngine : IChessPositionEngine
    {
        public int Starts { get; private set; }

        public IChessReplay Start(string? fen)
        {
            Starts++;
            return new GeraPositionEngine().Start(fen);
        }
    }
}
