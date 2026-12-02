using System.Diagnostics;
using Microsoft.Win32;

namespace Takt.Sistem;

/// <summary>
/// Starting with Windows, for this user only (HKCU, no administrator): one value under Run, pointing at
/// <c>Takt.exe --u-traci</c>, so the program comes up in the tray without a window.
/// </summary>
public static class Pokretanje
{
    private const string Kljuc = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// The Run value's name. Tests get their own (TAKT_POKRETANJE): on 2. 12. 2026 a test run that was stopped
    /// halfway had deleted the user's real value and never put it back, and Takt no longer started with Windows.
    /// </summary>
    public static string Ime => Environment.GetEnvironmentVariable("TAKT_POKRETANJE") is { Length: > 0 } ime
        ? ime : "BronxSoft Takt";

    /// <summary>What the Run value must say: the quoted program and the switch that keeps it in the tray.</summary>
    public static string Linija(string putanja) => $"\"{putanja}\" --u-traci";

    public static bool Ukljuci()
    {
        try
        {
            var putanja = Environment.ProcessPath;
            if (string.IsNullOrEmpty(putanja)) return false;

            using var kljuc = Registry.CurrentUser.CreateSubKey(Kljuc);
            kljuc?.SetValue(Ime, Linija(putanja));
            return true;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Pokretanje sa Windowsom", ex);
            return false;
        }
    }

    public static bool Iskljuci()
    {
        try
        {
            using var kljuc = Registry.CurrentUser.OpenSubKey(Kljuc, writable: true);
            kljuc?.DeleteValue(Ime, throwOnMissingValue: false);
            return true;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Isključivanje pokretanja", ex);
            return false;
        }
    }

    /// <summary>
    /// At start: the settings say "start with Windows" but the Run value is gone (deleted by a cleaner, or the
    /// old test above) - it is written again, once, and the log says so. Only for the installed program.
    /// </summary>
    public static void Popravi(bool trebaDaRadi, string? instalirano)
    {
        try
        {
            var putanja = Environment.ProcessPath;
            if (!trebaDaRadi || putanja is null || Radi()) return;
            if (instalirano is null || !putanja.Equals(instalirano, StringComparison.OrdinalIgnoreCase)) return;
            if (Ukljuci()) Dnevnik.Upisi("Pokretanje sa Windowsom: upis u registru je nedostajao, vraćen je.");
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Popravka pokretanja sa Windowsom", ex);
        }
    }

    /// <summary>True when the Run value exists and still points at this program.</summary>
    public static bool Radi()
    {
        try
        {
            using var kljuc = Registry.CurrentUser.OpenSubKey(Kljuc);
            var upisano = kljuc?.GetValue(Ime) as string;
            var putanja = Environment.ProcessPath;
            if (upisano is null || putanja is null) return false;

            return upisano.Contains(putanja, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Provera pokretanja sa Windowsom", ex);
            return false;
        }
    }
}
