using System.Net;
using System.Net.Http.Json;
using StationSimulator.Contracts.Boards;
using StationSimulator.Contracts.Display;
using StationSimulator.Contracts.Recordings;
using StationSimulator.Contracts.Station;
using StationSimulator.Core.Protocols;
using StationSimulator.Core.Protocols.Elen;
using StationSimulator.Core.Protocols.Remote;
using StationSimulator.Core.Recording;
using StationSimulator.Core.Simulation;
using ToolsCore.Iniss.Tools;

namespace StationSimulator.Tests.Server;

/// <summary>Porovnanie zaznamov cez API: vysledok po tabuliach s krokmi, hlasenia rozhlasu a tabula zo zaznamu v case.</summary>
[TestClass]
[DoNotParallelize]
public sealed class RecordingComparisonApiTests
{
    internal static byte[] Row(int address, int row, string text) =>
        ElenFrame.Build(address, 1, [(byte)(0x80 | row), 0x10, 0x80, 0x1B, 0x52, .. Encodings.Win1250.GetBytes(text)]);

    /// <summary>Subor zaznamu s riadkami pre tabule linky 3.</summary>
    internal static byte[] Recording(params (double Time, byte[] Bytes)[] frames)
    {
        var sim = new Simulator();
        sim.SetLine(new LineConfig(3, 4, "TCP://127.0.0.1:47003") { Manufacturer = "ELEN10" });
        var header = new RecordingHeader(RecordingFile.FormatName, RecordingFile.Version, DateTimeOffset.UnixEpoch, sim.ToConfig(), null);
        var file = new RecordingFile(header, [.. frames.Select(f => new RecordingEntry(f.Time, 3, FrameDirection.Received, f.Bytes))]);
        using var stream = new MemoryStream();
        file.Write(stream);
        return stream.ToArray();
    }

    /// <summary>Subor zaznamu so spravami riadiaceho INISSu pre jedinu frontu rozhlasu vzdialeneho INISSu na linke 4.</summary>
    private static byte[] RemoteRecording(params (double Time, int Command, string? Recordings)[] messages)
    {
        var sim = new Simulator();
        sim.SetLine(new LineConfig(4, 128, "TCP://127.0.0.1:47004") { AutoLearn = false });
        var header = new RecordingHeader(RecordingFile.FormatName, RecordingFile.Version, DateTimeOffset.UnixEpoch, sim.ToConfig(), null);
        var entries = messages.Select((m, i) =>
        {
            var chunks = new List<RemoteChunk> { RemoteChunk.FromInt32("RCMD", m.Command) };
            if (m.Recordings is not null)
                chunks.Add(new RemoteChunk("RWAV", Encodings.Win1250.GetBytes(m.Recordings)));
            return new RecordingEntry(m.Time, 4, FrameDirection.Received, RemoteMessage.Build(RemoteMessage.Request, (uint)i + 1, [.. chunks]));
        });
        var file = new RecordingFile(header, [.. entries]);
        using var stream = new MemoryStream();
        file.Write(stream);
        return stream.ToArray();
    }

