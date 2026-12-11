using Android.Content;
using ChessNavigator.Core;
using ChessNavigator.Infrastructure;

namespace ChessNavigator.Mobile;

internal sealed class MobileLibrary
{
    private readonly Context context;
    private readonly string featured;
    private readonly PgnLibrary library;

    public MobileLibrary(Context context)
    {
        this.context = context;
        var files = context.FilesDir!.AbsolutePath;
        featured = Path.Combine(files, "featured");
        library = new(new FilePgnReader(new PgnReader(new GeraPositionEngine())),
            featured, Path.Combine(files, "library"));
    }

    public LibraryScan Load()
    {
        Directory.CreateDirectory(featured);
        foreach (var name in context.Assets!.List("featured") ?? [])
        {
            using var bundled = context.Assets.Open($"featured/{name}");
            using var target = File.Create(Path.Combine(featured, name));
            bundled.CopyTo(target);
        }
        return library.Scan();
    }

    public LibraryDocument Import(global::Android.Net.Uri uri, IReadOnlySet<string> knownDocuments)
    {
        var resolver = context.ContentResolver!;
        const string displayNameColumn = "_display_name";
        using var cursor = resolver.Query(uri, [displayNameColumn], null, null, null);
        string? name = cursor?.MoveToFirst() == true ? cursor.GetString(0) : null;
        name = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(name) || name is "." or "..")
            name = "Партии.pgn";

        var directory = Directory.CreateDirectory(Path.Combine(context.CacheDir!.AbsolutePath, Guid.NewGuid().ToString("N")));
        var path = Path.Combine(directory.FullName, name);
        try
        {
            using (var stream = resolver.OpenInputStream(uri) ?? throw new IOException("Файл недоступен."))
            using (var target = File.Create(path))
                stream.CopyTo(target);
            return library.Import(path, knownDocuments);
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }
    }
}
