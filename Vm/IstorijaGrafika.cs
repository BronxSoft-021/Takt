using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;

namespace Takt.Vm;

/// <summary>A range of the solo chart: "Uživo" (the last readings, as before), "1 h", "Dan", "7 dana".</summary>
public sealed record Raspon(string Naziv, int Sekundi)
{
    public bool Uzivo => Sekundi == 0;
}

/// <summary>
/// The solo chart over a longer range, from the history in the database (30. 11. 2026): until now the database
/// filled every minute and nothing on screen ever read it. The chart stays the same 120 points; each point is the
/// average of its slice of the range (30 s for an hour, 12 min for a day, 84 min for a week).
/// </summary>
public sealed class IstorijaGrafika : ObservableObject
{
    public const int Tacaka = 120;

    /// <summary>A minute is written once; an empty slice takes the last value if it is at most this old.</summary>
    public const long Praznina = 150;

    public static readonly Raspon[] Opcije =
    [
        new(Tekst.T("Uživo"), 0),
        new(Tekst.T("1 h"), 3600),
        new(Tekst.T("Dan"), 86_400),
        new(Tekst.T("7 dana"), 7 * 86_400),
    ];

    private Raspon _raspon = Opcije[0];
    private Prsten? _prsten;
    private int _tik;
    private string _poruka = "";
    private string? _ucitanKljuc;
    private Raspon? _ucitanRaspon;
    private DateTime _ucitanoU = DateTime.MinValue;
    private bool _ucitava;

    public Raspon[] OpcijeRaspona => Opcije;

    public Raspon Raspon
    {
        get => _raspon;
        set
        {
            if (value is null || !SetProperty(ref _raspon, value)) return;
            OnPropertyChanged(nameof(Uzivo));
            OnPropertyChanged(nameof(Perioda));
            Poruka = "";
        }
    }

    public bool Uzivo => _raspon.Uzivo;

    /// <summary>The chart of the range; null until the first load.</summary>
    public Prsten? Prsten
    {
        get => _prsten;
        private set => SetProperty(ref _prsten, value);
    }

    /// <summary>Seconds per point, for the chart's "pre 7 dana" and the time under the mouse.</summary>
    public int Perioda => Math.Max(1, _raspon.Sekundi / Tacaka);

    public int Tik
    {
        get => _tik;
        private set => SetProperty(ref _tik, value);
    }

    /// <summary>Why the chart is empty ("istorija je isključena"…); empty when it has something to show.</summary>
    public string Poruka
    {
        get => _poruka;
        private set
        {
            if (!SetProperty(ref _poruka, value)) return;
            OnPropertyChanged(nameof(ImaPoruku));
        }
    }

    public bool ImaPoruku => !Uzivo && _poruka.Length > 0;

    /// <summary>
    /// Called on every reading while the solo panel is open: loads again when the sensor or the range changed, and
    /// once a minute otherwise (a new row arrives once a minute). The query runs in the background.
    /// </summary>
    /// <param name="kljuc">The sensor's key in the database; null when no sensor is chosen.</param>
    /// <param name="baza">Which database: the service's, or the window's own.</param>
    /// <param name="istorijaUkljucena">False: nothing is written, and the message says where to turn it on.</param>
    public void Osvezi(string? kljuc, string baza, bool istorijaUkljucena, int dana, Action<Action> naNiti)
    {
        if (Uzivo || kljuc is null || _ucitava) return;

        bool isto = kljuc == _ucitanKljuc && ReferenceEquals(_raspon, _ucitanRaspon);
        if (isto && DateTime.Now - _ucitanoU < TimeSpan.FromMinutes(1)) return;

        var raspon = _raspon;
        _ucitava = true;
        _ucitanKljuc = kljuc;
        _ucitanRaspon = raspon;
        _ucitanoU = DateTime.Now;

        Task.Run(() =>
        {
            long sada = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            List<(long Vreme, double Vrednost)> uzorci;
            try
            {
                uzorci = Podaci.Baza.CitajSamo(baza, kljuc, sada - raspon.Sekundi - Praznina, sada);
            }
            catch (Exception ex)
            {
                Dnevnik.Greska("Čitanje istorije za grafikon", ex);
                uzorci = [];
            }

            var tacke = UTacke(uzorci, sada - raspon.Sekundi, sada, Tacaka);
            naNiti(() =>
            {
                _ucitava = false;
                if (!ReferenceEquals(raspon, _raspon) || kljuc != _ucitanKljuc) return;

                var prsten = new Prsten(Tacaka);
                foreach (var t in tacke) prsten.Dodaj(t);
                Prsten = prsten;
                Poruka = tacke.Any(t => t is not null) ? ""
                    : !istorijaUkljucena ? Tekst.T("Istorija je isključena: uključi „Čuvaj istoriju“ u Podešavanjima. Čuva se jedan red u minuti.")
                    : Tekst.P("Za ovaj raspon još nema zapisa (čuva se jedan red u minuti, {0} dana).", dana);
                Tik++;
            });
        });
    }

    /// <summary>
    /// <paramref name="tacaka"/> points between <paramref name="od"/> and <paramref name="doVreme"/> (seconds): each
    /// the average of the rows in its slice. An empty slice takes the last value seen if it is at most
    /// <see cref="Praznina"/> old - one row a minute would otherwise leave every other point of an hour empty - and
    /// stays empty (a break in the line) when the computer was off. Public for a test.
    /// </summary>
    public static double?[] UTacke(IReadOnlyList<(long Vreme, double Vrednost)> uzorci, long od, long doVreme, int tacaka)
    {
        var tacke = new double?[tacaka];
        double korak = (double)(doVreme - od) / tacaka;
        if (korak <= 0) return tacke;

        var zbir = new double[tacaka];
        var broj = new int[tacaka];
        double? prethodna = null;
        long prethodnaU = long.MinValue;

        // Rows before the range only seed the "last value" of the first slice.
        foreach (var (vreme, vrednost) in uzorci)
        {
            if (vreme < od) { prethodna = vrednost; prethodnaU = vreme; continue; }
            int i = (int)Math.Min(tacaka - 1, (vreme - od) / korak);
            zbir[i] += vrednost;
            broj[i]++;
        }

        int red = 0;
        var poVremenu = uzorci.Where(u => u.Vreme >= od).ToList();
        for (int i = 0; i < tacaka; i++)
        {
            long kraj = od + (long)((i + 1) * korak);
            if (broj[i] > 0)
            {
                tacke[i] = zbir[i] / broj[i];
            }
            else if (prethodna is not null && kraj - prethodnaU <= Praznina + (long)korak)
            {
                tacke[i] = prethodna;
            }

            // The last real row up to the end of this slice.
            while (red < poVremenu.Count && poVremenu[red].Vreme <= kraj)
            {
                prethodna = poVremenu[red].Vrednost;
                prethodnaU = poVremenu[red].Vreme;
                red++;
            }
        }

        return tacke;
    }
}
