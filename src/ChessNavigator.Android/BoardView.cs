using Android.Content;
using Android.Graphics;
using Android.Views;
using ChessNavigator.Core;
using Path = Android.Graphics.Path;

namespace ChessNavigator.Mobile;

internal sealed class BoardView(Context context) : View(context)
{
    private static readonly Color LightSquare = Color.Rgb(232, 226, 205);
    private static readonly Color DarkSquare = Color.Rgb(103, 130, 120);
    private static readonly Color Highlight = Color.Rgb(216, 184, 90);
    private static readonly Color Ink = Color.Rgb(23, 47, 38);
    private static readonly Color Ivory = Color.Rgb(255, 246, 224);
    private static readonly IReadOnlyDictionary<char, Path> Pieces = new Dictionary<char, Path>
    {
        ['P'] = P(), ['R'] = R(), ['N'] = N(), ['B'] = B(), ['Q'] = Q(), ['K'] = K()
    };

    private readonly Paint paint = new(PaintFlags.AntiAlias);
    private PositionSnapshot? position;
    private char[] squares = new char[64];
    private bool fromWhite = true;

    public void Show(PositionSnapshot? snapshot, bool white)
    {
        position = snapshot;
        fromWhite = white;
        var placement = snapshot?.Fen.Split(' ')[0] ?? "8/8/8/8/8/8/8/8";
        squares = placement.Where(c => c != '/')
            .SelectMany(c => c is >= '1' and <= '8' ? new string(' ', c - '0') : c.ToString()).ToArray();
        ContentDescription = snapshot is null ? "Доска" : $"Доска после полухода {snapshot.PlyIndex}";
        Invalidate();
    }

    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        var width = MeasureSpec.GetSize(widthMeasureSpec);
        var height = MeasureSpec.GetMode(heightMeasureSpec) == MeasureSpecMode.Unspecified
            ? width : Math.Min(width, MeasureSpec.GetSize(heightMeasureSpec));
        SetMeasuredDimension(width, height);
    }

    protected override void OnDraw(Canvas canvas)
    {
        base.OnDraw(canvas);
        float side = Math.Min(Width, Height);
        float edge = side / 60;
        float offset = (Width - side) / 2;
        float size = (side - 2 * edge) / 8;
        paint.Color = Ink;
        paint.SetStyle(Paint.Style.Fill);
        canvas.DrawRoundRect(offset, 0, offset + side, side, edge, edge, paint);
        if (size <= 0 || squares.Length != 64)
            return;

        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            int index = row * 8 + column;
            if (!fromWhite)
                index = 63 - index;
            string square = $"{(char)('a' + index % 8)}{8 - index / 8}";
            float x = offset + edge + column * size;
            float y = edge + row * size;
            paint.Color = square == position?.LastMoveFrom || square == position?.LastMoveTo
                ? Highlight : (row + column) % 2 == 0 ? LightSquare : DarkSquare;
            canvas.DrawRect(x, y, x + size + .1f, y + size + .1f, paint);

            char piece = squares[index];
            if (Pieces.TryGetValue(char.ToUpperInvariant(piece), out var shape))
            {
                bool white = char.IsUpper(piece);
                canvas.Save();
                canvas.Translate(x + size * .09f, y + size * .07f);
                canvas.Scale(size / 61, size / 61);
                paint.Color = white ? Ivory : Ink;
                canvas.DrawPath(shape, paint);
                paint.Color = white ? Ink : Color.Black;
                paint.StrokeWidth = 1.5f;
                paint.StrokeJoin = Paint.Join.Round;
                paint.SetStyle(Paint.Style.Stroke);
                canvas.DrawPath(shape, paint);
                paint.SetStyle(Paint.Style.Fill);
                canvas.Restore();
            }

            paint.Color = Ink;
            paint.TextSize = size * .19f;
            if (column == 0)
                canvas.DrawText(square[1..], x + size * .06f, y + size * .20f, paint);
            if (row == 7)
                canvas.DrawText(square[..1], x + size * .84f, y + size * .93f, paint);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            paint.Dispose();
        base.Dispose(disposing);
    }

    private static Path P()
    {
        var shape = new Path();
        shape.MoveTo(21, 32);
        shape.QuadTo(16, 30, 18, 24);
        shape.QuadTo(20, 18, 25, 18);
        shape.QuadTo(31, 18, 32, 24);
        shape.QuadTo(34, 30, 29, 32);
        shape.LineTo(32, 42);
        shape.LineTo(36, 45);
        shape.LineTo(36, 49);
        shape.LineTo(14, 49);
        shape.LineTo(14, 45);
        shape.LineTo(18, 42);
        shape.Close();
        return shape;
    }

    private static Path R()
    {
        var shape = new Path();
        shape.MoveTo(13, 16);
        shape.LineTo(19, 16);
        shape.LineTo(19, 22);
        shape.LineTo(22, 22);
        shape.LineTo(22, 16);
        shape.LineTo(28, 16);
        shape.LineTo(28, 22);
        shape.LineTo(31, 22);
        shape.LineTo(31, 16);
        shape.LineTo(37, 16);
        shape.LineTo(37, 27);
        shape.LineTo(33, 31);
        shape.LineTo(33, 41);
        shape.LineTo(38, 45);
        shape.LineTo(38, 49);
        shape.LineTo(12, 49);
        shape.LineTo(12, 45);
        shape.LineTo(17, 41);
        shape.LineTo(17, 31);
        shape.LineTo(13, 27);
        shape.Close();
        return shape;
    }

    private static Path N()
    {
        var shape = new Path();
        shape.MoveTo(14, 49);
        shape.LineTo(14, 45);
        shape.LineTo(19, 40);
        shape.QuadTo(31, 31, 26, 25);
        shape.LineTo(16, 32);
        shape.LineTo(10, 29);
        shape.LineTo(11, 24);
        shape.LineTo(21, 14);
        shape.LineTo(23, 8);
        shape.LineTo(28, 13);
        shape.QuadTo(40, 15, 40, 31);
        shape.LineTo(38, 44);
        shape.LineTo(40, 49);
        shape.Close();
        return shape;
    }

    private static Path B()
    {
        var shape = new Path();
        shape.MoveTo(24, 10);
        shape.QuadTo(37, 21, 34, 29);
        shape.QuadTo(32, 34, 28, 34);
        shape.LineTo(31, 41);
        shape.LineTo(37, 45);
        shape.LineTo(37, 49);
        shape.LineTo(13, 49);
        shape.LineTo(13, 45);
        shape.LineTo(19, 41);
        shape.LineTo(22, 34);
        shape.QuadTo(14, 34, 15, 26);
        shape.QuadTo(16, 21, 24, 10);
        shape.Close();
        shape.MoveTo(27, 16);
        shape.LineTo(23, 25);
        return shape;
    }

    private static Path Q()
    {
        var shape = new Path();
        shape.MoveTo(8, 16);
        shape.LineTo(18, 27);
        shape.LineTo(16, 12);
        shape.LineTo(23, 24);
        shape.LineTo(25, 8);
        shape.LineTo(28, 24);
        shape.LineTo(34, 12);
        shape.LineTo(32, 27);
        shape.LineTo(42, 16);
        shape.LineTo(35, 36);
        shape.LineTo(34, 42);
        shape.LineTo(39, 46);
        shape.LineTo(39, 49);
        shape.LineTo(11, 49);
        shape.LineTo(11, 46);
        shape.LineTo(16, 42);
        shape.LineTo(15, 36);
        shape.Close();
        return shape;
    }

    private static Path K()
    {
        var shape = new Path();
        shape.MoveTo(23, 7);
        shape.LineTo(27, 7);
        shape.LineTo(27, 12);
        shape.LineTo(33, 12);
        shape.LineTo(33, 16);
        shape.LineTo(27, 16);
        shape.LineTo(27, 23);
        shape.QuadTo(36, 16, 41, 23);
        shape.QuadTo(44, 30, 35, 38);
        shape.LineTo(34, 43);
        shape.LineTo(39, 46);
        shape.LineTo(39, 49);
        shape.LineTo(11, 49);
        shape.LineTo(11, 46);
        shape.LineTo(16, 43);
        shape.LineTo(15, 38);
        shape.QuadTo(6, 30, 9, 23);
        shape.QuadTo(14, 16, 23, 23);
        shape.LineTo(23, 16);
        shape.LineTo(17, 16);
        shape.LineTo(17, 12);
        shape.LineTo(23, 12);
        shape.Close();
        return shape;
    }
}
