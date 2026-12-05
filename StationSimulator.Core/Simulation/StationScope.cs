using StationSimulator.Core.Boards;

namespace StationSimulator.Core.Simulation;

/// <summary>
/// Co patri k stanici v case dotazu: jej zariadenia (ustredna aj cez svetla a audio linky), linky s nimi a miesta
/// v archive. Filtruje archiv, monitor hlaseni, statistiky a porovnanie zaznamov - tie su pre cely server.
/// </summary>
public sealed class StationScope
{
    private readonly HashSet<string> _boards;
    private readonly HashSet<int> _lines;

    /// <param name="station">stanica</param>
    /// <param name="boards">zariadenia stanice (linka, adresa)</param>
    public StationScope(StationConfig station, IEnumerable<(int Line, int Address)> boards)
    {
        ArgumentNullException.ThrowIfNull(station);
        ArgumentNullException.ThrowIfNull(boards);
        Station = station;
        var list = boards.ToList();
        _boards = list.Select(b => SimBoard.MakeId(b.Line, b.Address)).ToHashSet(StringComparer.Ordinal);
        _lines = list.Select(b => b.Line).ToHashSet();
    }

    public StationConfig Station { get; }

    /// <summary>Zariadenie s identifikatorom <c>linka-adresa</c> patri k stanici.</summary>
    public bool HasBoard(string id) => _boards.Contains(id);

    /// <summary>Zariadenie patri k stanici.</summary>
    public bool HasBoard(int line, int address) => _boards.Contains(SimBoard.MakeId(line, address));

    /// <summary>Na linke je aspon jedno zariadenie stanice (linky su spolocne pre vsetky stanice).</summary>
    public bool HasLine(int line) => _lines.Contains(line);

    /// <summary>Miesto udalosti v archive patri k stanici (<see cref="StationConfig.IsPlace" />).</summary>
    public bool IsPlace(string? place) => Station.IsPlace(place);
}
