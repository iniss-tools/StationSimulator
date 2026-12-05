using System.Globalization;
using StationSimulator.Application.Abstractions.Results;

namespace StationSimulator.Application.Station;

/// <summary>Chyby filtra stanice (parameter <c>station</c> archivu, statistik a porovnania zaznamov).</summary>
public static class StationErrors
{
    public const string Number = "station.number";
    public const string NotFound = "station.notFound";

    public static Error Unknown(int station) =>
        Error.NotFound(NotFound, string.Create(CultureInfo.InvariantCulture, $"Station {station} does not exist."));
}
