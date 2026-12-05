namespace StationSimulator.Core.Recording;

/// <summary>Co INISS v zazname ukazoval a hlasil: priebeh textu tabul a hlasenia po kanaloch a frontach.</summary>
/// <param name="Boards">tabule podla linky a adresy</param>
/// <param name="Announcements">postupnosti hlaseni podla zariadenia, kanala a fronty</param>
public sealed record RecordingContent(IReadOnlyList<BoardTimeline> Boards, IReadOnlyList<AnnouncementTimeline> Announcements);
