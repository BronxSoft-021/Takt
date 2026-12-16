using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>
/// The window's brain: owns the source of readings, builds the console (one channel per part of the computer)
/// and keeps the status line. The right side shows the solo channel or the settings.
/// </summary>
public sealed class ProzorVm : ObservableObject, IDisposable
{
    private readonly Dispatcher _dispatcher;

    /// <summary>What this run works with. Same object as <see cref="Podesavanja"/>, or a copy in a probe run.</summary>
    private readonly Sistem.Podesavanja _rad;
    private readonly bool _meriGrafiku;
    private readonly bool _meriFps;

    private Nadzor? _nadzor;
    private PomocnikKlijent? _pomocnik;
    private MeracKadrova? _kadrovi;
    private DispatcherTimer? _trazenje;
    private object? _prikaz;
    private KanalVm? _kanal;
    private string _stanje = "";
    private string _vrstaStanja = "ceka";
    private string? _upozorenje;
    private string _vreme = Format.Nema;
    private bool _disposed;
    private bool _trazimPomocnika;

    public ProzorVm(Dispatcher dispatcher, bool probno)
    {
        _dispatcher = dispatcher;

        Podesavanja = Sistem.Podesavanja.Ucitaj();
        _meriGrafiku = Podesavanja.KoristiGpuSenzore;
        _meriFps = Podesavanja.KoristiFps;
        Sesija = _meriGrafiku ? new SnimacSesije() : new SnimacSesije { MeriPozadinu = _ => "" };
        _rad = Podesavanja;
        if (probno)
        {
            // Test and screenshot runs must not touch the real history, nor the saved settings.
            _rad = Podesavanja.Kopija();
            _rad.ProbniPodaci = true;
            _rad.Istorija = false;
            // ... and the made-up game must not open the Scene by itself: every screenshot came out as the Scene
            // when the user had "Prelazi u Scenu kad igra počne" on (found 30. 11. 2026).
            _rad.ScenaSaIgre = false;
            // Probe disks have temperatures only: another choice left the disk strip saying "nema tog merenja".
            _rad.DiskMetar = KanalVm.VrsteDiskova[0];
        }

        _birac = new BiracIgre(() => Podesavanja.NisuIgre, () => Podesavanja.SuIgre);
        IzvestajSesije.CenaKwh = Podesavanja.CenaKwh;
        IzvestajSesije.ValutaKwh = Podesavanja.ValutaKwh;
        // A new range is read at once, not at the next reading.
        Istorija.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IstorijaGrafika.Raspon)) OsveziIstoriju();
        };
        Igre = new IgreVm((ime, jeste) => OznaciIgru(ime, jeste), SkiniSaSpiska);
        PodesavanjaVm = new PodesavanjaVm(Podesavanja, ObrisiIstoriju, PromeniOsvezavanje, PromeniDiskMetar) { Igre = Igre };
        Stanje = Tekst.T("Učitavam senzore…");
    }

    /// <summary>The user's saved choices, as the settings screen shows and saves them.</summary>
    public Sistem.Podesavanja Podesavanja { get; }

    public PodesavanjaVm PodesavanjaVm { get; }

    /// <summary>The game on screen (frames per second from the service), for the Scene's top third.</summary>
    public IgraVm Igra { get; } = new();

    private readonly BiracIgre _birac;

    /// <summary>Records game sessions on its own and saves a report when a game ends.</summary>
    public SnimacSesije Sesija { get; }

    private int _probniKadar;

    /// <summary>A made-up game for probe data: about 60 FPS with a slow wave and a stutter now and then.</summary>
    private Protokol.Igra ProbnaIgra(DateTime vreme)
    {
        int t = _probniKadar++;
        double fps = 58 + 8 * Math.Sin(t / 20.0);
        bool zastoj = t % 37 == 0;
        double najduzi = zastoj ? 74 : 1000 / fps + 3 * Math.Abs(Math.Sin(t / 3.0));
        return new Protokol.Igra(0, Tekst.T("Probna igra"), null, Math.Round(fps), 1000 / fps, najduzi,
            Math.Round(fps * 0.72), zastoj ? 1 : 0);
    }

    /// <summary>
    /// A made-up 70-minute session for probe runs: steady at first, then the VRAM fills after 45 minutes and the
    /// stutters begin - the story the curve is there to tell. Public for a test.
    /// </summary>
    public static IzvestajSesije ProbnaSesija(DateTime pocetak, string ime = "Probna igra", double brzina = 1, string? oznaka = null)
    {
        var kriva = new SakupljacKrive();
        double zbir = 0, low = double.MaxValue;
        int zastoji = 0, sekundi = 70 * 60;
        for (int s = 0; s < sekundi; s += 2)
        {
            if (s is > 1500 and < 1560) continue;                    // an Alt+Tab: a gap in the curve
            bool pun = s > 45 * 60;
            double fps = (72 + 6 * Math.Sin(s / 90.0) - (pun ? 9 : 0) - (s % 600 < 20 ? 14 : 0)) * brzina;
            int z = pun && s % 14 == 0 ? 1 : 0;
            double l = fps * (pun ? 0.45 : 0.78);
            zbir += fps;
            low = Math.Min(low, l);
            zastoji += z;
            kriva.Dodaj(s, fps, l, 58 + 9 * (1 - Math.Exp(-s / 900.0)) + Math.Sin(s / 50.0), 66 + 4 * Math.Sin(s / 300.0),
                pun ? 96 + s % 3 : 70 + s / 120.0, z);
        }

        int citanih = sekundi / 2;
        var uzroci = new UzrociZastoja(zastoji, citanih, (int)(zastoji * 0.82), 760, 2, 140, (int)(zastoji * 0.12), 90,
            0, 0, 0, 0, 97.4, 38.5);
        return new IzvestajSesije(ime, pocetak, sekundi, zbir / (sekundi / 2.0), 31, zastoji,
            73.5, pocetak.AddMinutes(52), 68.2, pocetak.AddMinutes(61), 84, 25 * 60, Tekst.P("jezgro {0}", 3), 88, 0,
            420, 180, "AMD Adrenalin 26.11.2", kriva.Gotova(), "Viber 1,0 GB VRAM · Edge 920 MB VRAM",
            uzroci, oznaka);
    }

    /// <summary>
    /// "Izveštaj o računaru" (14. 12. 2026): one text file a friend can send back - the program, Windows, the
    /// monitoring state, every sensor with its value, lowest and highest, and the end of the log. Nothing personal:
    /// the user name and the computer's name are replaced wherever they appear (paths in the log).
    /// </summary>
    public string IzvestajORacunaru()
    {
        var sb = new System.Text.StringBuilder();
        void Red(string tekst = "") => sb.AppendLine(tekst);

        Red("BronxSoft Takt · " + Tekst.T("izveštaj o računaru"));
        Red(new string('=', 60));
        Red($"Takt:        {Izmene.Trenutna.Broj}");
        Red($"Windows:     {Environment.OSVersion.VersionString} ({(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")})");
        Red($".NET:        {Environment.Version}");
        Red($"{Tekst.T("Procesor")}:    {ImeProcesora()}");
        Red($"{Tekst.T("Jezik")}:       {(Tekst.JeEngleski ? "English" : "Srpski")}");
        Red($"{Tekst.T("Izvor")}:       {_nadzor?.Izvor.Naziv ?? "-"} ({_nadzor?.Izvor.Senzori.Count ?? 0} {Tekst.T("senzora")})");
        Red($"{Tekst.T("Stanje")}:      {Stanje}");
        Red($"PawnIO:      {PawnIo.Stanje}");
        Red($"{Tekst.T("Prava")}:       {Admin.Stanje}");
        Red($"FPS:         {KadroviTekst} · {KadroviOpis}");
        Red($"{Tekst.T("Probni podaci")}: {(_rad.ProbniPodaci ? Tekst.T("da") : Tekst.T("ne"))}");
        Red();

        Red(Tekst.T("SENZORI") + "  (" + Tekst.T("grupa | uređaj | ime | sada | najmanje | najviše | ključ") + ")");
        Red(new string('-', 60));
        if (_nadzor is { } nadzor)
        {
            var (snimak, najmanje, najvise) = nadzor.Stanje();
            var senzori = nadzor.Izvor.Senzori;
            string V(double?[]? niz, int i, Jedinica j) =>
                niz is not null && i < niz.Length && niz[i] is { } v ? Format.Vrednost(v, j) : "-";
            for (int i = 0; i < senzori.Count; i++)
            {
                var s = senzori[i];
                Red($"{s.Grupa} | {s.Uredjaj} | {s.Ime} | {V(snimak?.Vrednosti, i, s.Jedinica)} | {V(najmanje, i, s.Jedinica)} | {V(najvise, i, s.Jedinica)} | {s.Kljuc.Tekst}");
            }
        }
        Red();

        Red(Tekst.T("PULT"));
        Red(new string('-', 60));
        foreach (var k in Kanali)
            Red($"{k.Naslov}: {k.Uredjaj}" + (k.Prazan ? "  (" + Tekst.T("prazan") + ")" : ""));
        Red();

        Red(Tekst.T("DNEVNIK (poslednjih 80 redova)"));
        Red(new string('-', 60));
        try
        {
            if (File.Exists(Putanje.Greske))
            {
                using var tok = new FileStream(Putanje.Greske, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var citac = new StreamReader(tok);
                var redovi = citac.ReadToEnd().Split('\n');
                foreach (var r in redovi.TakeLast(80)) Red(r.TrimEnd('\r'));
            }
        }
        catch (Exception ex)
        {
            Red(ex.Message);
        }

        return Bezlicno(sb.ToString());
    }

    /// <summary>The person's user name, profile folder and computer name out of a text that leaves the computer. Public for a test.</summary>
    public static string Bezlicno(string tekst)
    {
        var profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (profil.Length > 3) tekst = tekst.Replace(profil, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        foreach (var ime in new[] { Environment.UserName, Environment.MachineName }.Where(i => i.Length >= 3))
            tekst = System.Text.RegularExpressions.Regex.Replace(tekst, System.Text.RegularExpressions.Regex.Escape(ime), "<…>",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return tekst;
    }

    private static string ImeProcesora()
    {
        try
        {
            using var kljuc = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return (kljuc?.GetValue("ProcessorNameString") as string)?.Trim() ?? "-";
        }
        catch
        {
            return "-";
        }
    }

    /// <summary>The master strip at the right end of the console; null when the parts give no power or heat.</summary>
    private MasterKanal? _master;

    private ReprodukcijaVm? _reprodukcija;
    private System.Windows.Threading.DispatcherTimer? _tajmerReprodukcije;

    /// <summary>A recorded session played on the console; null while the console shows the live readings.</summary>
    public ReprodukcijaVm? Reprodukcija
    {
        get => _reprodukcija;
        private set
        {
            if (!SetProperty(ref _reprodukcija, value)) return;
            OnPropertyChanged(nameof(Reprodukuje));
        }
    }

    public bool Reprodukuje => _reprodukcija is not null;

    /// <summary>
    /// "Pusti na pultu" from a session's report: the console shows that game second by second. Not while a game
    /// is being recorded - the recorder reads the console, and it would record the playback.
    /// </summary>
    public string? Pusti(IzvestajSesije izvestaj, string fajl)
    {
        if (Sesija.Snima) return Tekst.T("Dok se igra snima, reprodukcija čeka da se igra završi.");
        if (!File.Exists(fajl)) return Tekst.T("Za ovu sesiju nema snimka sekundu po sekundu.");

        ZapisSesije zapis;
        try
        {
            zapis = ZapisSesije.Ucitaj(fajl);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Čitanje snimka sesije", ex);
            return Tekst.T("Snimak sesije ne može da se pročita. Detalji su u dnevniku.");
        }

        Reprodukcija = new ReprodukcijaVm(zapis);
        Scena = false;
        var nazad = _prePodesavanja ?? Kanali.FirstOrDefault(k => !k.Prazan) ?? Kanali.FirstOrDefault();
        if (nazad is not null) Kanal = nazad;
        _tajmerReprodukcije ??= new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(250),
            System.Windows.Threading.DispatcherPriority.Normal, (_, _) =>
            {
                if (Reprodukcija is not { } r) return;
                r.Napred(0.25);
                Osvezi();
            }, _dispatcher);
        _tajmerReprodukcije.Start();
        Osvezi();
        return null;
    }

    /// <summary>Back to the live readings.</summary>
    public void ZavrsiReprodukciju()
    {
        if (Reprodukcija is null) return;
        _tajmerReprodukcije?.Stop();
        Reprodukcija = null;
        Igra.Postavi(null);
        Osvezi();
    }

    /// <summary>
    /// One step of the playback: the recording on the console and on the Game channel. The live side still
    /// watches for a game: one that starts ends the playback, so the recorder gets the real console back.
    /// </summary>
    private void OsveziReprodukciju(ReprodukcijaVm r)
    {
        var crtaju = !_meriFps ? null : _pomocnik is { } izvor ? izvor.Igre
            : _kadrovi is { } kadrovi ? kadrovi.Stanje().ToArray()
            : null;
        if (crtaju is not null && _birac.Izaberi(crtaju) is not null)
        {
            ZavrsiReprodukciju();
            return;
        }

        var (snimak, najmanje, najvise) = r.Stanje(_nadzor!.Izvor.Senzori);
        if (_master is { } master) (snimak, najmanje, najvise) = master.Dopuni(snimak, najmanje, najvise);
        Vreme = snimak.Vreme.ToString("HH:mm:ss");
        var sada = DateTime.Now;
        bool tabela = sada - _poslednjaTabela >= TabelaNa;
        if (tabela) _poslednjaTabela = sada;
        foreach (var kanal in Kanali)
            kanal.Osvezi(snimak, najmanje, najvise, sada, tabela && ReferenceEquals(kanal, Kanal));
        Igra.Postavi(r.Kadrovi());
    }

    /// <summary>
    /// A made-up second-by-second recording for a probe session: every sensor of the console around its value
    /// now, with slow waves, and the frames of <see cref="ProbnaSesija"/> (VRAM full and stalls after 45 minutes).
    /// </summary>
    private ZapisSesije? ProbniZapis(IzvestajSesije sesija)
    {
        if (_nadzor is null || _nadzor.Stanje().Snimak is not { } sada) return null;
        var senzori = _nadzor.Izvor.Senzori;
        var sakupljac = new SakupljacZapisa();
        for (int s = 0; s < sesija.TrajanjeSekundi; s += 2)
        {
            bool pun = s > 45 * 60;
            double fps = 72 + 6 * Math.Sin(s / 90.0) - (pun ? 9 : 0) - (s % 600 < 20 ? 14 : 0);
            var vrednosti = new double?[senzori.Count];
            for (int i = 0; i < senzori.Count; i++)
                if (sada.Ovo(i) is { } v)
                    vrednosti[i] = senzori[i].Jedinica == Jedinica.Procenat
                        ? Math.Clamp(v * (1 + 0.15 * Math.Sin(s / 60.0 + i)) + (pun && senzori[i].Ime.Contains("VRAM") ? 30 : 0), 0, 100)
                        : v * (1 + 0.06 * Math.Sin(s / 120.0 + i) + (pun ? 0.04 : 0));
            sakupljac.Dodaj(s, fps, fps * (pun ? 0.45 : 0.78), pun && s % 14 == 0 ? 1 : 0, 1000 / fps * (pun ? 2.2 : 1.3),
                new Snimak(sesija.Pocetak.AddSeconds(s), vrednosti), senzori);
        }
        return sakupljac.Gotov(sesija.Pocetak, sesija.Igra);
    }

    /// <summary>The list of past sessions, opened from the header in place of the solo panel.</summary>
    public void PrikaziSesije()
    {
        if (Prikaz is SesijeVm)
        {
            // The same button closes the list: back to the channel that was in solo.
            var nazad = _prePodesavanja ?? Kanali.FirstOrDefault(k => !k.Prazan) ?? Kanali.FirstOrDefault();
            if (nazad is not null) Kanal = nazad;
            else Prikaz = null;
            return;
        }

        _prePodesavanja = _kanal ?? _prePodesavanja;
        Kanal = null;
        // Probe runs (and the screenshots, which go to the public README) show only made-up sessions with a curve:
        // the person's own games stay out of them.
        if (!_rad.ProbniPodaci)
        {
            Prikaz = new SesijeVm(Sesija.Ucitaj(), NijeIgra, Sesija, Pusti);
            return;
        }

        // Probe sessions live in a folder of their own under %TEMP%, made fresh each time, with a made-up recording
        // each: playback, the CSV and labels can be tried (and pictured) without touching the person's sessions.
        var danas = DateTime.Today;
        IzvestajSesije[] probne =
        [
            ProbnaSesija(danas.AddHours(20), Tekst.T("Probna igra")),
            ProbnaSesija(danas.AddDays(-2).AddHours(21), Tekst.T("Probna igra"), 0.92, Tekst.T("FSR uključen")),
            ProbnaSesija(danas.AddDays(-4).AddHours(19), Tekst.T("Druga igra"), 1.3),
            ProbnaSesija(danas.AddDays(-9).AddHours(20), Tekst.T("Probna igra"), 1.05),
            ProbnaSesija(danas.AddDays(-11).AddHours(18), Tekst.T("Treća igra"), 0.8),
        ];
        var folder = Path.Combine(Path.GetTempPath(), "BronxSoft Takt probno", "sesije");
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (IOException) { }
        var probni = new SnimacSesije(folder);
        foreach (var s in probne) probni.Upisi(s, ProbniZapis(s));
        Prikaz = new SesijeVm(probni.Ucitaj(), NijeIgra, probni, Pusti);
    }

    /// <summary>
    /// "Nije igra" from the session list: the program never counts as a game again (no session, no Scene). Only
    /// that list is written to the settings file, like <see cref="Scena"/> - unsaved choices on the settings
    /// screen do not go with it. With <paramref name="obrisiSesije"/> its sessions go to the Recycle Bin.
    /// Returns the sessions that are left.
    /// </summary>
    public IReadOnlyList<IzvestajSesije> NijeIgra(string igra, bool obrisiSesije)
    {
        OznaciIgru(igra, false);
        if (obrisiSesije) Sesija.Obrisi(igra);
        return Sesija.Ucitaj();
    }

    /// <summary>The "Igre" part of the settings: programs drawing now and the user's two lists.</summary>
    public IgreVm Igre { get; }

    /// <summary>The solo chart's range: live, or an hour, a day, a week from the history (30. 11. 2026).</summary>
    public IstorijaGrafika Istorija { get; } = new();

    /// <summary>The history the solo chart reads: the service's when the service reads the sensors, else our own.</summary>
    private string BazaIstorije => _pomocnik is { JeUsluga: true } ? PodaciUsluge.Baza : Putanje.Baza;

    private void OsveziIstoriju() =>
        Istorija.Osvezi(Kanal?.Detalj.Izabran?.Senzor.Kljuc.Tekst, BazaIstorije, _rad.Istorija, _rad.IstorijaDana,
            posao => _dispatcher.BeginInvoke(posao));

    /// <summary>
    /// "Ovo je igra" (<paramref name="jeste"/> true) or "Nije igra": the name goes on one list and off the other.
    /// Only the two lists are written to the settings file, like <see cref="Scena"/> - unsaved choices on the
    /// settings screen do not go with them.
    /// </summary>
    public void OznaciIgru(string igra, bool jeste)
    {
        PromeniSpiskove(p =>
        {
            Skini(p.SuIgre, igra);
            Skini(p.NisuIgre, igra);
            (jeste ? p.SuIgre : p.NisuIgre).Add(igra);
        });
    }

    /// <summary>The × beside a name in the settings: off both lists, back to the usual rule (full screen).</summary>
    public void SkiniSaSpiska(string igra)
    {
        PromeniSpiskove(p =>
        {
            Skini(p.SuIgre, igra);
            Skini(p.NisuIgre, igra);
        });
    }

    private static void Skini(List<string> spisak, string ime) =>
        spisak.RemoveAll(n => n.Equals(ime, StringComparison.OrdinalIgnoreCase));

    private void PromeniSpiskove(Action<Sistem.Podesavanja> izmena)
    {
        izmena(Podesavanja);
        if (!ReferenceEquals(_rad, Podesavanja)) izmena(_rad);
        else
        {
            try
            {
                var naDisku = Sistem.Podesavanja.Ucitaj();
                izmena(naDisku);
                naDisku.Sacuvaj();
            }
            catch (Exception ex)
            {
                Dnevnik.Greska("Čuvanje spiska igara", ex);
            }
        }

        OsveziIgre();
    }

    /// <summary>The settings' list of programs drawing now: only while the settings are open.</summary>
    private void OsveziIgre()
    {
        if (Prikaz is not Takt.Vm.PodesavanjaVm) return;
        var crtaju = !_meriFps && !_rad.ProbniPodaci ? null : _pomocnik is { } izvor ? izvor.Igre
            : _kadrovi is { } kadrovi ? kadrovi.Stanje().ToArray()
            : _rad.ProbniPodaci ? [ProbnaIgra(DateTime.Now)] : null;
        Igre.Osvezi(crtaju, Igra.Aktivna ? Igra.Pid : null, Podesavanja.SuIgre, Podesavanja.NisuIgre);
    }

    /// <summary>
    /// What the disk strip measures (right click on it, or the settings): it changes at once - until 22. 11. 2026
    /// it waited for the next start. Only that value is written to the settings file, like the "Nije igra" list.
    /// During a game the strip keeps the game's drive; the choice shows when the game is over.
    /// </summary>
    public void PromeniDiskMetar(string metar)
    {
        if (!KanalVm.VrsteDiskova.Contains(metar)) return;

        bool promena = _rad.DiskMetar != metar;
        Podesavanja.DiskMetar = metar;
        _rad.DiskMetar = metar;
        if (ReferenceEquals(_rad, Podesavanja))
        {
            try
            {
                var naDisku = Sistem.Podesavanja.Ucitaj();
                naDisku.DiskMetar = metar;
                naDisku.Sacuvaj();
            }
            catch (Exception ex)
            {
                Dnevnik.Greska("Čuvanje merača diskova", ex);
            }
        }

        PodesavanjaVm.MetarPromenjen();
        if (promena && _diskIgre is null) ZameniDiskove(null);
    }

    /// <summary>The disk strip as it is now: the game's drive, or the group.</summary>
    public KanalVm? KanalDiskova => Kanali.FirstOrDefault(k => k.Kljuc == $"{Grupa.Diskovi}|");

    /// <summary>
    /// The Scene: the console large over the whole second screen, read from a distance while playing. Remembered
    /// (only that one value is written to the settings file, nothing else unsaved goes with it).
    /// </summary>
    public bool Scena
    {
        get => Podesavanja.Scena || EkranAutomatskeScene is not null;
        set
        {
            if (Scena == value) return;
            EkranAutomatskeScene = null;
            Podesavanja.Scena = value;
            OnPropertyChanged();

            if (ReferenceEquals(_rad, Podesavanja))
            {
                try
                {
                    var naDisku = Sistem.Podesavanja.Ucitaj();
                    naDisku.Scena = value;
                    naDisku.Sacuvaj();
                }
                catch (Exception ex)
                {
                    Dnevnik.Greska("Čuvanje Scene", ex);
                }
            }
        }
    }

    public ProzorPamet.Ekran? EkranAutomatskeScene { get; private set; }
    public event Action<int>? ZahtevZaAutomatskuScenu;

    public void OtvoriAutomatskuScenu(ProzorPamet.Ekran ekran)
    {
        if (Scena) return;
        EkranAutomatskeScene = ekran;
        OnPropertyChanged(nameof(Scena));
    }

    /// <summary>The Scene's strips: the console without the muted channels.</summary>
    public IEnumerable<KanalVm> KanaliScene => Kanali.Where(k => !k.Utisan);

    /// <summary>The console, left to right: CPU, GPU, RAM, disks, fans.</summary>
    public ObservableCollection<KanalVm> Kanali { get; } = [];

    /// <summary>What the right side shows: a <see cref="KanalVm"/> (solo) or <see cref="PodesavanjaVm"/>.</summary>
    public object? Prikaz
    {
        get => _prikaz;
        private set
        {
            if (!SetProperty(ref _prikaz, value)) return;
            OnPropertyChanged(nameof(NemaPrikaza));
            OnPropertyChanged(nameof(PodesavanjaOtvorena));
        }
    }

    /// <summary>True while the sensors are still opening: the window shows "Učitavam senzore…" instead of nothing.</summary>
    public bool NemaPrikaza => _prikaz is null;

    public bool PodesavanjaOtvorena => _prikaz is PodesavanjaVm;

    /// <summary>The channel in solo. Null while the settings are open.</summary>
    public KanalVm? Kanal
    {
        get => _kanal;
        set
        {
            if (_kanal == value) return;
            if (_kanal is not null) _kanal.Solo = false;
            _kanal = value;
            if (value is not null)
            {
                value.Solo = true;
                Prikaz = value;

                // The new channel's table may be two seconds old: show it now, not on the next turn.
                _poslednjaTabela = DateTime.MinValue;
                Osvezi();
            }
            OnPropertyChanged();
        }
    }

    public string Stanje
    {
        get => _stanje;
        private set => SetProperty(ref _stanje, value);
    }

    /// <summary>"pravo", "pomocnik", "probno", "nema" or "ceka": picks the colour of the dot in the header.</summary>
    public string VrstaStanja
    {
        get => _vrstaStanja;
        private set => SetProperty(ref _vrstaStanja, value);
    }

    public string? Upozorenje
    {
        get => _upozorenje;
        private set
        {
            if (!SetProperty(ref _upozorenje, value)) return;
            OnPropertyChanged(nameof(UpozorenjeVidljivo));
        }
    }

    public bool UpozorenjeVidljivo => !string.IsNullOrWhiteSpace(_upozorenje);

    public string Vreme
    {
        get => _vreme;
        private set => SetProperty(ref _vreme, value);
    }

    /// <summary>Seconds between readings in this run; the chart turns it into "pre 2 min".</summary>
    public int Perioda => _rad.Osvezavanje;

    /// <summary>The beat in the header: "♩ 1 s".</summary>
    public string Ritam => $"♩ {_rad.Osvezavanje} s";

    public string Verzija => Izmene.Trenutna.Oznaka;

    /// <summary>"What is new", over the window; the version in the status bar opens it (2. 12. 2026).</summary>
    public bool IzmeneOtvorene
    {
        get => _izmeneOtvorene;
        set => SetProperty(ref _izmeneOtvorene, value);
    }
    private bool _izmeneOtvorene;

    public IReadOnlyList<Unos> Istorijat => Izmene.Spisak;

    /// <summary>"Pomoć", over the window like "What is new"; the "?" in the header opens it (11. 12. 2026).</summary>
    public bool PomocOtvorena
    {
        get => _pomocOtvorena;
        set
        {
            if (!SetProperty(ref _pomocOtvorena, value)) return;
            if (value) PomocUpit = "";
        }
    }
    private bool _pomocOtvorena;
    private string _pomocUpit = "";

    /// <summary>What is typed in the help's search field (14. 12. 2026); empty shows the whole help.</summary>
    public string PomocUpit
    {
        get => _pomocUpit;
        set
        {
            if (!SetProperty(ref _pomocUpit, value ?? "")) return;
            OnPropertyChanged(nameof(PomocOdeljci));
            OnPropertyChanged(nameof(PomocNema));
        }
    }

    /// <summary>The help's sections that match the search.</summary>
    public IReadOnlyList<Pomoc.Odeljak> PomocOdeljci => Pomoc.Trazi(_pomocUpit);

    public bool PomocNema => PomocOdeljci.Count == 0;

    private string _prava = Admin.Stanje;

    /// <summary>
    /// Who is actually reading the sensors: the service, the helper, or this window raised to administrator.
    /// The footer used to say „običan korisnik“ while the header said „Potpuni nadzor · usluga“ - two panels,
    /// two truths. Now both come from one switch (<see cref="OpisStanja"/>).
    /// </summary>
    public string Prava
    {
        get => _prava;
        private set => SetProperty(ref _prava, value);
    }

    /// <summary>
    /// True when the PawnIO driver is installed. Without it the processor's temperature, clocks, power and
    /// voltage, the board's fans and the drives' SMART cannot be read at all - asking for administrator again
    /// would change nothing, so the window says "bez drajvera" instead of pretending.
    /// </summary>
    public bool Drajver => PawnIo.JeTu;

    public string DrajverStanje => PawnIo.JeTu ? "instaliran" : "nije instaliran";

    public bool DrajverFali => !PawnIo.JeTu;

    /// <summary>Opens pawnio.eu; the button in the empty channel and in the settings both come here.</summary>
    public void OtvoriDrajver()
    {
        if (PawnIo.Otvori()) return;
        Upozorenje = Tekst.P("Adresa nije otvorena. Ukucaj je u pregledač: {0}", PawnIo.Adresa);
    }

    public int BrojSenzora => _nadzor?.Senzori.Count ?? 0;

    // ---- "FPS radi" in the footer (2. 12. 2026) ----

    private string _kadroviTekst = "";
    private string _kadroviOpis = "";
    private bool _kadroviLose;
    private DateTime? _loseOd;
    private bool _javljeno;

    /// <summary>"FPS: radi", "FPS: merenje ne radi"…: whether frames arrive, so a dead counter shows at once.</summary>
    public string KadroviTekst
    {
        get => _kadroviTekst;
        private set => SetProperty(ref _kadroviTekst, value);
    }

    public string KadroviOpis
    {
        get => _kadroviOpis;
        private set => SetProperty(ref _kadroviOpis, value);
    }

    public bool KadroviLose
    {
        get => _kadroviLose;
        private set => SetProperty(ref _kadroviLose, value);
    }

    /// <summary>Raised once after a minute of unavailable ETW session/health status; the tray says it.</summary>
    public event Action<string>? KadroviNeRade;

    /// <summary>
    /// On every reading: the processor's own temperature for the icon by the clock (null when there is none, or the
    /// user turned it off) and the processor's name. The tray redraws only when the whole degree or colour changes.
    /// </summary>
    public event Action<SenzorVm?, string?>? TemperaturaZaTraku;

    /// <summary>
    /// The temperature of the whole processor, not of a core (user, 14. 12. 2026): Tctl/Tdie on a Ryzen, the package
    /// on an Intel; failing both, the processor strip's own thermometer. Null when nothing gives a number.
    /// </summary>
    public static SenzorVm? TemperaturaProcesora(KanalVm? procesor)
    {
        if (procesor is null) return null;
        var sve = procesor.Detalj.Senzori.Where(s => s.Senzor.Jedinica == Jedinica.Celzijus && s.Broj is not null).ToList();
        return sve.FirstOrDefault(s => Tekst.Isto(s.Ime, "Temperatura procesora"))
               ?? sve.FirstOrDefault(s => Tekst.Isto(s.Ime, "Temperatura paketa"))
               ?? procesor.Meraci.Select(m => m.Senzor)
                   .FirstOrDefault(s => s.Senzor.Jedinica == Jedinica.Celzijus && s.Broj is not null);
    }

    private void JaviTemperaturu()
    {
        if (TemperaturaZaTraku is not { } javi) return;
        var procesor = Kanali.FirstOrDefault(k => k.Kljuc.StartsWith($"{Grupa.Procesor}|", StringComparison.Ordinal) && !k.Prazan);
        javi(Podesavanja.TemperaturaUTraci ? TemperaturaProcesora(procesor) : null, procesor?.Uredjaj);
    }

    /// <summary>After this long without ETW events, show an idle/waiting state rather than an error.</summary>
    public const double TisinaSekundi = 20;

    /// <summary>
    /// The footer's verdict on frame counting. A live ETW session may be silent on a static screen,
    /// even with a visible or full-screen window. Silence alone cannot establish an ETW failure.
    /// </summary>
    public static (string Tekst, bool Lose, string Opis) OceniKadrove(bool probno, bool imaIzvor, bool salje,
        Protokol.StanjeKadrova? stanje)
    {
        if (probno) return (Tekst.T("FPS: probni"), false, Tekst.T("Probni podaci: igra je izmišljena."));
        if (!imaIzvor)
            return (Tekst.T("FPS se ne meri"), false,
                Tekst.T("Kadrove broji usluga (ili potpuni nadzor). Bez nje nema FPS-a, sesija ni Scene na početku igre."));
        if (!salje || stanje is null)
            return (Tekst.T("FPS: usluga ne javlja"), true,
                Tekst.T("Usluga ne šalje stanje kadrova. Igre se možda neće prepoznati; ponovo pokreni Takt ili računar."));
        if (!stanje.Radi)
            return (Tekst.T("FPS: merenje ne radi"), true,
                Tekst.T("Windowsovo merenje kadrova ne radi. Usluga pokušava da ga pokrene ponovo; dok ne uspe, igre se ne prepoznaju."));
        if (stanje.PreSekundi < 0 || stanje.PreSekundi > TisinaSekundi)
            return (Tekst.T("FPS: čeka događaje"), false,
                Tekst.T("ETW sesija radi, ali trenutno nema grafičkih događaja. To je normalno na mirnom ekranu i nije dokaz pada drajvera."));
        return (Tekst.T("FPS: radi"), false, Tekst.T("ETW sesija prima grafičke događaje. FPS je dostupan kada se prepoznaju kadrovi."));
    }

    private void ProveriKadrove(DateTime sada)
    {
        if (!_meriFps && !_rad.ProbniPodaci)
        {
            KadroviTekst = Tekst.T("FPS: isključeno u podešavanjima");
            KadroviOpis = Tekst.T("FPS, automatsko prepoznavanje igre i snimanje sesija su isključeni.");
            KadroviLose = false;
            return;
        }
        var stanje = _pomocnik?.Kadrovi ?? _kadrovi?.Zdravlje();
        bool imaIzvor = _pomocnik is not null || _kadrovi is not null;
        bool salje = _pomocnik?.SaljeIgre ?? _kadrovi is not null;
        var (tekst, lose, opis) = OceniKadrove(_rad.ProbniPodaci, imaIzvor, salje, stanje);
        KadroviTekst = tekst;
        KadroviOpis = opis;
        KadroviLose = lose;

        if (!lose)
        {
            if (_javljeno) Dnevnik.Upisi("Kadrovi: upozorenje više nije aktivno.");
            _loseOd = null;
            _javljeno = false;
            return;
        }

        _loseOd ??= sada;
        if (_javljeno || sada - _loseOd < TimeSpan.FromMinutes(1)) return;
        _javljeno = true;
        Dnevnik.Upisi($"Kadrovi: {tekst} - {opis}");
        KadroviNeRade?.Invoke(opis);
    }

    public string BrojSenzoraTekst => BrojSenzora switch
    {
        0 => Tekst.T("nema senzora"),
        var n => Tekst.Broj(n, "{0} senzor", "{0} senzora", "{0} senzora", "{0} sensor", "{0} sensors"),
    };

    private bool _pokrecem;
    private int _osvezavanjeCeka;

    /// <summary>
    /// Opens the sources off the UI thread: the driver, the helper's pipe and the database can each take a
    /// second, and the window must never show "Not responding" because of it. The window is already on screen
    /// when this runs and says "Učitavam senzore…". A helper the caller already reached is used as it is.
    /// </summary>
    public async Task PokreniAsync(PomocnikKlijent? gotovPomocnik = null)
    {
        if (_pokrecem) return;
        _pokrecem = true;

        try
        {
            Stanje = Tekst.T("Učitavam senzore…");
            VrstaStanja = "ceka";

            var (izvor, nadzor) = await Task.Run(() =>
            {
                IIzvorSenzora i = _rad.ProbniPodaci ? new LazniIzvor() : PraviIzvor(gotovPomocnik);

                // The service keeps the history itself (it reads even while the window is closed): the window
                // must not write the same rows a second time.
                var podesavanja = i is PomocnikKlijent { JeUsluga: true } ? _rad.Kopija() : _rad;
                if (!ReferenceEquals(podesavanja, _rad)) podesavanja.Istorija = false;

                return (i, new Nadzor(i, podesavanja));
            });

            if (_disposed)
            {
                nadzor.Dispose();
                return;
            }

            _nadzor = nadzor;

            // Everything there is to get: the driver, and administrator through the service, the helper or the
            // window itself. Empty strips then say "nema senzora" instead of asking for monitoring again.
            KanalVm.PotpunNadzor = PawnIo.JeTu && izvor.Pravi && (izvor is PomocnikKlijent || Admin.JeAdmin);
            _nadzor.NoviUzorak += _ => ZakaziOsvezavanje();
            _nadzor.Poruka += poruka => _dispatcher.BeginInvoke(new Action(() => Upozorenje = poruka));

            // Readings before the console is shown: the meters start with real numbers.
            if (!izvor.Pravi)
                for (int i = 0; i < 180; i++) _nadzor.UzmiJednom();
            else
                _nadzor.UzmiJednom();

            NapraviPult();
            Osvezi();
            _nadzor.Pokreni();
            PostaviStanje(izvor);
            OnPropertyChanged(nameof(PomocnikMoguc));
            OnPropertyChanged(nameof(BrojSenzora));
            OnPropertyChanged(nameof(BrojSenzoraTekst));

            // If the service was not up yet (it is installed but Windows starts it a moment after logon, and right
            // after an update), this window would read with its own rights until it was closed and opened again.
            // Keep asking every few seconds instead.
            PokreniTrazenje();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Pokretanje nadzora", ex);
            Upozorenje = Tekst.T("Program ne može da čita senzore: ") + ex.Message;
            Stanje = "Nema podataka";
            VrstaStanja = "nema";
        }
        finally
        {
            _pokrecem = false;
        }
    }

    /// <summary>At most one redraw waiting: a busy window must not queue a hundred updates.</summary>
    private void ZakaziOsvezavanje()
    {
        if (Interlocked.Exchange(ref _osvezavanjeCeka, 1) == 1) return;

        _dispatcher.BeginInvoke(new Action(() =>
        {
            Interlocked.Exchange(ref _osvezavanjeCeka, 0);
            Osvezi();
        }));
    }

    /// <summary>
    /// A helper already running as administrator gives everything; otherwise this account reads what it can.
    /// The helper is preferred even when the window itself is elevated, because then there is only one driver.
    /// </summary>
    private IIzvorSenzora PraviIzvor(PomocnikKlijent? gotov)
    {
        _pomocnik = gotov ?? PomocnikKlijent.Probaj();
        if (_pomocnik is not null) return _pomocnik;

        // Frames belong to the service or the helper - but when the window itself was started as administrator
        // and nobody else is running, it is the only one who may count them. Without this, exactly the most
        // privileged window would be the one without FPS.
        if (_meriFps && SamMeriKadrove(imaPomocnika: false, Admin.JeAdmin)) PokreniKadrove();

        return new SlozeniIzvor(new LhmIzvor(_meriGrafiku), new RamIzvor());
    }

    /// <summary>
    /// Who counts frames: the service/helper whenever there is one (one ETW session, one driver), otherwise this
    /// window - if it is elevated. Public for a test.
    /// </summary>
    public static bool SamMeriKadrove(bool imaPomocnika, bool admin) => !imaPomocnika && admin;

    private void PokreniKadrove()
    {
        if (_kadrovi is not null) return;

        _kadrovi = new MeracKadrova("prozor");
        _kadrovi.Pokreni();
        if (_kadrovi.Greska is { } greska)
            _dispatcher.BeginInvoke(new Action(() => Upozorenje = greska));
    }

    /// <summary>True while a button offering the helper makes sense: real data, not elevated, no helper yet.</summary>
    public bool PomocnikMoguc => !_rad.ProbniPodaci && _pomocnik is null && !Admin.JeAdmin && !_trazimPomocnika;

    /// <summary>Whether asking again makes sense: real data, nobody connected, no request already open. Public for a test.</summary>
    public static bool VrediTrazi(bool probno, bool imaPomocnika, bool trazi, bool disposed) =>
        !probno && !imaPomocnika && !trazi && !disposed;

    private void PokreniTrazenje()
    {
        if (!VrediTrazi(_rad.ProbniPodaci, _pomocnik is not null, _trazimPomocnika, _disposed)) return;

        _trazenje ??= new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background,
            (_, _) => TraziVeze(), _dispatcher);
        _trazenje.Start();
    }

    /// <summary>
    /// Asks the pipe every five seconds while this window reads with its own rights. The connect is a blocking
    /// call, so it runs off the drawing thread; when the service answers, the window moves onto it (one driver,
    /// full monitoring) without being restarted.
    /// </summary>
    private async void TraziVeze()
    {
        if (!VrediTrazi(_rad.ProbniPodaci, _pomocnik is not null, _trazimPomocnika || _pokrecem, _disposed))
        {
            _trazenje?.Stop();
            return;
        }

        PomocnikKlijent? klijent = null;
        for (int pokusaj = 0; pokusaj < 3 && klijent is null && !_disposed; pokusaj++)
            klijent = await Task.Run(() => PomocnikKlijent.Probaj(500));

        if (klijent is null || _disposed || _pomocnik is not null)
        {
            klijent?.Dispose();
            return;
        }

        _trazenje?.Stop();
        Upozorenje = null;
        await PonovoOtvoriAsync(klijent);
    }

    /// <summary>
    /// Asks for administrator rights. The Windows question is modal and can stay on screen for a while, so it
    /// is asked from a background thread and the window keeps drawing. Then the helper gets up to ten seconds
    /// to open the driver and answer on the pipe - loading the driver the first time can take that long.
    /// </summary>
    public async Task UkljuciPomocnikaAsync()
    {
        if (_trazimPomocnika) return;
        _trazimPomocnika = true;
        OnPropertyChanged(nameof(PomocnikMoguc));

        try
        {
            Upozorenje = Tekst.T("Tražim administratorska prava…");

            var (uspeh, poruka) = await Task.Run(() => Pomocnik.Pokreni(_meriGrafiku, _meriFps));
            Upozorenje = poruka;
            if (!uspeh) return;

            PomocnikKlijent? klijent = null;
            for (int pokusaj = 0; pokusaj < 20 && klijent is null && !_disposed; pokusaj++)
                klijent = await Task.Run(() => PomocnikKlijent.Probaj(500));

            if (_disposed)
            {
                klijent?.Dispose();
                return;
            }

            if (klijent is null)
            {
                Upozorenje = Tekst.T("Pomoćnik se nije javio. Razlog je u greske.log; program nastavlja bez njega.");
                return;
            }

            await PonovoOtvoriAsync(klijent);
        }
        finally
        {
            _trazimPomocnika = false;
            OnPropertyChanged(nameof(PomocnikMoguc));
        }
    }

    private async Task PonovoOtvoriAsync(PomocnikKlijent klijent)
    {
        var stari = _nadzor;
        string? soloKljuc = _kanal?.Kljuc;
        bool jePodesavanja = Prikaz is PodesavanjaVm;
        _nadzor = null;
        _pomocnik = null;
        Prikaz = null;
        Kanal = null;
        Kanali.Clear();
        Upozorenje = null;

        if (stari is not null) await Task.Run(() => stari.Dispose());

        // The helper brings its own frame counter (and the ETW session has one name): stop ours before it starts.
        _kadrovi?.Dispose();
        _kadrovi = null;

        await PokreniAsync(klijent);

        // The user stays where he was: in the settings, or in the same channel after the helper brought more sensors.
        if (jePodesavanja)
        {
            Kanal = null;
            PrikaziPodesavanja();
        }
        else if (soloKljuc is not null && Kanali.FirstOrDefault(k => k.Kljuc == soloKljuc) is { } isti)
        {
            Kanal = isti;
        }
    }

    private void NapraviPult()
    {
        if (_nadzor is null) return;

        var senzori = new List<SenzorVm>(_nadzor.Senzori.Count);
        for (int i = 0; i < _nadzor.Senzori.Count; i++)
            senzori.Add(new SenzorVm(_nadzor.Senzori[i], i, _nadzor.Istorija[i]));

        Kanali.Clear();
        _diskIgre = null;
        _bezIgreOd = null;
        _master = MasterKanal.Napravi(_nadzor.Senzori, _nadzor.Istorija.FirstOrDefault()?.Kapacitet ?? 600);
        foreach (var kanal in KanalVm.Napravi(senzori, _nadzor.Poslednji, _rad.DiskMetar).Append(_master?.Kanal).OfType<KanalVm>())
        {
            kanal.Utisan = Podesavanja.Utisani.Contains(kanal.Kljuc);
            Kanali.Add(kanal);
        }

        // Building the console must not pull the user out of the settings: the tray can open them before the
        // first reading, and then the pult would arrive a second later and replace them.
        if (Prikaz is not Takt.Vm.PodesavanjaVm)
            Kanal = Kanali.FirstOrDefault(k => !k.Prazan && !k.Utisan) ?? Kanali.FirstOrDefault();
        OnPropertyChanged(nameof(KanaliScene));
    }

    /// <summary>A console profile: the key kept in the settings and the name shown.</summary>
    public sealed record ProfilPulta(string Kljuc, string Naziv)
    {
        public override string ToString() => Naziv;
    }

    public static readonly ProfilPulta[] ProfiliPulta = [new("Rad", Tekst.T("Rad")), new("Igranje", Tekst.T("Igranje"))];

    public ProfilPulta[] OpcijeProfila => ProfiliPulta;

    /// <summary>The profile in use; choosing another puts its muted channels and its solo on the console.</summary>
    public ProfilPulta Profil
    {
        get => ProfiliPulta.FirstOrDefault(p => p.Kljuc == Podesavanja.Profil) ?? ProfiliPulta[0];
        set
        {
            if (value is null) return;
            _profilSam = false;
            PromeniProfil(value.Kljuc);
        }
    }

    /// <summary>The profile was taken by a game (<see cref="ProveriProfil"/>), and goes back when it ends.</summary>
    private bool _profilSam;
    private string _profilPreIgre = "Rad";
    private DateTime? _profilBezIgreOd;

    private void PromeniProfil(string novi)
    {
        if (novi == Podesavanja.Profil) return;

        var p = Podesavanja;
        p.ProfiliUtisani[p.Profil] = [.. p.Utisani];
        if (_kanal is not null) p.ProfiliSolo[p.Profil] = _kanal.Kljuc;

        p.Profil = novi;
        if (p.ProfiliUtisani.TryGetValue(novi, out var utisani)) p.Utisani = [.. utisani];
        foreach (var kanal in Kanali) kanal.Utisan = p.Utisani.Contains(kanal.Kljuc);

        if (Prikaz is null or KanalVm && p.ProfiliSolo.TryGetValue(novi, out var solo) &&
            Kanali.FirstOrDefault(k => k.Kljuc == solo) is { } soloKanal)
            Kanal = soloKanal;

        if (!ReferenceEquals(_rad, p))
        {
            _rad.Profil = p.Profil;
            _rad.Utisani = [.. p.Utisani];
            _rad.ProfiliUtisani = p.ProfiliUtisani.ToDictionary(x => x.Key, x => x.Value.ToList());
            _rad.ProfiliSolo = new Dictionary<string, string>(p.ProfiliSolo);
        }
        if (!_rad.ProbniPodaci || ReferenceEquals(_rad, p)) p.Sacuvaj();
        OnPropertyChanged(nameof(Profil));
        OnPropertyChanged(nameof(KanaliScene));
    }

    /// <summary>
    /// "Igranje" while a game runs, if the person asked for it: taken when the game starts, and the profile from
    /// before given back when it has been gone as long as the Scene waits. A profile chosen by hand meanwhile stays.
    /// </summary>
    private void ProveriProfil(DateTime sada)
    {
        if (!_rad.ProfilSaIgre) return;
        if (Igra.Aktivna)
        {
            _profilBezIgreOd = null;
            if (_profilSam || Podesavanja.Profil == "Igranje") return;
            _profilPreIgre = Podesavanja.Profil;
            PromeniProfil("Igranje");
            _profilSam = true;
            return;
        }

        if (!_profilSam) return;
        _profilBezIgreOd ??= sada;
        if (sada - _profilBezIgreOd < AutoScena.Strpljenje) return;
        _profilSam = false;
        _profilBezIgreOd = null;
        PromeniProfil(_profilPreIgre);
    }

    /// <summary>M on a strip: the channel folds into a narrow band, and the choice is remembered.</summary>
    public void Utisaj(KanalVm kanal)
    {
        kanal.Utisan = !kanal.Utisan;

        Podesavanja.Utisani.Remove(kanal.Kljuc);
        if (kanal.Utisan) Podesavanja.Utisani.Add(kanal.Kljuc);
        if (!ReferenceEquals(_rad, Podesavanja)) _rad.Utisani = [.. Podesavanja.Utisani];
        if (!_rad.ProbniPodaci || ReferenceEquals(_rad, Podesavanja)) Podesavanja.Sacuvaj();
        OnPropertyChanged(nameof(KanaliScene));
    }

    /// <summary>
    /// The header sentence, its colour kind, and the footer's word for who reads the sensors - one place, so the
    /// two panels cannot tell different stories. Full monitoring has two keys: administrator rights (by the
    /// window itself, or lent by the service/helper) and the PawnIO driver; each state names the one missing.
    /// </summary>
    /// <param name="pravi">False for the sample source: nothing here is a real reading.</param>
    /// <param name="usluga">The readings come from the installed service.</param>
    /// <param name="pomocnik">They come from the helper this window started (elevated for its lifetime only).</param>
    /// <param name="drajver">PawnIO is installed.</param>
    /// <param name="senzora">How many sensors this source gave.</param>
    /// <param name="admin">This window itself runs as administrator.</param>
    public static (string Stanje, string Vrsta, string Prava) OpisStanja(bool pravi, bool usluga, bool pomocnik,
        bool drajver, int senzora, bool admin)
    {
        if (!pravi) return (Tekst.T("Probni podaci"), "probno", Admin.Stanje);

        if (pomocnik)
        {
            string ko = usluga ? Tekst.T("usluga") : Tekst.T("pomoćnik");
            string nadzor = drajver ? $"{Tekst.T("Potpuni nadzor")} · {ko}" : $"{Tekst.T("Potpuni nadzor")} · {ko}, {Tekst.T("bez drajvera")}";
            return (nadzor, drajver ? "pomocnik" : "pravo", ko);
        }

        if (senzora == 0) return (Tekst.T("Nema podataka"), "nema", admin ? Tekst.T("administrator") : Admin.Stanje);

        if (!admin)
            return drajver
                ? (Tekst.T("Ograničen nadzor"), "pravo", Admin.Stanje)
                : ($"{Tekst.T("Ograničen nadzor")} · {Tekst.T("bez drajvera")}", "pravo", Admin.Stanje);

        return drajver
            ? ($"{Tekst.T("Potpuni nadzor")} · {Tekst.T("administrator")}", "pomocnik", Tekst.T("administrator"))
            : ($"{Tekst.T("Ograničen nadzor")} · {Tekst.T("bez drajvera")}", "pravo", Tekst.T("administrator"));
    }

    private void PostaviStanje(IIzvorSenzora izvor)
    {
        // Full monitoring has two keys, not one: administrator rights and the PawnIO driver. Only both together
        // give everything, so each state names the one that is missing instead of offering "potpuni nadzor".
        var (stanje, vrsta, prava) = OpisStanja(izvor.Pravi, izvor is PomocnikKlijent { JeUsluga: true },
            izvor is PomocnikKlijent, Drajver, izvor.Senzori.Count, Admin.JeAdmin);
        Stanje = stanje;
        VrstaStanja = vrsta;
        Prava = prava;

        OnPropertyChanged(nameof(Drajver));
        OnPropertyChanged(nameof(DrajverStanje));
        OnPropertyChanged(nameof(DrajverFali));

        // One line per run, so a report ("nema temperature") can be checked without guessing.
        Dnevnik.Upisi($"Izvor: {izvor.Naziv}, {izvor.Senzori.Count} senzora, stanje: {Stanje}, drajver: {DrajverStanje}.");

        if (!izvor.Pravi)
        {
            Upozorenje = Tekst.T("Prikazani su probni podaci, ne stvarna merenja. U podešavanjima isključi „Probni podaci“.");
            return;
        }

        if (izvor.Senzori.Count == 0)
        {
            Upozorenje = (izvor.Poruka ?? "Nijedan senzor nije dostupan.") +
                         (Drajver
                             ? Tekst.T(" Uključi potpuni nadzor ili probne podatke u podešavanjima.")
                             : $" Nedostaje i PawnIO drajver ({PawnIo.Adresa}).");
            return;
        }

        if (!Drajver)
        {
            // The driver is the first thing missing; without it administrator rights add only the drives.
            bool vecPovisen = Admin.JeAdmin || izvor is PomocnikKlijent;
            Upozorenje = Tekst.T("Nedostaje PawnIO drajver, pa nema temperature procesora, potrošnje, napona ni ventilatora. ") +
                         $"Preuzmi ga sa {PawnIo.Adresa}" +
                         Tekst.T(vecPovisen ? " i pokreni Takt ponovo." : " i uključi potpuni nadzor.");
            return;
        }

        if (!Admin.JeAdmin && izvor is not PomocnikKlijent)
            Upozorenje = Tekst.T("Temperatura procesora, potrošnja, ventilatori i diskovi traže potpuni nadzor (administrator).");
    }

    private DateTime _poslednjaTabela = DateTime.MinValue;

    /// <summary>A changed text costs a layout, so the long table hears about it every two seconds, not every second.</summary>
    private static readonly TimeSpan TabelaNa = TimeSpan.FromSeconds(2);

    private void Osvezi()
    {
        if (_disposed || _nadzor is null) return;

        var (snimak, najmanje, najvise) = _nadzor.Stanje();
        if (snimak is null) return;
        if (Reprodukcija is { } reprodukcija)
        {
            OsveziReprodukciju(reprodukcija);
            return;
        }
        if (_master is { } master) (snimak, najmanje, najvise) = master.Dopuni(snimak, najmanje, najvise);

        // The helper explains its own troubles (no driver, no permission) and the window repeats it.
        if (_nadzor.Izvor.Poruka is { } poruka) Upozorenje = poruka;

        Vreme = snimak.Vreme.ToString("HH:mm:ss");
        var sada = DateTime.Now;

        bool tabela = sada - _poslednjaTabela >= TabelaNa;
        if (tabela) _poslednjaTabela = sada;

        foreach (var kanal in Kanali)
            kanal.Osvezi(snimak, najmanje, najvise, sada, tabela && ReferenceEquals(kanal, Kanal));
        JaviTemperaturu();

        // The game: the service and the helper count frames (Windows gives frame events to administrators); when
        // the window itself is the elevated one, it counts them (see PraviIzvor). Probe data play a made-up game
        // too, so the Scene can be seen (and pictured) without one.
        var crtaju = !_meriFps && !_rad.ProbniPodaci ? null : _pomocnik is { } izvor ? izvor.Igre
            : _kadrovi is { } kadrovi ? kadrovi.Stanje().ToArray()
            : null;
        Igra.Postavi(crtaju is not null ? _birac.Izaberi(crtaju)
            : _rad.ProbniPodaci ? ProbnaIgra(snimak.Vreme) : null);
        Igre.Zapamti(crtaju, DateTime.Now);
        Sesija?.Uzmi(Igra, Kanali, sada, snimak, _nadzor.Izvor.Senzori);
        ProveriAutoScenu(sada);
        ProveriProfil(sada);
        ProveriDiskIgre(sada);
        ProveriKadrove(sada);
        OsveziIgre();
        OsveziIstoriju();
        ProveriZdravlje();
        OsveziZdravlje();
    }

    private string? _prijavljenoZdravlje;

    private readonly Dictionary<string, Protokol.DiskZdravlje> _zdravljePoModelu = new(StringComparer.OrdinalIgnoreCase);

    private readonly AutoScena _autoScena = new();

    /// <summary>
    /// The window resolves a separate display before showing the automatic Scene.
    /// </summary>
    private void ProveriAutoScenu(DateTime sada)
    {
        var odluka = _autoScena.Odluci(_rad.ScenaSaIgre, Igra.Aktivna, Scena, sada);
        if (EkranAutomatskeScene is not null && (!_rad.ScenaSaIgre || odluka == AutoScena.Odluka.Izadji))
        {
            EkranAutomatskeScene = null;
            OnPropertyChanged(nameof(Scena));
        }
        else if (odluka == AutoScena.Odluka.Uci && Igra.Pid is > 0 and var pid)
            ZahtevZaAutomatskuScenu?.Invoke(pid);
    }

    private string? _putanjaIgre;
    private int? _diskPutanje;

    /// <summary>The drive the disk strip now shows for a game; null while it shows the usual group.</summary>
    private int? _diskIgre;
    private DateTime? _bezIgreOd;

    /// <summary>
    /// A game is on: the disk strip shows only the drive the game was started from (temperature, read, write,
    /// lifetime), and the usual group comes back when the game is over - with the Scene's patience, so an Alt+Tab
    /// or a loading screen does not swap it back and forth. A game on a drive the console does not have (network,
    /// a USB box without sensors) leaves the strip as it is.
    /// </summary>
    private void ProveriDiskIgre(DateTime sada)
    {
        int? zeljeni = null;
        if (Igra.Putanja is { } putanja)
        {
            if (!string.Equals(putanja, _putanjaIgre, StringComparison.OrdinalIgnoreCase))
            {
                _putanjaIgre = putanja;
                _diskPutanje = DiskBrzina.BrojDiska(putanja);
            }

            zeljeni = _diskPutanje is { } broj && KanalDiskova?.Podkanali.Any(p => p.BrojDiska == broj) == true ? broj : null;
            _bezIgreOd = null;
        }
        else if (_diskIgre is not null)
        {
            _bezIgreOd ??= sada;
            if (sada - _bezIgreOd < AutoScena.Strpljenje) return;
            _bezIgreOd = null;
        }

        if (zeljeni == _diskIgre) return;
        _diskIgre = zeljeni;
        ZameniDiskove(zeljeni);
    }

    /// <summary>
    /// Builds the disk strip again in its place: the game's drive (<paramref name="broj"/>) or the usual group in
    /// the chosen quantity. The disks inside are the same objects, so their charts and history stay.
    /// </summary>
    private void ZameniDiskove(int? broj)
    {
        int mesto = -1;
        for (int i = 0; i < Kanali.Count && mesto < 0; i++)
            if (Kanali[i].Kljuc == $"{Grupa.Diskovi}|") mesto = i;
        if (mesto < 0) return;

        var stari = Kanali[mesto];
        if (stari.Podkanali.Count == 0) return;

        var disk = broj is { } b ? stari.Podkanali.FirstOrDefault(p => p.BrojDiska == b) : null;
        var novi = disk is not null
            ? KanalVm.DiskaIgre(stari.Podkanali, disk)
            : KanalVm.GrupaDiskova(stari.Podkanali, _rad.DiskMetar);
        novi.PreuzmiOd(stari);

        Kanali[mesto] = novi;
        if (ReferenceEquals(_prePodesavanja, stari)) _prePodesavanja = novi;

        // In solo: the panel follows the new strip. Not through Kanal, which reads the sensors once more and would
        // count this second twice for the game and the session.
        if (ReferenceEquals(_kanal, stari))
        {
            _kanal = novi;
            novi.Solo = true;
            Prikaz = novi;
            OnPropertyChanged(nameof(Kanal));
        }

        OnPropertyChanged(nameof(KanaliScene));
        OsveziZdravlje();
    }

    /// <summary>
    /// The Scene was closed by hand (Esc, or its own button). The same game does not open it again: the automatic
    /// Scene opens only when a game starts, and a game is over only after 15 s without frames.
    /// </summary>
    public void UgasiScenuRukom() => Scena = false;

    /// <summary>
    /// A drive that says something is wrong gets the line at the bottom and one log entry - once per verdict, not
    /// every second. The window itself cannot read SMART (that needs administrator); the service or the helper
    /// reads it and sends the verdicts.
    /// </summary>
    private void ProveriZdravlje()
    {
        if (_pomocnik is not { } izvor) return;

        var diskovi = izvor.Diskovi;
        if (diskovi.Length == 0) return;

        _zdravljePoModelu.Clear();
        foreach (var disk in diskovi) _zdravljePoModelu[disk.Model] = disk;

        var najgore = diskovi
            .Where(d => d.Nivo >= (int)NivoZdravlja.Upozorenje)
            .OrderByDescending(d => d.Nivo)
            .FirstOrDefault();

        if (najgore is not null && najgore.Naslov != _prijavljenoZdravlje)
        {
            _prijavljenoZdravlje = najgore.Naslov;
            Upozorenje = $"{najgore.Model}: {najgore.Naslov} — {najgore.Detalj}";
            Dnevnik.Upisi($"Zdravlje diska: {najgore.Model}: {najgore.Naslov} - {najgore.Detalj}");
        }

        OsveziZdravlje();
    }

    /// <summary>
    /// Writes the verdict of the disk that is chosen in the solo panel - each disk has its own, and the group strip
    /// follows whichever one is picked. Cheap enough to run on every reading: the text only changes when it changes.
    /// </summary>
    private void OsveziZdravlje()
    {
        if (_zdravljePoModelu.Count == 0) return;

        foreach (var kanal in Kanali.Where(k => k.Kljuc.StartsWith(Grupa.Diskovi + "|", StringComparison.Ordinal)))
        {
            var nadjen = _zdravljePoModelu.FirstOrDefault(p => IstiDisk(kanal.Uredjaj, p.Key));
            if (nadjen.Value is not { } nalaz) continue;

            // A healthy drive shows why ("Zdrav · 99 % · 34 °C · SSD"); a problem shows just the verdict, because the
            // whole sentence is already in the line at the bottom and would not fit here.
            string tekst = nalaz.Nivo >= (int)NivoZdravlja.Upozorenje ? nalaz.Naslov : "Zdrav · " + nalaz.Detalj;
            kanal.PostaviZdravlje(tekst, nalaz.Nivo);
        }
    }

    /// <summary>The library trims model names differently from the toolkit; a trimmed, case-blind compare is enough.</summary>
    private static bool IstiDisk(string uredjaj, string model)
    {
        string a = uredjaj.Trim(), b = model.Trim();
        return a.Equals(b, StringComparison.OrdinalIgnoreCase) ||
               a.StartsWith(b, StringComparison.OrdinalIgnoreCase) ||
               b.StartsWith(a, StringComparison.OrdinalIgnoreCase);
    }

    private KanalVm? _prePodesavanja;

    /// <summary>
    /// Opens the settings in place of the solo panel. A second call changes nothing: the tray menu calls this, and
    /// clicking "Podešavanja" twice must not close them and show the console instead (it looked like the menu
    /// opening the program).
    /// </summary>
    public void PrikaziPodesavanja()
    {
        if (Prikaz is PodesavanjaVm) return;

        _prePodesavanja = _kanal ?? _prePodesavanja;
        Kanal = null;
        Prikaz = PodesavanjaVm;
        OsveziIgre();
    }

    /// <summary>The gear in the header: opens the settings, or closes them and brings the channel back.</summary>
    public void PreklopiPodesavanja()
    {
        if (Prikaz is not Takt.Vm.PodesavanjaVm)
        {
            PrikaziPodesavanja();
            return;
        }

        var nazad = _prePodesavanja ?? Kanali.FirstOrDefault(k => !k.Prazan) ?? Kanali.FirstOrDefault();
        if (nazad is not null) Kanal = nazad;
        else Prikaz = null;
    }

    private void PromeniOsvezavanje(int sekundi)
    {
        _rad.Osvezavanje = sekundi;
        _nadzor?.PromeniPeriodu(sekundi);
        OnPropertyChanged(nameof(Perioda));
        OnPropertyChanged(nameof(Ritam));
    }

    /// <summary>
    /// Empties the window's own history and asks the service to empty its own. The service keeps its history in a
    /// folder the window may only read, so the request is a mark in the user's settings file, which the service
    /// reads every half minute. Returns what the settings screen says.
    /// </summary>
    private string ObrisiIstoriju()
    {
        bool lokalno = ObrisiLokalnuIstoriju();

        try
        {
            // Only the mark is written: whatever else is changed on the screen and not saved stays unsaved.
            long sada = DateTime.UtcNow.Ticks;
            var naDisku = Sistem.Podesavanja.Ucitaj();
            naDisku.ObrisiIstorijuZahtev = sada;
            naDisku.Sacuvaj();
            Podesavanja.ObrisiIstorijuZahtev = sada;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Zahtev usluzi za brisanje istorije", ex);
        }

        if (!lokalno) return "Brisanje nije uspelo, razlog je u greske.log.";
        return _pomocnik is { JeUsluga: true }
            ? "Istorija je obrisana. Usluga briše i svoju u roku od pola minuta."
            : "Istorija je obrisana.";
    }

    private bool ObrisiLokalnuIstoriju()
    {
        if (_nadzor is not null) return _nadzor.ObrisiIstoriju();

        // Sensors not open (still loading or failed): the file can still be emptied.
        try
        {
            if (File.Exists(Putanje.Baza))
            {
                using var baza = new Podaci.Baza(Putanje.Baza);
                baza.ObrisiSve();
            }
            return true;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Brisanje istorije", ex);
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _tajmerReprodukcije?.Stop();

        _trazenje?.Stop();
        _trazenje = null;

        try
        {
            _nadzor?.Dispose();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Zatvaranje nadzora", ex);
        }
        _nadzor = null;
        _pomocnik = null;

        // The window counted frames itself (elevated, no service): its ETW session goes with it.
        try
        {
            _kadrovi?.Dispose();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Zatvaranje merenja kadrova", ex);
        }
        _kadrovi = null;
    }
}
