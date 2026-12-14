using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>
/// One meter of a channel strip: one sensor drawn as a column of segments, with a VU-style peak that holds for
/// two seconds and then falls. The scale is a display choice (0-100 %, 20-100 °C…), never a value.
/// </summary>
public sealed class MeracVm : ObservableObject
{
    /// <summary>How long the peak stays put before it starts to fall, and how fast it falls per second.</summary>
    public static readonly TimeSpan Zadrzavanje = TimeSpan.FromSeconds(2);
    public const double PadPoSekundi = 1.0 / 20;

    private double _udeo;
    private double _vrh;
    private DateTime _vrhOd = DateTime.MinValue;
    private DateTime _poslednje = DateTime.MinValue;
    private double _skalaDo;

    public MeracVm(SenzorVm senzor, string oznaka)
    {
        Senzor = senzor;
        Oznaka = oznaka;
        (SkalaOd, _skalaDo) = senzor.Senzor.Jedinica switch
        {
            Jedinica.Celzijus => (20.0, 100.0),
            Jedinica.Obrtaj => (0.0, 3000.0),
            Jedinica.Vat => (0.0, 200.0),
            _ => (0.0, 100.0),
        };

        // Watts get a column only on the master strip, whose scale grows to fit (14. 12. 2026: the W column
        // stood empty beside its own number).
        ImaSkalu = senzor.Senzor.Jedinica is Jedinica.Procenat or Jedinica.Celzijus or Jedinica.Obrtaj
            or Jedinica.MegabajtUSekundi
            || senzor.Senzor.Jedinica == Jedinica.Vat && senzor.Senzor.Grupa == Grupa.Master;
    }

    public SenzorVm Senzor { get; }

    /// <summary>The small print under the meter: "%", "°C", "akt", "com", "1"…</summary>
    public string Oznaka { get; }

    /// <summary>Tool tip of the meter: which device and which sensor it shows.</summary>
    public string Opis => $"{Senzor.Uredjaj} · {Senzor.Ime}";

    public double SkalaOd { get; }
    public double SkalaDo => _skalaDo;

    /// <summary>How full, 0 to 1. Zero when the sensor gives nothing - the readout under it says "—".</summary>
    public double Udeo
    {
        get => _udeo;
        private set => SetProperty(ref _udeo, value);
    }

    public double Vrh
    {
        get => _vrh;
        private set => SetProperty(ref _vrh, value);
    }

    /// <summary>Where the meter turns amber and red, as a share of the scale; null when the sensor has no limits.</summary>
    public double? Toplo { get; private set; }
    public double? Vruce { get; private set; }

    public bool ImaVrednost => Senzor.Broj is not null;

    /// <summary>
    /// False for units without a natural top (volts, watts, megahertz, megabytes). The strip then draws no column
    /// and shows only the number: a 1,2 V sensor on a 0-100 scale would either be a sliver or, worse, a full column
    /// pretending to be "100 %" of something.
    /// </summary>
    public bool ImaSkalu { get; }

    private double UUdeo(double vrednost) => Math.Clamp((vrednost - SkalaOd) / (SkalaDo - SkalaOd), 0, 1);

