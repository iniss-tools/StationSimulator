using StationSimulator.Application.Abstractions.Results;
using StationSimulator.Core.Simulation;

namespace StationSimulator.Application.Station;

/// <summary>Filter stanice z dotazu: co k nej patri v tejto chvili.</summary>
public static class StationScopes
{
    /// <summary>Rozsah stanice; null pri vsetkych staniciach. Neznama stanica je chyba.</summary>
    /// <param name="simulator">simulator</param>
    /// <param name="station">cislo stanice; null = vsetky</param>
    public static Result<StationScope?> Resolve(Simulator simulator, int? station)
    {
        ArgumentNullException.ThrowIfNull(simulator);
        if (station is not { } number)
            return Result.Success<StationScope?>(null);
        return simulator.Read(s => s.ScopeOf(number)) is { } scope
            ? Result.Success<StationScope?>(scope)
            : Result.Failure<StationScope?>(StationErrors.Unknown(number));
    }
}
