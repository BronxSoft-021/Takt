using System.IO.Pipes;
using System.Text;
using Takt.Merenje;

namespace Takt.Sistem;

/// <summary>
/// The window's side of the helper: a read-only view of the sensors another process reads as administrator.
/// Connecting is quick and may fail (no helper running), in which case the caller falls back to reading
/// whatever this account can read by itself.
/// </summary>
public sealed class PomocnikKlijent : IIzvorSenzora
{
    private readonly NamedPipeClientStream _cev;
    private readonly StreamReader _citalac;
    private readonly List<Senzor> _senzori = [];
    private readonly object _brava = new();
    private Snimak? _poslednji;
    private string? _poruka;
    private volatile bool _radi = true;

    private PomocnikKlijent(NamedPipeClientStream cev, StreamReader citalac, List<Senzor> senzori, string? izvor)
    {
        _cev = cev;
        _citalac = citalac;
        _senzori = senzori;
        Izvor = izvor;
    }

    /// <summary>"usluga" when a service serves, "pomocnik" for the temporary helper, null for an old build.</summary>
    public string? Izvor { get; }

    /// <summary>The service writes the history itself; when it serves, the window must not write it a second time.</summary>
    public bool JeUsluga => Izvor == Protokol.Usluga;

    public string Naziv => JeUsluga ? "Pravi senzori (usluga)" : "Pravi senzori (pomoćnik)";
    public bool Pravi => true;
    public IReadOnlyList<Senzor> Senzori => _senzori;

    public string? Poruka
    {
        get { lock (_brava) return _poruka; }
    }

    /// <summary>Tries to reach a running helper. Null when there is none - that is not an error.</summary>
    public static PomocnikKlijent? Probaj(int cekanjeMs = 300)
    {
        NamedPipeClientStream? cev = null;

        try
        {
            cev = new NamedPipeClientStream(".", Cev.Ime, PipeDirection.In);
            cev.Connect(cekanjeMs);

            var citalac = new StreamReader(cev, new UTF8Encoding(false));
            var prva = citalac.ReadLine();
            var poruka = prva is null ? null : Protokol.Citaj(prva);

            if (poruka is not { Vrsta: Protokol.SpisakVrsta, Senzori: { } opisi })
            {
                cev.Dispose();
                return null;
            }

            var senzori = new List<Senzor>(opisi.Length);
            foreach (var opis in opisi)
            {
                if (!Enum.TryParse<Grupa>(opis.Grupa, out var grupa))
                {
                    Dnevnik.Upisi("Pomoćnik: nepoznata grupa " + opis.Grupa);
                    continue;
                }
                if (!Enum.TryParse<Jedinica>(opis.Jedinica, out var jedinica)) jedinica = Jedinica.Nepoznato;

                senzori.Add(new Senzor(new SenzorKljuc(grupa, opis.Uredjaj, opis.Ime, opis.Ident), jedinica));
            }

            var klijent = new PomocnikKlijent(cev, citalac, senzori, poruka.Izvor);
            klijent.PokreniCitanje();
            return klijent;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException
                                       or InvalidOperationException)
        {
            cev?.Dispose();
            return null;
        }
    }

    public Snimak Uzmi()
    {
        lock (_brava)
            return _poslednji ?? new Snimak(DateTime.Now, new double?[_senzori.Count]);
    }

    private Protokol.Igra[] _igre = [];
    private DateTime _igreVreme = DateTime.MinValue;

    /// <summary>
    /// How old the frame list may be and still count. Fifteen seconds, not three: a loading screen, a menu or an
    /// Alt+Tab stops the frames for a moment and the game card vanished from the Scene each time - the same
    /// tolerance the session recorder uses before it ends a session.
    /// </summary>
    public static readonly TimeSpan IgreSvezina = TimeSpan.FromSeconds(15);

    /// <summary>Public for a test: five seconds without frames is a pause, not a game that ended.</summary>
    public static bool IgreSveze(TimeSpan starost) => starost < IgreSvezina;

    private Protokol.DiskZdravlje[] _diskovi = [];
    private DateTime _diskoviVreme = DateTime.MinValue;

    /// <summary>
    /// The health verdicts the reader sent; empty until it sends them, and empty again after five minutes without
    /// a word (the service stopped, or it cannot read SMART at all).
    /// </summary>
    public Protokol.DiskZdravlje[] Diskovi
    {
        get
        {
            lock (_brava)
                return DateTime.UtcNow - _diskoviVreme < TimeSpan.FromMinutes(5) ? _diskovi : [];
        }
    }

    /// <summary>
    /// The programs that drew frames in the last second, as the service measured them; empty when the list is
    /// older than <see cref="IgreSvezina"/> (the service stopped measuring, or nothing draws). Only the service and
    /// the helper send it: frame events need administrator.
    /// </summary>
    public Protokol.Igra[] Igre
    {
        get
        {
            lock (_brava)
                return IgreSveze(DateTime.UtcNow - _igreVreme) ? _igre : [];
        }
    }

    private Protokol.StanjeKadrova? _kadrovi;

    /// <summary>
    /// Whether the service's frame counting works, as it said a moment ago; null when it said nothing for
    /// <see cref="IgreSvezina"/> (an older service, or one that stopped sending).
    /// </summary>
    public Protokol.StanjeKadrova? Kadrovi
    {
        get
        {
            lock (_brava)
                return IgreSveze(DateTime.UtcNow - _igreVreme) ? _kadrovi : null;
        }
    }

    /// <summary>True when a list of programs came lately (the service counts frames at all).</summary>
    public bool SaljeIgre
    {
        get
        {
            lock (_brava)
                return IgreSveze(DateTime.UtcNow - _igreVreme);
        }
    }

    private void PokreniCitanje()
    {
        var nit = new Thread(Citaj)
        {
            IsBackground = true,
            Name = "Takt pomoćnik",
        };
        nit.Start();
    }

    private void Citaj()
    {
        try
        {
            while (_radi)
            {
                var linija = _citalac.ReadLine();
                if (linija is null) break;

                var poruka = Protokol.Citaj(linija);
                if (poruka is null) continue;

                switch (poruka.Vrsta)
                {
                    case Protokol.UzorakVrsta when poruka.Vrednosti is { } vrednosti:
                        var vreme = DateTimeOffset.FromUnixTimeMilliseconds(poruka.Vreme).LocalDateTime;
                        lock (_brava) _poslednji = new Snimak(vreme, vrednosti);
                        break;

                    case Protokol.GreskaVrsta:
                        lock (_brava) _poruka = poruka.Greska;
                        break;

                    case Protokol.IgreVrsta:
                        lock (_brava)
                        {
                            _igre = poruka.Igre ?? [];
                            _igreVreme = DateTime.UtcNow;
                            _kadrovi = poruka.Kadrovi;
                        }
                        break;

                    case Protokol.ZdravljeVrsta:
                        lock (_brava)
                        {
                            _diskovi = poruka.Diskovi ?? [];
                            _diskoviVreme = DateTime.UtcNow;
                        }
                        break;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The helper stopped or we closed the pipe first.
        }
        finally
        {
            lock (_brava)
                _poruka ??= "Pomoćnik je prestao da radi. Zatvori i otvori program da ga pokreneš ponovo.";
        }
    }

    public void Dispose()
    {
        _radi = false;
        try
        {
            _cev.Dispose();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Zatvaranje cevi pomoćnika", ex);
        }
    }
}
