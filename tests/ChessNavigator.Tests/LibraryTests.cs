using ChessNavigator.Core;
using ChessNavigator.Infrastructure;
using Xunit;

namespace ChessNavigator.Tests;

public sealed class LibraryTests
{
    [Fact]
    public void ReopensImportedGamesWithoutOriginalFileAndDoesNotDuplicateImports()
    {
        var root = Directory.CreateTempSubdirectory("chess-library-");
        try
        {
            string bundled = root.CreateSubdirectory("samples").FullName;
            string user = Path.Combine(root.FullName, "library");
            string source = Path.Combine(root.FullName, "мои партии.pgn");
            var reader = new FilePgnReader(new PgnReader(new GeraPositionEngine()));
            File.WriteAllText(Path.Combine(bundled, "sample.pgn"), "[White \"Bundled\"]\n1.d4 *");
            File.WriteAllText(source, "[White \"Import 1\"]\n1.e4 *\n[White \"Import 2\"]\n1.Nf3 *");
            var library = new PgnLibrary(reader, bundled, user);
            Assert.Single(library.Scan().Documents);
            var first = library.Import(source);
            Assert.Equal(first.Id, library.Import(source).Id);
            Assert.Single(Directory.EnumerateFiles(user, "*.pgn", SearchOption.AllDirectories));
            File.Delete(source);

            var reopened = new PgnLibrary(reader, bundled, user).Scan();
            Assert.Empty(reopened.Errors);
            Assert.Equal(2, reopened.Documents.Count);
            var saved = Assert.Single(reopened.Documents, document => document.Id == first.Id);
            Assert.Equal("мои партии.pgn", saved.FileName);
            Assert.Equal(new[] { "Import 1", "Import 2" }, saved.Document.Games.Select(g => g.White));

            File.WriteAllText(source, "[White \"Different content\"]\n1.c4 *");
            Assert.NotEqual(first.Id, library.Import(source).Id);
            Assert.Equal(3, library.Scan().Documents.Count);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void ReplaysTheTwoChampionshipGamesWithTheirActualResults()
    {
        var reader = new FilePgnReader(new PgnReader(new GeraPositionEngine()));
        var document = reader.ReadFile(Path.Combine(AppContext.BaseDirectory, "gukesh_sindarov_2026.pgn"));
        Assert.Empty(document.Diagnostics);
        Assert.Collection(document.Games,
            win =>
            {
                Assert.Equal("12", win.Round);
                Assert.Equal("0-1", win.Result);
                Assert.Equal(66, win.Moves.Count);
                Assert.Equal("Qe2+", win.Moves[^1].San);
            },
            draw =>
            {
                Assert.Equal("13", draw.Round);
                Assert.Equal("1/2-1/2", draw.Result);
                Assert.Equal(137, draw.Moves.Count);
                Assert.Equal("Kf2", draw.Moves[^1].San);
            });
    }
}
