using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Takt.Merenje;

namespace Takt.Sistem;

/// <summary>
/// The helper: a second copy of this program, started as administrator, that reads the sensors the driver
/// needs and sends them over a named pipe. The window stays an ordinary user; the helper is the only thing
/// that is elevated, and only while the window is open (it stops when the pipe closes).
/// </summary>
public static class Pomocnik
{
    /// <summary>Asks Windows for administrator rights and starts <c>Takt.exe --pomocnik &lt;our pid&gt;</c>.</summary>
    public static (bool Uspeh, string Poruka) Pokreni(bool meriGrafiku = true, bool meriFps = true)
    {
        try
        {
            var putanja = Environment.ProcessPath;
            if (string.IsNullOrEmpty(putanja))
                return (false, Tekst.T("Pomoćnik ne može da se pokrene: putanja programa nije poznata."));

            Process.Start(new ProcessStartInfo(putanja)
            {
                Arguments = $"--pomocnik {Environment.ProcessId}" + (meriGrafiku ? "" : " --bez-gpu") + (meriFps ? "" : " --bez-fps"),
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            });

            return (true, Tekst.T("Pomoćnik se pokreće. Ako Windows pita za dozvolu, pritisni „Da“."));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // ERROR_CANCELLED: the user said no to the UAC question. Not an error, just no full monitoring.
            return (false, Tekst.T("Pokretanje je otkazano — program ostaje na čitanju bez administratora."));
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Pokretanje pomoćnika", ex);
            return (false, Tekst.T("Pomoćnik nije pokrenut: ") + ex.Message);
        }
    }

    /// <summary>
    /// The helper's loop: open the sensors, wait for the window, send the sensor list once and a reading every
    /// second. Returns when the window closes, when the parent program disappears, or when nobody connects.
    /// </summary>
    public static int Radi(int? roditelj, bool meriGrafiku = true, bool meriFps = true)
    {
        try
        {
            using var cev = Cev.Napravi();

            // Nobody connected within half a minute: the program that asked for us is gone.
            if (!cev.WaitForConnectionAsync().Wait(TimeSpan.FromSeconds(30)))
            {
                Dnevnik.Upisi("Pomoćnik: niko se nije povezao, zatvaram se.");
                return 2;
            }

            using var pisac = new StreamWriter(cev, new UTF8Encoding(false)) { AutoFlush = true };
            Dnevnik.Upisi($"Pomocnik: GPU senzori={meriGrafiku}, FPS ETW={meriFps}.");
            using var izvor = new SlozeniIzvor(new LhmIzvor(meriGrafiku), new RamIzvor());

            // Frames per second too: the helper is elevated, like the service.
            using var kadrovi = meriFps ? new MeracKadrova("pomocnik") : null;
            kadrovi?.Pokreni();

            pisac.WriteLine(Protokol.Spisak(izvor.Senzori));
            Dnevnik.Upisi($"Pomoćnik: poslato {izvor.Senzori.Count} senzora, administrator: {Admin.JeAdmin}, " +
                          $"PawnIO drajver: {PawnIo.Stanje}.");

            string? poslednjaGreska = null;

            // The drive verdicts travel the same way as the readings: the window cannot read SMART as a user.
            DateTime sledeceZdravlje = DateTime.MinValue;

            while (true)
            {
                if (roditelj is { } pid && !Ziv(pid)) return 0;

                var snimak = izvor.Uzmi();
                pisac.WriteLine(Protokol.Uzorak(snimak));

                if (DateTime.UtcNow >= sledeceZdravlje)
                {
                    pisac.WriteLine(Protokol.Zdravlje(Smart.Nalazi()));
                    // Ten minutes, not one: a SMART query can wake a sleeping hard disk (see UsluzniMotor).
                    sledeceZdravlje = DateTime.UtcNow.AddMinutes(10);
                }
                if (kadrovi is not null) pisac.WriteLine(kadrovi.Greska is null
                    ? Protokol.Igre(kadrovi.Stanje(), kadrovi.Zdravlje())
                    : Protokol.Igre([], new Protokol.StanjeKadrova(false, -1)));

                // Once, not every second: the window shows the last message it got anyway.
                if (izvor.Poruka is { } poruka && poruka != poslednjaGreska)
                {
                    pisac.WriteLine(Protokol.Greska(poruka));
                    poslednjaGreska = poruka;
                }

                Thread.Sleep(1000);
            }
        }
        catch (IOException)
        {
            // The window closed the pipe; that is the normal way to stop.
            return 0;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Pomoćnik", ex);
            return 1;
        }
    }

    private static bool Ziv(int pid)
    {
        try
        {
            using var proces = Process.GetProcessById(pid);
            return !proces.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