    /// <summary>After the sensor took its reading. <paramref name="sada"/> is passed in so a test can move time.</summary>
    public void Osvezi(DateTime sada)
    {
        // Fans have no natural top: the scale grows to fit the fastest seen, in steps of 500.
        if (Senzor.Senzor.Jedinica == Jedinica.Obrtaj && Senzor.Broj is { } obrtaji && obrtaji > _skalaDo)
        {
            _skalaDo = Math.Ceiling(obrtaji * 1.1 / 500) * 500;
            OnPropertyChanged(nameof(SkalaDo));
        }

        // Nor has a disk's speed: from 100 MB/s up to the fastest seen, in steps of 100 (a hard disk ends near 250,
        // a fast NVMe in the thousands - one fixed scale would be a sliver for one or always full for the other).
        // Power too: from 200 W up to the most seen, in steps of 50 (the master channel, 14. 12. 2026).
        if (Senzor.Senzor.Jedinica == Jedinica.Vat && Senzor.Broj is { } vati && vati > _skalaDo)
        {
            _skalaDo = Math.Ceiling(vati * 1.1 / 50) * 50;
            OnPropertyChanged(nameof(SkalaDo));
        }

        if (Senzor.Senzor.Jedinica == Jedinica.MegabajtUSekundi && Senzor.Broj is { } brzina && brzina > _skalaDo)
        {
            _skalaDo = Math.Ceiling(brzina * 1.1 / 100) * 100;
            OnPropertyChanged(nameof(SkalaDo));
        }

        if (Senzor.Pragovi() is { } prag)
        {
            // A limit above the scale stretches the scale, so the hot mark is always on the meter.
            if (prag.Vruce + 5 > _skalaDo) { _skalaDo = prag.Vruce + 5; OnPropertyChanged(nameof(SkalaDo)); }
            Toplo = UUdeo(prag.Toplo);
            Vruce = UUdeo(prag.Vruce);
        }

        double udeo = ImaSkalu && Senzor.Broj is { } broj ? UUdeo(broj) : 0;
        double proteklo = _poslednje == DateTime.MinValue ? 0 : Math.Max(0, (sada - _poslednje).TotalSeconds);
        _poslednje = sada;

        if (udeo >= _vrh)
        {
            Vrh = udeo;
            _vrhOd = sada;
        }
        else if (sada - _vrhOd >= Zadrzavanje)
        {
            Vrh = Math.Max(udeo, _vrh - PadPoSekundi * proteklo);
        }

        Udeo = udeo;
        OnPropertyChanged(nameof(ImaVrednost));
    }
}

/// <summary>
/// One strip on the console: a part of the computer with its meters, a readout, S (solo) and M (mute). Its
/// sensors are an <see cref="EkranVm"/> that the solo panel shows as a chart and a table.
/// The disks are one strip too - a group, like a bus on a mixing desk: one narrow meter per disk, and the solo
/// panel picks the disk (<see cref="Podkanali"/>). Six disks as six strips pushed everything else off the console.
/// </summary>
public sealed class KanalVm : ObservableObject
{
    private readonly string _uredjaj;
    private bool _solo;
    private bool _utisan;
    private KanalVm? _izabraniPodkanal;
    private EkranVm _detalj;

    public KanalVm(string kljuc, string naslov, string uredjaj, EkranVm detalj, IEnumerable<MeracVm?> meraci,
        IReadOnlyList<KanalVm>? podkanali = null)
    {
        Kljuc = kljuc;
        Naslov = naslov;
        _uredjaj = uredjaj;
        _detalj = detalj;
        Meraci = meraci.OfType<MeracVm>().ToList();
        Podkanali = podkanali ?? [];

        _izabraniPodkanal = Podkanali.FirstOrDefault(p => !p.Prazan) ?? Podkanali.FirstOrDefault();
        if (_izabraniPodkanal is not null) _detalj = _izabraniPodkanal.Detalj;

        Jezgra = detalj.Senzori
            .Where(s => s.Senzor.Jedinica == Jedinica.Procenat && JeJezgro(s.Senzor.Kljuc))
            .ToList();
    }

    /// <summary>
    /// A per-core load, recognised by the library's own path (<c>/amdcpu/0/load/1</c> …) and not by the name that
    /// is shown, so a translated or renamed sensor still lands in the row under the processor. The library also
    /// lists "Core Max" and "Core Average" on the same path; a core's name ends with its number, theirs does not,
    /// which holds in any language. Public for a test.
    /// </summary>
    public static bool JeJezgro(SenzorKljuc kljuc)
    {
        if (kljuc.Ident is { } ident && ident.Contains("/load/", StringComparison.Ordinal))
        {
            int kosa = ident.LastIndexOf('/');
            if (kosa <= 0 || !int.TryParse(ident[(kosa + 1)..], out int broj) || broj <= 0) return false;
            return kljuc.Ime.Length > 0 && char.IsDigit(kljuc.Ime[^1]);
        }

        // A source without a library path (probe data): the old way, by the name shown.
        return Tekst.PoSablonu(kljuc.Ime, "Opterećenje jezgra {0}") is not null;
    }

    /// <summary>
    /// The drive health verdict for this channel, as one short line ("Zdrav · 45 °C · 31.700 h"); filled by the
    /// window from what the service read, null when there is nothing to say (not a disk, or no SMART).
    /// </summary>
    public string? Zdravlje
    {
        get => _zdravlje;
        set
        {
            if (!SetProperty(ref _zdravlje, value)) return;
            OnPropertyChanged(nameof(ImaZdravlje));
        }
    }

