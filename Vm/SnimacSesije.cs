using System.Text.Json;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>What one game session was like, as a person reads it afterwards.</summary>
public sealed record IzvestajSesije(
    string Igra,
    DateTime Pocetak,
    double TrajanjeSekundi,
    double ProsekFps,
    double Low1,
    // Saved reports keep the old key ("Stucanja"): the word changed on screen, the files that exist must still read.
    [property: JsonPropertyName("Stucanja")] int Zastoji,
    double? NajCpu, DateTime? NajCpuKada,
    double? NajGpu, DateTime? NajGpuKada,
    double? NajHotspot,
    int VramPunSekundi,
    string? NajJezgro, double NajJezgroProcenat,
    int JezgroNa100Sekundi,
    // Added 30. 11. 2026; older reports read them as null.
    double? EnergijaWh = null,
    double? SnagaW = null,
    string? Drajver = null,
    // Added 30. 11. 2026: the session over time, and what held the graphics card in the background.
    KrivaSesije? Kriva = null,
    string? Pozadina = null,
    // Added 14. 12. 2026: why it stuttered, and the person's own label ("FSR uključen", "novi drajver").
    UzrociZastoja? Uzroci = null,
    string? Oznaka = null)
{
    /// <summary>
    /// Price of one kWh for the report's "≈ 12 din" (taxes in): set from the settings. The default is EPS' green zone,
    /// higher tariff (9,61 din without taxes, 2026) with VAT and excise - a guess the user corrects for his own bill.
    /// </summary>
    public static double? CenaKwh { get; set; } = 12;
    public static string ValutaKwh { get; set; } = "RSD";

    /// <summary>"0,42 kWh · 180 W · ≈ 5 din"; null when the parts gave no power reading.</summary>
    public string? StrujaTekst => EnergijaWh is { } wh
        ? Tekst.P("{0} · prosečno {1} W", Energija(wh), (SnagaW ?? 0).ToString("0", Format.Kultura)) + DodatakCene(wh)
        : null;

    /// <summary>"29 Wh" under a kilowatt-hour (a short session's "0,03 kWh" said nothing), "1,24 kWh" above.</summary>
    public static string Energija(double wh) => wh < 1000
        ? wh.ToString("0", Format.Kultura) + " Wh"
        : (wh / 1000).ToString("0.00", Format.Kultura) + " kWh";

    public static string DodatakCene(double wh)
    {
        if (CenaKwh is not { } cena) return "";
        double iznos = wh / 1000 * cena;
        if (iznos is > 0 and < 0.0001)
            return " · < " + 0.0001.ToString("0.0000", Format.Kultura) + " " + ValutaKwh;
        return " · ≈ " + iznos.ToString(iznos is > 0 and < 0.01 ? "0.0000" : "0.00", Format.Kultura) + " " + ValutaKwh;
    }

    public static string EnergijaSaCenom(double wh) => Energija(wh) + DodatakCene(wh);

    public string TrajanjeTekst => Trajanje(TrajanjeSekundi);
    public string Naslov => $"{Igra} · {Format.DanGodinaVreme(Pocetak)}";

    /// <summary>The file name the report and its recording share: "2026-12-14_21-05_Igra".</summary>
    public string Osnova => $"{Pocetak:yyyy-MM-dd_HH-mm}_" +
                            string.Concat(Igra.Select(z => Path.GetInvalidFileNameChars().Contains(z) ? '_' : z));
    public string Kratko => Tekst.P("{0} · prosek {1} FPS · 1% low {2}", TrajanjeTekst, ProsekFps.ToString("0"), Low1.ToString("0"));

    /// <summary>The report line by line, in plain words.</summary>
    public IReadOnlyList<string> Redovi
    {
        get
        {
            var redovi = new List<string>
            {
                Tekst.P("Trajanje: {0}, od {1}", TrajanjeTekst, $"{Pocetak:HH:mm}"),
                Tekst.P("Prosečno {0} FPS, 1% low {1} FPS", ProsekFps.ToString("0"), Low1.ToString("0")),
                Zastoji == 0 ? Tekst.T("Bez zastoja") : Tekst.P("Zastoji: {0}", Zastoji),
            };
            // Through the table since 14. 12. 2026: these three lines stayed in Serbian in the English program.
            if (NajCpu is { } c) redovi.Add(Tekst.P("Procesor najtopliji {0} °C u {1}", c.ToString("0.0", Format.Kultura), $"{NajCpuKada:HH:mm}"));
            if (NajGpu is { } g) redovi.Add(Tekst.P("Grafička najtoplija {0} °C u {1}", g.ToString("0.0", Format.Kultura), $"{NajGpuKada:HH:mm}") +
                                            (NajHotspot is { } h ? $" (hotspot {h.ToString("0.0", Format.Kultura)} °C)" : ""));
            redovi.Add(VramPunSekundi > 0
                ? Tekst.P("VRAM pun (95 % i više): {0} - tada igra najčešće secka", Trajanje(VramPunSekundi))
                : Tekst.T("VRAM nijednom pun"));
            if (NajJezgro is not null)
                redovi.Add(Tekst.P("Najopterećenije: {0} do {1} %", NajJezgro, NajJezgroProcenat.ToString("0")) +
                           (JezgroNa100Sekundi > 0 ? Tekst.P(", na 100 % ukupno {0} (usko grlo)", Trajanje(JezgroNa100Sekundi)) : ""));
            if (Kriva?.NajgoriMinut(Pocetak) is { } najgori) redovi.Add(najgori);
            if (Pozadina is { Length: > 0 }) redovi.Add(Tekst.P("Na početku igre u pozadini: {0}", Pozadina));
            if (StrujaTekst is { } struja) redovi.Add(Tekst.P("Struja (procesor + grafička): {0}", struja));
            if (Drajver is not null) redovi.Add(Tekst.P("Drajver grafičke: {0}", Drajver));
            return redovi;
        }
    }

    public static string Trajanje(double sekundi)
    {
        var t = TimeSpan.FromSeconds(Math.Round(sekundi));
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours} h {t.Minutes} min";
        if (t.TotalMinutes >= 1) return $"{t.Minutes} min {t.Seconds} s";
        return $"{t.Seconds} s";
    }

    /// <summary>
    /// The 1 % low of a whole session: the average of the worst one percent of its seconds, where each second's
    /// own 1 % low was worked out from frames (see <c>MeracKadrova.Izracunaj</c>). The old code took the 5th
    /// percentile of those seconds - a "worst 5 % of seconds" wearing the name of a 1 % low, so the report and
    /// the screen showed two different numbers for the same game. Public for a test.
    /// </summary>
    public static double Najgorih1Procenat(IReadOnlyList<double> uzorci)
    {
        if (uzorci.Count == 0) return 0;

        var sortirano = uzorci.OrderBy(x => x).ToList();
        int koliko = Math.Max(1, (int)Math.Ceiling(sortirano.Count * 0.01));
        return sortirano.Take(koliko).Average();
    }
}

