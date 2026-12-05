using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Abstractions.Results;
using StationSimulator.Application.Mapping;
using StationSimulator.Application.Station;
using StationSimulator.Contracts.Archive;
using StationSimulator.Core.Archive;
using StationSimulator.Core.Simulation;

namespace StationSimulator.Application.Archive;

public sealed class GetReportArchiveQueryHandler(ArchiveCatalog archive, Simulator simulator) : IQueryHandler<GetReportArchiveQuery, ReportArchivePageDto>
{
    public Task<Result<ReportArchivePageDto>> Handle(GetReportArchiveQuery query, CancellationToken cancellationToken)
    {
        var scope = StationScopes.Resolve(simulator, query.Station);
        if (scope.IsFailure)
            return Task.FromResult(Result.Failure<ReportArchivePageDto>(scope.Error));

        ArchiveContent? content;
        try
        {
            content = archive.Read(ArchiveKind.Reports, query.Date);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(Result.Failure<ReportArchivePageDto>(ArchiveErrors.Unreadable(e.Message)));
        }

        if (content is null)
            return Task.FromResult(Result.Failure<ReportArchivePageDto>(ArchiveErrors.NotFound(query.Date)));

        var matching = content.Reports.Where(e => ArchiveFilter.Matches(e, query.Train, query.Text) && (scope.Value is null || scope.Value.IsPlace(e.Station))).ToArray();
        IEnumerable<ReportArchiveEntry> ordered = query.Newest ? matching.Reverse() : matching;
        var page = ordered.Skip(query.Offset).Take(query.Limit).Select(DtoMapper.ToDto).ToArray();
        return Task.FromResult(Result.Success(new ReportArchivePageDto(query.Date, page, matching.Length, content.Skipped)));
    }
}
