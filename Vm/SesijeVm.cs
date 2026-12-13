using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;

namespace Takt.Vm;

/// <summary>One session as a row of its game's table; a click on it shows its report.</summary>
public sealed record RedPoredjenja(IzvestajSesije Sesija, string Datum, string Trajanje, string Fps, string Low, string Gpu,
    string Struja, string Drajver, bool Ova, bool NoviDrajver)
{
    /// <summary>The person's label, shown in the driver's column when there is one.</summary>
    public string DrajverIliOznaka => Sesija.Oznaka ?? Drajver;

    public bool ImaOznaku => Sesija.Oznaka is not null;
}

/// <summary>
/// One game in the list on the left (30. 11. 2026, the user's wish): every session of it together - how many, how
/// long in all, when last - instead of a row per session where the same game repeated ten times.
/// </summary>
public sealed class IgraSesija
{
    public IgraSesija(string ime, IEnumerable<IzvestajSesije> sesije)
    {
        Ime = ime;
        Sesije = sesije.OrderByDescending(s => s.Pocetak).ToList();
    }

    public string Ime { get; }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<IzvestajSesije> Sesije { get; }

    public IzvestajSesije Poslednja => Sesije[0];

    public double UkupnoSekundi => Sesije.Sum(s => s.TrajanjeSekundi);

    /// <summary>Average FPS weighted by the time played: an hour counts more than a five-minute try.</summary>
    public double ProsekFps => UkupnoSekundi > 0 ? Sesije.Sum(s => s.ProsekFps * s.TrajanjeSekundi) / UkupnoSekundi : 0;

    public double ProsekLow => UkupnoSekundi > 0 ? Sesije.Sum(s => s.Low1 * s.TrajanjeSekundi) / UkupnoSekundi : 0;

    /// <summary>"10 sesija · 12 h 5 min"</summary>
    public string Kratko => $"{SesijeVm.BrojSesija(Sesije.Count)} · {IzvestajSesije.Trajanje(UkupnoSekundi)}";

    /// <summary>"poslednja 27. 11. · prosek 85 FPS"</summary>
    public string Drugo => Tekst.P("poslednja {0} · prosek {1} FPS", Format.Dan(Poslednja.Pocetak), ProsekFps.ToString("0"));

    /// <summary>The game's overview in plain sentences, above its table.</summary>
    public IReadOnlyList<string> Pregled
    {
        get
        {
            var prva = Sesije[^1];
            var redovi = new List<string>
            {
                Sesije.Count == 1
                    ? Tekst.P("Igrano {0}, {1}", IzvestajSesije.Trajanje(UkupnoSekundi), Format.DanGodina(prva.Pocetak))
                    : Tekst.P("Igrano ukupno {0} u {1}, od {2} do {3}", IzvestajSesije.Trajanje(UkupnoSekundi),
                        SesijeVm.BrojSesija(Sesije.Count), Format.Dan(prva.Pocetak), Format.Dan(Poslednja.Pocetak)),
                Tekst.P("Prosečno {0} FPS, 1% low {1} FPS (po vremenu igranja)", ProsekFps.ToString("0"), ProsekLow.ToString("0")),
            };

            if (Sesije.Count > 1)
            {
                var najbolja = Sesije.MaxBy(s => s.ProsekFps)!;
                var najslabija = Sesije.MinBy(s => s.ProsekFps)!;
                redovi.Add(Tekst.P("Najbolja sesija {0} ({1} FPS), najslabija {2} ({3} FPS)",
                    Format.Dan(najbolja.Pocetak), najbolja.ProsekFps.ToString("0"), Format.Dan(najslabija.Pocetak), najslabija.ProsekFps.ToString("0")));
            }

            if (Sesije.Where(s => s.NajGpu is not null).MaxBy(s => s.NajGpu) is { NajGpu: { } gpu } topla)
                redovi.Add(Tekst.P("Grafička najtoplija {0} °C ({1})", gpu.ToString("0"), Format.Dan(topla.Pocetak)));

            var saStrujom = Sesije.Where(s => s.EnergijaWh is not null).ToList();
            if (saStrujom.Count > 0)
            {
                double wh = saStrujom.Sum(s => s.EnergijaWh!.Value);
                redovi.Add(Tekst.P("Struja: {0} ≈ {1} din", IzvestajSesije.Energija(wh), IzvestajSesije.Dinara(wh)) +
                           (saStrujom.Count < Sesije.Count ? " " + Tekst.P("(u {0} koje je mere)", SesijeVm.BrojSesija(saStrujom.Count)) : ""));
            }

            if (Poslednja.Drajver is { } drajver) redovi.Add(Tekst.P("Drajver grafičke: {0}", drajver));
            return redovi;
        }
    }
}

