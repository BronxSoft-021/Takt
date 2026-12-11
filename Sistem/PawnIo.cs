using System.Diagnostics;
using Microsoft.Win32;

namespace Takt.Sistem;

/// <summary>
/// Is the PawnIO driver installed? LibreHardwareMonitor 0.9.6 reads the processor's temperature, clocks, power
/// and voltage, the board's fans and the drives' SMART only through it; without it even an administrator sees
/// just load, the graphics card (through AMD's own interface) and what Windows itself reports. The driver is a
/// separate, free download from pawnio.eu and is not ours to ship, so the program says that instead of asking
/// for administrator rights again - which would not help.
/// </summary>
public static class PawnIo
{
    /// <summary>Where the driver comes from. Only ever written on screen; the program opens nothing by itself.</summary>
    public const string Adresa = "pawnio.eu";

    private const string Servis = @"SYSTEM\CurrentControlSet\Services\PawnIO";
    private const string Instalacija = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";
    private const string Instalacija32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";
    private static bool? _jeTu;
    private static Lazy<Version?> _verzija = new(ProcitajVerziju);

    /// <summary>Checked once per run: a driver cannot be installed in the middle of a reading.</summary>
    public static bool JeTu => _jeTu ??= Proveri(Environment.SystemDirectory, File.Exists, KljucPostoji);
    public static Version? Verzija => _verzija.Value;

    public static string Stanje => !JeTu ? Tekst.T("Nije instaliran")
        : Verzija is { } verzija ? Tekst.P("Instaliran ({0})", verzija)
        : Tekst.T("Instaliran (verzija nepoznata)");

    /// <summary>
    /// The part worth testing, without touching the real machine: the driver's file, the service the driver
    /// installs, or its entry in the list of installed programs (both registry views, because the installer may
    /// be 32-bit). The service key is the surest of the three and does not depend on how the installer names
    /// its entry.
    /// </summary>
    public static bool Proveri(string sistemski, Func<string, bool> postojiFajl, Func<string, bool> postojiKljuc) =>
        postojiFajl(Path.Combine(sistemski, "drivers", "PawnIO.sys")) ||
        postojiKljuc(Servis) || postojiKljuc(Instalacija) || postojiKljuc(Instalacija32);

    /// <summary>Forgets the answer, for a test or after the driver is installed while the program runs.</summary>
    public static void Zaboravi()
    {
        _jeTu = null;
        _verzija = new(ProcitajVerziju);
    }

    private static Version? ProcitajVerziju()
    {
        // Recent installers register the binary in DriverStore. Use its version before the installer's metadata.
        string sistemski = Environment.SystemDirectory;
        string? putanja = VrednostRegistra(Servis, "ImagePath")?.Trim().Trim('"');
        const string sistemskiPrefiks = @"\SystemRoot\";
        if (putanja?.StartsWith(sistemskiPrefiks, StringComparison.OrdinalIgnoreCase) == true)
            putanja = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), putanja[sistemskiPrefiks.Length..]);

        return VerzijaFajla(putanja, sistemski)
            ?? VerzijaFajla(Path.Combine(sistemski, "drivers", "PawnIO.sys"), sistemski)
            ?? ProcitajBroj(VrednostRegistra(Instalacija, "DisplayVersion"))
            ?? ProcitajBroj(VrednostRegistra(Instalacija32, "DisplayVersion"));
    }

    private static Version? VerzijaFajla(string? putanja, string sistemski)
    {
        if (string.IsNullOrEmpty(putanja)) return null;
        try
        {
            var puna = Path.GetFullPath(putanja);
            if (!puna.StartsWith(Path.TrimEndingDirectorySeparator(sistemski) + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase) || !File.Exists(puna)) return null;

            return ProcitajBroj(FileVersionInfo.GetVersionInfo(puna).FileVersion);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Provera verzije PawnIO fajla", ex);
            return null;
        }
    }

    private static Version? ProcitajBroj(string? tekst)
    {
        if (!Version.TryParse(tekst, out var verzija)) return null;
        return verzija is { Build: >= 0, Revision: 0 }
            ? new Version(verzija.Major, verzija.Minor, verzija.Build)
            : verzija;
    }

    private static string? VrednostRegistra(string putanja, string ime)
    {
        try
        {
            using var kljuc = Registry.LocalMachine.OpenSubKey(putanja);
            return kljuc?.GetValue(ime) as string;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Provera verzije PawnIO u registru", ex);
            return null;
        }
    }

    /// <summary>
    /// Opens the driver's page in the user's browser and says whether it worked. Only ever called from a click;
    /// the program itself still sends nothing anywhere.
    /// </summary>
    public static bool Otvori()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://" + Adresa)
            {
                UseShellExecute = true,
            });
            return true;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Otvaranje " + Adresa, ex);
            return false;
        }
    }

    private static bool KljucPostoji(string putanja)
    {
        try
        {
            using var kljuc = Registry.LocalMachine.OpenSubKey(putanja);
            return kljuc is not null;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Provera PawnIO u registru", ex);
            return false;
        }
    }
}
