using System.Globalization;
using Takt.Merenje;

namespace Takt.Vm;

/// <summary>One game in a week: its time and its share of the week (the bar).</summary>
public sealed record RedNedelje(string Ime, string Vreme, double Udeo, string Opis);

/// <summary>
/// One week of playing (30. 11. 2026), Monday to Sunday: how long, what, how much power and which game was the
/// hardest on the computer - "Nedeljni pregled".
/// </summary>
public sealed class NedeljaSesija
{
    public NedeljaSesija(DateTime ponedeljak, IEnumerable<IzvestajSesije> sesije, NedeljaSesija? prethodna)
    {
        Od = ponedeljak;
        Sesije = sesije.OrderByDescending(s => s.Pocetak).ToList();
        Prethodna = prethodna;
    }

    public DateTime Od { get; }
    public DateTime Do => Od.AddDays(6);
    public IReadOnlyList<IzvestajSesije> Sesije { get; }

    /// <summary>The week before it, when it had sessions (for "više nego prošle nedelje").</summary>
    public NedeljaSesija? Prethodna { get; }

    public double UkupnoSekundi => Sesije.Sum(s => s.TrajanjeSekundi);

    /// <summary>Monday of the week <paramref name="dan"/> is in.</summary>
    public static DateTime Ponedeljak(DateTime dan) => dan.Date.AddDays(-(((int)dan.DayOfWeek + 6) % 7));

    /// <summary>"24. 11. - 30. 11. 2026."; "ova nedelja" in front for the current one.</summary>
    public string Naslov => $"{Od:d. M.} - {Do:d. M. yyyy.}";

    public bool Ova => Ponedeljak(DateTime.Now) == Od;

    public string Kratko => (Ova ? Tekst.T("ova nedelja") + " · " : "") + IzvestajSesije.Trajanje(UkupnoSekundi);

    public string Drugo => Tekst.P("{0} · {1}", SesijeVm.BrojSesija(Sesije.Count), BrojIgara(Igre.Count));

    /// <summary>"1 igra", "3 igre", "5 igara".</summary>
    public static string BrojIgara(int n) => n switch
    {
        _ when n % 10 == 1 && n % 100 != 11 => Tekst.P("{0} igra", n),
        _ when n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 => Tekst.P("{0} igre", n),
        _ => Tekst.P("{0} igara", n),
    };

    /// <summary>The week's games, the one played longest first, each with its share of the week.</summary>
    public IReadOnlyList<RedNedelje> Igre
    {
        get
        {
            double ukupno = Math.Max(1, UkupnoSekundi);
            return Sesije.GroupBy(s => s.Igra, StringComparer.OrdinalIgnoreCase)
                .Select(g => (Ime: g.First().Igra, Sekundi: g.Sum(s => s.TrajanjeSekundi), Sesije: g.ToList()))
                .OrderByDescending(g => g.Sekundi)
                .Select(g =>
                {
                    double fps = g.Sesije.Sum(s => s.ProsekFps * s.TrajanjeSekundi) / Math.Max(1, g.Sekundi);
                    return new RedNedelje(g.Ime, IzvestajSesije.Trajanje(g.Sekundi), g.Sekundi / ukupno,
                        Tekst.P("{0} · prosek {1} FPS", SesijeVm.BrojSesija(g.Sesije.Count), fps.ToString("0")));
                })
                .ToList();
        }
    }