/// <summary>
/// The game sessions: one entry per game on the left; on the right that game's overview and table, and the report of
/// the session chosen in the table.
/// </summary>
public sealed class SesijeVm : ObservableObject
{
    private IgraSesija? _izabranaIgra;
    private IzvestajSesije? _izabrana;
    private NedeljaSesija? _izabranaNedelja;
    private string _pogled = Pogledi[0];

    /// <summary>The two ways to look at the sessions: by game, or week by week (30. 11. 2026).</summary>
    public static readonly string[] Pogledi = [Tekst.T("Po igrama"), Tekst.T("Po nedeljama")];

    public string[] OpcijePogleda => Pogledi;

    public string Pogled
    {
        get => _pogled;
        set
        {
            if (value is null || !SetProperty(ref _pogled, value)) return;
            OnPropertyChanged(nameof(PoNedeljama));
            OnPropertyChanged(nameof(PoIgrama));
        }
    }

    public bool PoNedeljama => _pogled == Pogledi[1];
    public bool PoIgrama => !PoNedeljama;

    /// <summary>Weeks with sessions, the newest first.</summary>
    public ObservableCollection<NedeljaSesija> Nedelje { get; } = [];

    public NedeljaSesija? IzabranaNedelja
    {
        get => _izabranaNedelja;
        set => SetProperty(ref _izabranaNedelja, value);
    }
    private readonly Func<string, bool, IReadOnlyList<IzvestajSesije>>? _nijeIgra;

    /// <param name="nijeIgra">Marks a program "not a game" (and optionally moves its sessions to the Recycle Bin);
    /// gives back the sessions that are left.</param>
    private readonly SnimacSesije? _snimac;
    private readonly Func<IzvestajSesije, string, string?>? _pusti;
    private string _oznaka = "";

    /// <param name="snimac">The recorder whose files these are: labels are saved and recordings found through it
    /// (null for probe sessions, which have no files).</param>
    /// <param name="pusti">Plays a session on the console; gives a reason when it cannot.</param>
    public SesijeVm(IEnumerable<IzvestajSesije> sesije, Func<string, bool, IReadOnlyList<IzvestajSesije>>? nijeIgra = null,
        SnimacSesije? snimac = null, Func<IzvestajSesije, string, string?>? pusti = null)
    {
        _nijeIgra = nijeIgra;
        _snimac = snimac;
        _pusti = pusti;
        Napuni(sesije);
    }

    /// <summary>The chosen session has a second-by-second recording: it can be played and exported.</summary>
    public string? Zapis => Izabrana is { } s ? _snimac?.Zapis(s) : null;

    public bool ImaZapis => Zapis is not null;

    /// <summary>Sessions recorded from 14. 12. 2026 on say why they stuttered.</summary>
    public bool ImaUzroke => Izabrana?.Uzroci is { } u && u.Objasnjenje.Count > 0;

    /// <summary>Plays the chosen session on the console; a reason when it cannot (shown to the person).</summary>
    public string? Pusti() => Izabrana is { } s && Zapis is { } fajl && _pusti is { } pusti ? pusti(s, fajl) : null;

    /// <summary>The label being typed for the chosen session; saved by <see cref="SacuvajOznaku"/>.</summary>
    public string Oznaka
    {
        get => _oznaka;
        set => SetProperty(ref _oznaka, value ?? "");
    }

    /// <summary>Labels can be written only to sessions that have a file (not the probe ones).</summary>
    public bool MozeOznaka => _snimac is not null;