    private static async Task Upload(HttpClient client, string name, byte[] content)
    {
        var response = await client.PostAsync($"/api/recordings/upload?name={name}.stsrec", new ByteArrayContent(content));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Porovnanie_PoTabuliachAStavVCase()
    {
        await using var server = SimulatorServer.Start();
        using var client = server.Client();
        await Upload(client, "pred", Recording((0, Row(3, 1, "Os 1234 Žilina")), (10, Row(3, 1, "Os 1236 Košice")), (12, Row(5, 1, "Pokladňa"))));
        await Upload(client, "po", Recording((3, Row(3, 1, "Os 1234 Žilina")), (14, Row(3, 1, "Os 1238 Prešov")), (15, Row(7, 1, "Nová"))));

        var comparison = await client.GetFromJsonAsync<RecordingComparisonDto>("/api/recordings/compare?a=pred&b=po");

        Assert.AreEqual("pred", comparison!.A.Name);
        CollectionAssert.AreEqual(new[] { "3-3", "3-5", "3-7" }, comparison.Boards.Select(b => b.Id).ToArray());
        var board = comparison.Boards[0];
        Assert.AreEqual(BoardDifference.Different, board.Result);
        CollectionAssert.AreEqual(new[] { ComparisonStepKind.Same, ComparisonStepKind.Changed }, board.Steps.Select(s => s.Kind).ToArray());
        Assert.AreEqual("Os 1236 Košice", board.Steps[1].A!.Rows[^1]);
        Assert.AreEqual("Os 1238 Prešov", board.Steps[1].B!.Rows[^1]);
        Assert.AreEqual(14d, board.Steps[1].B!.Time);
        Assert.AreEqual(BoardDifference.OnlyA, comparison.Boards[1].Result);
        Assert.AreEqual(BoardDifference.OnlyB, comparison.Boards[2].Result);

        var before = await client.GetFromJsonAsync<BoardDto>("/api/recordings/pred/boards/3-3?time=5");
        Assert.AreEqual("Os 1234 Žilina", before!.Display.Rows.Single().Elements.Single().Run!.Text);

        Assert.IsEmpty(comparison.Announcements);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync("/api/recordings/compare?a=pred&b=neexistuje")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync("/api/recordings/pred/boards/9-9?time=5")).StatusCode);
    }

    [TestMethod]
    public async Task Porovnanie_LenZariadeniaStanice()
    {
        await using var server = SimulatorServer.Start();
        using var client = server.Client();
        await Upload(client, "pred", Recording((0, Row(3, 1, "Os 1234 Žilina")), (12, Row(5, 1, "Pokladňa"))));
        await Upload(client, "po", Recording((3, Row(3, 1, "Os 1234 Žilina")), (15, Row(7, 1, "Nová"))));
        // stanica podla zariadeni simulatora teraz - tabula 3-5 patri stanici, ostatne nie
        var import = await client.PostAsJsonAsync("/api/station", new StationImportRequest([new StationLineDto(3, 4, 47013)],
            [new StationBoardDto(3, 5, "ELEN10") { Station = 5400010 }, new StationBoardDto(3, 7, "ELEN10")])
        {
            Stations = [new StationDto(5400010, "Lipovec")]
        });
        Assert.AreEqual(HttpStatusCode.OK, import.StatusCode, await import.Content.ReadAsStringAsync());

        var comparison = await client.GetFromJsonAsync<RecordingComparisonDto>("/api/recordings/compare?a=pred&b=po&station=5400010");

        Assert.AreEqual("3-5", comparison!.Boards.Single().Id);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync("/api/recordings/compare?a=pred&b=po&station=5400020")).StatusCode);
    }

    [TestMethod]
    public async Task Porovnanie_HlaseniaRozhlasu()
    {
        await using var server = SimulatorServer.Start();
        using var client = server.Client();
        await Upload(client, "hlasenia-pred", RemoteRecording((0, 0, "SK/R1/1,0,0"), (1, 1, null), (10, 0, "SK/R1/2,0,0"), (11, 1, null), (13, 1, null)));
        await Upload(client, "hlasenia-po", RemoteRecording((5, 0, "SK/R1/1,0,0"), (6, 1, null), (20, 0, "SK/R1/3,0,200"), (21, 1, null)));

        var comparison = await client.GetFromJsonAsync<RecordingComparisonDto>("/api/recordings/compare?a=hlasenia-pred&b=hlasenia-po");

        // rozhlas nie je medzi tabulami, jeho hlasenia su jedna postupnost jedinej fronty
        Assert.IsEmpty(comparison!.Boards);
        var queue = comparison.Announcements.Single();
        Assert.AreEqual(("4-0", 0, "", BoardDifference.Different, 2, 2), (queue.Id, queue.Channel, queue.Queue, queue.Result, queue.CountA, queue.CountB));
        CollectionAssert.AreEqual(new[] { ComparisonStepKind.Same, ComparisonStepKind.Changed }, queue.Steps.Select(s => s.Kind).ToArray());
        var changed = queue.Steps[1];
        Assert.AreEqual(("SK/R1/2", "SK/R1/3"), (changed.A!.Sounds.Single(), changed.B!.Sounds.Single()));
        Assert.AreEqual((10d, 11.5, AnnouncementResult.Completed), (changed.A.Start, changed.A.End!.Value, changed.A.Result));
        Assert.AreEqual(200, changed.B.Pauses!.Single().AfterMs);
        Assert.AreEqual(AnnouncementResult.Playing, changed.B.Result, "na konci zaznamu este hra");
    }
}
