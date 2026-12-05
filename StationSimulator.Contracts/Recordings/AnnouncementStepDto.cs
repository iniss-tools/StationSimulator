namespace StationSimulator.Contracts.Recordings;

/// <summary>Krok porovnania hlaseni: hlasenie v prvom a druhom zazname.</summary>
/// <param name="A">hlasenie v prvom zazname; null pri pridanom</param>
/// <param name="B">hlasenie v druhom zazname; null pri odobranom</param>
public sealed record AnnouncementStepDto(ComparisonStepKind Kind, RecordedAnnouncementDto? A, RecordedAnnouncementDto? B);
