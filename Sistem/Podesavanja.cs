using System.IO;
using System.Text.Json;

namespace Takt.Sistem;

/// <summary>What the user chose. Kept in %APPDATA%\BronxSoft Takt\podesavanja.json.</summary>
public sealed class Podesavanja
{
    /// <summary>Seconds between two readings. 1, 2 or 5.</summary>
    public int Osvezavanje { get; set; } = 1;

    /// <summary>Write one row per minute to the database.</summary>
    public bool Istorija { get; set; } = true;

    /// <summary>How many days of history to keep. 1, 7, 30 or 90.</summary>
    public int IstorijaDana { get; set; } = 7;

    /// <summary>Show made-up readings instead of the real hardware. Used when there is no driver and for screenshots.</summary>
    public bool ProbniPodaci { get; set; }

    public string Faza { get; set; } = "alfa";

    /// <summary>The quantity the drive strip measures: one of <see cref="Vm.KanalVm.VrsteDiskova"/>.</summary>
    public string DiskMetar { get; set; } = "Temperatura";

    /// <summary>The Scene opens by itself when a game starts, and closes when the game stops drawing.</summary>
    public bool ScenaSaIgre { get; set; }

    /// <summary>Programs the user marked "Nije igra" in the session list: never a game, never a session.</summary>
    public List<string> NisuIgre { get; set; } = [];

    /// <summary>Programs the user marked "Ovo je igra": a game also in a window (WinUAE, StarCraft…).</summary>
    public List<string> SuIgre { get; set; } = [];

    /// <summary>Price of one kWh in the selected currency, taxes in; null means no estimate.</summary>
    public double? CenaKwh { get; set; } = 12;
    public string ValutaKwh { get; set; } = "RSD";

    public static string? KodValute(string? vrednost)
    {
        var kod = vrednost?.Trim().ToUpperInvariant();
        return kod is { Length: 3 } && kod.All(c => c is >= 'A' and <= 'Z') ? kod : null;
    }

    public bool PromeniValutu(string? vrednost)
    {
        if (KodValute(vrednost) is not { } kod) return false;
        if (kod != ValutaKwh)
        {
            ValutaKwh = kod;
            CenaKwh = null; // A price in the previous currency must not be silently relabelled.
        }
        return true;
    }

    /// <summary>"sr" (Serbian) or "en" (English). Takes effect at the next start, like the driver.</summary>
    public string Jezik { get; set; } = Tekst.Srpski;

    /// <summary>Channels the user muted (M) on the console, by <c>KanalVm.Kljuc</c>: those of the profile in use.</summary>
    public List<string> Utisani { get; set; } = [];

    /// <summary>
    /// Console profiles (14. 12. 2026), like scenes on a mixing desk: "Rad" and "Igranje", each with its own muted
    /// channels and its own channel in solo. <see cref="Utisani"/> is always the profile in use; the others wait here.
    /// </summary>
    public string Profil { get; set; } = "Rad";

    public Dictionary<string, List<string>> ProfiliUtisani { get; set; } = [];
    public Dictionary<string, string> ProfiliSolo { get; set; } = [];

    /// <summary>The console takes the "Igranje" profile while a game runs, and goes back after it.</summary>
    public bool ProfilSaIgre { get; set; }

    // Where the window was: in DIPs, as WPF measures it. Zeroes mean "first run, use the built-in size".
    public double ProzorLevo { get; set; }
    public double ProzorGore { get; set; }
    public double ProzorSirina { get; set; }
    public double ProzorVisina { get; set; }

    /// <summary>"Normal" or "Maximized"; a window is never restored minimized.</summary>
    public string ProzorStanje { get; set; } = "Normal";

    /// <summary>
    /// The monitor the window was on when it was last saved ("\\.\DISPLAY2"). Needed apart from the rectangle: a
    /// window maximized on the second monitor (dragged to its top edge, Win+Shift+→) keeps the restored rectangle of
    /// the first one, and was maximized back on the main monitor at the next start (2. 12. 2026).
    /// </summary>
    public string ProzorEkran { get; set; } = "";

    /// <summary>Where the window opens: "" = where it was last time, "glavni" = the main monitor, or a monitor's name.</summary>
    public string ProzorNaEkranu { get; set; } = "";

    /// <summary>Where the Scene goes: "" = the other monitor than the window's, "isti" = the window's, or a monitor's name.</summary>
    public string ScenaNaEkranu { get; set; } = "";

    /// <summary>X hides the program to the tray instead of closing it. Off = X really closes it.</summary>
    public bool ZatvoriUTraku { get; set; } = true;

    /// <summary>
    /// The icon by the clock shows the processor's own temperature as a number (Tctl/Tdie on a Ryzen, the package
    /// on an Intel), not every core (user, 14. 12. 2026, after Core Temp). Off = the plain Takt icon.
    /// </summary>
    public bool TemperaturaUTraci { get; set; } = true;

