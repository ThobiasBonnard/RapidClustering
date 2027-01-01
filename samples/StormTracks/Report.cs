using System.Globalization;

namespace StormTracks;

internal static class Report
{
    public static string Header =>
        $"{"Storms",-8}{"Hurricanes",-12}{"Major",-7}{"Hit land",-10}{"Busiest month",-17}";

    public static string Describe(Storm[] storms)
    {
        var busiestMonth = storms.CountBy(storm => storm.Start.Month).MaxBy(month => month.Value);
        var monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(busiestMonth.Key);
        var busiest = $"{monthName} ({Percent((double)busiestMonth.Value / storms.Length)})";
        return $"{storms.Length,-8}{Share(storm => storm.IsHurricane),-12}{Share(storm => storm.IsMajorHurricane),-7}" +
            $"{Share(storm => storm.HitLand),-10}{busiest,-17}";

        string Share(Func<Storm, bool> condition) => Percent((double)storms.Count(condition) / storms.Length);
    }

    public static string Percent(double share) => $"{100 * share:F0}%";
}