/// <summary>
/// The session over time (30. 11. 2026): one point per <see cref="Korak"/> seconds - the average FPS, the worst
/// 1 % low, the graphics card's and the processor's highest temperature, the highest VRAM use and how many
/// stutters. Null where the game was not on screen (an Alt+Tab). A three-hour session is about a thousand points.
/// </summary>
public sealed record KrivaSesije(int Korak, float?[] Fps, float?[] Low, float?[] Gpu, float?[] Cpu, float?[] Vram, int[] Zastoji)
{
    public int Duzina => Fps.Length;

    /// <summary>
    /// "Najviše zastoja oko 15:52 (12 u minuti), VRAM pun": the minute with the most stutters and what the card
    /// was doing then; null when there were hardly any.
    /// </summary>
    public string? NajgoriMinut(DateTime pocetak)
    {
        int poMinuti = Math.Max(1, 60 / Korak);
        int najIndeks = -1, najvise = 0;
        for (int i = 0; i < Duzina; i++)
        {
            int zbir = 0;
            for (int j = i; j < Math.Min(Duzina, i + poMinuti); j++) zbir += Zastoji[j];
            if (zbir > najvise) { najvise = zbir; najIndeks = i; }
        }
        if (najvise < 3 || najIndeks < 0) return null;

        // The moment is the middle of the stutters themselves, not of the minute around them.
        var isecci = Enumerable.Range(najIndeks, Math.Min(poMinuti, Duzina - najIndeks)).ToList();
        float? vram = isecci.Where(i => Zastoji[i] > 0).Select(i => Vram[i]).Max();
        double sredina = isecci.Sum(i => (i + 0.5) * Korak * Zastoji[i]) / najvise;
        var kada = pocetak.AddSeconds(sredina);
        return Takt.Tekst.P("Najviše zastoja oko {0} ({1} u minuti)", $"{kada:HH:mm}", najvise) +
               (vram >= 95 ? ", " + Takt.Tekst.T("VRAM pun") : "");
    }
}

