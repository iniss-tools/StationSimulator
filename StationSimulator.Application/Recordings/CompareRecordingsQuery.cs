using FluentValidation;
using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Abstractions.Results;
using StationSimulator.Application.Mapping;
using StationSimulator.Application.Station;
using StationSimulator.Contracts.Recordings;
using StationSimulator.Core.Recording;
using StationSimulator.Core.Simulation;
using RecordingFileFormat = StationSimulator.Core.Recording.RecordingFile;

namespace StationSimulator.Application.Recordings;

/// <summary>Porovna, co ukazovali tabule a co hlasil rozhlas v dvoch zaznamoch.</summary>
/// <param name="A">prvy zaznam (napr. pred zmenou grafikonu)</param>
/// <param name="B">druhy zaznam (po zmene)</param>
/// <param name="Station">len zariadenia stanice (podla stanic zariadeni teraz); null = vsetky</param>
public sealed record CompareRecordingsQuery(string A, string B, int? Station = null) : IQuery<RecordingComparisonDto>;

public sealed class CompareRecordingsQueryValidator : AbstractValidator<CompareRecordingsQuery>
{
    public CompareRecordingsQueryValidator()
    {
        RuleFor(q => q.A).Must(RecordingNames.IsValid).WithErrorCode(RecordingErrors.Name);
        RuleFor(q => q.B).Must(RecordingNames.IsValid).WithErrorCode(RecordingErrors.Name);
        RuleFor(q => q.Station).GreaterThan(0).When(q => q.Station is not null).WithErrorCode(StationErrors.Number);
    }
}

public sealed class CompareRecordingsQueryHandler(RecordingService recordings, Simulator simulator) : IQueryHandler<CompareRecordingsQuery, RecordingComparisonDto>
{
    public async Task<Result<RecordingComparisonDto>> Handle(CompareRecordingsQuery query, CancellationToken cancellationToken)
    {
        var resolved = StationScopes.Resolve(simulator, query.Station);
        if (resolved.IsFailure)
            return Result.Failure<RecordingComparisonDto>(resolved.Error);
        var scope = resolved.Value;

        foreach (var name in new[] { query.A, query.B })
        {
            if (!recordings.Exists(name))
                return Result.Failure<RecordingComparisonDto>(RecordingErrors.NotFound(name));
        }

        // prehratie dlhych zaznamov chvilu trva - mimo vlakna poziadavky
        return await Task.Run(() =>
        {
            RecordingFileFormat a, b;
            try
            {
                a = RecordingFileFormat.Load(recordings.PathFor(query.A)!);
                b = RecordingFileFormat.Load(recordings.PathFor(query.B)!);
            }
            catch (FormatException)
            {
                return Result.Failure<RecordingComparisonDto>(RecordingErrors.Format());
            }

            return Result.Success(Compare(query.A, a, query.B, b, scope));
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <param name="scope">len zariadenia stanice; null = vsetky</param>
    private static RecordingComparisonDto Compare(string nameA, RecordingFileFormat a, string nameB, RecordingFileFormat b, StationScope? scope)
    {
        var contentA = RecordingTimeline.Analyze(a);
        var contentB = RecordingTimeline.Analyze(b);
        var timelinesA = contentA.Boards.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var timelinesB = contentB.Boards.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var boards = timelinesA.Keys.Union(timelinesB.Keys).Where(id => scope is null || scope.HasBoard(id)).Order(BoardIdComparer.Instance).Select(id =>
        {
            var statesA = timelinesA.TryGetValue(id, out var ta) ? ta.States : [];
            var statesB = timelinesB.TryGetValue(id, out var tb) ? tb.States : [];
            var steps = TimelineDiff.Compare(statesA, statesB);
            var name = ta?.Name is { Length: > 0 } n ? n : tb?.Name ?? "";
            return new BoardComparisonDto(id, name, Difference(statesA.Count, statesB.Count, steps), statesA.Count, statesB.Count,
                [.. steps.Select(s => new ComparisonStepDto(ToDto(s.Kind), ToDto(s.A), ToDto(s.B)))]);
        }).ToList();
        return new RecordingComparisonDto(Side(nameA, a), Side(nameB, b), boards) { Announcements = Announcements(contentA, contentB, scope) };
    }

    /// <summary>Hlasenia po kanaloch a frontach: postupnosti A a B rovnakeho zariadenia, kanala a fronty zarovnane podla kluca hlasenia.</summary>
    private static List<AnnouncementComparisonDto> Announcements(RecordingContent a, RecordingContent b, StationScope? scope)
    {
        static (string Id, int Channel, string? Queue) Key(AnnouncementTimeline t) => (t.Id, t.Channel, t.Queue);
        var sequencesA = a.Announcements.ToDictionary(Key);
        var sequencesB = b.Announcements.ToDictionary(Key);
        return sequencesA.Keys.Union(sequencesB.Keys)
            .Where(k => scope is null || scope.HasBoard(k.Id))
            .OrderBy(k => k.Id, BoardIdComparer.Instance).ThenBy(k => k.Channel).ThenBy(k => k.Queue, StringComparer.Ordinal)
            .Select(key =>
            {
                var listA = sequencesA.TryGetValue(key, out var ta) ? ta.Announcements : [];
                var listB = sequencesB.TryGetValue(key, out var tb) ? tb.Announcements : [];
                var steps = TimelineDiff.Compare(listA, listB, r => r.Key);
                var name = ta?.Name is { Length: > 0 } n ? n : tb?.Name ?? "";
                return new AnnouncementComparisonDto(key.Id, name, key.Channel, key.Queue, Difference(listA.Count, listB.Count, steps), listA.Count, listB.Count,
                    [.. steps.Select(s => new AnnouncementStepDto(ToDto(s.Kind), ToDto(s.A), ToDto(s.B)))]);
            }).ToList();
    }

    private static BoardDifference Difference<T>(int countA, int countB, IReadOnlyList<DiffStep<T>> steps) where T : class =>
        countA == 0 ? BoardDifference.OnlyB
        : countB == 0 ? BoardDifference.OnlyA
        : steps.All(s => s.Kind == DiffKind.Same) ? BoardDifference.Same
        : BoardDifference.Different;

    private static RecordingSideDto Side(string name, RecordingFileFormat recording) =>
        new(name, recording.Header.Created, recording.Duration, recording.Header.Note);

    private static ComparisonStepKind ToDto(DiffKind kind) => kind switch
    {
        DiffKind.Same => ComparisonStepKind.Same,
        DiffKind.Changed => ComparisonStepKind.Changed,
        DiffKind.Removed => ComparisonStepKind.Removed,
        _ => ComparisonStepKind.Added
    };

    private static BoardStateDto? ToDto(BoardState? state) => state is null ? null : DtoMapper.ToDto(state);

    private static RecordedAnnouncementDto? ToDto(RecordedAnnouncement? announcement) => announcement is null ? null : DtoMapper.ToDto(announcement);
}