    public bool ImaZdravlje => !string.IsNullOrWhiteSpace(_zdravlje);

    /// <summary>True when the verdict is a warning or a fault: the line then goes amber or red.</summary>
    public bool ZdravljeLose => _zdravljeNivo is >= (int)Merenje.NivoZdravlja.Upozorenje;

    public int _zdravljeNivo;

    /// <summary>Sets the line and its colour in one go (used by the window, once a minute).</summary>
    public void PostaviZdravlje(string? tekst, int nivo)
    {
        _zdravljeNivo = nivo;
        Zdravlje = tekst;
        OnPropertyChanged(nameof(ZdravljeLose));
    }

    private string? _zdravlje;

    /// <summary>Stable name for remembering a muted channel: group and device.</summary>
    public string Kljuc { get; }

    /// <summary>"CPU", "GPU", "RAM", "Diskovi", "Vent."; a disk inside the group is "Disk 1", "Disk 2"…</summary>
    public string Naslov { get; }

    /// <summary>The full device name; for the disk group, the disk now in the solo panel.</summary>
    public string Uredjaj => _izabraniPodkanal?.Uredjaj ?? _uredjaj;

    /// <summary>The small line under the name: "Ryzen 5 5600", or "6 diskova" for the group.</summary>
    public string Kratko => DiskIgre is { } diskIgre ? Skrati(diskIgre.Uredjaj)
        : JeGrupa ? BrojDiskova(Podkanali.Count)
        // The board's sensors come as "ASUS TUF GAMING B550-PLUS WIFI II › Nuvoton NCT6798D": far too wide for a
        // strip. The full name stays in the tool tip and the solo panel.
        : _uredjaj.Contains('›') ? Tekst.T("Matična ploča")
        : Skrati(_uredjaj);

    /// <summary>The sensors in the solo panel; for the disk group, those of the chosen disk.</summary>
    public EkranVm Detalj
    {
        get => _detalj;
        private set => SetProperty(ref _detalj, value);
    }

    public IReadOnlyList<MeracVm> Meraci { get; }

    public MeracVm? Levi => Meraci.Count > 0 ? Meraci[0] : null;
    public MeracVm? Desni => Meraci.Count > 1 ? Meraci[1] : null;

    public bool DvaMeraca => Meraci.Count == 2;

    /// <summary>A place holder: the part exists but gives no sensor without the driver.</summary>
    public bool Prazan => Meraci.Count == 0;

    /// <summary>Width of one meter's column and of the meter in it: wide alone, narrow in a group of many.</summary>
    public double SirinaKolone => Meraci.Count switch { <= 1 => 30, 2 => 24, _ => 16 };
    public double SirinaMeraca => Meraci.Count switch { <= 1 => 22, 2 => 14, _ => 10 };

    /// <summary>The same in the Scene, where a strip is a fifth of a Full HD screen.</summary>
    public double SirinaKoloneScene => Meraci.Count switch { <= 1 => 70, 2 => 56, <= 4 => 34, _ => 24 };
    public double SirinaMeracaScene => Meraci.Count switch { <= 1 => 48, 2 => 36, <= 4 => 22, _ => 16 };

    public IReadOnlyList<KanalVm> Podkanali { get; }

    public bool JeGrupa => Podkanali.Count > 0;

    /// <summary>The selector above the chart only makes sense with more than one disk.</summary>
    public bool ImaIzbor => Podkanali.Count > 1;

    public KanalVm? IzabraniPodkanal
    {
        get => _izabraniPodkanal;
        set
        {
            if (value is null || !SetProperty(ref _izabraniPodkanal, value)) return;
            Detalj = value.Detalj;
            OnPropertyChanged(nameof(Uredjaj));
        }
    }

