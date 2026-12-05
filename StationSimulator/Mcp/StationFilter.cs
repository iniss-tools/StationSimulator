using ModelContextProtocol;
using StationSimulator.Application.Station;
using StationSimulator.Contracts.Boards;
using StationSimulator.Contracts.State;

namespace StationSimulator.Mcp;

/// <summary>Filter nastrojov podla stanice servera INISS2 - cislo SR70 zo zoznamu get_status.</summary>
public static class StationFilter
{
    public const string Description = "Only this station (number from get_status); null = all stations.";

    public const string DevicesDescription =
        "Stations the device belongs to (numbers from get_status): its own station and, for an AK Signal controller, the stations of its circuits; empty = none.";

    /// <summary>Zariadenia stanice <paramref name="station" /> (null = vsetky); neznama stanica je chyba pre model.</summary>
    public static IEnumerable<BoardDto> Boards(StateDto state, int? station)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (station is not { } number)
            return state.Boards;
        if (state.Stations.All(s => s.Number != number))
            throw new McpException(McpResults.Describe(StationErrors.Unknown(number)));
        return state.Boards.Where(b => b.Stations.Contains(number));
    }

    /// <summary>Cislo stanice z parametra nastroja: 0 = bez stanice, null = <paramref name="current" />.</summary>
    public static int? Value(int? station, int? current) => station is 0 ? null : station ?? current;
}
