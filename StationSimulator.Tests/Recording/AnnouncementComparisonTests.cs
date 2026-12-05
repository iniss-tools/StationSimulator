using System.Text;
using StationSimulator.Core.Boards;
using StationSimulator.Core.Boards.AkSignal;
using StationSimulator.Core.Boards.Announcements;
using StationSimulator.Core.Protocols;
using StationSimulator.Core.Protocols.AkSignal;
using StationSimulator.Core.Protocols.Remote;
using StationSimulator.Core.Recording;
using StationSimulator.Core.Simulation;
using ToolsCore.Iniss.Tools;

namespace StationSimulator.Tests.Recording;

/// <summary>
/// Hlasenia v porovnani zaznamov: kazde hlasenie, ktore zariadenie v prehrati zacalo, po kanaloch ustredne AK Signal
/// a frontach vzdialeneho INISSu, koniec podla odhadnutej dlzky aj na konci zaznamu, kluc hlasenia a rozhlas mimo
/// textu tabul.
/// </summary>
[TestClass]
public class AnnouncementComparisonTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 9, 8, 0, 0, TimeSpan.Zero);

    private static RecordingFile Recording(LineConfig line, BoardConfig? board, params (double Time, byte[] Bytes)[] frames)
    {
        var sim = new Simulator();
        sim.SetLine(line);
        if (board is not null)
            sim.SetBoard(board);
        var header = new RecordingHeader(RecordingFile.FormatName, RecordingFile.Version, Start, sim.ToConfig(), null);
        return new RecordingFile(header, [.. frames.Select(f => new RecordingEntry(f.Time, line.Number, FrameDirection.Received, f.Bytes))]);
    }

    /// <summary>Sprava riadiaceho INISSu pre frontu <paramref name="queue" /> vzdialeneho INISSu.</summary>
    private static byte[] Queue(uint seq, string queue, int command, string? recordings = null, string? title = null)
    {
        var chunks = new List<RemoteChunk> { new("QNAM", Encodings.Win1250.GetBytes(queue)), RemoteChunk.FromInt32("RCMD", command) };
        if (recordings is not null)
            chunks.Add(new RemoteChunk("RWAV", Encodings.Win1250.GetBytes(recordings)));
        if (title is not null)
            chunks.Add(new RemoteChunk("RTIT", Encodings.Win1250.GetBytes(title)));
        return RemoteMessage.Build(RemoteMessage.Request, seq, [.. chunks]);
    }

    private static readonly LineConfig RemoteLine = new(4, 128, "TCP://127.0.0.1:8090") { AutoLearn = false };

    private static readonly LineConfig UhLine = new(7, 132, "TCP://127.0.0.1:47007") { AutoLearn = false, Manufacturer = AkSignalUhProtocol.Manufacturer };

    private static RecordedAnnouncement Announcement(params string[] sounds) => new(0, null, new Announcement(1, 1, sounds, Start));

    [TestMethod]
    public void Hlasenia_VzdialenyInissPoFrontachAKoniecZaznamu()
    {
        var recording = Recording(RemoteLine, null,
            (0, Queue(1, "Hala", 0, "SK/R1/1,0,0,SK/VLAK/prich,0,500", "Os 3412")),
            (1, Queue(2, "Hala", 1)),
            (2, Queue(3, "Peron", 0, "SK/R1/9,0,0")),
            (10, Queue(4, "Hala", 0, "SK/R1/2,0,0")),
            (11, Queue(5, "Hala", 1)));

        var content = RecordingTimeline.Analyze(recording);

        // rozhlas nema text tabule - porovnavaju sa len jeho hlasenia
        Assert.IsEmpty(content.Boards);
        CollectionAssert.AreEqual(new[] { "Hala", "Peron" }, content.Announcements.Select(a => a.Queue).ToArray());
        Assert.IsTrue(content.Announcements.All(a => a is { Id: "4-0", Channel: 0 }));
        var hala = content.Announcements[0].Announcements;
        Assert.HasCount(2, hala);
        // bez banky 1,5 s na nahravku: prve dohralo pred dalsim hlasenim, druhe na konci zaznamu (11 s) este hra
        Assert.AreEqual((0d, 3.5, AnnouncementResult.Completed), (hala[0].Start, hala[0].End!.Value, hala[0].Announcement.Result));
        Assert.AreEqual("Os 3412", hala[0].Announcement.Title);
        Assert.AreEqual((10d, (double?)null, AnnouncementResult.Playing), (hala[1].Start, hala[1].End, hala[1].Announcement.Result));
        // fronta bez dalsej spravy: koniec podla dlzky az na konci zaznamu
        var peron = content.Announcements[1].Announcements.Single();
        Assert.AreEqual((2d, 3.5, AnnouncementResult.Completed), (peron.Start, peron.End!.Value, peron.Announcement.Result));
    }

    [TestMethod]
    public void Hlasenia_RovnakeZaSebouSuDve()
    {
        // druhe hlasenie pride skor, nez by prve podla odhadnutej dlzky dohralo - po prevzati je to nove hlasenie
        var recording = Recording(RemoteLine, null,
            (0, Queue(1, "", 0, "SK/R1/1,0,0,SK/R1/2,0,0")),
            (0.5, Queue(2, "", 1)),
            (2, Queue(3, "", 0, "SK/R1/1,0,0,SK/R1/2,0,0")),
            (2.5, Queue(4, "", 1)));

        var announcements = RecordingTimeline.Analyze(recording).Announcements.Single().Announcements;

        Assert.HasCount(2, announcements);
        Assert.AreEqual(announcements[0].Key, announcements[1].Key);
        Assert.AreEqual(2d, announcements[0].End);
    }

    [TestMethod]
    public void Hlasenia_UstrednaPoKanalochTabulaLenSvetlo()
    {
        static byte[] Text(string text) => Encoding.UTF8.GetBytes(text);
        var controller = new BoardConfig(UhLine.Number, AkSignalUhProtocol.Address, AkSignalUhProtocol.Manufacturer)
        {
            Profile = new BoardProfile { AkSignal = new AkSignalProfile { Sensor = new TwilightSensor { Mode = TwilightMode.Dark }, SoundSeconds = 2 } }
        };
        var recording = Recording(UhLine, controller,
            (0, Text("<light|lit=1>")),
            (1, Text("<aud|ch=1|CZ/vlak/1234*CZ/kolaj/2>")),
            (2, Text("<aud|ch=2|CZ/gong>")),
            (3, Text("<aud|ch=1|stop>")),
            (30, Text("<aud|ch=1|CZ/vlak/5678>")));

        var content = RecordingTimeline.Analyze(recording);

        // svetlo ostava medzi tabulami, hrajuci kanal nie
        var board = content.Boards.Single();
        Assert.AreEqual("7-0", board.Id);
        Assert.IsTrue(board.States.All(s => s.Rows.Count == 1 && s.Rows[0].StartsWith("LIGHT", StringComparison.Ordinal)));
        CollectionAssert.AreEqual(new[] { 1, 2 }, content.Announcements.Select(a => a.Channel).ToArray());
        Assert.IsTrue(content.Announcements.All(a => a.Queue is null));
        var channel1 = content.Announcements[0].Announcements;
        CollectionAssert.AreEqual(new[] { AnnouncementResult.Stopped, AnnouncementResult.Playing }, channel1.Select(a => a.Announcement.Result).ToArray());
        CollectionAssert.AreEqual(new[] { "CZ/vlak/1234", "CZ/kolaj/2" }, channel1[0].Announcement.Sounds.ToArray());
        Assert.AreEqual(3d, channel1[0].End);
    }

    [TestMethod]
    public void Kluc_NahravkyPauzyTitulokOkruhHodnota()
    {
        var a = new Announcement(1, 0, ["x", "y"], Start);
        Assert.AreEqual(RecordedAnnouncement.KeyOf(a), RecordedAnnouncement.KeyOf(a with { Pauses = [new SoundPause(0, 0), new SoundPause(0, 0)] }),
            "bez pauz = pauzy 0");
        // cas, dlzka, poradove cislo a vysledok v kluci nie su
        Assert.AreEqual(RecordedAnnouncement.KeyOf(a),
            RecordedAnnouncement.KeyOf(a.End(Start.AddSeconds(5), AnnouncementResult.Stopped) with { Id = 7, StartedAt = Start.AddHours(1), Duration = TimeSpan.FromSeconds(3) }));
        foreach (var other in new[]
                 {
                     a with { Sounds = ["y", "x"] }, a with { Pauses = [new SoundPause(0, 0), new SoundPause(0, 500)] }, a with { Title = "Os 1" },
                     a with { Circuit = "Peron" }, a with { Value = 2 }
                 })
            Assert.AreNotEqual(RecordedAnnouncement.KeyOf(a), RecordedAnnouncement.KeyOf(other));
    }

    [TestMethod]
    public void Porovnanie_PodlaKlucaHlasenia()
    {
        var steps = TimelineDiff.Compare([Announcement("a"), Announcement("b"), Announcement("b")], [Announcement("a"), Announcement("c"), Announcement("b")], r => r.Key);

        CollectionAssert.AreEqual(new[] { DiffKind.Same, DiffKind.Changed, DiffKind.Same }, steps.Select(s => s.Kind).ToArray());
        Assert.AreEqual("b", steps[1].A!.Announcement.Sounds.Single());
        Assert.AreEqual("c", steps[1].B!.Announcement.Sounds.Single());
    }
}
