using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>
/// The settings screen. The refresh rate and the number of days apply at once; the rest (history on or off,
/// probe data) waits for the next start - opening the sensors twice in one run would mean two drivers.
/// "Sačuvaj" writes everything to podesavanja.json.
/// </summary>
public sealed record OpcijaMetra(string Vrednost, string Naziv);

/// <summary>A monitor choice in the settings: the value saved ("", "glavni", "isti" or a monitor's name) and its label.</summary>
public sealed record OpcijaEkrana(string Vrednost, string Naziv);

public sealed class PodesavanjaVm : ObservableObject
{
    private readonly Sistem.Podesavanja _podesavanja;
    private readonly Func<string> _obrisiIstoriju;
    private readonly Action<int> _promeniOsvezavanje;
    private readonly Action<string>? _promeniMetar;
    private string _poruka = "";
    private bool _potvrdaBrisanja;

    /// <param name="obrisiIstoriju">Deletes the history and says what happened (now, or "the service will").</param>
    /// <param name="promeniMetar">Changes the drive strip at once (and saves just that); null in tests.</param>
    public PodesavanjaVm(Sistem.Podesavanja podesavanja, Func<string> obrisiIstoriju, Action<int> promeniOsvezavanje,
        Action<string>? promeniMetar = null)
    {
        _podesavanja = podesavanja;
        _obrisiIstoriju = obrisiIstoriju;
        _promeniOsvezavanje = promeniOsvezavanje;
        _promeniMetar = promeniMetar;
    }

    /// <summary>The "Igre" part: programs drawing now and the user's lists. Null in tests without a window.</summary>
    public IgreVm? Igre { get; init; }

    public int[] OpcijeOsvezavanja { get; } = [1, 2, 5];

    /// <summary>The monitors plugged in when the program started; a test gives its own.</summary>
    public IReadOnlyList<ProzorPamet.Ekran> Ekrani { get; init; } = ProzorPamet.SviEkrani();

    /// <summary>Two monitors or more: only then are the monitor choices shown.</summary>
    public bool ViseEkrana => Ekrani.Count > 1;

    /// <summary>"Ekran 2 - desno (2560×1440)": the number Windows gives it, where it is next to the main one, its resolution.</summary>
    public static string NazivEkrana(ProzorPamet.Ekran ekran, IReadOnlyList<ProzorPamet.Ekran> ekrani)
    {
        var rezolucija = $"{ekran.SirinaPx}×{ekran.VisinaPx}";
        if (ekran.Glavni) return Tekst.P("Ekran {0} - glavni ({1})", ekran.Broj, rezolucija);

        var glavni = ekrani.FirstOrDefault(e => e.Glavni)?.Okvir ?? new System.Windows.Rect();
        string strana = ekran.Okvir.Left >= glavni.Right ? Tekst.T("desno")
            : ekran.Okvir.Right <= glavni.Left ? Tekst.T("levo")
            : ekran.Okvir.Bottom <= glavni.Top ? Tekst.T("gore")
            : ekran.Okvir.Top >= glavni.Bottom ? Tekst.T("dole") : Tekst.T("preklopljen");
        return Tekst.P("Ekran {0} - {1} ({2})", ekran.Broj, strana, rezolucija);
    }

    public OpcijaEkrana[] OpcijeProzora => [
        new("", Tekst.T("Gde je bio poslednji put")),
        .. Ekrani.Select(e => new OpcijaEkrana(e.Glavni ? ProzorPamet.NaGlavnom : e.Ime, NazivEkrana(e, Ekrani)))];

    public OpcijaEkrana[] OpcijeScene => [
        new("", Tekst.T("Drugi ekran od prozora")),
        new(ProzorPamet.IstiKaoProzor, Tekst.T("Isti ekran kao prozor")),
        .. Ekrani.Select(e => new OpcijaEkrana(e.Ime, NazivEkrana(e, Ekrani)))];

    /// <summary>Where the window opens. A monitor no longer plugged in shows as the first choice, but stays saved.</summary>
    public OpcijaEkrana? IzabraniEkranProzora
    {
        get => OpcijeProzora.FirstOrDefault(o => o.Vrednost == _podesavanja.ProzorNaEkranu) ?? OpcijeProzora[0];
        set
        {
            if (value is null || _podesavanja.ProzorNaEkranu == value.Vrednost) return;
            _podesavanja.ProzorNaEkranu = value.Vrednost;
            _podesavanja.Sacuvaj();
            Poruka = Tekst.T("Važi sledeći put kad se prozor otvori.");
            OnPropertyChanged();
        }
    }

