using System.Management;
using Microsoft.Win32;

namespace Takt.Sistem;

/// <summary>
/// The graphics driver's version as people know it ("AMD Adrenalin 26.11.2", "NVIDIA 560.94"), so a session can
/// say "a new driver since the last time" (30. 11. 2026). Windows itself only knows the internal number
/// (32.0.21045.29003); AMD writes its own name in the registry, NVIDIA's is the tail of the internal one.
/// Read in the background at the start of a session: WMI can take a few hundred milliseconds.
/// </summary>
public static class DrajverGrafike
{
    public static string? Procitaj()
    {
        try
        {
            string? amd = null;
            using (var kljuc = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ATI Technologies\Install"))
                if (kljuc?.GetValue("RadeonSoftwareVersion") is string verzija && verzija.Length > 0)
                    amd = "AMD Adrenalin " + verzija;

            using var trazio = new ManagementObjectSearcher("select Name, DriverVersion from Win32_VideoController");
            foreach (var objekat in trazio.Get())
            {
                using (objekat)
                {
                    var ime = objekat["Name"] as string ?? "";
                    var verzija = objekat["DriverVersion"] as string;
                    if (verzija is null || ime.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) ||
                        ime.Contains("Virtual", StringComparison.OrdinalIgnoreCase)) continue;

                    if (ime.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) return "NVIDIA " + Nvidia(verzija);
                    if (ime.Contains("AMD", StringComparison.OrdinalIgnoreCase) || ime.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                        return amd ?? "AMD " + verzija;
                    return $"{ime} {verzija}";
                }
            }

            return amd;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Verzija drajvera grafike", ex);
            return null;
        }
    }

    /// <summary>"32.0.15.6094" → "560.94": NVIDIA's own number is the last five digits of Windows' one. Public for a test.</summary>
    public static string Nvidia(string verzija)
    {
        var cifre = new string(verzija.Where(char.IsDigit).ToArray());
        if (cifre.Length < 5) return verzija;
        var rep = cifre[^5..];
        return $"{int.Parse(rep[..3])}.{rep[3..]}";
    }
}
