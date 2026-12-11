using Android.App;
using Android.Content;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using ChessNavigator.Core;
using ChessNavigator.Infrastructure;
using ColorStateList = Android.Content.Res.ColorStateList;

namespace ChessNavigator.Mobile;

[Activity(Name = "org.chessnavigator.app.MainActivity", MainLauncher = true, Exported = true,
    Theme = "@android:style/Theme.Material.Light.NoActionBar")]
public sealed class MainActivity : Activity
{
    private const int OpenPgnRequest = 100;
    private static readonly Color Ink = Color.Rgb(23, 47, 38);
    private static readonly Color Paper = Color.Rgb(244, 241, 229);
    private static readonly Color Surface = Color.Rgb(255, 253, 245);
    private static readonly Color Muted = Color.Rgb(74, 98, 86);
    private static readonly Color Gold = Color.Rgb(227, 190, 119);
    private static readonly Color Selected = Color.Rgb(220, 233, 214);

    private readonly Dictionary<string, LibraryDocument> documents = new(StringComparer.Ordinal);
    private readonly NavigationSession navigation = new();
    private MobileLibrary library = null!;
    private LinearLayout root = null!;
    private BoardView? board;
    private TextView? progress;
    private TextView? currentMove;
    private TextView? comment;
    private SeekBar? slider;
    private HorizontalScrollView? moveStrip;
    private readonly List<Button> moveButtons = [];
    private Button[] navigationButtons = [];
    private int displayedPly;
    private string? documentId;
    private bool fromWhite = true;
    private bool busy;
    private string query = "";
    private string status = "";
    private bool CanUpdateUi => !IsFinishing && !IsDestroyed;

