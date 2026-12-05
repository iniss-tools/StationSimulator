namespace StationSimulator.Contracts.Station;

/// <summary>Stanica servera INISS2, ku ktorej patria zariadenia simulatora.</summary>
/// <param name="Number">cislo stanice SR70</param>
/// <param name="Name">nazov stanice (ako ho pouziva server, napr. v archive)</param>
public sealed record StationDto(int Number, string Name)
{
    /// <summary>Audio linky a fronty hlaseni stanice - miesta udalosti v archive hlaseni, ktore patria k stanici.</summary>
    public IReadOnlyList<string> Audio { get; init; } = [];
}
