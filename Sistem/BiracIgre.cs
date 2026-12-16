using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Takt.Sistem;

/// <summary>
/// Which of the programs drawing frames is "the game". The service sees every program that presents frames;
/// the window knows which one the user is looking at. The game is the program in the foreground that draws at
/// least a few frames a second **and covers its whole screen** (borderless or exclusive full screen), and is not
/// one of the everyday ones (browsers, video players, chat, Takt itself, Windows' own) nor one the user marked
/// "Nije igra". With two screens the user looks at Takt on the other one: clicking Takt does not end the game,
/// the last game stays until it stops drawing.
/// Until 21. 11. 2026 a window was enough: Viber (48 FPS while chatting), RadioBOSS and Slack were recorded as
/// game sessions - 30 of them in three days - and the Scene opened by itself over them.
/// A program the user marked "Ovo je igra" is a game in a window too (WinUAE, StarCraft in a window; 30. 11. 2026):
/// that mark wins over every other rule, the everyday list included.
/// </summary>
public sealed class BiracIgre
{
    private static readonly HashSet<string> Svakodnevni = new(StringComparer.OrdinalIgnoreCase)
    {
        "Takt", "TaktSluzba", "dwm", "explorer", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost",
        "TextInputHost", "ApplicationFrameHost", "LockApp",
        // browsers: a full-screen browser is a video far more often than a game
        "msedge", "msedgewebview2", "chrome", "firefox", "opera", "brave", "vivaldi",
        // video players: full screen and 24-60 frames a second, like a game
        "vlc", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "PotPlayer", "PotPlayerMini", "PotPlayerMini64", "mpv",
        "wmplayer", "Video.UI", "Microsoft.Media.Player", "kodi",
        // chat and everyday programs
        "Claude", "Discord", "Spotify", "Teams", "ms-teams", "Slack", "Viber", "Telegram", "WhatsApp", "Zoom",
        "steamwebhelper", "obs64",
    };

    private readonly Func<IEnumerable<string>> _nisuIgre;
    private readonly Func<IEnumerable<string>> _suIgre;
    private int? _pid;

    /// <param name="nisuIgre">The names the user marked "Nije igra" (as the session list shows them).</param>
    /// <param name="suIgre">The names the user marked "Ovo je igra": a game even in a window.</param>
    public BiracIgre(Func<IEnumerable<string>>? nisuIgre = null, Func<IEnumerable<string>>? suIgre = null)
    {
        _nisuIgre = nisuIgre ?? (() => []);
        _suIgre = suIgre ?? (() => []);
    }

    /// <summary>The game among <paramref name="igre"/>, or null. Called once per reading.</summary>
    public Protokol.Igra? Izaberi(Protokol.Igra[] igre) =>
        Izaberi(igre, Prednji(), CeoEkran);

    /// <summary>The decision without Windows, for a test: who is in front, and whether a program fills its screen.</summary>
    public Protokol.Igra? Izaberi(Protokol.Igra[] igre, int? prednji, Func<int, bool> ceoEkran)
    {
        // The game we already have keeps its place while it still draws, whoever is in front.
        if (_pid is { } staro && igre.FirstOrDefault(i => i.Pid == staro) is { } ista && ista.Fps >= 1 && !NijeIgra(ista.Ime))
        {
            // ... unless another program came to the front and plays: then that one is the game now.
            if (prednji is { } p && p != staro && igre.FirstOrDefault(i => i.Pid == p) is { } nova && JeIgra(nova, ceoEkran))
                return Uzmi(nova);
            return ista;
        }

        _pid = null;
        if (prednji is { } pid && igre.FirstOrDefault(i => i.Pid == pid) is { } prednja && JeIgra(prednja, ceoEkran))
            return Uzmi(prednja);

        return null;
    }

    private Protokol.Igra Uzmi(Protokol.Igra igra)
    {
        _pid = igra.Pid;
        return igra;
    }

    private bool JeIgra(Protokol.Igra igra, Func<int, bool> ceoEkran) =>
        igra.Fps >= 5 && (JesteIgra(igra.Ime) || (!NijeIgra(igra.Ime) && ceoEkran(igra.Pid)));

    /// <summary>Everyday programs and the ones the user marked, by the raw process name or the shown one.</summary>
    private bool NijeIgra(string proces)
    {
        if (JesteIgra(proces)) return false;
        if (Svakodnevan(proces)) return true;
        return NaSpisku(_nisuIgre(), proces);
    }

    /// <summary>The user marked it "Ovo je igra".</summary>
    private bool JesteIgra(string proces) => NaSpisku(_suIgre(), proces);

    /// <summary>One of the programs that are never a game unless the user says so (browsers, players, chat).</summary>
    public static bool Svakodnevan(string proces) => Svakodnevni.Contains(proces);

    /// <summary>A name on one of the user's lists, compared with the raw process name and with the shown one.</summary>
    public static bool NaSpisku(IEnumerable<string> spisak, string proces)
    {
        var ime = Vm.IgraVm.LepoIme(proces);
        return spisak.Any(n => n.Equals(proces, StringComparison.OrdinalIgnoreCase) ||
                               n.Equals(ime, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A program covers the screen in front (a game, most likely): frames must be arriving then.</summary>
    public static bool PrednjiPrekoCelogEkrana() => Prednji() is { } pid && pid != Environment.ProcessId && CeoEkran(pid);

    public static string? EkranPrednjeIgre(int pid)
    {
        var prozor = GetForegroundWindow();
        if (prozor == IntPtr.Zero || GetWindowThreadProcessId(prozor, out uint vlasnik) == 0 || vlasnik != pid)
            return null;
        return System.Windows.Forms.Screen.FromHandle(prozor).DeviceName;
    }

    private static int? Prednji()
    {
        try
        {
            var prozor = GetForegroundWindow();
            if (prozor == IntPtr.Zero) return null;
            GetWindowThreadProcessId(prozor, out uint pid);
            return pid == 0 ? null : (int)pid;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// True when the program's front window covers the whole monitor it is on (borderless or exclusive full screen).
    /// A **maximized** window is not full screen, although on a monitor without a taskbar its rectangle covers the
    /// whole monitor - which is why a maximized browser used to count as a game.
    /// </summary>
    private static bool CeoEkran(int pid)
    {
        try
        {
            var prozor = GetForegroundWindow();
            GetWindowThreadProcessId(prozor, out uint vlasnik);
            if (vlasnik != pid || !GetWindowRect(prozor, out var okvir)) return false;

            var monitor = MonitorFromWindow(prozor, 2 /* MONITOR_DEFAULTTONEAREST */);
            var info = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info)) return false;

            return Pokriva(okvir.Left, okvir.Top, okvir.Right, okvir.Bottom,
                info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom,
                maksimizovan: IsZoomed(prozor));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// The rule without Windows, for a test: the window covers the whole monitor and is not merely maximized.
    /// </summary>
    public static bool Pokriva(int levo, int gore, int desno, int dole,
        int monitorLevo, int monitorGore, int monitorDesno, int monitorDole, bool maksimizovan) =>
        !maksimizovan &&
        levo <= monitorLevo && gore <= monitorGore && desno >= monitorDesno && dole >= monitorDole;

    [StructLayout(LayoutKind.Sequential)]
    private struct Pravougaonik { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int cbSize;
        public Pravougaonik rcMonitor;
        public Pravougaonik rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr prozor, out uint pid);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsZoomed(IntPtr prozor);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetWindowRect(IntPtr prozor, out Pravougaonik okvir);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr prozor, uint zastavice);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
