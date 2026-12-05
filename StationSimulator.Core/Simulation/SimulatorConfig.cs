using StationSimulator.Core.Boards.Faces;

namespace StationSimulator.Core.Simulation;

/// <summary>
/// Ulozene nastavenie liniek a tabul simulatora.
/// </summary>
public sealed record SimulatorConfig
{
    public List<LineConfig> Lines { get; init; } = [];
    public List<BoardConfig> Boards { get; init; } = [];

    /// <summary>Stanice, ku ktorym patria zariadenia (server INISS2); prazdne = zariadenia bez stanice.</summary>
    public List<StationConfig> Stations { get; init; } = [];

    /// <summary>
    /// Vlastne predlohy ciel, ktore tabule pouzivaju - len v subore konfiguracie (export a import); simulator ich
    /// nedrzi, su v databaze servera.
    /// </summary>
    public List<BoardFace> Faces { get; init; } = [];
}
