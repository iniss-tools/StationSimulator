using System.Text.Json;

namespace StationSimulator.Persistence.Simulation;

/// <summary>Stanica servera INISS2, ku ktorej patria zariadenia (tabulka <c>Stations</c>, kluc cislo stanice).</summary>
public sealed class StationRecord
{
    /// <summary>Cislo stanice SR70.</summary>
    public int Number { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Audio linky a fronty hlaseni stanice ako pole JSON (rovnaky stlpec v SQLite aj PostgreSQL).</summary>
    public string Audio { get; set; } = "[]";

    /// <summary>Pole JSON zo zoznamu nazvov.</summary>
    public static string WriteAudio(IReadOnlyList<string> audio) => JsonSerializer.Serialize(audio);

    /// <summary>Zoznam nazvov z pola JSON; poskodeny stlpec = ziadne.</summary>
    public static IReadOnlyList<string> ReadAudio(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json)?.Where(a => !string.IsNullOrWhiteSpace(a)).ToList() ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
