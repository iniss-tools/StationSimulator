using StationSimulator.Contracts.Display;

namespace StationSimulator.Contracts.Recordings;

/// <summary>Hlasenie v zazname: co INISS hlasil, kedy a ako hlasenie skoncilo.</summary>
/// <param name="Start">zaciatok [s od zaciatku zaznamu]</param>
/// <param name="End">koniec [s]; null = na konci zaznamu este hra</param>
/// <param name="Result">ako skoncilo; <c>playing</c> = na konci zaznamu este hra</param>
/// <param name="Sounds">nahravky v poradi, ako ich poslal INISS; prazdne = zvuk hra server sam (AKSIGNAL)</param>
public sealed record RecordedAnnouncementDto(double Start, double? End, AnnouncementResult Result, IReadOnlyList<string> Sounds)
{
    /// <summary>Ticho pred a po kazdej nahravke v poradi zvukov; null = nahravky idu hned po sebe.</summary>
    public IReadOnlyList<SoundPauseDto>? Pauses { get; init; }

    /// <summary>Titulok hlasenia vzdialeneho INISSu; null = ziadny.</summary>
    public string? Title { get; init; }

    /// <summary>Okruh hlasenia vzdialeneho INISSu; null = nezadany.</summary>
    public string? Circuit { get; init; }

    /// <summary>Hodnota zapnutia rozhlasu AKSIGNAL; null = ine zariadenie.</summary>
    public int? Value { get; init; }
}
