namespace StationSimulator.Contracts.Recordings;

/// <summary>
/// Porovnanie dvoch zaznamov (GET /api/recordings/compare): co INISS ukazoval na tabuliach - postupnosti textu kazdej
/// tabule porovnane ako <c>diff</c> - a co hlasil rozhlasom; na case nezalezi, len na poradi.
/// </summary>
public sealed record RecordingComparisonDto(RecordingSideDto A, RecordingSideDto B, IReadOnlyList<BoardComparisonDto> Boards)
{
    /// <summary>
    /// Hlasenia po kanaloch ustredni AK Signal a frontach rozhlasu vzdialeneho INISSu; starsi server ich neposiela
    /// (prazdne).
    /// </summary>
    public IReadOnlyList<AnnouncementComparisonDto> Announcements { get; init; } = [];
}
