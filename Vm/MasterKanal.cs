using Takt.Merenje;

namespace Takt.Vm;

/// <summary>
/// The master channel (14. 12. 2026), as on a mixing desk the last strip on the right: the power the processor and
/// the graphics card draw together, and the temperature of the hottest part (processor, graphics card or a drive).
/// Its two values are worked out from the others at every reading and laid after the source's own values, so the
/// console, the solo panel and a played-back session treat them like any sensor. It is not written to the history.
/// </summary>
public sealed class MasterKanal
{
    public const string Kljuc = "Master|";

    private readonly int[] _snaga, _toplota;
    private readonly int _n;
    private double? _snagaMin, _snagaMax, _toplotaMin, _toplotaMax;
    private DateTime _poslednje;

    private MasterKanal(int n, int[] snaga, int[] toplota, int kapacitet)
    {
        _n = n;
        _snaga = snaga;
        _toplota = toplota;
        Snaga = new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Master, Tekst.T("Procesor + grafička"), Tekst.T("Ukupna potrošnja"), "takt/master/snaga"),
            Jedinica.Vat), n, new Prsten(kapacitet));
        Toplota = new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Master, Tekst.T("Ceo računar"), Tekst.T("Najtopliji deo"), "takt/master/toplota"),
            Jedinica.Celzijus), n + 1, new Prsten(kapacitet));
        Kanal = new KanalVm(Kljuc, "MASTER", Tekst.T("Procesor + grafička"), new EkranVm(Grupa.Master, [Snaga, Toplota]),
            [new MeracVm(Snaga, "W"), new MeracVm(Toplota, "°C")]);
    }

    public SenzorVm Snaga { get; }
    public SenzorVm Toplota { get; }
    public KanalVm Kanal { get; }

    /// <summary>
    /// The master for this list of sensors; null when the parts give neither power nor temperature (then the strip
    /// would only stand empty).
    /// </summary>
    public static MasterKanal? Napravi(IReadOnlyList<Senzor> senzori, int kapacitet)
    {
        var snaga = new List<int>();
        var toplota = new List<int>();
        for (int i = 0; i < senzori.Count; i++)
        {
            var s = senzori[i];
            switch (s.Grupa)
            {
                case Grupa.Procesor when s.Jedinica == Jedinica.Vat && Tekst.Isto(s.Ime, "Potrošnja paketa"):
                case Grupa.Grafika when s.Jedinica == Jedinica.Vat && Tekst.Isto(s.Ime, "Potrošnja"):
                    snaga.Add(i);
                    break;
                case Grupa.Procesor when s.Jedinica == Jedinica.Celzijus &&
                                        (Tekst.Isto(s.Ime, "Temperatura procesora") || Tekst.Isto(s.Ime, "Temperatura paketa")):
                case Grupa.Grafika when s.Jedinica == Jedinica.Celzijus && Tekst.Isto(s.Ime, "Temperatura"):
                case Grupa.Diskovi when s.Jedinica == Jedinica.Celzijus && Tekst.Isto(s.Ime, "Temperatura"):
                    toplota.Add(i);
                    break;
            }
        }

        return snaga.Count == 0 && toplota.Count == 0 ? null : new MasterKanal(senzori.Count, [.. snaga], [.. toplota], kapacitet);
    }

    /// <summary>
    /// The reading with the master's two values after the source's own (and their lowest and highest so far).
    /// The chart's ring gets a value once per reading, however often the console is redrawn.
    /// </summary>
    public (Snimak Snimak, double?[] Najmanje, double?[] Najvise) Dopuni(Snimak snimak, double?[] najmanje, double?[] najvise)
    {
        double? snaga = null, toplota = null;
        foreach (var i in _snaga)
            if (snimak.Ovo(i) is { } w and > 0 and < 2000) snaga = (snaga ?? 0) + w;
        foreach (var i in _toplota)
            if (snimak.Ovo(i) is { } t and > 0 and < 150 && (toplota is null || t > toplota)) toplota = t;

        if (snaga is { } s) { _snagaMin = Math.Min(_snagaMin ?? s, s); _snagaMax = Math.Max(_snagaMax ?? s, s); }
        if (toplota is { } c) { _toplotaMin = Math.Min(_toplotaMin ?? c, c); _toplotaMax = Math.Max(_toplotaMax ?? c, c); }

        if (snimak.Vreme != _poslednje)
        {
            _poslednje = snimak.Vreme;
            Snaga.Prsten.Dodaj(snaga);
            Toplota.Prsten.Dodaj(toplota);
        }

        var vrednosti = new double?[_n + 2];
        Array.Copy(snimak.Vrednosti, vrednosti, Math.Min(_n, snimak.Vrednosti.Length));
        vrednosti[_n] = snaga;
        vrednosti[_n + 1] = toplota;
        return (new Snimak(snimak.Vreme, vrednosti), Prosiri(najmanje, _snagaMin, _toplotaMin), Prosiri(najvise, _snagaMax, _toplotaMax));
    }

    private double?[] Prosiri(double?[] niz, double? a, double? b)
    {
        var novi = new double?[_n + 2];
        Array.Copy(niz, novi, Math.Min(_n, niz.Length));
        novi[_n] = a;
        novi[_n + 1] = b;
        return novi;
    }
}
