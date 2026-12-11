using System.Text;
using System.Text.Json;
using ChessNavigator.Cli;
using ChessNavigator.Core;
using ChessNavigator.Infrastructure;
using Xunit;

namespace ChessNavigator.Tests;

public sealed class IntegrationTests
{
    [Fact]
    public void CliHandlesUnicodePathsJsonAndExitCodes()
    {
        var directory = Directory.CreateTempSubdirectory("chess-");
        string path = Path.Combine(directory.FullName, "мои партии.pgn");
        try
        {
            File.WriteAllText(path, "[White \"Иван\"]\n1.e4 *", new UTF8Encoding(true, true));
            using var output = new StringWriter();
            using var error = new StringWriter();
            Assert.Equal(0, CliApplication.Run(["list", path, "--json"], output, error));
            using var json = JsonDocument.Parse(output.ToString());
            Assert.Equal("Иван", json.RootElement[0].GetProperty("White").GetString());
            Assert.Equal(2, CliApplication.Run(["show", path, "--game", "0", "--ply", "1"], output, error));
            Assert.Equal(2, CliApplication.Run(["list", path, "--bogus"], output, error));
            File.WriteAllText(path, "1.e5 *");
            output.GetStringBuilder().Clear();
            Assert.Equal(1, CliApplication.Run(["validate", path, "--json"], output, error));
            using var invalid = JsonDocument.Parse(output.ToString());
            Assert.Equal(1, invalid.RootElement.GetProperty("diagnostics").GetArrayLength());
            File.WriteAllBytes(path, [0xff]);
            output.GetStringBuilder().Clear();
            Assert.Equal(1, CliApplication.Run(["validate", path, "--json"], output, error));
            using var encodingError = JsonDocument.Parse(output.ToString());
            Assert.True(encodingError.RootElement.TryGetProperty("error", out _));
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }
    }

    [Fact]
    public void SettingsCanRoundTripAndRecoverFromCorruptedJson()
    {
        var directory = Directory.CreateTempSubdirectory("chess-settings-");
        string path = Path.Combine(directory.FullName, "settings.json");
        try
        {
            var store = new JsonSettingsStore(path);
            store.Save(new ApplicationSettings { Theme = "Dark", BoardScheme = "Blue", BoardFromWhite = false });
            var settings = store.Load(out var warning);
            Assert.Null(warning);
            Assert.Equal("Dark", settings.Theme);
            Assert.Equal("Blue", settings.BoardScheme);
            Assert.False(settings.BoardFromWhite);
            File.WriteAllText(path, "{bad");
            settings = store.Load(out warning);
            Assert.NotNull(warning);
            Assert.Equal("Light", settings.Theme);
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }
    }
}
