using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ChessNavigator.Core;

public sealed partial class PgnReader(IChessPositionEngine engine) : IPgnReader
{
    [GeneratedRegex("""\G\[\s*(?<key>[A-Za-z0-9_]+)\s+"(?<value>(?:\\["\\]|[^"\\\r\n])*)"\s*\]""")]
    private static partial Regex Tag();
    [GeneratedRegex(@"^(?:[0-9]+\.{1,3}|\.+)")]
    private static partial Regex MoveNumber();
    [GeneratedRegex("[!?]+$")]
    private static partial Regex Evaluation();

    public PgnDocument Read(string text)
    {
        var games = new List<PgnGame>();
        var headers = NewHeaders();
        var moves = new List<PendingMove>();
        var initialComments = new List<string>();
        PgnDiagnostic? error = null;
        int depth = 0;
        bool body = false, variations = false;
        string? result = null;

        void Fail(string message, int offset)
        {
            error ??= new(games.Count + 1, $"{message} (символ {offset + 1})", offset + 1);
        }

        void Finish()
        {
            if (headers.Count == 0 && !body && error is null)
                return;
            int number = games.Count + 1;
            var readOnlyHeaders = new ReadOnlyDictionary<string, string>(headers);
            var mainLine = moves;
            var startComment = Combine(initialComments);
            games.Add(new PgnGame(new Lazy<GameReplay>(() => Replay(number, readOnlyHeaders, mainLine, startComment)))
            {
                Number = number,
                Headers = readOnlyHeaders,
                Result = result ?? headers.GetValueOrDefault("Result", "*"),
                HasVariations = variations,
                StructuralError = error
            });
            headers = NewHeaders();
            moves = [];
            initialComments = [];
            result = null;
            error = null;
            body = variations = false;
        }

        for (int i = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0; i < text.Length;)
        {
            int start = i;
            char current = text[i++];
            if (char.IsWhiteSpace(current))
                continue;
            if (current == '[' && depth == 0)
            {
                if (body || result is not null)
                    Finish();
                var tag = Tag().Match(text, start);
                if (tag.Success)
                {
                    var value = tag.Groups["value"].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
                    headers[tag.Groups["key"].Value] = value;
                    i = start + tag.Length;
                }
                else
                {
                    Fail("Повреждён заголовок PGN", start);
                    while (i < text.Length && text[i] is not ('\r' or '\n'))
                        i++;
                }
                continue;
            }

            if (current is '{' or ';')
            {
                while (i < text.Length && (current == '{' ? text[i] != '}' : text[i] is not ('\r' or '\n')))
                    i++;
                if (current == '{' && i == text.Length)
                {
                    Fail("Не закрыт комментарий", start);
                    break;
                }
                if (depth == 0)
                {
                    if (result is null)
                        (moves.Count == 0 ? initialComments : moves[^1].Comments).Add(text[(start + 1)..i].Trim());
                }
                if (current == '{')
                    i++;
                continue;
            }
            if (current == '(')
            {
                body = variations = true;
                depth++;
                continue;
            }
            if (current == ')')
            {
                if (depth == 0)
                    Fail("Лишняя закрывающая скобка варианта", start);
                else
                    depth--;
                continue;
            }
            if (current is ']' or '}')
            {
                if (depth == 0)
                    Fail($"Лишний символ «{current}»", start);
                continue;
            }

            if (current == '$')
            {
                while (i < text.Length && char.IsAsciiDigit(text[i]))
                    i++;
                if (depth == 0)
                {
                    if (i > start + 1 && moves.Count > 0)
                        moves[^1].Nags.Add(text[start..i]);
                    else
                        Fail("Некорректная оценка хода", start);
                }
                continue;
            }

            if (current == '*' && depth == 0)
            {
                if (result is not null)
                    Finish();
                ReadResult("*", start);
                continue;
            }

            while (i < text.Length && !char.IsWhiteSpace(text[i]) && !"[]{}();$*".Contains(text[i]))
                i++;
            if (depth != 0)
                continue;
            if (result is not null)
                Finish();
            body = true;
            var word = text[start..i];
            if (word is "1-0" or "0-1" or "1/2-1/2")
            {
                ReadResult(word, start);
                continue;
            }

            var prefix = MoveNumber().Match(word);
            var san = word[prefix.Length..];
            if (san.Length == 0 || san == "e.p.")
                continue;
            var suffix = Evaluation().Match(san);
            if (suffix.Success)
                san = san[..suffix.Index];
            if (san.Length > 0)
                moves.Add(new PendingMove(san, start + prefix.Length));
            if (suffix.Success)
            {
                if (moves.Count > 0 && suffix.Value is "!" or "?" or "!!" or "??" or "!?" or "?!")
                    moves[^1].Nags.Add(suffix.Value);
                else
                    Fail($"Недопустимая оценка «{suffix.Value}»", start);
            }
        }

        if (depth != 0)
            Fail("Не закрыт альтернативный вариант", text.Length);
        Finish();
        return new PgnDocument { Games = games.AsReadOnly() };

        void ReadResult(string marker, int offset)
        {
            body = true;
            result = marker;
            if (headers.TryGetValue("Result", out string? tagValue) && tagValue != marker)
                Fail($"Result «{tagValue}» не совпадает с «{marker}»", offset);
        }
    }

    private GameReplay Replay(int number, IReadOnlyDictionary<string, string> headers, List<PendingMove> line,
        string? initialComment)
    {
        var moves = new List<MoveInfo>();
        var positions = new List<PositionSnapshot>();
        var variant = headers.GetValueOrDefault("Variant");
        if (variant is not (null or "?" or "Standard" or "Chess" or "From Position"))
            return new([], [], new(number, $"Вариант «{variant}» не поддерживается."));

        IChessReplay replay;
        try
        {
            var fen = headers.GetValueOrDefault("FEN");
            if (headers.GetValueOrDefault("SetUp") == "1" && string.IsNullOrWhiteSpace(fen))
                throw new FormatException("SetUp=1 требует заголовок FEN.");
            replay = engine.Start(fen);
            positions.Add(new(replay.Fen, 0, initialComment, null, null));
        }
        catch (FormatException ex)
        {
            return new([], [], new(number, ex.Message));
        }

        PgnDiagnostic? error = null;
        foreach (var token in line)
        {
            var fields = positions[^1].Fen.Split(' ');
            int fullMove = int.Parse(fields[5], CultureInfo.InvariantCulture);
            bool white = fields[1] == "w";
            try
            {
                var move = replay.Apply(token.San);
                int ply = moves.Count + 1;
                string? comment = Combine(token.Comments);
                int equals = token.San.IndexOf('=');
                string? promotion = equals >= 0 ? token.San[(equals + 1)..].TrimEnd('+', '#') : null;
                moves.Add(new(ply, fullMove, white, token.San, comment, token.Nags.AsReadOnly(), move.From, move.To, promotion));
                positions.Add(new(replay.Fen, ply, comment, move.From, move.To));
            }
            catch (FormatException ex)
            {
                error = new(number, $"SAN «{token.San}», символ {token.Offset + 1}: {ex.Message}", token.Offset + 1);
                break;
            }
        }

        return new(moves.AsReadOnly(), positions.AsReadOnly(), error);
    }

    private static string? Combine(List<string> comments) => comments.Count > 0 ? string.Join(Environment.NewLine, comments) : null;
    private static Dictionary<string, string> NewHeaders() => new(StringComparer.OrdinalIgnoreCase);
    private sealed record PendingMove(string San, int Offset)
    {
        public List<string> Comments { get; } = [];
        public List<string> Nags { get; } = [];
    }
}
