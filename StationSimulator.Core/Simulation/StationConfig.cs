using System.Globalization;

namespace StationSimulator.Core.Simulation;

/// <summary>
/// Stanica, ku ktorej patria zariadenia - server INISS2 obsluhuje viac stanic naraz. Len skupina zariadeni pre obsluhu,
/// simulacia od nej nezavisi.
/// </summary>
/// <param name="Number">cislo stanice SR70 (ako v datach servera)</param>
/// <param name="Name">nazov stanice</param>
public sealed record StationConfig(int Number, string Name)
{
    /// <summary>
    /// Audio linky a fronty hlaseni stanice (Audio.xml servera) - miesto udalosti v archive hlaseni moze byt aj
    /// audio linka alebo fronta, nielen stanica.
    /// </summary>
    public IReadOnlyList<string> Audio { get; init; } = [];

    /// <summary>
    /// Miesto udalosti v archive (atribut <c>s</c>) patri k stanici: jej nazov, cislo (stanica bez nazvu), audio linka
    /// alebo fronta hlaseni.
    /// </summary>
    /// <param name="place">miesto zo zaznamu archivu</param>
    public bool IsPlace(string? place)
    {
        var value = place?.Trim();
        if (string.IsNullOrEmpty(value))
            return false;
        return string.Equals(value, Name, StringComparison.OrdinalIgnoreCase)
               || value == Number.ToString(CultureInfo.InvariantCulture)
               || Audio.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
}