    /// <summary>
    /// The big number under the meters: the left meter's sensor, or in the disk group the hottest **temperature**
    /// (the one worth watching). A meter that has no thermometer falls back to its used space in percent, and a
    /// 76 % cannot be "hotter" than 45 °C - comparing bare numbers across units was the lie. Null on an empty strip.
    /// </summary>
    public SenzorVm? Glavni => JeGrupa
        ? Meraci.Select(m => m.Senzor).Where(s => s.Broj is not null)
              .OrderByDescending(s => s.Ime == Takt.Tekst.T(GlavnaVrsta))
              .ThenByDescending(s => s.Senzor.Jedinica == Jedinica.Celzijus)
              .ThenByDescending(s => s.Broj)
              .FirstOrDefault() ?? Levi?.Senzor
        : Levi?.Senzor;

    /// <summary>
    /// Which quantity the group's meters and its big number show - the one the user picked for the drives
    /// (temperature, used space or lifetime). Set by <see cref="Napravi"/>; temperature otherwise.
    /// </summary>
    public string GlavnaVrsta { get; init; } = "Temperatura";

    /// <summary>"najtopliji" only when the big number really is a temperature; otherwise the line stays empty.</summary>
    private string Najtopliji => DiskIgre is null && Glavni is { Senzor.Jedinica: Jedinica.Celzijus } ? Tekst.T("najtopliji") : "";

    /// <summary>
    /// During a game the disk strip shows only the drive the game was started from, with its temperature, read
    /// and write speed and lifetime side by side (the user's wish, 22. 11. 2026). Null for the usual strip.
    /// </summary>
    public KanalVm? DiskIgre { get; private init; }

    /// <summary>The quantities the drive strip can show, in the order of the menu on its right click.</summary>
    public static readonly string[] VrsteDiskova = ["Temperatura", "Brzina čitanja", "Brzina upisa", "Životni vek", "Zauzeće"];

    /// <summary>The physical disk number of a disk channel (Windows' own: PhysicalDrive3 is 3); null if unknown.</summary>
    public int? BrojDiska => Detalj.Senzori.Select(s => DiskBrzina.IzIdenta(s.Senzor.Kljuc.Ident)).FirstOrDefault(b => b is not null);

    /// <summary>
    /// True when the window gets everything there is to get (driver, and administrator through the service, the
    /// helper or the window itself). An empty strip then has nothing to wait for: it says so, instead of
    /// "traži nadzor". Set by <see cref="ProzorVm"/> once it knows its source.
    /// </summary>
    public static bool PotpunNadzor { get; set; }

    /// <summary>
    /// The small line under it: the right meter's value, "najtopliji" for the group, and what an empty place waits
    /// for. A group that has sensors but no meter in the chosen quantity is not empty - it says "nema termometra"
    /// rather than asking for monitoring that is already running.
    /// </summary>
    public string DrugiTekst => Prazan
        ? Detalj.Senzori.Count > 0 ? Tekst.T(GlavnaVrsta == "Temperatura" ? "nema termometra" : "nema tog merenja")
        : !PawnIo.JeTu ? Tekst.T("traži drajver") : PotpunNadzor ? Tekst.T("nema senzora") : Tekst.T("traži nadzor")
        : JeGrupa ? (Meraci.Count > 1 ? Najtopliji : "")
        : Desni?.Senzor.Vrednost ?? "";

    /// <summary>Tool tip of the strip: the device, or what is missing on an empty place.</summary>
    public string OpisKanala => Prazan
        ? !PawnIo.JeTu
            ? $"{Naslov}: nedostaje PawnIO drajver ({PawnIo.Adresa}). Bez njega ni administrator ne vidi " +
              "temperaturu, potrošnju ni napon. Klikni za objašnjenje."
            : PotpunNadzor
                ? Tekst.P("{0}: ovaj deo ne daje senzore ni uz potpuni nadzor. Klikni za objašnjenje.", Naslov)
                : Tekst.P("{0}: ovaj deo traži potpuni nadzor (administrator i drajver). Klikni za objašnjenje.", Naslov)
        : Uredjaj;

