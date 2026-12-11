using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ChessNavigator.Wpf;

internal static class PieceDrawing
{
    private static readonly IReadOnlyDictionary<char, Geometry> Shapes = new Dictionary<char, Geometry>
    {
        ['P'] = Geometry.Parse("M 21,32 Q 16,30 18,24 Q 20,18 25,18 Q 31,18 32,24 Q 34,30 29,32 L 32,42 L 36,45 L 36,49 L 14,49 L 14,45 L 18,42 Z"),
        ['R'] = Geometry.Parse("M 13,16 L 19,16 L 19,22 L 22,22 L 22,16 L 28,16 L 28,22 L 31,22 L 31,16 L 37,16 L 37,27 L 33,31 L 33,41 L 38,45 L 38,49 L 12,49 L 12,45 L 17,41 L 17,31 L 13,27 Z"),
        ['N'] = Geometry.Parse("M 14,49 L 14,45 L 19,40 Q 31,31 26,25 L 16,32 L 10,29 L 11,24 L 21,14 L 23,8 L 28,13 Q 40,15 40,31 L 38,44 L 40,49 Z"),
        ['B'] = Geometry.Parse("M 24,10 Q 37,21 34,29 Q 32,34 28,34 L 31,41 L 37,45 L 37,49 L 13,49 L 13,45 L 19,41 L 22,34 Q 14,34 15,26 Q 16,21 24,10 Z M 27,16 L 23,25"),
        ['Q'] = Geometry.Parse("M 8,16 L 18,27 L 16,12 L 23,24 L 25,8 L 28,24 L 34,12 L 32,27 L 42,16 L 35,36 L 34,42 L 39,46 L 39,49 L 11,49 L 11,46 L 16,42 L 15,36 Z"),
        ['K'] = Geometry.Parse("M 23,7 L 27,7 L 27,12 L 33,12 L 33,16 L 27,16 L 27,23 Q 36,16 41,23 Q 44,30 35,38 L 34,43 L 39,46 L 39,49 L 11,49 L 11,46 L 16,43 L 15,38 Q 6,30 9,23 Q 14,16 23,23 L 23,16 L 17,16 L 17,12 L 23,12 Z")
    };

    public static FrameworkElement? Create(char piece)
    {
        if (!Shapes.TryGetValue(char.ToUpperInvariant(piece), out var geometry))
            return null;
        bool white = char.IsUpper(piece);
        var path = new Path
        {
            Data = geometry, Fill = white ? Brushes.FloralWhite : Brushes.DarkSlateGray,
            Stroke = white ? Brushes.DarkSlateGray : Brushes.Black, StrokeThickness = 1.5,
            StrokeLineJoin = PenLineJoin.Round
        };
        var canvas = new System.Windows.Controls.Canvas { Width = 50, Height = 54 };
        canvas.Children.Add(path);
        return new System.Windows.Controls.Viewbox { Margin = new Thickness(5), Child = canvas, IsHitTestVisible = false };
    }
}