/// <summary>Gathers <see cref="KrivaSesije"/> reading by reading.</summary>
public sealed class SakupljacKrive
{
    public const int Korak = 10;

    private readonly List<float?> _fps = [], _low = [], _gpu = [], _cpu = [], _vram = [];
    private readonly List<int> _zastoji = [];
    private int _isecak = -1, _broj, _z;
    private double _zbirFps;
    private double? _najLow, _najGpu, _najCpu, _najVram;

    /// <param name="sekundi">Seconds since the start of the session.</param>
    public void Dodaj(double sekundi, double fps, double? low, double? gpu, double? cpu, double? vram, int zastoji)
    {
        int i = Math.Max(0, (int)(sekundi / Korak));
        if (i != _isecak)
        {
            Zatvori();
            _isecak = i;
        }

        _zbirFps += fps;
        _broj++;
        _z += zastoji;
        if (low is { } l && (_najLow is null || l < _najLow)) _najLow = l;
        if (gpu is { } g && (_najGpu is null || g > _najGpu)) _najGpu = g;
        if (cpu is { } c && (_najCpu is null || c > _najCpu)) _najCpu = c;
        if (vram is { } v && (_najVram is null || v > _najVram)) _najVram = v;
    }

    public KrivaSesije? Gotova()
    {
        Zatvori();
        _isecak = -1;
        return _fps.Count == 0 ? null
            : new KrivaSesije(Korak, [.. _fps], [.. _low], [.. _gpu], [.. _cpu], [.. _vram], [.. _zastoji]);
    }

    public void Ocisti()
    {
        _fps.Clear(); _low.Clear(); _gpu.Clear(); _cpu.Clear(); _vram.Clear(); _zastoji.Clear();
        _isecak = -1;
        Resetuj();
    }

    /// <summary>Writes the slice that is being gathered; the slices nothing was read in stay empty (null).</summary>
    private void Zatvori()
    {
        if (_isecak < 0 || _broj == 0) return;
        while (_fps.Count < _isecak) Upisi(null, null, null, null, null, 0);
        if (_fps.Count == _isecak)
            Upisi((float)(_zbirFps / _broj), (float?)_najLow, (float?)_najGpu, (float?)_najCpu, (float?)_najVram, _z);
        Resetuj();
    }

    private void Upisi(float? fps, float? low, float? gpu, float? cpu, float? vram, int zastoji)
    {
        _fps.Add(fps.HasValue ? MathF.Round(fps.Value, 1) : null);
        _low.Add(low.HasValue ? MathF.Round(low.Value, 1) : null);
        _gpu.Add(gpu.HasValue ? MathF.Round(gpu.Value, 1) : null);
        _cpu.Add(cpu.HasValue ? MathF.Round(cpu.Value, 1) : null);
        _vram.Add(vram.HasValue ? MathF.Round(vram.Value) : null);
        _zastoji.Add(zastoji);
    }

    private void Resetuj()
    {
        _broj = _z = 0;
        _zbirFps = 0;
        _najLow = _najGpu = _najCpu = _najVram = null;
    }
}

/// <summary>
/// Records a game session on its own: it starts when a game has been on screen for ten seconds and ends fifteen
/// seconds after it stops drawing (a loading screen or an Alt+Tab does not split it). Sessions shorter than a
/// minute are not kept. The report is saved as JSON in the data folder, under "sesije".
/// </summary>
public sealed class SnimacSesije : ObservableObject
{
    public static readonly TimeSpan Pocni = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan Zavrsi = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan Najkraca = TimeSpan.FromSeconds(60);