    /// <summary>
    /// One more line for the Scene on the second screen - the thing worth a glance besides the big number:
    /// the busiest thread (strategy games and emulators load one core, the total hides it), the graphics card's
    /// memory (a full VRAM is what makes heavy games stutter), memory in use, the hottest disk's name.
    /// </summary>
    public string Dodatak
    {
        get
        {
            if (Prazan) return DrugiTekst;

            if (Jezgra.Where(j => j.Broj is not null).MaxBy(j => j.Broj) is { } jezgro)
                return $"{ImeJezgra(jezgro.Ime)}: {jezgro.Vrednost}";

            if (Detalj.Grupa == Grupa.Grafika && Detalj.Senzori.FirstOrDefault(s => Tekst.Isto(s.Ime, "VRAM zauzeto")) is { Broj: not null } vram)
                return $"{Desni?.Senzor.Vrednost ?? ""} · VRAM {vram.Vrednost}".TrimStart(' ', '·');

            if (Detalj.Grupa == Grupa.Memorija && Detalj.Senzori.FirstOrDefault(s => Tekst.Isto(s.Ime, "Zauzeto")) is { Broj: not null } ram)
                return ram.Vrednost;

            if (DiskIgre is { } disk)
            {
                var c = disk.Detalj.Senzori.FirstOrDefault(s => s.Ime == Tekst.T("Brzina čitanja"));
                var u = disk.Detalj.Senzori.FirstOrDefault(s => s.Ime == Tekst.T("Brzina upisa"));
                return c is null && u is null ? DrugiTekst
                    : Tekst.P("čita {0} · piše {1}", c?.Vrednost ?? Format.Nema, u?.Vrednost ?? Format.Nema);
            }

            if (JeGrupa && Glavni is { } najtopliji)
                return Skrati(najtopliji.Uredjaj);

            return DrugiTekst;
        }
    }

    private string? _clip;
    private DateTime _clipKada;
    private readonly Dictionary<SenzorVm, int> _uzastopno = [];

    /// <summary>
    /// The clip light above the strip, like on a mixing desk: it comes on when something crosses a line and
    /// stays on until clicked, so a 92 °C during a fight is still there to see after the game.
    /// </summary>
    public bool Clip => _clip is not null;

    /// <summary>What lit it and when, for the tool tip.</summary>
    public string ClipOpis => _clip is null
        ? "Lampica se pali kad nešto pređe granicu i ostaje upaljena dok je ne klikneš."
        : $"{_clip} u {_clipKada:HH:mm:ss}. Klikni da ugasiš.";

    public void UgasiClip()
    {
        _clip = null;
        OnPropertyChanged(nameof(Clip));
        OnPropertyChanged(nameof(ClipOpis));
    }

    private void Upali(string razlog, DateTime kada)
    {
        if (_clip is not null) return; // the first reason stays: it is what happened first
        _clip = razlog;
        _clipKada = kada;
        OnPropertyChanged(nameof(Clip));
        OnPropertyChanged(nameof(ClipOpis));
    }

    /// <summary>
    /// The lines that light the clip: a temperature over its hot limit, a temperature that jumped 15 °C in ten
    /// seconds, graphics memory 95 % full, a thread at 100 % for ten readings in a row, a case fan that stopped.
    /// A graphics card's fan is left out on purpose: they stop by design when the card is cool.
    /// </summary>
    private void ProveriClip(DateTime sada)
    {
        if (_clip is not null) return;

        IEnumerable<SenzorVm> senzori = JeGrupa ? Podkanali.SelectMany(p => p.Detalj.Senzori) : Detalj.Senzori;
        foreach (var s in senzori)
        {
            if (s.Broj is not { } broj) { _uzastopno.Remove(s); continue; }
            string ko = JeGrupa ? $"{Skrati(s.Uredjaj)}: {s.Ime}" : s.Ime;

            if (s.Senzor.Jedinica == Jedinica.Celzijus && !s.JeGranica)
            {
                if (s.Nivo == "vruce") { Upali(Tekst.P("{0} {1}, preko granice", ko, s.Vrednost), sada); return; }

                var nedavno = s.Prsten.Poslednjih(10).Where(v => v is not null).Select(v => v!.Value).ToArray();
                if (nedavno.Length >= 5 && broj - nedavno.Min() >= 15)
                {
                    Upali(Tekst.P("{0} skočila za {1} °C za 10 s", ko, (broj - nedavno.Min()).ToString("0")), sada);
                    return;
                }
            }

            // Names as shown: in English the Serbian ones never matched, and these two lights never came on.
            if (Tekst.Isto(s.Ime, "Zauzeće VRAM") && broj >= 95) { Upali(Tekst.P("VRAM pun ({0})", s.Vrednost), sada); return; }

            bool dugo(bool uslov)
            {
                _uzastopno[s] = uslov ? _uzastopno.GetValueOrDefault(s) + 1 : 0;
                return _uzastopno[s] >= 10;
            }

            if (s.Senzor.Jedinica == Jedinica.Procenat && JeJezgro(s.Senzor.Kljuc) && dugo(broj >= 99))
            {
                Upali(Tekst.P("{0} na 100 % duže od 10 s (usko grlo)", ImeJezgra(s.Ime)), sada);
                return;
            }

            if (s.Senzor.Grupa == Grupa.Hladjenje && s.Senzor.Jedinica == Jedinica.Obrtaj)
            {
                var pre = s.Prsten.Poslednjih(15).Where(v => v is not null).Select(v => v!.Value).ToArray();
                if (broj < 1 && pre.Length >= 10 && pre.Take(5).All(v => v > 200)) { Upali(Tekst.P("{0} je stao", ko), sada); return; }
            }
        }
    }

