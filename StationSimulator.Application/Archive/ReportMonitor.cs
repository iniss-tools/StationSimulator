using StationSimulator.Application.Live;
using StationSimulator.Application.Mapping;
using StationSimulator.Contracts.Archive;
using StationSimulator.Contracts.Live;
using StationSimulator.Core.Archive;

namespace StationSimulator.Application.Archive;

/// <summary>
/// Monitor hlaseni: sleduje najnovsi denny archiv hlaseni v priecinkoch logov INISSu (<see cref="ReportTail" />)
/// a nove zaznamy posiela prehliadacom. Po polnoci prejde na novy subor.
/// </summary>
public sealed class ReportMonitor(ILiveNotifier live)
{
    /// <summary>Najviac zaznamov v prvom nacitani monitora.</summary>
    public const int MaxEntries = 1000;

    private readonly Lock _lock = new();
    private readonly ReportTail _tail = new();

    /// <summary>
    /// Pozrie sa na najnovsi archiv hlaseni v <paramref name="folders" /> a nove zaznamy posle prehliadacom.
    /// </summary>
    /// <exception cref="IOException">subor sa neda precitat</exception>
    public void Poll(IReadOnlyList<string> folders)
    {
        var days = ArchiveFiles.Days(folders, ArchiveKind.Reports);
        var day = days.Count > 0 ? days[0] : null;
        ReportsMessage message;
        lock (_lock)
        {
            var update = _tail.Update(day);
            if (update.IsEmpty)
                return;
            message = new ReportsMessage(_tail.Day?.Date, update.Reset ? [] : update.Added.Select(DtoMapper.ToDto).ToArray(), update.Reset,
                _tail.Entries.Count, _tail.Skipped);
        }

        live.Publish(message);
    }

    /// <summary>Najnovsich <paramref name="limit" /> zaznamov od najnovsieho.</summary>
    /// <param name="limit">najviac zaznamov</param>
    /// <param name="place">len zaznamy s vyhovujucim miestom udalosti (stanica); null = vsetky</param>
    public ReportMonitorDto Snapshot(int limit, Func<string, bool>? place = null)
    {
        lock (_lock)
        {
            IReadOnlyList<ReportArchiveEntry> entries = place is null ? _tail.Entries : _tail.Entries.Where(e => place(e.Station)).ToList();
            var newest = entries.Skip(Math.Max(0, entries.Count - limit)).Reverse().Select(DtoMapper.ToDto).ToArray();
            return new ReportMonitorDto(_tail.Day?.Date, _tail.Day is { } day ? Path.GetFileName(day.Path) : null, newest, entries.Count, _tail.Skipped);
        }
    }
}
