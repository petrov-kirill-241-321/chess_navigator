using System.Windows;
namespace ChessNavigator.Wpf;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        await window.InitializeAsync();
        if (e.Args.Length == 0)
            return;

        string? path = null;
        int game = 1, ply = 0;
        for (int i = 0; i < e.Args.Length; i += 2)
        {
            if (i + 1 >= e.Args.Length || !ReadOption(e.Args[i], e.Args[i + 1]))
            {
                MessageBox.Show(window, "Используйте --file <путь> [--game N] [--ply K].", "Параметры запуска");
                return;
            }
        }
        if (path is not null)
            await window.LoadAsync(path, game, ply);
        else
            MessageBox.Show(window, "Укажите путь через --file.", "Параметры запуска");

        bool ReadOption(string option, string value)
        {
            switch (option)
            {
                case "--file": path = value; return !string.IsNullOrWhiteSpace(value);
                case "--game": return int.TryParse(value, out game) && game > 0;
                case "--ply": return int.TryParse(value, out ply) && ply >= 0;
                default: return false;
            }
        }
    }
}