    /// <summary>Load of every thread, for the row of small bars in the processor's solo panel.</summary>
    public IReadOnlyList<SenzorVm> Jezgra { get; }

    public bool ImaJezgra => Jezgra.Count > 0;

    public string JezgraNaslov => Jezgra.Count == 1 ? Tekst.T("Jezgro") : Tekst.P("Jezgra ({0} niti)", Jezgra.Count);

    public bool Solo
    {
        get => _solo;
        set => SetProperty(ref _solo, value);
    }

    public bool Utisan
    {
        get => _utisan;
        set => SetProperty(ref _utisan, value);
    }

    /// <summary>
    /// One reading: the sensors, the meters, then the readout. <paramref name="obavestiTabelu"/> false skips the
    /// notifications for the long table (a text layout per cell), but the strip's own numbers are always told:
    /// they are on screen all the time and they are what the eye follows.
    /// </summary>
    public void Osvezi(Snimak snimak, double?[] najmanje, double?[] najvise, DateTime sada, bool obavestiTabelu = true)
    {
        if (JeGrupa)
            foreach (var pod in Podkanali)
                pod.Osvezi(snimak, najmanje, najvise, sada,
                    obavestiTabelu && ReferenceEquals(pod, _izabraniPodkanal));
        else
            Detalj.Osvezi(snimak, najmanje, najvise, obavestiTabelu);

        foreach (var merac in Meraci)
        {
            merac.Osvezi(sada);
            merac.Senzor.Obavesti();
        }

        // The big number's DataContext is a sensor, not a text: telling the window it changed every second makes
        // WPF tear down and rebuild those bindings each time. Say it only when another sensor takes the number
        // (the hottest disk can change); the texts themselves are refreshed through Obavesti above.
        var glavni = Glavni;
        if (!ReferenceEquals(glavni, _glavniPre))
        {
            _glavniPre = glavni;
            OnPropertyChanged(nameof(Glavni));
        }

        OnPropertyChanged(nameof(DrugiTekst));
        OnPropertyChanged(nameof(Dodatak));
        ProveriClip(sada);
    }

    private SenzorVm? _glavniPre;

    /// <summary>"AMD Radeon RX 6600" → "RX 6600": the brand is in the tool tip, the strip is narrow.</summary>
    public static string Skrati(string uredjaj)
    {
        string ime = uredjaj;
        foreach (var deo in new[] { "AMD ", "Intel(R) ", "Intel ", "NVIDIA ", "GeForce ", "Radeon ", "Core(TM) ", "(TM)", "(R)" })
            ime = ime.Replace(deo, "", StringComparison.OrdinalIgnoreCase);
        return ime.Trim();
    }

    /// <summary>"Opterećenje jezgra 6" → "jezgro 6": the sensor's name is in the genitive, a label is not.</summary>
    public static string ImeJezgra(string imeSenzora)
    {
        // "Core 6 load" in English gives "core 6" the same way.
        if (Tekst.PoSablonu(imeSenzora, "Opterećenje jezgra {0}") is { } broj) return Tekst.P("jezgro {0}", broj);
        var srpski = imeSenzora.Replace("Opterećenje jezgra ", "jezgro ").Replace("Opterećenje ", "");
        return srpski.StartsWith("jezgro ", StringComparison.Ordinal) ? Tekst.P("jezgro {0}", srpski[7..]) : srpski;
    }

