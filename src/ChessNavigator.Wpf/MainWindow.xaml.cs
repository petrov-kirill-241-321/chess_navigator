using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace ChessNavigator.Wpf;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel vm;

    public MainWindow() : this(new MainWindowViewModel(
        new Infrastructure.PgnLibrary(
            new Infrastructure.FilePgnReader(new Core.PgnReader(new Infrastructure.GeraPositionEngine())),
            Path.Combine(AppContext.BaseDirectory, "featured"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChessNavigator", "library")),
        new Infrastructure.JsonSettingsStore()))
    {
    }

    private MainWindow(MainWindowViewModel viewModel)
    {
        vm = viewModel;
        InitializeComponent();
        DataContext = vm;
        vm.Session.PositionChanged += (_, _) => RenderBoard();
        ApplyAppearance();
    }

    internal Task InitializeAsync() => vm.InitializeAsync();
    internal Task LoadAsync(string path, int game = 1, int ply = 0) => vm.ImportAsync([path], game, ply);

    private async void OpenClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Шахматные партии (*.pgn)|*.pgn|Все файлы (*.*)|*.*",
            Multiselect = true,
            InitialDirectory = Directory.Exists(vm.Settings.LastOpenDirectory) ? vm.Settings.LastOpenDirectory : ""
        };
        if (dialog.ShowDialog(this) == true)
            await vm.ImportAsync(dialog.FileNames);
    }

    private void FlipClick(object sender, RoutedEventArgs e)
    {
        vm.Settings.BoardFromWhite = !vm.Settings.BoardFromWhite;
        vm.SaveSettings();
        RenderBoard();
    }

    private void SettingsClick(object sender, RoutedEventArgs e)
    {
        var dark = new CheckBox { Content = "Тёмная тема", IsChecked = vm.Settings.Theme == "Dark" };
        var blue = new CheckBox { Content = "Сине-серая доска", IsChecked = vm.Settings.BoardScheme == "Blue" };
        var flipped = new CheckBox { Content = "Чёрные снизу", IsChecked = !vm.Settings.BoardFromWhite };
        var highlight = new CheckBox { Content = "Подсветка последнего хода", IsChecked = vm.Settings.HighlightLastMove };
        var save = new Button { Content = "Сохранить", IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new StackPanel { Margin = new Thickness(18) };
        foreach (var control in new Control[] { dark, blue, flipped, highlight, save })
        {
            control.Margin = new Thickness(0, 0, 0, 10);
            panel.Children.Add(control);
        }
        var dialog = new Window
        {
            Title = "Настройки", Owner = this, Content = panel, SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize
        };
        save.Click += (_, _) => dialog.DialogResult = true;
        if (dialog.ShowDialog() != true)
            return;
        vm.Settings.Theme = dark.IsChecked == true ? "Dark" : "Light";
        vm.Settings.BoardScheme = blue.IsChecked == true ? "Blue" : "Classic";
        vm.Settings.BoardFromWhite = flipped.IsChecked != true;
        vm.Settings.HighlightLastMove = highlight.IsChecked == true;
        vm.SaveSettings();
        ApplyAppearance();
    }

    private void HelpClick(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this, """
            Просмотрщик обычных шахматных партий из PGN. Свободные ходы недоступны.
            Ctrl+O — добавить файлы в библиотеку; Ctrl+F — найти партию; F1 — справка.
            Встроенные и ранее добавленные партии появляются в списке автоматически.
            ← / → — предыдущий / следующий полуход; Home / End — начало / конец.
            Выберите ход в списке, чтобы увидеть позицию после него.
            Партии нумеруются с 1; полуход 0 — старт записи, в том числе из FEN.
            Показывается только основная линия; альтернативные варианты не воспроизводятся.
            Поддерживаются файлы UTF-8. Chess960 не поддерживается.

            GUI: ChessNavigator.exe --file "партии.pgn" --game 2 --ply 8
            CLI: list "партии.pgn" [--json]
            CLI: show "партии.pgn" --game 1 --ply 10 --format fen
            CLI: validate "партии.pgn" --json
            """, "Справка");
    }

    private void HandleKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1)
            HelpClick(sender, e);
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O)
            OpenClick(sender, e);
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
            Search.Focus();
        else if (Keyboard.Modifiers == ModifierKeys.None && Keyboard.FocusedElement is not TextBox)
        {
            var command = e.Key switch
            {
                Key.Left => vm.Previous, Key.Right => vm.Next,
                Key.Home => vm.First, Key.End => vm.Last, _ => null
            };
            if (command is null)
                return;
            if (command.CanExecute(null))
                command.Execute(null);
        }
        else
            return;
        e.Handled = true;
    }

    private void ScrollToMove(object sender, SelectionChangedEventArgs e)
    {
        if (MovesList.SelectedItem is { } move)
            MovesList.ScrollIntoView(move);
    }

    private void ApplyAppearance()
    {
        bool dark = vm.Settings.Theme == "Dark";
        Resources["Paper"] = Brush(dark ? "#14231F" : "#EEEDE5");
        Resources["Surface"] = Brush(dark ? "#20342E" : "#FBFAF4");
        Resources["Ink"] = Brush(dark ? "#F4F0E2" : "#172C25");
        Resources["Muted"] = Brush(dark ? "#BBCAC1" : "#51655A");
        Resources["Line"] = Brush(dark ? "#41574D" : "#CDCFC0");
        Resources["Hover"] = Brush(dark ? "#2E493D" : "#E8EEE3");
        Resources["Selected"] = Brush(dark ? "#365B4A" : "#DCE9D6");
        Background = (Brush)Resources["Paper"];
        RenderBoard();
    }

    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));

    private void RenderBoard()
    {
        BoardGrid.Children.Clear();
        BoardGrid.RowDefinitions.Clear();
        BoardGrid.ColumnDefinitions.Clear();
        for (int i = 0; i < 8; i++)
        {
            BoardGrid.RowDefinitions.Add(new());
            BoardGrid.ColumnDefinitions.Add(new());
        }

        var position = vm.Session.Current;
        string fallback = vm.Session.Game is null
            ? "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR"
            : "8/8/8/8/8/8/8/8";
        var placement = (position?.Fen ?? fallback).Split(' ')[0];
        var pieces = placement.Where(c => c != '/')
            .SelectMany(c => c is >= '1' and <= '8' ? new string(' ', c - '0') : c.ToString()).ToArray();
        if (pieces.Length != 64)
            return;

        bool blue = vm.Settings.BoardScheme == "Blue";
        var light = Brush(blue ? "#DFE9EE" : "#E8E2CD");
        var dark = Brush(blue ? "#6A889C" : "#678278");
        var accent = Brush("#D8B85A");
        for (int row = 0; row < 8; row++)
        for (int col = 0; col < 8; col++)
        {
            int index = row * 8 + col;
            if (!vm.Settings.BoardFromWhite)
                index = 63 - index;
            string square = $"{(char)('a' + index % 8)}{8 - index / 8}";
            var cell = new Grid
            {
                Background = vm.Settings.HighlightLastMove &&
                    (square == position?.LastMoveFrom || square == position?.LastMoveTo)
                        ? accent : (row + col) % 2 == 0 ? light : dark
            };
            if (PieceDrawing.Create(pieces[index]) is { } figure)
                cell.Children.Add(figure);
            if (col == 0)
                AddCoordinate(square[1..], HorizontalAlignment.Left, VerticalAlignment.Top);
            if (row == 7)
                AddCoordinate(square[..1], HorizontalAlignment.Right, VerticalAlignment.Bottom);
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, col);
            BoardGrid.Children.Add(cell);

            void AddCoordinate(string label, HorizontalAlignment horizontal, VerticalAlignment vertical)
            {
                cell.Children.Add(new TextBlock
                {
                    Text = label, Margin = new Thickness(4, 1, 4, 1), FontSize = 10,
                    Foreground = Brush("#10241C"), FontWeight = FontWeights.Bold,
                    HorizontalAlignment = horizontal, VerticalAlignment = vertical
                });
            }
        }
    }
}