    private DateTime? _kandidatOd;
    private string? _igra;
    private DateTime _pocetak, _poslednje;
    private double _zbirFps;
    private int _uzoraka, _zastoji, _poslednjiZastoji;
    private double _vramPun, _jezgroNa100;
    private bool _bioPunVram, _biloPunoJezgro;
    private Protokol.BrojacZastoja? _brojacZastoja;
    private readonly List<double> _low = [];
    private double? _najCpu, _najGpu, _najHotspot;
    private DateTime? _najCpuKada, _najGpuKada;
    private string? _najJezgro;
    private double _najJezgroProcenat;
    private double _energijaWh, _snagaSekundi;
    private bool _imaSnagu;
    private DateTime? _poslednjiUzorak;
    private Task<string?>? _drajver;
    private Task<string>? _pozadina;
    private readonly SakupljacKrive _kriva = new();
    private readonly SakupljacUzroka _uzroci = new();
    private readonly SakupljacZapisa _zapis = new();
    private string _pozadinaTekst = "";

    /// <summary>
    /// Measures the programs in the background at the start of a session; a test replaces it. Gets the game's
    /// process id, gives "Viber 1,0 GB VRAM · Edge 920 MB VRAM" (empty when nothing stands out).
    /// </summary>
    public Func<int?, string> MeriPozadinu { get; init; } = pid => Sistem.PozadinaIgre.Opis(Sistem.PozadinaIgre.Izmeri(pid));

    /// <summary>What held the graphics card or the processor when the game started; the Scene shows it.</summary>
    public string Pozadina
    {
        get => _pozadinaTekst;
        private set
        {
            if (!SetProperty(ref _pozadinaTekst, value)) return;
            OnPropertyChanged(nameof(ImaPozadinu));
        }
    }

    public bool ImaPozadinu => _pozadinaTekst.Length > 0;

    /// <summary>Reads the graphics driver's version; a test replaces it (WMI is slow and not the same everywhere).</summary>
    public Func<string?> CitajDrajver { get; init; } = Sistem.DrajverGrafike.Procitaj;

    private readonly string _folder;

    public SnimacSesije(string? folder = null) => _folder = folder ?? Path.Combine(Putanje.Podaci, "sesije");

    public bool Snima => _igra is not null;

    private string _tekst = "";

    /// <summary>
    /// "snima sesiju 1:42:10", from the recorder itself - the same owner as the dot beside it
    /// (<see cref="Snima"/>), so the two cannot disagree. Empty when nothing is recorded.
    /// </summary>
    public string Tekst
    {
        get => _tekst;
        private set => SetProperty(ref _tekst, value);
    }

    public string Folder => _folder;

    /// <summary>Raised when a session ends and is saved; the window says so from the tray.</summary>
    public event Action<IzvestajSesije>? Zavrsena;
    public event Action<string>? CuvanjeNijeUspelo;

    /// <summary>One reading.</summary>
    /// <param name="snimak">Every sensor's value at this reading, with <paramref name="senzori"/> the source's list:
    /// the second-by-second recording that the console plays back. Without them only the report is made.</param>
    public void Uzmi(IgraVm igra, IEnumerable<KanalVm> kanali, DateTime sada, Snimak? snimak = null, IReadOnlyList<Senzor>? senzori = null)
    {
        if (igra.Aktivna && igra.Fps is { } fps)
        {
            if (_igra is not null && _igra != igra.Ime) Zavrsi_();

            if (_igra is null)
            {
                _kandidatOd ??= sada;
                if (sada - _kandidatOd < Pocni) return;

                _igra = igra.Ime;
                _pocetak = _kandidatOd.Value;
                Tekst = "";
                var citaj = CitajDrajver;
                _drajver = Task.Run(citaj);
                var meri = MeriPozadinu;
                var pid = igra.Pid;
                _pozadina = Task.Run(() => meri(pid));
                OnPropertyChanged(nameof(Snima));
            }

            _poslednje = sada;
            if (Pozadina.Length == 0 && _pozadina is { IsCompletedSuccessfully: true } p && p.Result.Length > 0)
                Pozadina = Takt.Tekst.P("U pozadini: {0}", p.Result);
            Dodaj(fps, igra, kanali, sada);
            _zapis.Dodaj((sada - _pocetak).TotalSeconds, fps, igra.Low1, _poslednjiZastoji, igra.NajviseMs, snimak, senzori);
            Tekst = Takt.Tekst.P("snima sesiju {0}", Formatiraj(sada - _pocetak));
            return;
        }

        _kandidatOd = null;
        _poslednjiUzorak = null;
        if (_igra is not null && sada - _poslednje >= Zavrsi) Zavrsi_();
    }

