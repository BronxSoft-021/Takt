using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;

namespace Takt.Vm;

/// <summary>One earlier session of the same game, as a row of the comparison table.</summary>
public sealed record RedPoredjenja(string Datum, string Trajanje, string Fps, string Low, string Gpu, string Struja,
    string Drajver, bool Ova, bool NoviDrajver);

/// <summary>The list of game sessions (newest first) and the report of the one chosen.</summary>
public sealed class SesijeVm : ObservableObject
{
    /// <summary>How many sessions of one game the table shows (newest first).</summary>
    public const int NajviseRedova = 12;

    private IzvestajSesije? _izabrana;
    private readonly Func<string, bool, IReadOnlyList<IzvestajSesije>>? _nijeIgra;

    /// <param name="nijeIgra">Marks a program "not a game" (and optionally moves its sessions to the Recycle Bin);
    /// gives back the sessions that are left.</param>
    public SesijeVm(IEnumerable<IzvestajSesije> sesije, Func<string, bool, IReadOnlyList<IzvestajSesije>>? nijeIgra = null)
    {
        Sesije = new ObservableCollection<IzvestajSesije>(sesije);
        _izabrana = Sesije.FirstOrDefault();
        _nijeIgra = nijeIgra;
    }

    public ObservableCollection<IzvestajSesije> Sesije { get; }

    public IzvestajSesije? Izabrana
    {
        get => _izabrana;
        set
        {
            if (!SetProperty(ref _izabrana, value)) return;
            OnPropertyChanged(nameof(IstaIgra));
            OnPropertyChanged(nameof(Poredjenje));
            OnPropertyChanged(nameof(ImaPoredjenje));
            OnPropertyChanged(nameof(NaslovPoredjenja));
        }
    }

    public bool Prazno => Sesije.Count == 0;

    /// <summary>How many saved sessions the program has (the question before "Nije igra" says it).</summary>
    public int BrojZa(string igra) => Sesije.Count(s => s.Igra.Equals(igra, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every session of the chosen one's game, newest first (the chosen one among them).</summary>
    private List<IzvestajSesije> Iste => Izabrana is { } izabrana
        ? Sesije.Where(s => s.Igra.Equals(izabrana.Igra, StringComparison.OrdinalIgnoreCase)).OrderByDescending(s => s.Pocetak).ToList()
        : [];

    /// <summary>The comparison needs at least one other session of the same game.</summary>
    public bool ImaPoredjenje => Iste.Count >= 2;

    public string NaslovPoredjenja => Izabrana is { } i ? Tekst.P("{0} kroz vreme", i.Igra) : "";

    /// <summary>
    /// The game across its sessions (30. 11. 2026), newest first: the table marks the chosen session and the one
    /// where the graphics driver changed since the session before it.
    /// </summary>
    public IReadOnlyList<RedPoredjenja> IstaIgra
    {
        get
        {
            var iste = Iste;
            var redovi = new List<RedPoredjenja>();
            for (int i = 0; i < iste.Count && i < NajviseRedova; i++)
            {
                var s = iste[i];
                var ranija = i + 1 < iste.Count ? iste[i + 1] : null;
                bool novi = s.Drajver is not null && ranija?.Drajver is not null && s.Drajver != ranija.Drajver;
                redovi.Add(new RedPoredjenja(
                    $"{s.Pocetak:d. M. HH:mm}",
                    s.TrajanjeTekst,
                    s.ProsekFps.ToString("0"),
                    s.Low1.ToString("0"),
                    s.NajGpu is { } g ? $"{g:0} °C" : Format.Nema,
                    s.EnergijaWh is { } wh ? (wh / 1000).ToString("0.00", Format.Kultura) + " kWh" : Format.Nema,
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

    /// <summary>"AMD Adrenalin 26.11.2" → "26.11.2" in the narrow table; the full name is in the report.</summary>
    public static string KratakDrajver(string? drajver) =>
        drajver is null ? Format.Nema : drajver.Split(' ').Last();

    /// <summary>The chosen session's program is not a game: Takt stops counting it, and the list is refreshed.</summary>
    public void NijeIgra(bool obrisiSesije)
    {
        if (_nijeIgra is null || Izabrana is not { } izabrana) return;

        var ostale = _nijeIgra(izabrana.Igra, obrisiSesije);
        Sesije.Clear();
        foreach (var s in ostale) Sesije.Add(s);
        Izabrana = Sesije.FirstOrDefault();
        OnPropertyChanged(nameof(Prazno));
    }
}
