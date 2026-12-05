using System.ComponentModel;
using StationSimulator.Contracts.Recordings;

namespace StationSimulator.Mcp.Results;

/// <summary>Porovnanie dvoch zaznamov pre model.</summary>
public sealed record ComparisonResult(
    RecordingSideDto A,
    RecordingSideDto B,
    [property: Description("Boards that showed the same sequence of states in both recordings.")]
    int Same,
    int Different,
    [property: Description("Boards present only in recording A.")]
    int OnlyA,
    [property: Description("Boards present only in recording B.")]
    int OnlyB,
    [property: Description("Compared boards (without the same ones when onlyDifferences); steps align the states of A and B: same, changed, removed (only in A), added (only in B).")]
    IReadOnlyList<BoardComparisonDto> Boards,
    [property: Description("Boards whose steps were cut to maxSteps.")]
    IReadOnlyList<string> TruncatedBoards,
    [property: Description("Announcement sequences (one per channel of an AK Signal controller or queue of a remote INISS) by result.")]
    ComparisonCounts AnnouncementCounts,
    [property: Description("Compared announcement sequences (without the same ones when onlyDifferences); steps align the announcements of A and B by their recordings, "
                          + "pauses, title, circuit and switch-on value. Times [s from the start of the recording] and result are shown only: the replay estimates recording lengths.")]
    IReadOnlyList<AnnouncementComparisonDto> Announcements,
    [property: Description("Announcement sequences whose steps were cut to maxSteps, as \"line-address channel N\" or \"line-address queue NAME\".")]
    IReadOnlyList<string> TruncatedAnnouncements);
