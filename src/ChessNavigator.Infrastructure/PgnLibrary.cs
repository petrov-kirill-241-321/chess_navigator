using System.Security.Cryptography;
using ChessNavigator.Core;

namespace ChessNavigator.Infrastructure;

public sealed record LibraryDocument(string Id, string FileName, PgnDocument Document);

public sealed record LibraryScan(IReadOnlyList<LibraryDocument> Documents, IReadOnlyList<string> Errors);

public sealed class PgnLibrary(FilePgnReader reader, string bundledDirectory, string userDirectory)
{
    public LibraryScan Scan()
    {
        var documents = new Dictionary<string, LibraryDocument>(StringComparer.Ordinal);
        var errors = new List<string>();
        ScanDirectory(bundledDirectory, recursive: false);
        ScanDirectory(userDirectory, recursive: true);
        return new(documents.Values.ToArray(), errors.AsReadOnly());

        void ScanDirectory(string directory, bool recursive)
        {
            try
            {
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = recursive,
                    IgnoreInaccessible = false,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                foreach (var path in Directory.EnumerateFiles(directory, "*.pgn", options))
                {
                    try
                    {
                        using var stream = File.OpenRead(path);
                        var document = ReadDocument(path, stream);
                        if (document.Document.Games.Count > 0)
                            documents.TryAdd(document.Id, document);
                    }
                    catch (Exception ex) when (IsFileError(ex))
                    {
                        errors.Add($"{Path.GetFileName(path)}: {ex.Message}");
                    }
                }
            }
            catch (DirectoryNotFoundException)
            {
                // A fresh user library need not exist before the first import.
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                errors.Add($"{directory}: {ex.Message}");
            }
        }
    }

    public LibraryDocument Import(string path, IReadOnlySet<string>? knownDocuments = null)
    {
        using var source = File.OpenRead(path);
        var document = ReadDocument(path, source);
        if (document.Document.Games.Count == 0)
            throw new InvalidDataException("В файле нет партий.");
        if (knownDocuments?.Contains(document.Id) == true)
            return document;

        // Content-based storage avoids conflicts between equally named source files.
        var directory = Directory.CreateDirectory(Path.Combine(userDirectory, document.Id)).FullName;
        if (Directory.EnumerateFiles(directory, "*.pgn").Any())
            return document;

        string destination = Path.Combine(directory, Path.GetFileNameWithoutExtension(document.FileName) + ".pgn");
        string temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            source.Position = 0;
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                source.CopyTo(output);
                output.Flush(flushToDisk: true);
            }
            try
            {
                File.Move(temporary, destination);
            }
            catch (IOException) when (File.Exists(destination))
            {
                // Another instance finished importing the same file.
            }
        }
        finally
        {
            File.Delete(temporary);
        }

        return document;
    }

    public static bool IsFileError(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or ArgumentException;

    private LibraryDocument ReadDocument(string path, FileStream stream)
    {
        string id = Convert.ToHexString(SHA256.HashData(stream));
        stream.Position = 0;
        return new(id, Path.GetFileName(path), reader.Read(stream));
    }
}