    /// <summary>The week in plain sentences.</summary>
    public IReadOnlyList<string> Pregled
    {
        get
        {
            var redovi = new List<string>();
            int dana = Sesije.Select(s => s.Pocetak.Date).Distinct().Count();
            redovi.Add(Tekst.P("Igrano ukupno {0} u {1}, {2}", IzvestajSesije.Trajanje(UkupnoSekundi),
                SesijeVm.BrojSesija(Sesije.Count), BrojDana(dana)));

            if (Prethodna is { } pre)
            {
                double razlika = UkupnoSekundi - pre.UkupnoSekundi;
                redovi.Add(Math.Abs(razlika) < 600
                    ? Tekst.P("Koliko i prethodne nedelje ({0})", IzvestajSesije.Trajanje(pre.UkupnoSekundi))
                    : Tekst.P(razlika > 0 ? "{0} više nego prethodne nedelje ({1})" : "{0} manje nego prethodne nedelje ({1})",
                        IzvestajSesije.Trajanje(Math.Abs(razlika)), IzvestajSesije.Trajanje(pre.UkupnoSekundi)));
            }

            var najduza = Sesije.MaxBy(s => s.TrajanjeSekundi)!;
            var dan = najduza.Pocetak.ToString("dddd d. M.", Format.Kultura);
            if (!Tekst.JeEngleski) dan = dan.ToLower(Format.Kultura);
            redovi.Add(Tekst.P("Najduža sesija: {0}, {1} ({2})", najduza.Igra, najduza.TrajanjeTekst, dan));

            var saStrujom = Sesije.Where(s => s.EnergijaWh is not null).ToList();
            if (saStrujom.Count > 0)
            {
                double wh = saStrujom.Sum(s => s.EnergijaWh!.Value);
                redovi.Add(Tekst.P("Struja: {0} ≈ {1} din", IzvestajSesije.Energija(wh), IzvestajSesije.Dinara(wh)) +
                           (saStrujom.Count < Sesije.Count ? " " + Tekst.P("(u {0} koje je mere)", SesijeVm.BrojSesija(saStrujom.Count)) : ""));
            }

            if (NajtezaIgra() is { } najteza) redovi.Add(najteza);

            int zastoji = Sesije.Sum(s => s.Zastoji);
            if (zastoji > 0)
            {
                var najvise = Sesije.GroupBy(s => s.Igra, StringComparer.OrdinalIgnoreCase)
                    .Select(g => (Ime: g.First().Igra, NaSat: g.Sum(s => s.Zastoji) / Math.Max(1.0 / 60, g.Sum(s => s.TrajanjeSekundi) / 3600)))
                    .MaxBy(g => g.NaSat);
                redovi.Add(Tekst.P("Zastoja ukupno {0}; najviše ih ima {1} ({2} na sat)", zastoji, najvise.Ime, najvise.NaSat.ToString("0")));
            }

            return redovi;
        }
    }

    /// <summary>
    /// The game hardest on the computer: the highest average power of the processor and the graphics card, or -
    /// for sessions from before power was measured - the hottest graphics card.
    /// </summary>
    private string? NajtezaIgra()
    {
        var poIgri = Sesije.GroupBy(s => s.Igra, StringComparer.OrdinalIgnoreCase).ToList();
        var sa = poIgri
            .Select(g => (Ime: g.First().Igra, Sesije: g.Where(s => s.SnagaW is not null).ToList(),
                Gpu: g.Where(s => s.NajGpu is not null).Select(s => s.NajGpu!.Value).DefaultIfEmpty().Max()))
            .ToList();

        var poSnazi = sa.Where(g => g.Sesije.Count > 0)
            .Select(g => (g.Ime, g.Gpu, W: g.Sesije.Sum(s => s.SnagaW!.Value * s.TrajanjeSekundi) / Math.Max(1, g.Sesije.Sum(s => s.TrajanjeSekundi))))
            .MaxBy(g => g.W);
        if (poSnazi.Ime is not null)
            return Tekst.P("Najteža za računar: {0} (prosečno {1} W, grafička do {2} °C)", poSnazi.Ime, poSnazi.W.ToString("0"), poSnazi.Gpu.ToString("0"));

        var poToploti = sa.Where(g => g.Gpu > 0).MaxBy(g => g.Gpu);
        return poToploti.Ime is null ? null
            : Tekst.P("Najviše greje grafičku: {0} (do {1} °C)", poToploti.Ime, poToploti.Gpu.ToString("0"));
    }

    private static string BrojDana(int n) => n == 1 ? Tekst.T("jednog dana") : Tekst.P("{0} dana", n);

    /// <summary>The weeks with sessions, newest first. Public for a test.</summary>
    public static IReadOnlyList<NedeljaSesija> Napravi(IEnumerable<IzvestajSesije> sesije)
    {
        var nedelje = new List<NedeljaSesija>();
        NedeljaSesija? prethodna = null;
        foreach (var grupa in sesije.GroupBy(s => Ponedeljak(s.Pocetak)).OrderBy(g => g.Key))
        {
            // The week before counts only if it is really the week before; a gap of three weeks says nothing.
            var pre = prethodna?.Od == grupa.Key.AddDays(-7) ? prethodna : null;
            var nedelja = new NedeljaSesija(grupa.Key, grupa, pre);
            nedelje.Add(nedelja);
            prethodna = nedelja;
        }
        nedelje.Reverse();
        return nedelje;
    }
}
