using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>
/// A recorded session played back on the console (14. 12. 2026): the meters, the clip lights and the Game channel
/// move as they did then, at 1×, 10× or 60×, and the slider jumps anywhere in it. The live readings go on in the
/// background (history, service); only what the console shows is taken from the recording. A game that starts
/// meanwhile ends the playback.
/// </summary>
public sealed class ReprodukcijaVm : ObservableObject
{
    private readonly ZapisSesije _zapis;
    private IReadOnlyList<Senzor>? _lista;
    private int[] _kolone = [];
    private double?[] _najmanje = [], _najvise = [];
    private double _pozicija;
    private bool _svira = true;
    private string _brzina = Brzine[0];

    public static readonly string[] Brzine = ["1×", "10×", "60×"];

    public ReprodukcijaVm(ZapisSesije zapis) => _zapis = zapis;

    public string Igra => _zapis.Igra;

    public string Naslov => Tekst.P("Reprodukcija: {0}, {1}", _zapis.Igra, Format.DanGodinaVreme(_zapis.Pocetak));

    public double Trajanje => _zapis.Trajanje;

    public string[] OpcijeBrzine => Brzine;

    public string Brzina
    {
        get => _brzina;
        set { if (value is not null) SetProperty(ref _brzina, value); }
    }

    public double Puta => _brzina switch { "10×" => 10, "60×" => 60, _ => 1 };

    public bool Svira
    {
        get => _svira;
        set
        {
            if (!SetProperty(ref _svira, value)) return;
            OnPropertyChanged(nameof(DugmeTekst));
        }
    }

    /// <summary>"❚❚" while it plays, "▶" when it stands (and "↺" at the end).</summary>
    public string DugmeTekst => _svira ? "❚❚" : _pozicija >= Trajanje ? "↺" : "▶";

    /// <summary>Seconds from the start of the session; the slider is bound to it.</summary>
    public double Pozicija
    {
        get => _pozicija;
        set
        {
            value = Math.Clamp(value, 0, Trajanje);
            if (!SetProperty(ref _pozicija, value)) return;
            OnPropertyChanged(nameof(VremeTekst));
            OnPropertyChanged(nameof(DugmeTekst));
        }
    }

    /// <summary>"21:14:05 · 0:42:10 / 1:45:00"</summary>
    public string VremeTekst =>
        $"{_zapis.Pocetak.AddSeconds(_pozicija):HH:mm:ss} · {Sat(_pozicija)} / {Sat(Trajanje)}";

    private static string Sat(double sekundi)
    {
        var t = TimeSpan.FromSeconds(Math.Round(sekundi));
        return $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
    }

    /// <summary>Moves on by <paramref name="sekundi"/> of real time; stops at the end.</summary>
    public void Napred(double sekundi)
    {
        if (!_svira) return;
        Pozicija = _pozicija + sekundi * Puta;
        if (_pozicija >= Trajanje) Svira = false;
    }

    public void PustiIliStani()
    {
        if (!_svira && _pozicija >= Trajanje) Pozicija = 0;
        Svira = !_svira;
    }

    /// <summary>
    /// The recorded values laid on the console's own sensor list, with each sensor's lowest and highest in the
    /// whole recording. The list is matched by key again whenever the console was rebuilt.
    /// </summary>
    public (Snimak Snimak, double?[] Najmanje, double?[] Najvise) Stanje(IReadOnlyList<Senzor> senzori)
    {
        if (!ReferenceEquals(senzori, _lista)) Mapiraj(senzori);

        var red = _zapis.Red(_pozicija);
        var vrednosti = new double?[senzori.Count];
        if (red is not null)
            for (int i = 0; i < _kolone.Length; i++)
                vrednosti[i] = red.Vrednost(_kolone[i]);

        return (new Snimak(_zapis.Pocetak.AddSeconds(red?.Sekunda ?? 0), vrednosti), _najmanje, _najvise);
    }

    /// <summary>The game as it was at this second, for the Game channel and the Scene.</summary>
    public Protokol.Igra? Kadrovi()
    {
        if (_zapis.Red(_pozicija) is not { Fps: { } fps } red || fps <= 0) return null;
        return new Protokol.Igra(-1, _zapis.Igra, null, fps, 1000 / fps, red.NajviseMs ?? 0, red.Low ?? 0, red.Zastoji);
    }

    private void Mapiraj(IReadOnlyList<Senzor> senzori)
    {
        _lista = senzori;
        var poKljucu = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < _zapis.Senzori.Count; i++) poKljucu.TryAdd(_zapis.Senzori[i].Kljuc, i);

        _kolone = new int[senzori.Count];
        _najmanje = new double?[senzori.Count];
        _najvise = new double?[senzori.Count];
        for (int i = 0; i < senzori.Count; i++)
        {
            int kolona = poKljucu.TryGetValue(senzori[i].Kljuc.Tekst, out var k) ? k : -1;
            _kolone[i] = kolona;
            if (kolona < 0) continue;
            foreach (var red in _zapis.Redovi)
                if (red.Vrednost(kolona) is { } v)
                {
                    if (_najmanje[i] is null || v < _najmanje[i]) _najmanje[i] = v;
                    if (_najvise[i] is null || v > _najvise[i]) _najvise[i] = v;
                }
        }
    }
}
