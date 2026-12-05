using System.ComponentModel;

namespace StationSimulator.Mcp.Results;

/// <summary>Pocty porovnanych postupnosti podla vysledku.</summary>
public sealed record ComparisonCounts(
    [property: Description("Same sequence in both recordings.")]
    int Same,
    [property: Description("Sequences that differ.")]
    int Different,
    [property: Description("Present only in recording A.")]
    int OnlyA,
    [property: Description("Present only in recording B.")]
    int OnlyB);