    protected override async void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        library = new(this);
        fromWhite = GetPreferences(FileCreationMode.Private)?.GetBoolean("fromWhite", true) ?? true;
        query = savedInstanceState?.GetString("query") ?? "";
        navigation.PositionChanged += (_, _) => RenderPosition();
        busy = true;
        status = "Загружаем библиотеку…";
        ShowLibrary();
        try
        {
            var scan = await Task.Run(library.Load);
            foreach (var item in scan.Documents)
                documents.TryAdd(item.Id, item);
            status = scan.Errors.Count > 0 ? scan.Errors[0] : "";
        }
        catch (Exception ex) when (PgnLibrary.IsFileError(ex) || ex is Java.IO.IOException)
        {
            status = $"Не удалось открыть библиотеку: {ex.Message}";
        }
        finally
        {
            busy = false;
            if (CanUpdateUi)
            {
                string? previousDocument = savedInstanceState?.GetString("document");
                int previousGame = savedInstanceState?.GetInt("game") ?? 0;
                PgnGame? previous = previousDocument is not null && documents.TryGetValue(previousDocument, out var saved)
                    ? saved.Document.Games.FirstOrDefault(game => game.Number == previousGame)
                    : null;
                if (previous is null)
                    ShowLibrary();
                else
                    ShowGame(previousDocument!, previous, savedInstanceState?.GetInt("ply") ?? 0);
            }
        }
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        outState.PutString("query", query);
        if (documentId is not null && navigation.Game is { } game)
        {
            outState.PutString("document", documentId);
            outState.PutInt("game", game.Number);
            outState.PutInt("ply", navigation.PlyIndex);
        }
        base.OnSaveInstanceState(outState);
    }

    private void ShowLibrary()
    {
        board = null;
        progress = currentMove = comment = null;
        slider = null;
        moveStrip = null;
        moveButtons.Clear();
        documentId = null;
        navigationButtons = [];
        navigation.Clear();
        NewScreen();
        var heading = Column();
        heading.SetBackgroundColor(Ink);
        heading.SetPadding(Dp(18), Dp(17), Dp(18), Dp(15));
        heading.AddView(Text("Шахматный навигатор", 25, Paper, serif: true));
        var import = ActionButton("Добавить PGN", ChooseFile, primary: true);
        import.Enabled = !busy;
        Add(heading, import, 12);
        root.AddView(heading);

        var content = Column();
        content.SetPadding(Dp(16), Dp(14), Dp(16), Dp(16));
        var scroll = new ScrollView(this) { FillViewport = true };
        scroll.AddView(content);
        root.AddView(scroll, new LinearLayout.LayoutParams(-1, 0, 1));
        content.AddView(Text("Библиотека партий", 23, Ink, serif: true));
        var search = new EditText(this)
        {
            Hint = "Игрок, турнир или файл",
            Text = query,
            InputType = global::Android.Text.InputTypes.ClassText
        };
        search.SetSingleLine(true);
        search.SetTextColor(Ink);
        search.SetHintTextColor(Muted);
        search.SetPadding(Dp(12), Dp(8), Dp(12), Dp(8));
        search.Background = Rounded(Surface);
        Add(content, search, 10);
        if (status.Length > 0)
            Add(content, Text(status, 14, Muted), 10);

        var rows = Column();
        Add(content, rows, 8);
        search.TextChanged += (_, _) =>
        {
            query = search.Text ?? "";
            FillRows();
        };
        FillRows();

        void FillRows()
        {
            rows.RemoveAllViews();
            var games = documents.Values.SelectMany(document => document.Document.Games.Select(game => (document, game)))
                .OrderByDescending(entry => entry.game.Date == "?" ? "" : entry.game.Date, StringComparer.Ordinal);
            string filter = query.Trim();
            foreach (var (document, game) in games)
            {
                var name = GameTitle(game);
                if (!name.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                    !game.Event.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                    !document.FileName.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var row = Column();
                row.Background = Rounded(Surface);
                row.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
                row.AddView(Text(name, 17, Ink, serif: true));
                Add(row, Text(Caption(game), 13, Muted), 4);
                row.Clickable = row.Focusable = true;
                row.Click += (_, _) => ShowGame(document.Id, game);
                Add(rows, row, 8);
            }
            if (rows.ChildCount == 0 && !busy)
                Add(rows, Text("Партии не найдены.", 14, Muted), 8);
        }
    }

    private void ShowGame(string id, PgnGame game, int ply = 0)
    {
        documentId = id;
        displayedPly = 0;
        moveButtons.Clear();
        NewScreen();
        var heading = Column();
        heading.SetBackgroundColor(Ink);
        heading.SetPadding(Dp(12), Dp(6), Dp(12), Dp(6));
        var back = ActionButton("‹ Библиотека", ShowLibrary, primary: true);
        heading.AddView(back, new LinearLayout.LayoutParams(-2, -2));
        root.AddView(heading);

        var content = Column();
        content.SetPadding(Dp(14), Dp(12), Dp(14), Dp(18));
        var scroll = new ScrollView(this) { FillViewport = true };
        scroll.AddView(content);
        root.AddView(scroll, new LinearLayout.LayoutParams(-1, 0, 1));
        content.AddView(Text(GameTitle(game), 22, Ink, serif: true));
        Add(content, Text(Caption(game), 13, Muted), 4);

        board = new BoardView(this);
        // Keep the board usable in landscape without pushing all replay controls off screen.
        int side = Math.Max(Dp(120), Math.Min(Resources!.DisplayMetrics!.WidthPixels - Dp(28),
            Resources.DisplayMetrics.HeightPixels - Dp(210)));
        var boardLayout = new LinearLayout.LayoutParams(side, side) { Gravity = GravityFlags.CenterHorizontal, TopMargin = Dp(10) };
        content.AddView(board, boardLayout);

        var controls = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        navigationButtons =
        [
            ActionButton("⏮", navigation.First, description: "В начало"),
            ActionButton("‹", navigation.Previous, description: "Предыдущий полуход"),
            ActionButton("›", navigation.Next, primary: true, description: "Следующий полуход"),
            ActionButton("⏭", navigation.Last, description: "В конец"),
            ActionButton("↻", Flip, description: "Развернуть доску")
        ];
        foreach (var button in navigationButtons)
            controls.AddView(button, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = Dp(3), RightMargin = Dp(3) });
        Add(content, controls, 8);
        progress = Text("", 14, Ink);
        progress.Gravity = GravityFlags.CenterHorizontal;
        Add(content, progress, 4);
        slider = new SeekBar(this) { Max = game.Moves.Count, ContentDescription = "Перейти к полуходу" };
        slider.ProgressTintList = ColorStateList.ValueOf(Muted);
        slider.ThumbTintList = ColorStateList.ValueOf(Muted);
        slider.ProgressChanged += (_, args) =>
        {
            if (args.FromUser)
                navigation.GoToPly(args.Progress);
        };
        content.AddView(slider, new LinearLayout.LayoutParams(-1, Dp(40)));

        var moves = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        foreach (var move in game.Moves)
        {
            var label = MoveLabel(move);
            var button = ActionButton(label, () => navigation.GoToPly(move.PlyIndex));
            moves.AddView(button, new LinearLayout.LayoutParams(-2, -2) { RightMargin = Dp(6) });
            moveButtons.Add(button);
        }
        moveStrip = new HorizontalScrollView(this);
        moveStrip.AddView(moves);
        content.AddView(moveStrip);
        currentMove = Text("", 17, Ink, serif: true);
        Add(content, currentMove, 12);
        comment = Text("", 14, Muted);
        Add(content, comment, 5);
        if ((game.StructuralError ?? game.ReplayError) is { } issue)
            Add(content, Text(issue.Message, 14, Color.Rgb(125, 45, 28)), 8);
        else if (game.HasVariations)
            Add(content, Text("Показана только основная линия.", 13, Muted), 8);
        navigation.Select(game, ply);
    }

    private void RenderPosition()
    {
        if (board is null || navigation.Game is not { } game)
            return;
        int ply = navigation.PlyIndex;
        board.Show(navigation.Current, fromWhite);
        progress!.Text = $"Полуход {ply} из {game.Moves.Count}";
        currentMove!.Text = ply == 0 ? "Начальная позиция" : MoveLabel(game.Moves[ply - 1]);
        comment!.Text = navigation.Current?.Comment ?? "";
        comment.Visibility = comment.Text!.Length > 0 ? ViewStates.Visible : ViewStates.Gone;
        slider!.Progress = ply;
        if (displayedPly != ply)
        {
            if (displayedPly > 0)
                moveButtons[displayedPly - 1].BackgroundTintList = ColorStateList.ValueOf(Selected);
            if (ply > 0)
            {
                var button = moveButtons[ply - 1];
                button.BackgroundTintList = ColorStateList.ValueOf(Gold);
                var strip = moveStrip!;
                strip.Post(() => strip.SmoothScrollTo(Math.Max(0, button.Left - strip.Width / 3), 0));
            }
            displayedPly = ply;
        }
        navigationButtons[0].Enabled = navigationButtons[1].Enabled = ply > 0;
        navigationButtons[2].Enabled = navigationButtons[3].Enabled = ply < game.Moves.Count;
    }

    private void Flip()
    {
        fromWhite = !fromWhite;
        GetPreferences(FileCreationMode.Private)?.Edit()?.PutBoolean("fromWhite", fromWhite)?.Apply();
        RenderPosition();
    }

    private void ChooseFile()
    {
        using var picker = new Intent(Intent.ActionOpenDocument);
        picker.SetType("*/*");
        picker.AddCategory(Intent.CategoryOpenable);
#pragma warning disable CA1422 // Native document picker uses the Activity result callback.
        StartActivityForResult(picker, OpenPgnRequest);
    }

    protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != OpenPgnRequest || resultCode != Result.Ok || data?.Data is not { } uri)
            return;
        busy = true;
        status = "Добавляем файл…";
        ShowLibrary();
        try
        {
            var known = documents.Keys.ToHashSet(StringComparer.Ordinal);
            var entry = await Task.Run(() => library.Import(uri, known));
            status = documents.TryAdd(entry.Id, entry)
                ? $"Добавлено партий: {entry.Document.Games.Count}."
                : "Этот файл уже есть в библиотеке.";
            query = "";
        }
        catch (Exception ex) when (PgnLibrary.IsFileError(ex) || ex is Java.Lang.SecurityException or Java.IO.IOException)
        {
            status = $"Не удалось добавить файл: {ex.Message}";
        }
        finally
        {
            busy = false;
            if (CanUpdateUi)
                ShowLibrary();
        }
    }

    public override void OnBackPressed()
    {
        if (board is not null)
            ShowLibrary();
        else
            base.OnBackPressed();
    }
