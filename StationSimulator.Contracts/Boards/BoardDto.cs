using StationSimulator.Contracts.Display;

namespace StationSimulator.Contracts.Boards;

/// <summary>Tabula pre webove rozhranie.</summary>
/// <param name="Id">identifikator <c>linka-adresa</c></param>
public sealed record BoardDto(
    string Id,
    int Line,
    int Address,
    string Name,
    string Manufacturer,
    BoardProfileDto Profile,
    string? Design,
    BoardFaultDto Fault,
    bool AutoCreated,
    BoardStatsDto Stats,
    DisplayDto Display,
    long Version)
{
    /// <summary>Druha adresa panelu; null = len jedna.</summary>
    public int? SecondAddress { get; init; }

    /// <summary>Spravy od INISSu patria inemu vyrobcovi; null = v poriadku.</summary>
    public ManufacturerMismatchDto? Mismatch { get; init; }

    /// <summary>Predstierany vypadok napajania (scenar porucha) - tabula je zhasnuta a neodpoveda.</summary>
    public bool PoweredOff { get; init; }

    /// <summary>Cislo stanice, ku ktorej tabula patri; null = bez stanice. Ustredna patri aj k staniciam v <see cref="Stations" />.</summary>
    public int? Station { get; init; }

    /// <summary>Vsetky stanice zariadenia: jeho stanica a stanice svetiel a audio liniek ustredne.</summary>
    public int[] Stations { get; init; } = [];
}