    /// <summary>Writes the label into the chosen session's report and shows the list again with it.</summary>
    public void SacuvajOznaku()
    {
        if (_snimac is null || Izabrana is not { } ova) return;
        var nova = _oznaka.Trim();
        if (nova == (ova.Oznaka ?? "")) return;
        if (_snimac.Oznaci(ova, nova) is not { } sacuvana) return;

        var igra = IzabranaIgra?.Ime;
        Napuni(_snimac.Ucitaj());
        IzabranaIgra = Igre.FirstOrDefault(i => i.Ime == igra) ?? IzabranaIgra;
        Izabrana = IzabranaIgra?.Sesije.FirstOrDefault(s => s.Pocetak == sacuvana.Pocetak) ?? Izabrana;
    }

    /// <summary>Games, the one played last first.</summary>
    public ObservableCollection<IgraSesija> Igre { get; } = [];

    public IgraSesija? IzabranaIgra
    {
        get => _izabranaIgra;
        set
        {
            if (!SetProperty(ref _izabranaIgra, value)) return;
            Izabrana = value?.Poslednja;
        }
    }

    /// <summary>The session whose report is shown: the game's newest, or the row clicked in its table.</summary>
    public IzvestajSesije? Izabrana
    {
        get => _izabrana;
        set
        {
            if (!SetProperty(ref _izabrana, value)) return;
            OnPropertyChanged(nameof(IstaIgra));
            OnPropertyChanged(nameof(Poredjenje));
            OnPropertyChanged(nameof(ImaPoredjenje));
            OnPropertyChanged(nameof(NaslovSesije));
            OnPropertyChanged(nameof(Zapis));
            OnPropertyChanged(nameof(ImaZapis));
            OnPropertyChanged(nameof(ImaUzroke));
            Oznaka = value?.Oznaka ?? "";
        }
    }

    public bool Prazno => Igre.Count == 0;

    /// <summary>"Sesija 26. 11. 2026. 14:02"</summary>
    public string NaslovSesije => Izabrana is { } s ? Tekst.P("Sesija {0}", Format.DanGodinaVreme(s.Pocetak)) : "";

    /// <summary>How many saved sessions the program has (the question before "Nije igra" says it).</summary>
    public int BrojZa(string igra) =>
        Igre.FirstOrDefault(i => i.Ime.Equals(igra, StringComparison.OrdinalIgnoreCase))?.Sesije.Count ?? 0;

    private IReadOnlyList<IzvestajSesije> Iste => _izabranaIgra?.Sesije ?? [];

    /// <summary>The comparison needs at least one other session of the same game.</summary>
    public bool ImaPoredjenje => Iste.Count >= 2;

    /// <summary>
    /// The game's sessions, newest first: the table marks the chosen one and the one where the graphics driver
    /// changed since the session before it.
    /// </summary>
    public IReadOnlyList<RedPoredjenja> IstaIgra
    {
        get
        {
            var iste = Iste;
            var redovi = new List<RedPoredjenja>(iste.Count);
            for (int i = 0; i < iste.Count; i++)
            {
                var s = iste[i];
                var ranija = i + 1 < iste.Count ? iste[i + 1] : null;
                bool novi = s.Drajver is not null && ranija?.Drajver is not null && s.Drajver != ranija.Drajver;
                redovi.Add(new RedPoredjenja(
                    s,
                    Format.DanVreme(s.Pocetak),
                    s.TrajanjeTekst,
                    s.ProsekFps.ToString("0"),
                    s.Low1.ToString("0"),
                    s.NajGpu is { } g ? $"{g:0} °C" : Format.Nema,
                    s.EnergijaWh is { } wh ? IzvestajSesije.Energija(wh) : Format.Nema,
                    KratakDrajver(s.Drajver),
                    ReferenceEquals(s, Izabrana),
                    novi));
            }
            return redovi;
        }
    }

