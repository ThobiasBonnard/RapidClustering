using System.Net;
using System.Text;

namespace NbaArchetypes;

internal static class StyleMap
{
    private const int Columns = 2;
    private const int PanelWidth = 480;
    private const int PanelHeight = 270;
    private const int Margin = 24;
    private const int TitleHeight = 76;
    private const int PanelTitleHeight = 48;
    private const int PlotHeight = PanelHeight - PanelTitleHeight - 20;
    private const int PlotWidth = PanelWidth - 24;
    private const int PlayersToName = 6;

    private const string Theme = """
        .surface { fill: #ffffff } .title { fill: #191919; font: 600 20px system-ui, sans-serif }
        .heading { fill: #191919; font: 600 14px system-ui, sans-serif } .note { fill: #666666; font: 12px system-ui, sans-serif }
        .label { fill: #191919; font: 12px system-ui, sans-serif; paint-order: stroke; stroke: #ffffff; stroke-width: 3px }
        .typical { font-weight: 700 } .axis { stroke: #d9d9d9 } .link { stroke: #8c8c8c } .other { fill: #dcdcdc } .player { fill: #257de0; stroke: #ffffff }
        @media (prefers-color-scheme: dark) {
          .surface { fill: #191919 } .title, .heading { fill: #efefef } .note { fill: #9c9c9c }
          .label { fill: #efefef; stroke: #191919 } .axis { stroke: #3d3d3d } .other { fill: #3a3a3a }
          .player { fill: #338ced; stroke: #191919 }
        }
        """;

    public static void Save(string path, Style[] styles, Player[] players, League league)
    {
        var positions = Place(players, league);
        var rows = (styles.Length + Columns - 1) / Columns;
        var width = (Columns * PanelWidth) + (2 * Margin);
        var height = TitleHeight + (rows * PanelHeight) + Margin;
        var svg = new StringBuilder();
        svg.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" role=\"img\">");
        svg.AppendLine($"<title>{styles.Length} playing styles of {players.Length} NBA players</title>");
        svg.AppendLine($"<style>{Theme}</style>");
        svg.AppendLine($"<rect class=\"surface\" width=\"{width}\" height=\"{height}\"/>");
        AddText(svg, "title", Margin, 32, $"{styles.Length} playing styles of {players.Length} NBA players");
        AddText(
            svg,
            "note",
            Margin,
            54,
            "Each dot is a player. Higher: more points. To the left: more assists. To the right: more rebounds and " +
            "blocks, and a better shooting percentage.");

        svg.AppendLine("<defs><g id=\"everyone\" class=\"other\">");
        foreach (var (x, y) in positions.Values)
        {
            svg.AppendLine($"<circle cx=\"{x:F1}\" cy=\"{y:F1}\" r=\"2.5\"/>");
        }

        svg.AppendLine("</g></defs>");
        foreach (var (index, style) in styles.Index())
        {
            var x = Margin + (index % Columns * PanelWidth);
            var y = TitleHeight + (index / Columns * PanelHeight);
            svg.AppendLine($"<g transform=\"translate({x} {y})\">");
            AddPanel(svg, style, positions);
            svg.AppendLine("</g>");
        }

        svg.AppendLine("</svg>");
        File.WriteAllText(path, svg.ToString());
    }

    private static Dictionary<Player, (double X, double Y)> Place(Player[] players, League league)
    {
        var raw = players.Select(player => (Player: player, Scores: league.Compare(player.Statistics)))
            .Select(player => (player.Player, X: NearTheBasket(player.Scores), Y: (double)player.Scores[0]))
            .ToArray();
        var (left, right) = (raw.Min(player => player.X), raw.Max(player => player.X));
        var (bottom, top) = (raw.Min(player => player.Y), raw.Max(player => player.Y));
        return raw.ToDictionary(
            player => player.Player,
            player => (
                8 + ((player.X - left) / (right - left) * (PlotWidth - 16)),
                PanelTitleHeight + PlotHeight - 6 - ((player.Y - bottom) / (top - bottom) * (PlotHeight - 16))));
    }

    private static double NearTheBasket(float[] scores) => ((scores[1] + scores[4] + scores[5]) / 3) - scores[2];

    private static void AddPanel(StringBuilder svg, Style style, Dictionary<Player, (double X, double Y)> positions)
    {
        AddText(svg, "heading", 0, 14, $"Like {style.Typical.Name}, {style.Players.Length} players");
        AddText(svg, "note", 0, 32, style.Description);
        var floor = PanelTitleHeight + PlotHeight;
        svg.AppendLine($"<line class=\"axis\" x1=\"0\" y1=\"{floor}\" x2=\"{PlotWidth}\" y2=\"{floor}\"/>");

        svg.AppendLine("<use href=\"#everyone\"/>");
        foreach (var player in style.Players)
        {
            var (x, y) = positions[player];
            svg.AppendLine(
                $"<circle class=\"player\" cx=\"{x:F1}\" cy=\"{y:F1}\" r=\"4.5\">" +
                $"<title>{WebUtility.HtmlEncode(player.Name)}</title></circle>");
        }

        AddNames(svg, style, positions);
    }

    private static void AddNames(StringBuilder svg, Style style, Dictionary<Player, (double X, double Y)> positions)
    {
        var dots = style.Players.Select(player => positions[player]).ToArray();
        var placed = new List<Label>();
        foreach (var player in style.Players.Prepend(style.Typical).Distinct())
        {
            if (placed.Count == PlayersToName)
            {
                return;
            }

            var (x, y) = positions[player];
            var label = Label.FindPlacesAround(x, y, player.Name)
                .Where(IsFree)
                .MinBy(place => dots.Count(dot => place.HasLinkOver(dot.X, dot.Y)));
            if (label is null)
            {
                continue;
            }

            placed.Add(label);
            if (label.Distance > 0)
            {
                svg.AppendLine(
                    $"<line class=\"link\" x1=\"{x:F1}\" y1=\"{y:F1}\" x2=\"{label.LinkX:F1}\" " +
                    $"y2=\"{label.LinkY:F1}\"/>");
            }

            var emphasis = player == style.Typical ? "label typical" : "label";
            AddText(svg, emphasis, label.Left, label.Top + Label.Height - 3, player.Name);
        }

        bool IsFree(Label label) =>
            label.Left >= 0 && label.Right <= PlotWidth
            && label.Top >= PanelTitleHeight - 8 && label.Bottom <= PanelTitleHeight + PlotHeight
            && !placed.Any(label.Touches) && !dots.Any(dot => label.Covers(dot.X, dot.Y));
    }

    private static void AddText(StringBuilder svg, string style, double x, double y, string text) =>
        svg.AppendLine($"<text class=\"{style}\" x=\"{x:F1}\" y=\"{y:F1}\">{WebUtility.HtmlEncode(text)}</text>");
}
