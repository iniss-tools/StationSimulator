namespace StationSimulator.Core.Recording;

/// <summary>
/// Hlasenia jedneho kanala ustredne AK Signal alebo jednej fronty rozhlasu vzdialeneho INISSu v zazname - postupnost,
/// ktora sa porovnava.
/// </summary>
/// <param name="Id">zariadenie <c>linka-adresa</c></param>
/// <param name="Name">nazov zariadenia v zazname</param>
/// <param name="Channel">kanal ustredne AKSIGNALUH (1, 2), rozhlas AKSIGNAL a vzdialeny INISS 0</param>
/// <param name="Queue">fronta vzdialeneho INISSu ("" = jedina fronta); null = ustredna</param>
/// <param name="Announcements">hlasenia v poradi zaciatku</param>
public sealed record AnnouncementTimeline(string Id, string Name, int Channel, string? Queue, IReadOnlyList<RecordedAnnouncement> Announcements);
