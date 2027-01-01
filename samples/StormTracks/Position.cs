using System.Numerics;

namespace StormTracks;

internal readonly record struct Position(float Latitude, float Longitude)
{
    private const double EarthRadiusInKm = 6371;

    private readonly Vector3 _onUnitSphere = ToUnitSphere(Latitude, Longitude);

    public static double DistanceInKm(Position a, Position b)
    {
        var chord = Vector3.Distance(a._onUnitSphere, b._onUnitSphere);
        return 2 * EarthRadiusInKm * Math.Asin(Math.Min(1, chord / 2));
    }

    public static Position Average(IEnumerable<Position> positions)
    {
        var all = positions.ToArray();
        return new Position(all.Average(position => position.Latitude), all.Average(position => position.Longitude));
    }

    public override string ToString() =>
        $"{Math.Abs(Latitude):F0}°{(Latitude < 0 ? 'S' : 'N')} {Math.Abs(Longitude):F0}°{(Longitude < 0 ? 'W' : 'E')}";

    private static Vector3 ToUnitSphere(float latitude, float longitude)
    {
        var (sinLatitude, cosLatitude) = MathF.SinCos(float.DegreesToRadians(latitude));
        var (sinLongitude, cosLongitude) = MathF.SinCos(float.DegreesToRadians(longitude));
        return new Vector3(cosLatitude * cosLongitude, cosLatitude * sinLongitude, sinLatitude);
    }
}