#pragma warning restore CA1422

    private void NewScreen()
    {
        root = Column();
        root.SetBackgroundColor(Paper);
        root.FocusableInTouchMode = true;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
            root.SetOnApplyWindowInsetsListener(new SystemBars());
        SetContentView(root);
    }

    private LinearLayout Column() => new(this) { Orientation = Orientation.Vertical };

    private TextView Text(string text, int size, Color color, bool serif = false)
    {
        var label = new TextView(this) { Text = text, TextSize = size };
        label.SetTextColor(color);
        if (serif)
            label.Typeface = Typeface.Serif;
        return label;
    }

    private Button ActionButton(string label, Action action, bool primary = false, string? description = null)
    {
        var button = new Button(this)
        {
            Text = label, TextSize = 14, ContentDescription = description ?? label,
            BackgroundTintList = ColorStateList.ValueOf(primary ? Gold : Selected)
        };
        button.SetAllCaps(false);
        button.SetPadding(Dp(10), 0, Dp(10), 0);
        button.SetTextColor(Ink);
        button.Click += (_, _) => action();
        return button;
    }

    private global::Android.Graphics.Drawables.GradientDrawable Rounded(Color fill)
    {
        var background = new global::Android.Graphics.Drawables.GradientDrawable();
        background.SetColor(fill);
        background.SetCornerRadius(Dp(8));
        return background;
    }

    private void Add(LinearLayout parent, View child, int top)
    {
        parent.AddView(child, new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(top) });
    }

    private int Dp(int value) => (int)Math.Round(value * (Resources?.DisplayMetrics?.Density ?? 1));
    private static string GameTitle(PgnGame game) => $"{game.White} — {game.Black}";
    private static string Caption(PgnGame game) => string.Join(" · ", new[]
    {
        game.Event, game.Date, game.Round == "?" ? "" : $"Партия {game.Round}",
        game.Result == "1/2-1/2" ? "½–½" : game.Result
    }.Where(part => part is not ("" or "?" or "*")));
    private static string MoveLabel(MoveInfo move) =>
        $"{move.FullMoveNumber}{(move.IsWhite ? "." : "…")} {move.San}";

    private sealed class SystemBars : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View view, WindowInsets insets)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                var bars = insets.GetInsets(WindowInsets.Type.SystemBars());
                view.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
            }
            return insets;
        }
    }
}
