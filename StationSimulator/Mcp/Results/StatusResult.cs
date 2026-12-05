using System.ComponentModel;

namespace StationSimulator.Mcp.Results;

/// <summary>Prehlad simulatora pre model: linky a tabule s problemom.</summary>
public sealed record StatusResult(
    IReadOnlyList<LineSummary> Lines,
    [property: Description("Stations of an INISS2 server, each with its devices; empty when the simulator has no stations.")]
    IReadOnlyList<StationSummary> Stations,
    [property: Description("Boards with a simulated fault, power outage or manufacturer mismatch; empty when all boards are fine.")]
    IReadOnlyList<BoardIssue> Issues);
