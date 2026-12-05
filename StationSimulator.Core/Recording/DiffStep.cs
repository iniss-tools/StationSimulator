namespace StationSimulator.Core.Recording;

/// <summary>Krok porovnania dvoch postupnosti (stavy tabule, hlasenia kanala alebo fronty).</summary>
/// <param name="Kind">druh</param>
/// <param name="A">polozka v prvom zazname; null pri pridanej</param>
/// <param name="B">polozka v druhom zazname; null pri odobranej</param>
public sealed record DiffStep<T>(DiffKind Kind, T? A, T? B) where T : class;