    private void Dodaj(double fps, IgraVm igra, IEnumerable<KanalVm> kanali, DateTime sada)
    {
        _uzoraka++;
        _zbirFps += fps;
        if (igra.Low1 is { } low) _low.Add(low);
        var brojac = igra.BrojacZastoja;
        int zastoji = igra.PoslednjiZastoji;
        if (brojac is not null && _brojacZastoja?.Izvor == brojac.Izvor)
            zastoji = Math.Max(0, brojac.Ukupno - _brojacZastoja.Ukupno);
        _brojacZastoja = brojac;
        _zastoji += zastoji;
        _poslednjiZastoji = zastoji;
        double? gpuTemp = null, cpuTemp = null, vramZauzece = null, hotspot = null;
        double? opterecenjeGrafike = null, opterecenjeProcesora = null, ram = null, citanjeDiska = null;
        bool punoJezgro = false;
        double sekundi = _poslednjiUzorak is { } pre ? Math.Clamp((sada - pre).TotalSeconds, 0, 10) : 0;
        if (_bioPunVram) _vramPun += sekundi;
        if (_biloPunoJezgro) _jezgroNa100 += sekundi;

        // Energy: the processor's and the graphics card's power, times the time since the last reading (at most
        // ten seconds - a gap is not counted as if the parts drew power all through it).
        double? snaga = null;
        foreach (var kanal in kanali)
        {
            var w = kanal.Detalj.Grupa switch
            {
                Grupa.Procesor => kanal.Detalj.Senzori.FirstOrDefault(s => s.Ime == Takt.Tekst.T("Potrošnja paketa"))?.Broj,
                Grupa.Grafika => kanal.Detalj.Senzori.FirstOrDefault(s => s.Ime == Takt.Tekst.T("Potrošnja"))?.Broj,
                _ => null,
            };
            if (w is > 0 and < 2000) snaga = (snaga ?? 0) + w;
        }
        if (snaga is { } vati)
        {
            _energijaWh += vati * sekundi / 3600;
            _snagaSekundi += sekundi;
            _imaSnagu = true;
        }
        _poslednjiUzorak = sada;

        foreach (var kanal in kanali)
        {
            if (kanal.DiskIgre is { } disk)
                citanjeDiska = disk.Detalj.Senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Brzina čitanja"))?.Broj;

            var senzori = kanal.Detalj.Senzori;
            switch (kanal.Detalj.Grupa)
            {
                case Grupa.Procesor:
                    cpuTemp = kanal.Desni?.Senzor.Broj;
                    opterecenjeProcesora = senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Opterećenje procesora"))?.Broj;
                    if (kanal.Desni?.Senzor.Broj is { } c && (_najCpu is null || c > _najCpu)) { _najCpu = c; _najCpuKada = sada; }
                    if (kanal.Jezgra.Where(j => j.Broj is not null).MaxBy(j => j.Broj) is { Broj: { } p } jezgro)
                    {
                        if (p > _najJezgroProcenat) { _najJezgroProcenat = p; _najJezgro = KanalVm.ImeJezgra(jezgro.Ime); }
                        punoJezgro |= p >= 99;
                    }
                    break;

                case Grupa.Grafika:
                    gpuTemp = kanal.Desni?.Senzor.Broj;
                    vramZauzece = senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Zauzeće VRAM"))?.Broj;
                    opterecenjeGrafike = senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Opterećenje"))?.Broj;
                    hotspot = senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Hotspot"))?.Broj;
                    if (kanal.Desni?.Senzor.Broj is { } g && (_najGpu is null || g > _najGpu)) { _najGpu = g; _najGpuKada = sada; }
                    if (senzori.FirstOrDefault(s => s.Ime == Takt.Tekst.T("Hotspot"))?.Broj is { } h && (_najHotspot is null || h > _najHotspot)) _najHotspot = h;
                    break;

                case Grupa.Memorija:
                    ram = senzori.FirstOrDefault(s => Takt.Tekst.Isto(s.Ime, "Zauzeće"))?.Broj;
                    break;
            }
        }

        // Heat: the processor at 95 °C, the graphics card at 90 °C or its hotspot at 100 °C - where parts start
        // slowing themselves down.
        bool toplota = cpuTemp >= 95 || gpuTemp >= 90 || hotspot >= 100;
        _uzroci.Dodaj(zastoji, vramZauzece >= 95, punoJezgro, citanjeDiska >= SakupljacUzroka.DiskCita, ram >= 90, toplota,
            opterecenjeGrafike, opterecenjeProcesora);

        _bioPunVram = vramZauzece >= 95;
        _biloPunoJezgro = punoJezgro;
        _kriva.Dodaj((sada - _pocetak).TotalSeconds, fps, igra.Low1, gpuTemp, cpuTemp, vramZauzece, zastoji);
    }