    /// <summary>Where the Scene goes; takes effect at the next Scene.</summary>
    public OpcijaEkrana? IzabraniEkranScene
    {
        get => OpcijeScene.FirstOrDefault(o => o.Vrednost == _podesavanja.ScenaNaEkranu) ?? OpcijeScene[0];
        set
        {
            if (value is null || _podesavanja.ScenaNaEkranu == value.Vrednost) return;
            _podesavanja.ScenaNaEkranu = value.Vrednost;
            _podesavanja.Sacuvaj();
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Price of one kWh (taxes in) for the session report: "12" or "12,5" or "12.5". Saved at once; a number that
    /// cannot be read leaves the old one and says so.
    /// </summary>
    public string CenaKwh
    {
        get => _podesavanja.CenaKwh?.ToString("0.####", Merenje.Format.Kultura) ?? "";
        set
        {
            var tekst = (value ?? "").Trim().Replace(',', '.');
            double? cena = null;
            if (tekst.Length != 0)
            {
                if (!double.TryParse(tekst, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out double broj)
                    || !double.IsFinite(broj) || broj is < 0 or > 1_000_000)
                {
                    Poruka = Tekst.T("Cena struje mora biti broj, na primer 12 ili 12,5.");
                    OnPropertyChanged();
                    return;
                }
                cena = broj;
            }

            if (_podesavanja.CenaKwh == cena) return;
            _podesavanja.CenaKwh = cena;
            Vm.IzvestajSesije.CenaKwh = cena;
            _podesavanja.Sacuvaj();
            Poruka = Tekst.T("Cena struje je sačuvana; izveštaji sesija računaju po njoj.");
            OnPropertyChanged();
        }
    }

    public string ValutaKwh
    {
        get => _podesavanja.ValutaKwh;
        set
        {
            string stara = _podesavanja.ValutaKwh;
            if (!_podesavanja.PromeniValutu(value))
            {
                Poruka = Tekst.T("Unesi troslovni kod valute, na primer EUR, USD ili RSD.");
            }
            else if (stara != _podesavanja.ValutaKwh)
            {
                IzvestajSesije.ValutaKwh = _podesavanja.ValutaKwh;
                IzvestajSesije.CenaKwh = _podesavanja.CenaKwh;
                _podesavanja.Sacuvaj();
                OnPropertyChanged(nameof(CenaKwh));
                Poruka = Tekst.T("Valuta je promenjena. Unesi novu cenu po kWh; nema automatske konverzije.");
            }
            OnPropertyChanged();
        }
    }
    public int[] OpcijeDana { get; } = [1, 7, 30, 90];

    /// <summary>The Scene opens by itself when a game starts, and closes when the game stops drawing.</summary>
    public bool ScenaSaIgre
    {
        get => _podesavanja.ScenaSaIgre;
        set
        {
            if (_podesavanja.ScenaSaIgre == value) return;
            _podesavanja.ScenaSaIgre = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The console takes the "Igranje" profile while a game runs (14. 12. 2026).</summary>
    public bool ProfilSaIgre
    {
        get => _podesavanja.ProfilSaIgre;
        set
        {
            if (_podesavanja.ProfilSaIgre == value) return;
            _podesavanja.ProfilSaIgre = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The quantities the drive strip can show (the same as its right-click menu), named in the chosen language.</summary>
    public OpcijaMetra[] OpcijeMetra { get; } = KanalVm.VrsteDiskova.Select(v => new OpcijaMetra(v, NazivMetra(v))).ToArray();

    /// <summary>"Životni vek" is what SMART says of the drive's wear; the menu says so, as people know it by that name.</summary>
    public static string NazivMetra(string vrsta) => vrsta == "Životni vek" ? Tekst.T("Životni vek (SMART)") : Tekst.T(vrsta);

    public OpcijaMetra? IzabraniMetar
    {
        get => OpcijeMetra.FirstOrDefault(o => o.Vrednost == _podesavanja.DiskMetar) ?? OpcijeMetra[0];
        set
        {
            if (value is not null) DiskMetar = value.Vrednost;
        }
    }

    /// <summary>
    /// What the drive strip measures. One quantity for all drives: a strip mixing "99 %" and "45 °C" bars cannot be
    /// read (a report called it a mishmash, 19. 11. 2026). Takes effect at once (until 22. 11. 2026: at the next start).
    /// </summary>
    public string DiskMetar
    {
        get => _podesavanja.DiskMetar;
        set
        {
            if (value is null || _podesavanja.DiskMetar == value) return;

            if (_promeniMetar is not null) _promeniMetar(value);
            else
            {
                _podesavanja.DiskMetar = value;
                _podesavanja.Sacuvaj();
            }
            MetarPromenjen();
        }
    }

    /// <summary>The choice changed somewhere (here, or the strip's right-click menu): the list shows it.</summary>
    public void MetarPromenjen()
    {
        OnPropertyChanged(nameof(DiskMetar));
        OnPropertyChanged(nameof(IzabraniMetar));
    }

    public int Osvezavanje
    {
        get => _podesavanja.Osvezavanje;
        set
        {
            if (_podesavanja.Osvezavanje == value) return;
            _podesavanja.Osvezavanje = value;
            _promeniOsvezavanje(value);
            OnPropertyChanged();
        }
    }

    public bool Istorija
    {
        get => _podesavanja.Istorija;
        set
        {
            if (_podesavanja.Istorija == value) return;
            _podesavanja.Istorija = value;
            OnPropertyChanged();
        }
    }

    public int IstorijaDana
    {
        get => _podesavanja.IstorijaDana;
        set
        {
            if (_podesavanja.IstorijaDana == value) return;
            _podesavanja.IstorijaDana = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Made-up readings - for a look at the program, never a real measurement.</summary>
    public bool ProbniPodaci
    {
        get => _podesavanja.ProbniPodaci;
        set
        {
            if (_podesavanja.ProbniPodaci == value) return;
            _podesavanja.ProbniPodaci = value;
            OnPropertyChanged();
        }
    }

    /// <summary>X hides the program to the tray instead of closing it. Takes effect at once.</summary>
    public bool ZatvoriUTraku
    {
        get => _podesavanja.ZatvoriUTraku;
        set
        {
            if (_podesavanja.ZatvoriUTraku == value) return;
            _podesavanja.ZatvoriUTraku = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The processor's temperature in the tray icon. Takes effect at the next reading.</summary>
    public bool TemperaturaUTraci
    {
        get => _podesavanja.TemperaturaUTraci;
        set
        {
            if (_podesavanja.TemperaturaUTraci == value) return;
            _podesavanja.TemperaturaUTraci = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Draw through the graphics card instead of the processor; takes effect at the next start.</summary>
    public bool CrtanjeGrafickom
    {
        get => _podesavanja.CrtanjeGrafickom;
        set
        {
            if (_podesavanja.CrtanjeGrafickom == value) return;
            _podesavanja.CrtanjeGrafickom = value;
            _podesavanja.Sacuvaj();
            Poruka = Tekst.T("Važi posle ponovnog pokretanja Takta.");
            OnPropertyChanged();
        }
    }

    public bool RezimKompatibilnosti
    {
        get => _podesavanja.RezimKompatibilnosti;
        set
        {
            if (_podesavanja.RezimKompatibilnosti == value) return;
            _podesavanja.RezimKompatibilnosti = value;
            SacuvajKompatibilnost();
            OnPropertyChanged();
            OnPropertyChanged(nameof(PojedinacnaMerenja));
        }
    }

    public bool PojedinacnaMerenja => !_podesavanja.RezimKompatibilnosti;

    public bool MeriGrafiku
    {
        get => _podesavanja.MeriGrafiku;
        set
        {
            if (_podesavanja.MeriGrafiku == value) return;
            _podesavanja.MeriGrafiku = value;
            SacuvajKompatibilnost();
            OnPropertyChanged();
        }
    }

    public bool MeriFps
    {
        get => _podesavanja.MeriFps;
        set
        {
            if (_podesavanja.MeriFps == value) return;
            _podesavanja.MeriFps = value;
            SacuvajKompatibilnost();
            OnPropertyChanged();
        }
    }

    private void SacuvajKompatibilnost()
    {
        _podesavanja.Sacuvaj();
        Poruka = Tekst.T("Za primenu restartuj računar (ili servis i prozor Takta). ");
    }

    /// <summary>Start with Windows, in the tray. Written into the registry at once (HKCU, no administrator).</summary>
    public bool PokreniSaWindowsom
    {
        get => _podesavanja.PokreniSaWindowsom;
        set
        {
            if (_podesavanja.PokreniSaWindowsom == value) return;

            bool uspelo = value ? Pokretanje.Ukljuci() : Pokretanje.Iskljuci();
            if (!uspelo)
            {
                Poruka = Tekst.T("Windows nije prihvatio upis; pokušaj ponovo ili proveri zaštitu.");
                OnPropertyChanged();
                return;
            }

            _podesavanja.PokreniSaWindowsom = value;
            _podesavanja.Sacuvaj();
            Poruka = Tekst.T(value ? "Prozor Takta će se pokretati sa Windowsom, u traci." : "Prozor Takta se više ne pokreće sa Windowsom; servis je nezavisan.");
            OnPropertyChanged();
        }
    }

    private string _stanjeUsluge = "";
    public string StanjeUsluge
    {
        get => _stanjeUsluge;
        private set => SetProperty(ref _stanjeUsluge, value);
    }

    private bool _uslugaSlobodna = true;
    public bool UslugaSlobodna
    {
        get => _uslugaSlobodna;
        private set => SetProperty(ref _uslugaSlobodna, value);
    }

    public async Task OsveziUsluguAsync(bool? ukljuci = null)
    {
        if (!UslugaSlobodna) return;
        UslugaSlobodna = false;
        try
        {
            if (ukljuci is bool promena)
                Poruka = await Task.Run(() => NadzorUsluge.Promeni(promena));
            StanjeUsluge = await Task.Run(NadzorUsluge.Stanje);
        }
        finally { UslugaSlobodna = true; }
    }

    public string Poruka
    {
        get => _poruka;
        private set => SetProperty(ref _poruka, value);
    }

    /// <summary>The first click on "Obriši istoriju" only asks; the second one deletes.</summary>
    public bool PotvrdaBrisanja
    {
        get => _potvrdaBrisanja;
        private set
        {
            if (!SetProperty(ref _potvrdaBrisanja, value)) return;
            OnPropertyChanged(nameof(TekstBrisanja));
        }
    }

    public string TekstBrisanja => Tekst.T(PotvrdaBrisanja ? "Da, obriši sve" : "Obriši istoriju");

    public string Folder => Putanje.Podaci;

    /// <summary>Serbian is the program's own language; English is the second one. Both take effect at the next start.</summary>
    public bool Srpski
    {
        get => _podesavanja.Jezik != Tekst.Engleski;
        set
        {
            if (value) PostaviJezik(Tekst.Srpski);
        }
    }

    public bool Engleski
    {
        get => _podesavanja.Jezik == Tekst.Engleski;
        set
        {
            if (value) PostaviJezik(Tekst.Engleski);
        }
    }

    private void PostaviJezik(string jezik)
    {
        if (_podesavanja.Jezik == jezik) return;

        _podesavanja.Jezik = jezik;
        _podesavanja.Sacuvaj();
        OnPropertyChanged(nameof(Srpski));
        OnPropertyChanged(nameof(Engleski));
        Poruka = Tekst.T("Jezik važi posle ponovnog pokretanja programa.");
    }

    /// <summary>
    /// The second key to full monitoring, and the one the program cannot turn by itself: pawnio.eu is a
    /// separate, free download, and nothing is opened unless the user clicks the button.
    /// </summary>
    public string DrajverStanje => PawnIo.Stanje;

    public bool DrajverFali => !PawnIo.JeTu;

    public string DrajverOpis => PawnIo.JeTu
        ? Tekst.T("Preko njega se čitaju temperatura procesora, potrošnja, napon, ventilatori i SMART diskova.")
        : Tekst.T("Bez njega se, i kao administrator, vide samo opterećenje, grafička karta i ono što Windows sam daje. ") +
          Tekst.T("Preuzmi ga sa pawnio.eu i pokreni Takt ponovo; program ga ne donosi sa sobom jer nije naš da se deli.");

    public void OtvoriDrajver()
    {
        PotvrdaBrisanja = false;
        if (!PawnIo.Otvori()) Poruka = "Adresa nije otvorena. Ukucaj je u pregledač: " + PawnIo.Adresa;
    }

    public string Verzija => Izmene.Trenutna.Oznaka;

    public string Prava => Admin.Stanje;

    public IReadOnlyList<Unos> Istorijat => Izmene.Spisak;

    public void Sacuvaj()
    {
        _podesavanja.Sacuvaj();
        PotvrdaBrisanja = false;
        // Only the probe data need a restart: the source is chosen when the program starts. Everything else the
        // window takes at once, and the service reads the file again within half a minute.
        Poruka = Tekst.T("Sačuvano. Za režim kompatibilnosti, GPU senzore, FPS i crtanje potreban je restart računara ili servisa i prozora Takta.");
    }

    public void OtvoriFolder()
    {
        PotvrdaBrisanja = false;
        try
        {
            Directory.CreateDirectory(Putanje.Podaci);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Putanje.Podaci}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Otvaranje foldera podataka", ex);
            Poruka = "Folder nije otvoren.";
        }
    }

    public void ObrisiIstoriju()
    {
        if (!PotvrdaBrisanja)
        {
            PotvrdaBrisanja = true;
            Poruka = Tekst.T("Brišu se sva sačuvana merenja iz baze, i to ne može da se vrati. Klikni još jednom za potvrdu.");
            return;
        }

        PotvrdaBrisanja = false;
        Poruka = _obrisiIstoriju();
    }
}
