using Microsoft.AspNetCore.Routing;
using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Archive;
using StationSimulator.Application.Auth;
using StationSimulator.Contracts.Archive;

namespace StationSimulator.Api.Archive;

/// <summary>GET /api/archive/reports/live?limit=&amp;station= - monitor hlaseni: najnovsie zaznamy sledovaneho archivu hlaseni.</summary>
public sealed class GetReportMonitor : IEndpoint
{
    private const int DefaultLimit = 500;

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("archive/reports/live", async (int? limit, int? station, IQueryHandler<GetReportMonitorQuery, ReportMonitorDto> handler, CancellationToken cancellationToken) =>
            (await handler.Handle(new GetReportMonitorQuery(limit ?? DefaultLimit, station), cancellationToken)).Match(Results.Ok, CustomResults.Problem))
            .Produces<ReportMonitorDto>()
            .RequireAuthorization(Permissions.ArchiveView);
}
