using Microsoft.AspNetCore.Routing;
using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Archive;
using StationSimulator.Application.Auth;
using StationSimulator.Contracts.Archive;

namespace StationSimulator.Api.Archive;

/// <summary>GET /api/archive/reports/{datum}?train=&amp;text=&amp;newest=&amp;offset=&amp;limit=&amp;station= - stranka archivu jedneho dna.</summary>
public sealed class GetReportArchive : IEndpoint
{
    private const int DefaultLimit = 200;

    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("archive/reports/{date}", async (DateOnly date, string? train, string? text, bool? newest, int? offset, int? limit, int? station,
            IQueryHandler<GetReportArchiveQuery, ReportArchivePageDto> handler, CancellationToken cancellationToken) =>
            (await handler.Handle(new GetReportArchiveQuery(date, train, text, newest ?? false, offset ?? 0, limit ?? DefaultLimit, station), cancellationToken))
            .Match(Results.Ok, CustomResults.Problem))
            .Produces<ReportArchivePageDto>()
            .RequireAuthorization(Permissions.ArchiveView);
}
