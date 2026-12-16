using System.ComponentModel;
using System.Diagnostics;
using System.ServiceProcess;

namespace Takt.Sistem;

/// <summary>Windows service control is independent of the current user's Run entry.</summary>
public static class NadzorUsluge
{
    public const string Ime = "BronxSoftTakt";

    public static string Opis(ServiceControllerStatus stanje, ServiceStartMode pokretanje) =>
        Tekst.T(stanje switch
        {
            ServiceControllerStatus.Running => "Servis radi",
            ServiceControllerStatus.Stopped => "Servis je zaustavljen",
            _ => "Servis je u prelaznom ili pauziranom stanju",
        }) + " - " + Tekst.T(pokretanje switch
        {
            ServiceStartMode.Automatic => "automatsko pokretanje",
            ServiceStartMode.Disabled => "pokretanje onemogućeno",
            _ => "ručno ili drugo pokretanje",
        });

    public static string Stanje()
    {
        try
        {
            using var servis = new ServiceController(Ime);
            return Opis(servis.Status, servis.StartType);
        }
        catch (Exception ex) when (ex is Win32Exception { NativeErrorCode: 1060 } ||
                                   ex.InnerException is Win32Exception { NativeErrorCode: 1060 })
        {
            return Tekst.T("Servis nije instaliran.");
        }
        catch (Exception)
        {
            return Tekst.T("Status servisa nije dostupan.");
        }
    }

    public static string Promeni(bool ukljuci)
    {
        // Only elevate the installed, administrator-protected binary, never the development copy.
        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "BronxSoft Takt", "TaktSluzba.exe");
        if (!File.Exists(exe)) return Tekst.T("Instalirani servis nije pronađen.");
        try
        {
            using var proces = Process.Start(new ProcessStartInfo(exe)
            {
                Arguments = ukljuci ? "--nadzor-ukljuci" : "--nadzor-iskljuci",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
            });
            if (proces is null || !proces.WaitForExit(90_000) || proces.ExitCode != 0)
                return Tekst.T("Promena servisa nije potvrđena. Proveri status i pokušaj ponovo.");
            return Tekst.T("Promena servisa je završena. Ponovo pokreni prozor Takta za novi izvor podataka.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return Tekst.T("Promena servisa je otkazana.");
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Nadzor servisa", ex);
            return Tekst.T("Promena servisa nije potvrđena. Proveri status i pokušaj ponovo.");
        }
    }
}