    /// <summary>
    /// The chosen session against the average of the game's other sessions, in plain sentences: frames, the worst
    /// frames, the graphics card's heat, and a driver that changed since the session before.
    /// </summary>
    public IReadOnlyList<string> Poredjenje
    {
        get
        {
            if (Izabrana is not { } ova) return [];
            var ostale = Iste.Where(s => !ReferenceEquals(s, ova)).ToList();
            if (ostale.Count == 0) return [];

            var recenice = new List<string>
            {
                Tekst.P("Prema proseku ostalih sesija ove igre ({0}):", ostale.Count),
                Razlika(Tekst.T("Prosečan FPS"), ova.ProsekFps, ostale.Average(s => s.ProsekFps), "FPS", 1),
                Razlika(Tekst.T("1% low"), ova.Low1, ostale.Average(s => s.Low1), "FPS", 1),
            };

            var gpu = ostale.Where(s => s.NajGpu is not null).Select(s => s.NajGpu!.Value).ToList();
            if (ova.NajGpu is { } g && gpu.Count > 0)
                recenice.Add(Razlika(Tekst.T("Grafička najtoplija"), g, gpu.Average(), "°C", 1));

            // The person's label: the sessions that carry it against the rest ("FSR uključen" against without).
            if (ova.Oznaka is { } oznaka)
            {
                var sa = Iste.Where(s => s.Oznaka == oznaka).ToList();
                var bez = Iste.Where(s => s.Oznaka != oznaka).ToList();
                if (bez.Count > 0)
                    recenice.Add(Tekst.P("Sa oznakom „{0}“ ({1}): prosečno {2} FPS, 1% low {3}. Ostale ({4}): {5} FPS, 1% low {6}.",
                        oznaka, BrojSesija(sa.Count), sa.Average(s => s.ProsekFps).ToString("0"), sa.Average(s => s.Low1).ToString("0"),
                        BrojSesija(bez.Count), bez.Average(s => s.ProsekFps).ToString("0"), bez.Average(s => s.Low1).ToString("0")));
            }

            var pre = Iste.SkipWhile(s => !ReferenceEquals(s, ova)).Skip(1).FirstOrDefault();
            if (ova.Drajver is not null && pre?.Drajver is not null && ova.Drajver != pre.Drajver)
                recenice.Add(Tekst.P("Novi drajver grafičke od prošle sesije: {0} → {1}", KratakDrajver(pre.Drajver), KratakDrajver(ova.Drajver)));

            return recenice;
        }
    }

    /// <summary>"Prosečan FPS: 58 FPS, za 4 više (prosek 54)". Within ±<paramref name="prag"/> it says "kao i obično".</summary>
    public static string Razlika(string sta, double ova, double prosek, string jedinica, double prag)
    {
        double d = ova - prosek;
        string kako = Math.Abs(d) < prag
            ? Tekst.T("kao i obično")
            : Tekst.P(d > 0 ? "za {0} više" : "za {0} manje", $"{Math.Abs(d):0}");
        return $"{sta}: {ova:0} {jedinica}, {kako} ({Tekst.P("prosek {0}", $"{prosek:0}")})";
    }

    /// <summary>"1 sesija", "3 sesije", "10 sesija".</summary>
    public static string BrojSesija(int n) => n switch
    {
        _ => Tekst.Broj(n, "{0} sesija", "{0} sesije", "{0} sesija", "{0} session", "{0} sessions"),
    };

    /// <summary>"AMD Adrenalin 26.11.2" → "26.11.2" in the narrow table; the full name is in the report.</summary>
    public static string KratakDrajver(string? drajver) =>
        drajver is null ? Format.Nema : drajver.Split(' ').Last();

    /// <summary>The chosen game is not a game: Takt stops counting it, and the list is refreshed.</summary>
    public void NijeIgra(bool obrisiSesije)
    {
        if (_nijeIgra is null || IzabranaIgra is not { } igra) return;
        Napuni(_nijeIgra(igra.Ime, obrisiSesije));
    }

    private void Napuni(IEnumerable<IzvestajSesije> sesije)
    {
        Igre.Clear();
        foreach (var igra in sesije
                     .GroupBy(s => s.Igra, StringComparer.OrdinalIgnoreCase)
                     .Select(g => new IgraSesija(g.First().Igra, g))
                     .OrderByDescending(i => i.Poslednja.Pocetak))
            Igre.Add(igra);

        _izabranaIgra = null;
        IzabranaIgra = Igre.FirstOrDefault();


        Nedelje.Clear();
        foreach (var nedelja in NedeljaSesija.Napravi(Igre.SelectMany(i => i.Sesije))) Nedelje.Add(nedelja);
        IzabranaNedelja = Nedelje.FirstOrDefault();
        OnPropertyChanged(nameof(Prazno));
    }
}
