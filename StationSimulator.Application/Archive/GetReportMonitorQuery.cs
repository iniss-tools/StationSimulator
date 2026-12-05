using FluentValidation;
using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Abstractions.Results;
using StationSimulator.Application.Settings;
using StationSimulator.Application.Station;
using StationSimulator.Contracts.Archive;
using StationSimulator.Core.Simulation;

namespace StationSimulator.Application.Archive;

/// <summary>Monitor hlaseni - najnovsich <paramref name="Limit" /> zaznamov sledovaneho archivu.</summary>
/// <param name="Limit">najviac zaznamov</param>
/// <param name="Station">len zaznamy stanice (miesto udalosti je stanica, jej audio linka alebo fronta); null = vsetky</param>
public sealed record GetReportMonitorQuery(int Limit, int? Station = null) : IQuery<ReportMonitorDto>;

public sealed class GetReportMonitorQueryValidator : AbstractValidator<GetReportMonitorQuery>
{
    public GetReportMonitorQueryValidator()
    {
        RuleFor(q => q.Limit).InclusiveBetween(1, ReportMonitor.MaxEntries).WithErrorCode(ArchiveErrors.Page);
        RuleFor(q => q.Station).GreaterThan(0).When(q => q.Station is not null).WithErrorCode(StationErrors.Number);
    }
}

public sealed class GetReportMonitorQueryHandler(ReportMonitor monitor, ISettingsStore settings, Simulator simulator) : IQueryHandler<GetReportMonitorQuery, ReportMonitorDto>
{
    public Task<Result<ReportMonitorDto>> Handle(GetReportMonitorQuery query, CancellationToken cancellationToken)
    {
        var scope = StationScopes.Resolve(simulator, query.Station);
        if (scope.IsFailure)
            return Task.FromResult(Result.Failure<ReportMonitorDto>(scope.Error));

        // prve otvorenie hned po starte servera nemusi cakat na prvy prechod sluzby
        try
        {
            monitor.Poll(settings.Current.VirtualFolders);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(Result.Failure<ReportMonitorDto>(ArchiveErrors.Unreadable(e.Message)));
        }

        return Task.FromResult(Result.Success(monitor.Snapshot(query.Limit, scope.Value is { } station ? station.IsPlace : null)));
    }
}