    public static string BrojDiskova(int n) => n switch
    {
        0 => Tekst.T("nema diskova"),
        _ => Tekst.Broj(n, "{0} disk", "{0} diska", "{0} diskova", "{0} drive", "{0} drives"),
    };

    /// <summary>
    /// Builds the console from the sensors: one channel per processor and graphics card, one for memory, one group
    /// for all the disks and one for the fans. A part with no sensors still gets its strip (pale), so the console
    /// always shows where disks and fans would be once full monitoring is on.
    /// </summary>
    /// <param name="prvi">The first reading, if there is one: the fan strip then takes fans that turn, not the
    /// empty headers a board also reports (0 rpm).</param>
    public static List<KanalVm> Napravi(IReadOnlyList<SenzorVm> sviSenzori, Snimak? prvi = null, string metar = "Temperatura")
    {
        var kanali = new List<KanalVm>();

        List<KanalVm> PoUredjaju(Grupa grupa, Func<int, int, string> naslov, string[] levo, string[] desno, string oznakaL, string oznakaD)
        {
            var rezultat = new List<KanalVm>();
            var uredjaji = sviSenzori.Where(s => s.Senzor.Grupa == grupa).Select(s => s.Uredjaj).Distinct().ToList();
            for (int i = 0; i < uredjaji.Count; i++)
            {
                var senzori = sviSenzori.Where(s => s.Senzor.Grupa == grupa && s.Uredjaj == uredjaji[i]).ToList();
                rezultat.Add(new KanalVm($"{grupa}|{uredjaji[i]}", naslov(i, uredjaji.Count), uredjaji[i],
                    new EkranVm(grupa, senzori), [Merac(senzori, levo, oznakaL, Jedinica.Procenat),
                        Merac(senzori, desno, oznakaD, Jedinica.Celzijus)]));
            }
            return rezultat;
        }

        void Dodaj(Grupa grupa, List<KanalVm> nadjeni, string naslov)
        {
            if (nadjeni.Count > 0) kanali.AddRange(nadjeni);
            else kanali.Add(new KanalVm($"{grupa}|", naslov, GrupaOpis.Naslov(grupa), new EkranVm(grupa, []), []));
        }

        Dodaj(Grupa.Procesor, PoUredjaju(Grupa.Procesor, (i, n) => n == 1 ? "CPU" : $"CPU {i + 1}",
            ["Opterećenje procesora"], ["Temperatura procesora", "Temperatura paketa", "Temperatura jezgra 1"], "%", "°C"), "CPU");
        Dodaj(Grupa.Grafika, PoUredjaju(Grupa.Grafika, (i, n) => n == 1 ? "GPU" : $"GPU {i + 1}",
            ["Opterećenje"], ["Temperatura"], "%", "°C"), "GPU");
        Dodaj(Grupa.Memorija, PoUredjaju(Grupa.Memorija, (_, _) => "RAM",
            ["Zauzeće"], ["Zauzeće commit-a"], "RAM", "com"), "RAM");

        // All disks in one group: each disk keeps its own channel inside (for the solo panel), and the group shows
        // one meter per disk - its temperature. Activity in MB/s is no longer among the rows: it came from the
        // drive itself, and drives are now asked once in ten minutes (see LhmIzvor).
        var diskovi = PoUredjaju(Grupa.Diskovi, (i, _) => $"Disk {i + 1}", ["Zauzeće"], ["Temperatura"], "za", "°C");

        kanali.Add(GrupaDiskova(diskovi, metar));

        // Fans live on the board and on the cards; the strip shows the first two the board gives.
        var ventilatori = sviSenzori.Where(s => s.Senzor.Grupa == Grupa.Hladjenje).ToList();
        var obrtaji = ventilatori.Where(s => s.Senzor.Jedinica == Jedinica.Obrtaj)
            .OrderBy(s => prvi?.Ovo(s.Indeks) is > 0 ? 0 : 1)   // stable: among the turning ones, the board's order
            .ToList();
        kanali.Add(new KanalVm($"{Grupa.Hladjenje}|", Tekst.T("Vent."),
            ventilatori.Select(s => s.Uredjaj).FirstOrDefault() ?? Tekst.T("Hlađenje"),
            new EkranVm(Grupa.Hladjenje, ventilatori),
            [obrtaji.Count > 0 ? new MeracVm(obrtaji[0], "1") : null, obrtaji.Count > 1 ? new MeracVm(obrtaji[1], "2") : null]));

        return kanali;
    }

