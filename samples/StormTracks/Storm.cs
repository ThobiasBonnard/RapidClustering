namespace StormTracks;

internal sealed record Storm(string Name, DateOnly Start, int MaxWindInKnots, bool HitLand, Position[] Track)
{
    private const int HurricaneKnots = 64;
    private const int MajorHurricaneKnots = 96;

    public Position Birthplace => Track[0];

    public bool IsHurricane => MaxWindInKnots >= HurricaneKnots;

    public bool IsMajorHurricane => MaxWindInKnots >= MajorHurricaneKnots;

    public static Storm[] ReadAll(string path) => [.. File.ReadLines(path).Skip(1).Select(Parse)];

    private static Storm Parse(string line)
    {
        var fields = line.Split(',');
        var start = DateOnly.ParseExact(fields[2], "yyyy-MM-dd");
        var coordinates = fields[5].Split(' ').Select(float.Parse);
        return new Storm(
            $"{fields[1]} {start.Year}",
            start,
            int.Parse(fields[3]),
            bool.Parse(fields[4]),
            [.. coordinates.Chunk(2).Select(pair => new Position(pair[0], pair[1]))]);
    }
}
