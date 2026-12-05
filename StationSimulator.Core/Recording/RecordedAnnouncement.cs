using System.Globalization;
using System.Text;
using StationSimulator.Core.Boards.Announcements;

namespace StationSimulator.Core.Recording;

/// <summary>Hlasenie, ktore zariadenie v zazname zacalo, s casmi od zaciatku zaznamu.</summary>
/// <param name="Start">zaciatok [s od zaciatku zaznamu]</param>
/// <param name="End">koniec [s]; null = na konci zaznamu este hra</param>
/// <param name="Announcement">hlasenie: nahravky, pauzy, titulok, okruh, hodnota zapnutia a vysledok</param>
public sealed record RecordedAnnouncement(double Start, double? End, Announcement Announcement)
{
    /// <summary>
    /// Kluc na porovnanie - o com rozhodol INISS: nahravky s pauzami, titulok, okruh a hodnota zapnutia. Cas, dlzka
    /// a vysledok v nom nie su: prehratie dlzku nahravok len odhaduje.
    /// </summary>
    public string Key => KeyOf(Announcement);

    /// <summary>Kluc hlasenia (<see cref="Key" />).</summary>
    public static string KeyOf(Announcement announcement)
    {
        ArgumentNullException.ThrowIfNull(announcement);
        var key = new StringBuilder();
        for (var i = 0; i < announcement.Sounds.Count; i++)
        {
            // bez pauz = nahravky hned po sebe, ako pauzy 0
            var pause = announcement.Pauses is { } pauses && i < pauses.Count ? pauses[i] : new SoundPause(0, 0);
            key.Append(CultureInfo.InvariantCulture, $"{announcement.Sounds[i]},{pause.Before},{pause.After}\n");
        }

        key.Append(CultureInfo.InvariantCulture, $"title={announcement.Title}\ncircuit={announcement.Circuit}\nvalue={announcement.Value}");
        return key.ToString();
    }
}