    private void Zavrsi_()
    {
        if (_igra is null) return;

        IzvestajSesije? izvestaj = null;
        ZapisSesije? zapis = null;
        var trajanje = _poslednje - _pocetak;
        if (trajanje >= Najkraca && _uzoraka > 0)
        {
            izvestaj = new IzvestajSesije(
                _igra, _pocetak, trajanje.TotalSeconds,
                _zbirFps / _uzoraka,
                IzvestajSesije.Najgorih1Procenat(_low),
                _zastoji,
                _najCpu, _najCpuKada, _najGpu, _najGpuKada, _najHotspot,
                (int)Math.Round(_vramPun), _najJezgro, _najJezgroProcenat, (int)Math.Round(_jezgroNa100),
                _imaSnagu ? _energijaWh : null,
                _imaSnagu && _snagaSekundi > 0 ? _energijaWh * 3600 / _snagaSekundi : null,
                _drajver is { IsCompletedSuccessfully: true } d ? d.Result : null,
                _kriva.Gotova(),
                _pozadina is { IsCompletedSuccessfully: true, Result.Length: > 0 } p ? p.Result : null,
                _uzroci.Gotovi());
            zapis = _zapis.Gotov(_pocetak, _igra);
        }

        _igra = null;
        _kandidatOd = null;
        _zbirFps = 0;
        _uzoraka = _zastoji = 0;
        _vramPun = _jezgroNa100 = 0;
        _bioPunVram = _biloPunoJezgro = false;
        _brojacZastoja = null;
        _low.Clear();
        _najCpu = _najGpu = _najHotspot = null;
        _najCpuKada = _najGpuKada = null;
        _najJezgro = null;
        _najJezgroProcenat = 0;
        _energijaWh = _snagaSekundi = 0;
        _imaSnagu = false;
        _poslednjiUzorak = null;
        _drajver = null;
        _pozadina = null;
        _kriva.Ocisti();
        _uzroci.Ocisti();
        _zapis.Ocisti();
        _poslednjiZastoji = 0;
        Pozadina = "";
        Tekst = "";
        OnPropertyChanged(nameof(Snima));

        if (izvestaj is null) return;
        if (Sacuvaj(izvestaj))
        {
            if (zapis is not null) SacuvajZapis(izvestaj, zapis);
            Zavrsena?.Invoke(izvestaj);
        }
        else CuvanjeNijeUspelo?.Invoke(izvestaj.Igra);
    }

    /// <summary>Writes a report (and its recording) made elsewhere: the probe sessions of a probe run.</summary>
    public void Upisi(IzvestajSesije izvestaj, ZapisSesije? zapis)
    {
        if (Sacuvaj(izvestaj) && zapis is not null) SacuvajZapis(izvestaj, zapis);
    }

