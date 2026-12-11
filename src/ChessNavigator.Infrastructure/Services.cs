using System.Text;
using System.Text.Json;
using ChessNavigator.Core;

namespace ChessNavigator.Infrastructure;

public sealed class FilePgnReader(IPgnReader inner)
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public PgnDocument ReadFile(string path)
    {
        using var file = File.OpenRead(path);
        return Read(file);
    }

    internal PgnDocument Read(Stream file)
    {
        // StreamReader's BOM detection would also accept UTF-16 and UTF-32.
        using var reader = new StreamReader(file, StrictUtf8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        return inner.Read(reader.ReadToEnd());
    }
}

public sealed class JsonSettingsStore(string? path = null) : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string path = Path.GetFullPath(path ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChessNavigator", "settings.json"));

    public ApplicationSettings Load(out string? warning)
    {
        warning = null;
        try
        {
            var settings = JsonSerializer.Deserialize<ApplicationSettings>(File.ReadAllText(path))
                ?? throw new JsonException("Ожидался объект настроек.");
            if (settings.Theme is not ("Light" or "Dark") ||
                settings.BoardScheme is not ("Classic" or "Blue") || settings.LastOpenDirectory is null)
                throw new JsonException("Неизвестное значение настройки.");
            return settings;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            warning = "Настройки не прочитаны. Используются значения по умолчанию.";
            return new();
        }
    }

    public void Save(ApplicationSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, settings, Options);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
