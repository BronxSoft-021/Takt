using System.Diagnostics;
using System.Runtime.InteropServices;
using Takt.Merenje;

namespace Takt.Sistem;

/// <summary>One program in the background while a game runs: what it holds of the graphics card and the processor.</summary>
public sealed record UPozadini(string Ime, double VramMb, double GpuProcenat, double CpuProcenat);

/// <summary>
/// "Pre igre" (30. 11. 2026): when a game starts, which other programs hold the graphics card's memory or burn the
/// processor. On an 8 GB card a gigabyte of VRAM kept by a chat program (Viber held 1 GB, Edge 900 MB when this
/// was written) is a gigabyte the game does not get, and a full VRAM is what makes a game stutter. Read from
/// Windows' own counters (the same ones Task Manager's GPU columns use) - no administrator needed, nothing is
/// changed. Takes a second; it runs in the background.
/// </summary>
public static class PozadinaIgre
{
    /// <summary>Programs a person cannot or should not close: Windows itself and the desktop.</summary>
    private static readonly HashSet<string> Sistemski = new(StringComparer.OrdinalIgnoreCase)
    {
        "Idle", "System", "Registry", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost",
        "dwm", "explorer", "sihost", "ctfmon", "fontdrvhost", "TextInputHost", "ShellExperienceHost",
        "StartMenuExperienceHost", "SearchHost", "RuntimeBroker", "audiodg", "conhost", "dllhost",
        "Takt", "TaktSluzba", "MemCompression", "LsaIso", "WUDFHost", "spoolsv", "SecurityHealthService",
        "MsMpEng", "NisSrv", "atiesrxx", "atieclxx", "amdfendrsr", "nvcontainer", "NVDisplay.Container",
    };

    /// <summary>A program counts from this much: less is noise every computer has.</summary>
    public const double PragVramMb = 200, PragGpu = 3, PragCpu = 5;

    /// <summary>Measures for about a second and gives the programs over the thresholds, heaviest first (at most four).</summary>
    /// <param name="igraPid">The game itself, left out.</param>
    public static IReadOnlyList<UPozadini> Izmeri(int? igraPid)
    {
        try
        {
            var cpuPre = CpuVremena();
            var sat = Stopwatch.StartNew();
            var (vram, gpu) = GpuBrojaci(TimeSpan.FromSeconds(1));
            var cpuPosle = CpuVremena();
            double sekundi = Math.Max(0.2, sat.Elapsed.TotalSeconds) * Environment.ProcessorCount;

            var cpu = new Dictionary<int, double>();
            foreach (var (pid, posle) in cpuPosle)
                if (cpuPre.TryGetValue(pid, out var pre)) cpu[pid] = (posle - pre).TotalSeconds / sekundi * 100;

            return Izaberi(PoImenu(vram), PoImenu(gpu), PoImenu(cpu), igraPid is { } p ? ImeProcesa(p) : null, KarticaMb());
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Pozadina igre", ex);
            return [];
        }
    }

