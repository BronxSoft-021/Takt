using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Takt.Prikaz;
using Takt.Sistem;
using Takt.Vm;

namespace Takt;

public partial class App : Application
{
    private ProzorVm? _vm;
    private GlavniProzor? _prozor;
    private BrziPrikaz? _brziPrikaz;
    private Traka? _traka;
    private JedanPrimerak? _primerak;
    private bool _izlazim;
    private bool _testniRad;
    private bool _probno;

    /// <summary>The start and the exit of this run go to the log (not for tests, pictures or the helper).</summary>
    private bool _pratiZivot;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Before anything is drawn or written: the language the user chose, and with it the numbers (52,8 or 52.8).
        var pocetna = Takt.Sistem.Podesavanja.Ucitaj();
        // --jezik en|sr: pictures and sample runs in either language, without touching the saved choice.
        Takt.Tekst.Postavi(Argument(e.Args, "--jezik") ?? pocetna.Jezik);

        // Drawn by the processor unless the user asked for the graphics card: ~130 MB less memory, the same CPU
        // (see Podesavanja.CrtanjeGrafickom). Must be set before the first window.
        if (!pocetna.CrtanjeGrafickom)
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        base.OnStartup(e);

        DispatcherUnhandledException += (_, a) =>
        {
            Dnevnik.Greska("Greška u prozoru", a.Exception);
            a.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, a) =>
        {
            Dnevnik.Greska("Neobrađena greška", a.ExceptionObject as Exception);
            if (!_pratiZivot || !a.IsTerminating) return;
            ZivotPrograma.Razlog("pad programa: " + (a.ExceptionObject as Exception)?.GetType().Name);
            ZivotPrograma.Kraj(-1);
        };
        // An exit that skips OnExit (Environment.Exit from a library) still says so.
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            if (!_pratiZivot) return;
            ZivotPrograma.Razlog("proces je završen mimo uobičajenog gašenja");
            ZivotPrograma.Kraj(Environment.ExitCode);
        };
        TaskScheduler.UnobservedTaskException += (_, a) =>
        {
            Dnevnik.Greska("Zadatak", a.Exception);
            a.SetObserved();
        };

        // Started by the window (after the Windows question about administrator rights). It only reads the
        // sensors and sends them over a pipe; it has no window and stops when the window closes.
        if (e.Args.Contains("--pomocnik"))
        {
            PokreniPomocnika(e.Args);
            return;
        }

        // --probno: made-up readings. --snimak <folder>: save every screen as PNG and close.
        // --snimak --pravo takes the pictures from the real hardware instead.
        var snimak = Argument(e.Args, "--snimak");
        bool probno = e.Args.Contains("--probno") || (snimak is not null && !e.Args.Contains("--pravo"));
        _probno = probno;

        // Test runs must not move or resize the user's window, and must not write their settings.
        _testniRad = probno || snimak is not null;

        // Started by Windows (Run key): the program lives in the tray only. The window, the sensors and the
        // helper are made on the first "Otvori Takt", so a boot with Takt costs no UAC question and almost
        // nothing else; the service, if installed, keeps reading and filling the history meanwhile.
        bool uTraci = e.Args.Contains("--u-traci") && !_testniRad;

        // One Takt per session: a second start (desktop icon while the first sits in the tray) shows the first
        // one's window and leaves. Started by Windows with a copy already running, it just leaves.
        if (!_testniRad)
        {
            _primerak = new JedanPrimerak();
            if (!_primerak.Prvi)
            {
                if (!uTraci) _primerak.JaviPrvom();
                _primerak.Dispose();
                _primerak = null;
                Shutdown();
                return;
            }
            _primerak.Slusaj(() => Dispatcher.BeginInvoke(new Action(OtvoriProzor)));

            _pratiZivot = true;
            ZivotPrograma.Pocni(uTraci ? "sa Windowsom, u traci" : "sa prozorom");
            Pokretanje.Popravi(Takt.Sistem.Podesavanja.Ucitaj().PokreniSaWindowsom,
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "BronxSoft Takt", "Takt.exe"));
            SessionEnding += (_, a) => ZivotPrograma.Razlog(a.ReasonSessionEnding == ReasonSessionEnding.Shutdown
                ? "Windows se gasi ili restartuje" : "odjava korisnika");
        }

        bool precicaRadi = false;
        if (!_testniRad)
        {
            try
            {
                _brziPrikaz = new BrziPrikaz();
                precicaRadi = _brziPrikaz.RegistrujPrecicu(PrikaziNaZahtev);
            }
            catch (Exception ex)
            {
                Dnevnik.Greska("Prikaz na zahtev", ex);
            }
        }
        NapraviTraku(precicaRadi);

        if (!uTraci || _traka is null) NapraviProzor();
        else if (pocetna.ScenaSaIgre || pocetna.TemperaturaUTraci)
        {
            // The temperature in the tray icon needs the readings from the start too (14. 12. 2026).
            // "Prelazi u Scenu kad igra počne" needs someone watching for the game from the start: the window is
            // made hidden and reads from the service (no UAC question - the helper is only ever asked for by its
            // button). Until 21. 11. 2026 nothing watched before the first "Otvori Takt", so a game after a boot
            // never opened the Scene.
            NapraviProzor(prikazi: false);
            _ = _vm!.PokreniAsync();
        }

        if (snimak is not null)
        {
            var vm = _vm!;
            var prozor = _prozor!;
            _ = Dispatcher.BeginInvoke(new Action(async () =>
            {
                await vm.PokreniAsync();
                await Slike.SacuvajSve(prozor, vm, snimak);
            }));
        }
        else if (!uTraci)
        {
            // The window is already on screen; the sensors open behind it so it never says "Not responding".
            _ = _vm!.PokreniAsync();
        }
    }

    /// <summary>
    /// Makes the window (and the view models behind it); the sensors are started by whoever shows it first.
    /// <paramref name="prikazi"/> false: made hidden, for the automatic Scene after a start in the tray.
    /// </summary>
    private void NapraviProzor(bool prikazi = true)
    {
        if (_prozor is not null || _vm is not null) return;

        _vm = new ProzorVm(Dispatcher, _probno);

        // A finished game session says so from the tray: one line, the full report is under "Sesije".
        if (!_testniRad)
        {
            _vm.Sesija.Zavrsena += izvestaj =>
                _traka?.Reci(Tekst.P("Sesija: {0}", izvestaj.Igra), izvestaj.Kratko + Tekst.T(". Ceo izveštaj je pod „Sesije“."));
            _vm.Sesija.CuvanjeNijeUspelo += igra =>
                _traka?.Reci(Tekst.P("Sesija: {0}", igra), Tekst.T("Čuvanje izveštaja nije uspelo. Detalji su u dnevniku."));
            _vm.KadroviNeRade += opis => _traka?.Reci("BronxSoft Takt", opis);
            _vm.TemperaturaZaTraku += (senzor, procesor) => _traka?.Temperatura(senzor?.Broj, senzor?.Nivo ?? "", procesor);
        }
        _prozor = new GlavniProzor { DataContext = _vm };
        var vm = _vm;
        var prozor = _prozor;
        _prozor.IsVisibleChanged += (_, _) => vm.ProzorVidljiv = prozor.IsVisible && prozor.WindowState != WindowState.Minimized;
        _prozor.StateChanged += (_, _) => vm.ProzorVidljiv = prozor.IsVisible && prozor.WindowState != WindowState.Minimized;

        if (!_testniRad) ProzorPamet.Primeni(_prozor, _vm.Podesavanja);

        MainWindow = _prozor;
        _prozor.Closing += NaZatvaranje;
        _prozor.Closed += (_, _) => Shutdown();
        if (prikazi) _prozor.Show();
    }

    internal void PrikaziNaZahtev()
    {
        if (_izlazim || Dispatcher.HasShutdownStarted) return;

        if (_vm is null)
        {
            NapraviProzor(prikazi: false);
            _ = _vm!.PokreniAsync();
        }

        (_brziPrikaz ??= new BrziPrikaz()).Prikazi(_vm!);
    }

    private void NapraviTraku(bool precicaRadi)
    {
        if (_testniRad) return;

        try
        {
            _traka = new Traka(Izmene.Trenutna.Oznaka, precicaRadi ? BrziPrikaz.Precica : "");
            _traka.Otvori += () => IzTrake(OtvoriProzor);
            _traka.PrikazNaZahtev += () => IzTrake(PrikaziNaZahtev);
            _traka.Podesavanja += () => IzTrake(() =>
            {
                OtvoriProzor();
                _vm?.PrikaziPodesavanja();
            });
            _traka.Izlaz += () => Dispatcher.Invoke(() =>
            {
                ZivotPrograma.Razlog("„Izlaz“ iz menija ikonice pored sata");
                _izlazim = true;
                Shutdown();
            });
        }
        catch (Exception ex)
        {
            // Without the icon there is no way back from a hidden window: the old behaviour (X closes) stays.
            Dnevnik.Greska("Ikonica u traci", ex);
            _traka = null;
        }
    }

    /// <summary>
    /// A click in the tray menu. An error there used to reach Windows Forms, which showed its own crash dialog
    /// (1. 12. 2026); now it goes to the log, and the program goes on.
    /// </summary>
    private void IzTrake(Action posao) => Dispatcher.Invoke(() =>
    {
        try
        {
            posao();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Ikonica u traci", ex);
        }
    });

    private void OtvoriProzor()
    {
        bool novi = _prozor is null;
        if (novi) NapraviProzor();
        if (_prozor is null) return;

        // Shown by hand: it may take the focus (a Scene that failed halfway could have left this off).
        _prozor.ShowActivated = true;
        if (!_prozor.IsVisible) _prozor.Show();
        if (_prozor.WindowState == WindowState.Minimized) _prozor.WindowState = WindowState.Normal;
        _prozor.OtvorenRukom();
        _prozor.Activate();

        // The sensors and the helper wake up with the first window: no UAC question at boot.
        if (novi) _ = _vm!.PokreniAsync();
    }

    /// <summary>X hides to the tray (unless the user turned that off, or the tray could not be made).</summary>
    private void NaZatvaranje(object? sender, CancelEventArgs a)
    {
        if (_izlazim || _prozor is null) return;

        if (_testniRad)
        {
            _izlazim = true;
            return;
        }

        ProzorPamet.Sacuvaj(_prozor, _vm!.Podesavanja);
        _vm.Podesavanja.Sacuvaj();

        if (_traka is not null && _vm.Podesavanja.ZatvoriUTraku)
        {
            a.Cancel = true;
            _prozor.Hide();
            Dnevnik.Upisi("Prozor: X - sakriven u traku, program radi dalje.");
            PrviPutUTraci();
            return;
        }

        ZivotPrograma.Razlog(_traka is null
            ? "X na prozoru (ikonica u traci nije napravljena)"
            : "X na prozoru (u Podešavanjima je isključeno „Zatvori u traku umesto gašenja“)");
        _izlazim = true;
    }

    private void PrviPutUTraci()
    {
        if (_vm is null || _vm.Podesavanja.ObjasnjenoUTraci) return;

        _vm.Podesavanja.ObjasnjenoUTraci = true;
        _vm.Podesavanja.Sacuvaj();
        _traka?.Reci("BronxSoft Takt",
            "Program i dalje radi. Ikonica je pored sata: dvoklik otvara prozor, desni klik daje meni.");
    }

    private static string? Argument(string[] argumenti, string ime)
    {
        int mesto = Array.IndexOf(argumenti, ime);
        return mesto >= 0 && mesto + 1 < argumenti.Length ? argumenti[mesto + 1] : null;
    }

    /// <summary>Runs the helper on a background thread and closes this copy of the program when it ends.</summary>
    private void PokreniPomocnika(string[] argumenti)
    {
        int mesto = Array.IndexOf(argumenti, "--pomocnik");
        int? roditelj = mesto >= 0 && mesto + 1 < argumenti.Length && int.TryParse(argumenti[mesto + 1], out int pid)
            ? pid
            : null;

        _ = Task.Run(() =>
        {
            int kod = Pomocnik.Radi(roditelj);
            Dispatcher.BeginInvoke(new Action(() => Shutdown(kod)));
        });
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_testniRad && _vm is not null && _prozor is not null)
        {
            ProzorPamet.Sacuvaj(_prozor, _vm.Podesavanja);
            _vm.Podesavanja.Sacuvaj();
        }

        _traka?.Dispose();
        _traka = null;
        _vm?.Dispose();
        _primerak?.Dispose();
        _primerak = null;
        if (_pratiZivot) ZivotPrograma.Kraj(e.ApplicationExitCode);
        base.OnExit(e);
    }
}