    /// <summary>
    /// The disk group: one meter per disk, all in the quantity the user picked (right click on the strip, or the
    /// settings). Its key is the same with any choice, so a muted strip stays muted.
    /// </summary>
    public static KanalVm GrupaDiskova(IReadOnlyList<KanalVm> diskovi, string metar)
    {
        // The sensor's name arrives translated from the service ("Temperature" when the program speaks English), so
        // the choice is compared in the same language. Comparing "Temperatura" with an English list found no
        // thermometer at all and left the whole strip empty (a report, 19. 11. 2026).
        var trazeno = Takt.Tekst.T(metar);
        var meraci = diskovi.Select((d, i) =>
        {
            var senzor = d.Detalj.Senzori.FirstOrDefault(s => s.Ime == trazeno);
            return senzor is null ? null : new MeracVm(senzor, (i + 1).ToString());
        }).ToList();
        return new KanalVm($"{Grupa.Diskovi}|", Tekst.T("Diskovi"), GrupaOpis.Naslov(Grupa.Diskovi),
            diskovi.FirstOrDefault()?.Detalj ?? new EkranVm(Grupa.Diskovi, []), meraci, diskovi)
            { GlavnaVrsta = metar };
    }

    /// <summary>
    /// The disk strip during a game: only <paramref name="disk"/>, with one meter per quantity - temperature, read,
    /// write, lifetime (those the drive has). The other disks stay inside, so the solo panel can still show them.
    /// </summary>
    public static KanalVm DiskaIgre(IReadOnlyList<KanalVm> diskovi, KanalVm disk)
    {
        MeracVm? Merac(string ime, string oznaka) =>
            disk.Detalj.Senzori.FirstOrDefault(s => s.Ime == Takt.Tekst.T(ime)) is { } s ? new MeracVm(s, Takt.Tekst.T(oznaka)) : null;

        var grupa = new KanalVm($"{Grupa.Diskovi}|", Takt.Tekst.T("Disk igre"), disk.Uredjaj, disk.Detalj,
            [Merac("Temperatura", "°C"), Merac("Brzina čitanja", "čita"), Merac("Brzina upisa", "piše"), Merac("Životni vek", "vek")],
            diskovi)
        { GlavnaVrsta = "Temperatura", DiskIgre = disk };
        grupa.IzabraniPodkanal = disk;
        return grupa;
    }

    /// <summary>
    /// A rebuilt strip (another quantity, or the game's disk) takes over what the old one had: muted, solo, the lit
    /// clip and the chosen disk - a person who lit nothing should not see anything change but the meters.
    /// </summary>
    public void PreuzmiOd(KanalVm stari)
    {
        Utisan = stari.Utisan;
        Solo = stari.Solo;
        if (stari._clip is not null) { _clip = stari._clip; _clipKada = stari._clipKada; }
        PostaviZdravlje(stari.Zdravlje, stari._zdravljeNivo);
        if (DiskIgre is null && stari.IzabraniPodkanal is { } pod && Podkanali.Contains(pod)) IzabraniPodkanal = pod;
    }

    /// <summary>
    /// A meter from the first sensor with one of <paramref name="imena"/>, or - when a machine names its sensors
    /// differently (an older library, an untranslated one) - from the first sensor of the unit the meter is meant
    /// to show. Without that fallback a processor whose total load is called "CPU Total" left the strip empty
    /// while the solo panel had thirty-two cores to show.
    /// </summary>
    private static MeracVm? Merac(List<SenzorVm> senzori, string[] imena, string oznaka, Jedinica? umesto = null)
    {
        // The names are Serbian; the sensors may speak English (before 2. 12. 2026 the meter then fell back to
        // "the first percentage", which is not always the right one).
        foreach (var ime in imena)
            if (senzori.FirstOrDefault(s => Tekst.Isto(s.Ime, ime)) is { } nadjen)
                return new MeracVm(nadjen, oznaka);

        if (umesto is { } jedinica
            && senzori.FirstOrDefault(s => s.Senzor.Jedinica == jedinica) is { } kakavTakav)
            return new MeracVm(kakavTakav, oznaka);

        return null;
    }
}
