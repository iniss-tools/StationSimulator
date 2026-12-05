using StationSimulator.Core.Boards;
using StationSimulator.Core.Boards.Announcements;
using StationSimulator.Core.Protocols;
using StationSimulator.Core.Simulation;

namespace StationSimulator.Core.Recording;

/// <summary>
/// Prehratie zaznamu bez cakania do vlastneho simulatora (bez liniek a bez vplyvu na beziaci simulator) s hodinami
/// podla casu zaznamu: priebeh textu tabul a hlasenia alebo stav tabule v case.
/// </summary>
public static class RecordingTimeline
{
    /// <summary>
    /// Zmeny, medzi ktorymi ubehne najviac tolko [s], su jedna zmena - INISS posiela tabuli riadky po jednom, polovicne
    /// prepisana tabula nie je stav, ktory treba porovnat.
    /// </summary>
    public const double SettleSeconds = 1.0;

    /// <summary>
    /// Kazda zmena textu kazdej tabule v zazname; zmeny tesne za sebou (<see cref="SettleSeconds" />) sa zlucia do jednej
    /// s casom jej zaciatku.
    /// </summary>
    public static IReadOnlyList<BoardTimeline> Build(RecordingFile recording) => Analyze(recording).Boards;

    /// <summary>
    /// Priebeh textu tabul (ako <see cref="Build" />, rozhlas bez textu - <see cref="BoardText.ComparisonRows" />)
    /// a kazde hlasenie, ktore zariadenie v zazname zacalo, po kanaloch ustredne a frontach vzdialeneho INISSu. Hlasenie,
    /// ktore do konca zaznamu dohralo bez dalsej spravy INISSu, skonci podla svojej dlzky; ostatne na konci este hraju.
    /// </summary>
    public static RecordingContent Analyze(RecordingFile recording)
    {
        ArgumentNullException.ThrowIfNull(recording);
        var boards = new Dictionary<string, Tracker>(StringComparer.Ordinal);
        var devices = new Dictionary<string, AnnouncementTracker>(StringComparer.Ordinal);

        Replay(recording, double.PositiveInfinity, (simulator, time) => simulator.Read(s =>
        {
            foreach (var board in s.Boards)
            {
                if (!boards.TryGetValue(board.Id, out var tracker))
                    boards[board.Id] = tracker = new Tracker();
                tracker.Name = board.Name;
                // text sa sklada len pri zmene tabule (aj pocitadla - text sa potom porovna)
                if (tracker.Version == board.Version)
                    continue;
                tracker.Version = board.Version;
                tracker.Change(new BoardState(time, BoardText.ComparisonRows(board)));
                Observe(devices, board);
            }

            return 0;
        }), simulator =>
        {
            // koniec zaznamu: hlasenia, ktore dovtedy dohrali, aj ked INISS uz nic neposlal
            simulator.Tick();
            simulator.Read(s =>
            {
                foreach (var board in s.Boards)
                    Observe(devices, board);
                return 0;
            });
        });

        var start = recording.Header.Created;
        var announcements = devices.OrderBy(d => d.Key, BoardIdComparer.Instance)
            .SelectMany(d => d.Value.All
                .GroupBy(a => (a.Channel, a.Queue))
                .OrderBy(g => g.Key.Channel).ThenBy(g => g.Key.Queue, StringComparer.Ordinal)
                .Select(g => new AnnouncementTimeline(d.Key, d.Value.Name, g.Key.Channel, g.Key.Queue,
                [
                    .. g.OrderBy(a => a.StartedAt).Select(a => new RecordedAnnouncement((a.StartedAt - start).TotalSeconds,
                        a.EndedAt is { } end ? (end - start).TotalSeconds : null, a))
                ])))
            .ToList();
        return new RecordingContent(
        [
            .. boards.Where(b => b.Value.Flush().Count > 0)
                .OrderBy(b => b.Key, BoardIdComparer.Instance)
                .Select(b => new BoardTimeline(b.Key, b.Value.Name, b.Value.States))
        ], announcements);
    }

