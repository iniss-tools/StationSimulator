using System.ComponentModel;

namespace StationSimulator.Mcp.Results;

/// <summary>Stanica servera INISS2 v prehlade simulatora.</summary>
public sealed record StationSummary(
    [property: Description("Station number (SR70); pass it as station to the tools that filter by station.")]
    int Number,
    [property: Description("Station name as the server writes it to its archives.")]
    string Name,
    [property: Description("Audio lines and announcement queues of the station; in the announcement archive they stand for the station.")]
    IReadOnlyList<string> Audio,
    [property: Description("Number of devices of the station; an AK Signal controller counts for every station of its circuits.")]
    int Devices);