    /// <summary>The second-by-second recording beside the report; only the newest <see cref="ZapisSesije.Cuvaj"/> stay.</summary>
    private void SacuvajZapis(IzvestajSesije izvestaj, ZapisSesije zapis)
    {
        try
        {
            zapis.Sacuvaj(Path.Combine(_folder, izvestaj.Osnova + ZapisSesije.Nastavak));
            foreach (var stari in Directory.EnumerateFiles(_folder, "*" + ZapisSesije.Nastavak)
                         .OrderByDescending(File.GetLastWriteTimeUtc).Skip(ZapisSesije.Cuvaj).ToList())
                File.Delete(stari);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Čuvanje snimka sesije", ex);
        }
    }

    /// <summary>The session's second-by-second recording, or null when there is none (older sessions, or too old).</summary>
    public string? Zapis(IzvestajSesije izvestaj)
    {
        var fajl = Path.Combine(_folder, izvestaj.Osnova + ZapisSesije.Nastavak);
        return File.Exists(fajl) ? fajl : null;
    }

    /// <summary>The person's label on a session ("FSR uključen"): written into its report. Gives the new report.</summary>
    public IzvestajSesije? Oznaci(IzvestajSesije izvestaj, string? oznaka)
    {
        oznaka = string.IsNullOrWhiteSpace(oznaka) ? null : oznaka.Trim();
        var nova = izvestaj with { Oznaka = oznaka };
        return Sacuvaj(nova) ? nova : null;
    }

    private bool Sacuvaj(IzvestajSesije izvestaj)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            var fajl = Path.Combine(_folder, izvestaj.Osnova + ".json");
            var privremeni = Path.Combine(_folder, $"{Guid.NewGuid():N}.tmp");
            try
            {
                File.WriteAllText(privremeni, JsonSerializer.Serialize(izvestaj, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(privremeni, fajl, overwrite: true);
            }
            finally
            {
                File.Delete(privremeni);
            }
            return true;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Čuvanje sesije", ex);
            return false;
        }
    }

    /// <summary>Every saved session, newest first.</summary>
    public IReadOnlyList<IzvestajSesije> Ucitaj()
    {
        var sesije = new List<IzvestajSesije>();
        try
        {
            if (!Directory.Exists(_folder)) return sesije;
            foreach (var fajl in Directory.EnumerateFiles(_folder, "*.json"))
            {
                try
                {
                    if (JsonSerializer.Deserialize<IzvestajSesije>(File.ReadAllText(fajl)) is { } s) sesije.Add(s);
                }
                catch (Exception ex) when (ex is JsonException or IOException)
                {
                    Dnevnik.Greska("Čitanje sesije " + Path.GetFileName(fajl), ex);
                }
            }
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Čitanje sesija", ex);
        }
        return sesije.OrderByDescending(s => s.Pocetak).ToList();
    }

    /// <summary>
    /// Moves every saved session of <paramref name="igra"/> to the Recycle Bin (the person said it is not a game,
    /// so these were never game sessions). Returns how many went. The Recycle Bin, not a hard delete: a wrong click
    /// can be undone from there.
    /// </summary>
    public int Obrisi(string igra, bool uKorpu = true)
    {
        int obrisano = 0;
        try
        {
            if (!Directory.Exists(_folder)) return 0;
            foreach (var fajl in Directory.EnumerateFiles(_folder, "*.json").ToList())
            {
                try
                {
                    if (JsonSerializer.Deserialize<IzvestajSesije>(File.ReadAllText(fajl)) is not { } s ||
                        !s.Igra.Equals(igra, StringComparison.OrdinalIgnoreCase)) continue;

                    var snimak = Path.Combine(_folder, s.Osnova + ZapisSesije.Nastavak);
                    foreach (var f in new[] { fajl, snimak }.Where(File.Exists))
                    {
                        if (uKorpu)
                            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f,
                                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                        else
                            File.Delete(f);
                    }
                    obrisano++;
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
                {
                    Dnevnik.Greska("Brisanje sesije " + Path.GetFileName(fajl), ex);
                }
            }
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Brisanje sesija", ex);
        }
        return obrisano;
    }

    private static string Formatiraj(TimeSpan t) => $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
}