    /// <summary>Zapamata si hlasenia zariadenia, ak sa od posledneho pohladu zmenilo; ina tabula sa preskoci.</summary>
    private static void Observe(Dictionary<string, AnnouncementTracker> devices, SimBoard board)
    {
        if (board.Display is not IAnnouncementDisplay display)
            return;
        if (!devices.TryGetValue(board.Id, out var tracker))
            devices[board.Id] = tracker = new AnnouncementTracker();
        tracker.Name = board.Name;
        if (tracker.Version == board.Version)
            return;
        tracker.Version = board.Version;
        tracker.Observe(display);
    }

    /// <summary>
    /// Hlasenia jedneho zariadenia: zariadenie drzi len posledne, preto sa citaju po kazdej zmene a pamataju podla
    /// poradoveho cisla (posledna verzia hlasenia - s koncom a vysledkom).
    /// </summary>
    private sealed class AnnouncementTracker
    {
        private readonly Dictionary<long, Announcement> _current = [];
        private readonly List<Announcement> _earlier = [];
        private IAnnouncementDisplay? _display;

        public string Name { get; set; } = "";
        public long Version { get; set; } = -1;

        /// <summary>Vsetky hlasenia zariadenia od zaciatku zaznamu.</summary>
        public IEnumerable<Announcement> All => _earlier.Concat(_current.Values);

        public void Observe(IAnnouncementDisplay display)
        {
            // novy obsah zariadenia (iny vyrobca) cisluje hlasenia odznova
            if (!ReferenceEquals(display, _display))
            {
                _earlier.AddRange(_current.Values);
                _current.Clear();
                _display = display;
            }

            foreach (var announcement in display.Announcements)
                _current[announcement.Id] = announcement;
        }
    }

    /// <summary>Stavy jednej tabule: rozpracovana zmena sa zapise, az ked sa tabula na chvilu ustali.</summary>
    private sealed class Tracker
    {
        private BoardState? _pending;
        private double _lastChange;

        public string Name { get; set; } = "";
        public long Version { get; set; } = -1;
        public List<BoardState> States { get; } = [];

        public void Change(BoardState state)
        {
            if (_pending is not null && state.Time - _lastChange <= SettleSeconds)
                _pending = state with { Time = _pending.Time };
            else
            {
                Flush();
                _pending = state;
            }

            _lastChange = state.Time;
        }

        public List<BoardState> Flush()
        {
            if (_pending is { } pending)
            {
                _pending = null;
                // bez zmeny oproti poslednemu stavu (aj prazdna tabula na zaciatku) nie je novy stav
                var unchanged = States.Count > 0 ? States[^1].Key == pending.Key : pending.Rows.All(r => r.Length == 0);
                if (!unchanged)
                    States.Add(pending);
            }

            return States;
        }
    }

    /// <summary>Simulator po prehrati zaznamu az po cas <paramref name="until" /> (vratane).</summary>
    public static Simulator ReplayUntil(RecordingFile recording, double until)
    {
        ArgumentNullException.ThrowIfNull(recording);
        return Replay(recording, until, null, null);
    }

    /// <summary>
    /// Prehra spravy INISSu do <paramref name="until" />; <paramref name="afterEach" /> po kazdej sprave,
    /// <paramref name="atEnd" /> s hodinami na konci zaznamu.
    /// </summary>
    private static Simulator Replay(RecordingFile recording, double until, Action<Simulator, double>? afterEach, Action<Simulator>? atEnd)
    {
        var clock = new ReplayClock(recording.Header.Created);
        var simulator = new Simulator(clock);
        simulator.Load(recording.Header.Config);
        foreach (var entry in recording.Entries)
        {
            if (entry.Time > until)
                break;
            if (entry.Direction != FrameDirection.Received)
                continue;
            clock.Now = recording.Header.Created + TimeSpan.FromSeconds(entry.Time);
            simulator.Receive(entry.Line, entry.Bytes, TrafficSource.Replay);
            afterEach?.Invoke(simulator, entry.Time);
        }

        if (atEnd is not null)
        {
            clock.Now = recording.Header.Created + TimeSpan.FromSeconds(recording.Duration);
            atEnd(simulator);
        }

        return simulator;
    }

    /// <summary>Hodiny prehratia - cas spravy v zazname.</summary>
    private sealed class ReplayClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
