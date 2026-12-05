namespace StationSimulator.Contracts.Recordings;

/// <summary>
/// Porovnanie hlaseni jedneho kanala ustredne AK Signal alebo jednej fronty rozhlasu vzdialeneho INISSu v dvoch
/// zaznamoch. Hlasenia sa porovnavaju podla toho, o com rozhodol INISS (nahravky, pauzy, titulok, okruh, hodnota
/// zapnutia); cas a vysledok sa len ukazu.
/// </summary>
/// <param name="Id">zariadenie <c>linka-adresa</c></param>
/// <param name="Name">nazov zariadenia (z prveho zaznamu, v ktorom je)</param>
/// <param name="Channel">kanal ustredne AKSIGNALUH (1, 2), rozhlas AKSIGNAL a vzdialeny INISS 0</param>
/// <param name="Queue">fronta vzdialeneho INISSu ("" = jedina fronta); null = ustredna</param>
/// <param name="Result">vysledok</param>
/// <param name="CountA">pocet hlaseni v prvom zazname</param>
/// <param name="CountB">pocet hlaseni v druhom zazname</param>
/// <param name="Steps">kroky porovnania v poradi</param>
public sealed record AnnouncementComparisonDto(
    string Id,
    string Name,
    int Channel,
    string? Queue,
    BoardDifference Result,
    int CountA,
    int CountB,
    IReadOnlyList<AnnouncementStepDto> Steps);