    /// <summary>
    /// Sums by program name (Edge and Chrome are dozens of processes) and keeps what is over the thresholds,
    /// without Windows' own programs and the game. Public for a test.
    /// </summary>
    /// <param name="karticaMb">
    /// The graphics card's own memory. Windows' counter sometimes reports what no card has - Viber "72,2 GB" on an
    /// 8 GB RX 6600 (2. 12. 2026), the desktop's dwm 14 GB - so a program over the whole card is not believed:
    /// its VRAM is left out (it still counts for the GPU and the processor).
    /// </param>
    public static IReadOnlyList<UPozadini> Izaberi(IReadOnlyDictionary<string, double> vramMb, IReadOnlyDictionary<string, double> gpu,
        IReadOnlyDictionary<string, double> cpu, string? igra, double? karticaMb = null)
    {
        double Vram(string ime)
        {
            double mb = vramMb.GetValueOrDefault(ime);
            if (karticaMb is not { } kartica || mb <= kartica) return mb;
            Dnevnik.Upisi($"Pozadina igre: {ime} prema Windowsu drži {mb:0} MB VRAM-a, a kartica ima {kartica:0} MB - ne prikazujem.");
            return 0;
        }

        return vramMb.Keys.Concat(gpu.Keys).Concat(cpu.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(ime => !Sistemski.Contains(ime) && !ime.Equals(igra, StringComparison.OrdinalIgnoreCase))
            .Select(ime => new UPozadini(ime, Vram(ime), gpu.GetValueOrDefault(ime), cpu.GetValueOrDefault(ime)))
            .Where(p => p.VramMb >= PragVramMb || p.GpuProcenat >= PragGpu || p.CpuProcenat >= PragCpu)
            .OrderByDescending(p => p.VramMb + p.GpuProcenat * 50 + p.CpuProcenat * 30)
            .Take(4)
            .ToList();
    }

    /// <summary>"Viber 1,0 GB VRAM · Edge 920 MB VRAM · Docker Desktop 8 % CPU"; empty when nothing stands out.</summary>
    public static string Opis(IReadOnlyList<UPozadini> programi)
    {
        return string.Join(" · ", programi.Select(p =>
        {
            var delovi = new List<string>();
            if (p.VramMb >= PragVramMb) delovi.Add(Megabajta(p.VramMb) + " VRAM");
            if (p.GpuProcenat >= PragGpu) delovi.Add($"{p.GpuProcenat:0} % GPU");
            if (p.CpuProcenat >= PragCpu) delovi.Add($"{p.CpuProcenat:0} % CPU");
            return $"{Lepo(p.Ime)} {string.Join(", ", delovi)}";
        }));
    }

    /// <summary>"msedge" → "Edge": the names people know from the taskbar.</summary>
    public static string Lepo(string ime) => ime.ToLowerInvariant() switch
    {
        "msedge" => "Edge",
        "msedgewebview2" => "Edge WebView",
        "chrome" => "Chrome",
        "firefox" => "Firefox",
        "steamwebhelper" => "Steam",
        "discord" => "Discord",
        "amdrsserv" or "amdrssrcext" or "radeonsoftware" => "AMD Software",
        _ => ime,
    };

    /// <summary>
    /// The largest graphics card's own memory in MB, from the display drivers' registry key (what Windows' "Dedicated
    /// GPU memory" says), or null when no driver wrote it.
    /// </summary>
    public static double? KarticaMb()
    {
        try
        {
            using var klasa = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (klasa is null) return null;

            double? najvise = null;
            foreach (var ime in klasa.GetSubKeyNames())
            {
                try
                {
                    using var kljuc = klasa.OpenSubKey(ime);
                    double? mb = kljuc?.GetValue("HardwareInformation.qwMemorySize") switch
                    {
                        long q when q > 0 => q / 1048576.0,
                        byte[] b when b.Length >= 8 => BitConverter.ToInt64(b, 0) / 1048576.0,
                        _ => kljuc?.GetValue("HardwareInformation.MemorySize") switch
                        {
                            int d when d > 0 => (uint)d / 1048576.0,
                            byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b, 0) / 1048576.0,
                            _ => null,
                        },
                    };
                    if (mb is > 0 && (najvise is null || mb > najvise)) najvise = mb;
                }
                catch
                {
                    // A key we may not read ("Properties") is not a card.
                }
            }
            return najvise;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Memorija grafičke karte", ex);
            return null;
        }
    }

    public static string Megabajta(double mb) => mb >= 1000
        ? (mb / 1024).ToString("0.0", Format.Kultura) + " GB"
        : mb.ToString("0", Format.Kultura) + " MB";

