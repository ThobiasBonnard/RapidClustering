namespace NbaArchetypes;

internal sealed record Label(double X, double Y, double Left, double Top, double Width, double Distance)
{
    public const double Height = 14;
    private const double WidthPerLetter = 7.6;
    private const double Gap = 8;
    private const double DotRadius = 5;

    private static readonly double[] _distances = [0, 12, 24, 40, 60];

    private static readonly (double X, double Y)[] _directions =
        [(1, 0), (-1, 0), (0, -1), (0, 1), (1, -1), (-1, -1), (1, 1), (-1, 1)];

    public double Right => Left + Width;

    public double Bottom => Top + Height;

    public static IEnumerable<Label> FindPlacesAround(double x, double y, string text)
    {
        var width = text.Length * WidthPerLetter;
        return
            from distance in _distances
            from direction in _directions
            let centerX = x + (direction.X * (Gap + distance + (width / 2)))
            let centerY = y + (direction.Y * (Gap + distance + (Height / 2)))
            select new Label(x, y, centerX - (width / 2), centerY - (Height / 2), width, distance);
    }

    public double LinkX => Math.Clamp(X, Left, Right);

    public double LinkY => Math.Clamp(Y, Top, Bottom);

    public bool Covers(double x, double y) =>
        x > Left - DotRadius && x < Right + DotRadius && y > Top - DotRadius && y < Bottom + DotRadius;

    public bool HasLinkOver(double x, double y)
    {
        var (linkWidth, linkHeight) = (LinkX - X, LinkY - Y);
        var length = Math.Sqrt((linkWidth * linkWidth) + (linkHeight * linkHeight));
        var along = (((x - X) * linkWidth) + ((y - Y) * linkHeight)) / length;
        var away = Math.Abs(((x - X) * linkHeight) - ((y - Y) * linkWidth)) / length;
        return along > DotRadius && along < length && away < DotRadius;
    }

    public bool Touches(Label other) =>
        Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
}