    /// <summary>Start with Windows, in the tray, with no window.</summary>
    public bool PokreniSaWindowsom { get; set; }

    /// <summary>
    /// Draw the window through the graphics card (WPF's usual way). Off by default since 2. 12. 2026: drawn by the
    /// processor the window holds about 130 MB less (private 209 → 71 MB, measured), for the same processor time
    /// (0,18 % → 0,20 %) - the graphics driver's own buffers were most of the program's memory.
    /// </summary>
    public bool CrtanjeGrafickom { get; set; }

    // Defaults keep existing installations unchanged. Compatibility overrides, but does not erase, the choices.
    public bool RezimKompatibilnosti { get; set; }
    public bool MeriGrafiku { get; set; } = true;
    public bool MeriFps { get; set; } = true;
    [System.Text.Json.Serialization.JsonIgnore] public bool KoristiGpuSenzore => !RezimKompatibilnosti && MeriGrafiku;
    [System.Text.Json.Serialization.JsonIgnore] public bool KoristiFps => !RezimKompatibilnosti && MeriFps;
    [System.Text.Json.Serialization.JsonIgnore] public bool KoristiGpuCrtanje => !RezimKompatibilnosti && CrtanjeGrafickom;

    [System.Text.Json.Serialization.JsonIgnore] public string Dijagnostika => $"kompatibilnost={RezimKompatibilnosti}, GPU senzori={KoristiGpuSenzore}, FPS ETW={KoristiFps}, GPU crtanje={KoristiGpuCrtanje}";

    /// <summary>The Scene (large console over the whole second screen) was on: it comes back on at the next start.</summary>
    public bool Scena { get; set; }

    /// <summary>True once the "still running in the tray" balloon has been shown.</summary>
    public bool ObjasnjenoUTraci { get; set; }

    /// <summary>
    /// When the user last asked to delete the history (UTC ticks). The service reads the user's settings but
    /// cannot be written to by the window, so "Obriši istoriju" leaves this mark and the service acts on it.
    /// </summary>
    public long ObrisiIstorijuZahtev { get; set; }

    public static Podesavanja Ucitaj() => Ucitaj(Putanje.Podesavanja);

    /// <summary>
    /// Reads the settings from a given file. The service uses this for the user's file: it only reads it, and
    /// every value goes through <see cref="Ispravno"/>, so a hand-edited or hostile file cannot push it anywhere.
    /// </summary>
    public static Podesavanja Ucitaj(string fajl)
    {
        try
        {
            if (File.Exists(fajl))
            {
                var procitano = JsonSerializer.Deserialize<Podesavanja>(File.ReadAllText(fajl));
                if (procitano is not null) return procitano.Ispravno();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Čitanje podešavanja", ex);
        }
        return new Podesavanja();
    }

    public void Sacuvaj()
    {
        try
        {
            Directory.CreateDirectory(Putanje.Podaci);
            File.WriteAllText(Putanje.Podesavanja,
                JsonSerializer.Serialize(Ispravno(), new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Upis podešavanja", ex);
        }
    }

    /// <summary>
    /// A separate copy for one run. A screenshot or <c>--probno</c> run changes its copy (fake data, no history)
    /// and the user's saved choices stay as they were, even if "Sačuvaj" is pressed during that run.
    /// </summary>
    public Podesavanja Kopija()
    {
        var kopija = (Podesavanja)MemberwiseClone();
        kopija.Utisani = [.. Utisani];
        kopija.ProfiliUtisani = ProfiliUtisani.ToDictionary(p => p.Key, p => p.Value.ToList());
        kopija.ProfiliSolo = new Dictionary<string, string>(ProfiliSolo);
        kopija.NisuIgre = [.. NisuIgre];
        kopija.SuIgre = [.. SuIgre];
        return kopija;
    }

    /// <summary>Refuses values the program cannot work with (a hand-edited file must not break it).</summary>
    public Podesavanja Ispravno()
    {
        if (Osvezavanje is not (1 or 2 or 5)) Osvezavanje = 1;
        if (IstorijaDana is not (1 or 7 or 30 or 90)) IstorijaDana = 7;
        if (Jezik is not (Tekst.Srpski or Tekst.Engleski)) Jezik = Tekst.Srpski;
        if (!Vm.KanalVm.VrsteDiskova.Contains(DiskMetar)) DiskMetar = "Temperatura";
        Utisani ??= [];
        ProfiliUtisani ??= [];
        ProfiliSolo ??= [];
        if (Profil is not ("Rad" or "Igranje")) Profil = "Rad";
        NisuIgre ??= [];
        SuIgre ??= [];
        if (KodValute(ValutaKwh) is { } valuta) ValutaKwh = valuta;
        else { ValutaKwh = "RSD"; CenaKwh = null; }
        if (CenaKwh is double cena && (!double.IsFinite(cena) || cena < 0 || cena > 1_000_000)) CenaKwh = null;
        return this;
    }
}
