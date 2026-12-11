using System.Text.Json;
using ChessNavigator.Core;
using ChessNavigator.Infrastructure;

namespace ChessNavigator.Cli;

public static class CliApplication
{
    private const string ListHelp = "list <file.pgn> [--json]";
    private const string ShowHelp = "show <file.pgn> --game <N> --ply <K> [--format fen|json|text]";
    private const string ValidateHelp = "validate <file.pgn> [--json]";

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        bool json = false;
        if (args is ["--help"] or [])
        {
            output.WriteLine($"ChessNavigator CLI\n{ListHelp}\n{ShowHelp}\n{ValidateHelp}\nПартии: с 1. Полуходы: с 0.");
            return 0;
        }

        string command = args[0];
        string? usage = command switch { "list" => ListHelp, "show" => ShowHelp, "validate" => ValidateHelp, _ => null };
        if (usage is null)
            return Fail(2, $"Неизвестная команда «{command}». Используйте --help.");
        if (args is [_, "--help"])
        {
            output.WriteLine(usage);
            return 0;
        }

        if (args.Length < 2 || args[1].StartsWith("--", StringComparison.Ordinal))
            return Fail(2, usage);
        json = args is [_, _, "--json"];
        int gameNumber = 0, ply = -1;
        string format = "text";
        if (command == "show")
        {
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 2; i < args.Length; i += 2)
            {
                if (i + 1 >= args.Length || args[i] is not ("--game" or "--ply" or "--format") ||
                    !options.TryAdd(args[i], args[i + 1]))
                    return Fail(2, usage);
            }
            format = options.GetValueOrDefault("--format", "text");
            if (!int.TryParse(options.GetValueOrDefault("--game"), out gameNumber) || gameNumber < 1 ||
                !int.TryParse(options.GetValueOrDefault("--ply"), out ply) || ply < 0 ||
                format is not ("text" or "fen" or "json"))
                return Fail(2, usage);
            json = format == "json";
        }
        else if (args.Length != 2 && !json)
            return Fail(2, usage);

        try
        {
            var document = new FilePgnReader(new PgnReader(new GeraPositionEngine())).ReadFile(args[1]);
            if (command == "list")
            {
                var catalog = document.Games.Select(g => new
                {
                    game = g.Number, g.White, g.Black, g.Result, g.Date, g.Event, g.Headers,
                    structuralError = g.StructuralError?.Message
                });
                if (json)
                    WriteJson(catalog);
                else
                    foreach (var g in catalog)
                        output.WriteLine($"{g.game}: {g.White} — {g.Black}; {g.Result}; {g.Date}; {g.Event}");
                foreach (var issue in document.StructuralDiagnostics)
                    error.WriteLine($"Партия {issue.GameNumber}: {issue.Message}");
                return document.StructuralDiagnostics.Count == 0 ? 0 : 1;
            }

            if (command == "validate")
            {
                var diagnostics = document.Diagnostics;
                if (json)
                    WriteJson(new { games = document.Games.Count, diagnostics });
                else
                {
                    output.WriteLine($"Партий: {document.Games.Count}. Ошибок: {diagnostics.Count}.");
                    foreach (var issue in diagnostics)
                        output.WriteLine($"Партия {issue.GameNumber}: {issue.Message}");
                }
                return diagnostics.Count > 0 ? 1 : 0;
            }

            var game = document.Games.FirstOrDefault(g => g.Number == gameNumber);
            if (game is null)
                return Fail(1, $"Партия {gameNumber} отсутствует в файле.");
            if (game.IsCorrupted)
                return Fail(1, (game.StructuralError ?? game.ReplayError)!.Message);
            if (ply >= game.Positions.Count)
                return Fail(1, $"Допустимый диапазон полуходов: 0–{game.Moves.Count}.");
            var position = game.Positions[ply];
            var move = ply == 0 ? null : game.Moves[ply - 1];
            switch (format)
            {
                case "fen": output.WriteLine(position.Fen); break;
                case "json": WriteJson(new { game = game.Number, game.White, game.Black, game.Result, ply, fen = position.Fen, move }); break;
                default: output.WriteLine($"{game.White} — {game.Black} ({game.Result})\nПолуход {ply}: {move?.San ?? "старт"}\n{position.Fen}\n{position.Comment}"); break;
            }
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return Fail(1, ex.Message);
        }

        int Fail(int code, string message)
        {
            error.WriteLine(message);
            if (code == 1 && json)
                WriteJson(new { error = message });
            return code;
        }

        void WriteJson<T>(T value) => output.WriteLine(JsonSerializer.Serialize(value));
    }
}
