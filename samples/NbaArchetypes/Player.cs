using System.Globalization;

namespace NbaArchetypes;

internal sealed record Player(string Name, int Games, double MinutesPerGame, double PointsPerGame, float[] Style)
{
    private const double ReferenceMinutes = 36;

    public static string[] StyleNames { get; } =
        ["points", "rebounds", "assists", "steals", "blocks", "field goal percentage"];

    public double TotalPoints => Games * PointsPerGame;

    public static Player[] ReadAll(string path)
    {
        var lines = File.ReadAllLines(path);
        var columns = lines[0].Split(',');
        return [.. lines.Skip(1).Select(line => Read(columns, line.Split(',')))];
    }

    private static Player Read(string[] columns, string[] values)
    {
        double Number(string column) =>
            double.Parse(values[Array.IndexOf(columns, column)], CultureInfo.InvariantCulture);

        var minutes = Number("Minutes");
        float PerReferenceMinutes(string column) => (float)(Number(column) / minutes * ReferenceMinutes);

        return new Player(
            values[Array.IndexOf(columns, "Player")],
            (int)Number("Games"),
            minutes,
            Number("Points"),
            [
                PerReferenceMinutes("Points"),
                PerReferenceMinutes("Rebounds"),
                PerReferenceMinutes("Assists"),
                PerReferenceMinutes("Steals"),
                PerReferenceMinutes("Blocks"),
                (float)Number("FieldGoalPercentage") * 100,
            ]);
    }
}
