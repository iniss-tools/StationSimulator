using FluentValidation;
using StationSimulator.Application.Abstractions.Messaging;
using StationSimulator.Application.Abstractions.Results;
using StationSimulator.Application.Mapping;
using StationSimulator.Application.Station;
using StationSimulator.Contracts.Statistics;
using StationSimulator.Core.Lines;
using StationSimulator.Core.Simulation;
using StationSimulator.Core.Statistics;

namespace StationSimulator.Application.Statistics;

/// <summary>Statistika komunikacie za obdobie [<paramref name="From" />, <paramref name="To" />); linka null = vsetky.</summary>
/// <param name="From">zaciatok obdobia</param>
/// <param name="To">koniec obdobia (bez neho)</param>
/// <param name="Line">len linka; null = vsetky</param>
/// <param name="Station">len zariadenia stanice a linky s nimi (podla stanic zariadeni teraz); null = vsetky</param>
public sealed record GetTrafficStatisticsQuery(DateTimeOffset From, DateTimeOffset To, int? Line, int? Station = null) : IQuery<TrafficStatisticsDto>;

public sealed class GetTrafficStatisticsQueryValidator : AbstractValidator<GetTrafficStatisticsQuery>
{
    public const string Range = "statistics.range";
    public const string Line = "statistics.line";

    public GetTrafficStatisticsQueryValidator()
    {
        RuleFor(q => q.To).GreaterThan(q => q.From).WithErrorCode(Range).WithMessage("The end must be after the start.");
        RuleFor(q => q).Must(q => q.To - q.From <= TimeSpan.FromDays(TrafficRetention.MaxSpanDays)).WithErrorCode(Range)
            .WithMessage($"The period must not be longer than {TrafficRetention.MaxSpanDays} days.");
        RuleFor(q => q.Line).InclusiveBetween(1, 100).When(q => q.Line is not null).WithErrorCode(Line);
        RuleFor(q => q.Station).GreaterThan(0).When(q => q.Station is not null).WithErrorCode(StationErrors.Number);
    }
}

public sealed class GetTrafficStatisticsQueryHandler(ITrafficStatisticsRepository statistics, Simulator simulator)
    : IQueryHandler<GetTrafficStatisticsQuery, TrafficStatisticsDto>
{
    public async Task<Result<TrafficStatisticsDto>> Handle(GetTrafficStatisticsQuery query, CancellationToken cancellationToken)
    {
        var resolved = StationScopes.Resolve(simulator, query.Station);
        if (resolved.IsFailure)
            return Result.Failure<TrafficStatisticsDto>(resolved.Error);
        var scope = resolved.Value;

        var bucket = TrafficRetention.BucketFor(query.To - query.From);
        // zaciatok na hranici intervalu - intervaly su nasobky dlzky od 1. 1. 1970 UTC
        var from = TrafficMinutes.Of(query.From) / bucket * bucket;
        var to = TrafficMinutes.Of(query.To - TimeSpan.FromMilliseconds(1)) + 1;
        var data = await statistics.QueryAsync(from, to, bucket, query.Line, cancellationToken).ConfigureAwait(false);

        static DateTimeOffset Time(long minute) => TrafficMinutes.Start(minute);
        return Result.Success(new TrafficStatisticsDto(Time(from), query.To, bucket,
            data.Lines.Where(l => scope is null || scope.HasLine(l.Line)).OrderBy(l => l.Line).ThenBy(l => l.Minute)
                .Select(l => new LineTrafficPointDto(l.Line, Time(l.Minute), l.Ok, l.BadChecksum, l.NoBoard, l.Noise, l.Other, l.Replies, l.Faults,
                    l.BytesIn, l.BytesOut, l.Connections, l.Disconnections)).ToList(),
            data.Boards.Where(b => scope is null || scope.HasBoard(b.Line, b.Address)).OrderBy(b => b.Line).ThenBy(b => b.Address).ThenBy(b => b.Minute)
                .Select(b => new BoardTrafficPointDto(b.Line, b.Address, Time(b.Minute), b.Frames, b.Acks, b.Naks, b.Unanswered, b.MaxGapMs)).ToList(),
            data.StatusChanges.Where(s => scope is null || scope.HasLine(s.Line)).OrderBy(s => s.TimeMs).ThenBy(s => s.Id)
                .Select(s => new LineStatusChangeDto(s.Line, DateTimeOffset.FromUnixTimeMilliseconds(s.TimeMs),
                    DtoMapper.ToDto(SimulatorConfigJson.Parse<LineStatus>(s.Status)), s.Detail)).ToList(),
            TrafficRetention.Days));
    }
}