    private static Dictionary<string, double> PoImenu(Dictionary<int, double> poPidu)
    {
        var imena = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (pid, vrednost) in poPidu)
        {
            if (ImeProcesa(pid) is not { } ime) continue;
            imena[ime] = imena.GetValueOrDefault(ime) + vrednost;
        }
        return imena;
    }

    private static string? ImeProcesa(int pid)
    {
        try
        {
            using var proces = Process.GetProcessById(pid);
            return proces.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    private static Dictionary<int, TimeSpan> CpuVremena()
    {
        var vremena = new Dictionary<int, TimeSpan>();
        foreach (var proces in Process.GetProcesses())
        {
            using (proces)
            {
                try { vremena[proces.Id] = proces.TotalProcessorTime; }
                catch { /* protected processes: Windows' own, not ours to judge */ }
            }
        }
        return vremena;
    }

    /// <summary>The "pid_1234_luid_…" instance names of the GPU counters → the process id.</summary>
    public static int? PidIzInstance(string instanca)
    {
        if (!instanca.StartsWith("pid_", StringComparison.Ordinal)) return null;
        int kraj = instanca.IndexOf('_', 4);
        return int.TryParse(kraj < 0 ? instanca[4..] : instanca[4..kraj], out var pid) ? pid : null;
    }

    // ---- PDH (pdh.dll): the counters Task Manager reads ----

    private const uint PdhFmtDouble = 0x00000200, PdhFmtNoCap100 = 0x00008000;
    private const int PdhMoreData = unchecked((int)0x800007D2);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhOpenQueryW(string? izvor, IntPtr korisnik, out IntPtr upit);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhAddEnglishCounterW(IntPtr upit, string putanja, IntPtr korisnik, out IntPtr brojac);

    [DllImport("pdh.dll")]
    private static extern int PdhCollectQueryData(IntPtr upit);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern int PdhGetFormattedCounterArrayW(IntPtr brojac, uint format, ref uint velicina, ref uint broj, IntPtr niz);

    [DllImport("pdh.dll")]
    private static extern int PdhCloseQuery(IntPtr upit);

    /// <summary>Dedicated VRAM (MB) and 3D engine load (%) per process, over <paramref name="razmak"/>.</summary>
    private static (Dictionary<int, double> Vram, Dictionary<int, double> Gpu) GpuBrojaci(TimeSpan razmak)
    {
        var vram = new Dictionary<int, double>();
        var gpu = new Dictionary<int, double>();
        if (PdhOpenQueryW(null, IntPtr.Zero, out var upit) != 0) return (vram, gpu);
        try
        {
            bool imaVram = PdhAddEnglishCounterW(upit, @"\GPU Process Memory(*)\Dedicated Usage", IntPtr.Zero, out var memorija) == 0;
            bool imaGpu = PdhAddEnglishCounterW(upit, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out var motor) == 0;
            if (!imaVram && !imaGpu) return (vram, gpu);

            PdhCollectQueryData(upit);
            Thread.Sleep(razmak);
            PdhCollectQueryData(upit);

            if (imaVram) Saberi(memorija, PdhFmtDouble, vram, 1.0 / (1024 * 1024));
            if (imaGpu) Saberi(motor, PdhFmtDouble | PdhFmtNoCap100, gpu, 1);
        }
        finally
        {
            PdhCloseQuery(upit);
        }
        return (vram, gpu);
    }

    private static void Saberi(IntPtr brojac, uint format, Dictionary<int, double> zbir, double mnozilac)
    {
        uint velicina = 0, broj = 0;
        if (PdhGetFormattedCounterArrayW(brojac, format, ref velicina, ref broj, IntPtr.Zero) != PdhMoreData || velicina == 0) return;

        var niz = Marshal.AllocHGlobal((int)velicina);
        try
        {
            if (PdhGetFormattedCounterArrayW(brojac, format, ref velicina, ref broj, niz) != 0) return;

            // PDH_FMT_COUNTERVALUE_ITEM_W: name pointer, then CStatus (4 bytes, padded to 8) and the double.
            int korak = IntPtr.Size + 8 + 8;
            for (int i = 0; i < broj; i++)
            {
                var stavka = niz + i * korak;
                var ime = Marshal.PtrToStringUni(Marshal.ReadIntPtr(stavka));
                uint stanje = (uint)Marshal.ReadInt32(stavka, IntPtr.Size);
                double vrednost = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(stavka, IntPtr.Size + 8));
                if (ime is null || stanje > 1 || PidIzInstance(ime) is not { } pid || pid == 0) continue;
                zbir[pid] = zbir.GetValueOrDefault(pid) + vrednost * mnozilac;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(niz);
        }
    }
}
