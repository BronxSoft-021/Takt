using System.Windows;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Testovi;

/// <summary>Remembering the window: a saved place is used only if a screen still exists there.</summary>
public static class ProzorTestovi
{
    public static Task Sredi()
    {
        var ekrani = new Rect(0, 0, 1920, 1080);

        Proveri.Jednako<Rect?>(new Rect(100, 100, 1200, 760),
            ProzorPamet.Sredi(new Rect(100, 100, 1200, 760), ekrani), "unutar ekrana ostaje");
        Proveri.Da(ProzorPamet.Sredi(new Rect(-3000, 100, 1200, 760), ekrani) is null, "van ekrana se odbacuje");
        Proveri.Da(ProzorPamet.Sredi(new Rect(100, 100, 500, 300), ekrani) is null, "premali prozor se odbacuje");
        Proveri.Da(ProzorPamet.Sredi(null, ekrani) is null, "ništa sačuvano - ništa se ne primenjuje");

        // A second monitor: the window saved on the right one is still good.
        var dva = new Rect(0, 0, 3840, 1080);
        Proveri.Da(ProzorPamet.Sredi(new Rect(1920, 50, 1200, 760), dva) is not null, "drugi monitor se prihvata");

        // That monitor unplugged since: whatever is still on the first screen is enough to keep the window.
        Proveri.Da(ProzorPamet.Sredi(new Rect(1700, 50, 1200, 760), ekrani) is not null, "deo na ekranu je dovoljan");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The same settings on a smaller machine: a 1240-wide window saved on a big screen would lose its right edge
    /// and its status bar on a 1366×768 laptop. It is shrunk to the screen and kept inside; on two monitors the
    /// virtual desktop is wide enough, so nothing moves.
    /// </summary>
    public static Task TemperaturaUTraci()
    {
        // The whole processor, not a core: Tctl/Tdie wins even when a core is hotter and listed first.
        SenzorVm Temp(string ime, double broj, int i)
        {
            var s = new SenzorVm(new Merenje.Senzor(new Merenje.SenzorKljuc(Merenje.Grupa.Procesor, "Ryzen 5 5600", Tekst.T(ime), $"/amdcpu/0/temperature/{i}"),
                Merenje.Jedinica.Celzijus), i, new Merenje.Prsten(10));
            s.Postavi(broj, broj, broj);
            return s;
        }
        var jezgro = Temp("Temperatura jezgra 1", 61, 0);
        var ceo = Temp("Temperatura procesora", 52, 1);
        var cpu = new KanalVm("Procesor|Ryzen 5 5600", "CPU", "Ryzen 5 5600", new EkranVm(Merenje.Grupa.Procesor, [jezgro, ceo]),
            [new MeracVm(jezgro, "°C")]);
        Proveri.Da(ReferenceEquals(ProzorVm.TemperaturaProcesora(cpu), ceo), "Tctl/Tdie, ne jezgro");
        Proveri.Da(ProzorVm.TemperaturaProcesora(null) is null, "bez procesora nema broja");

        // The picture: the asked size, an opaque tile, and three digits still fit.
        foreach (var (broj, nivo, velicina) in new[] { (52, "", 16), (84, "toplo", 24), (105, "vruce", 32) })
        {
            using var slika = Traka.Nacrtaj(broj, nivo, velicina);
            Proveri.Jednako(velicina, slika.Width, "širina ikonice");
            Proveri.Da(slika.GetPixel(velicina / 2, 1).A == 255, "pločica je puna");
        }
        return Task.CompletedTask;
    }

    public static Task MaliEkran()
    {
        var laptop = new Rect(0, 0, 1366, 728);   // the screen without the taskbar
        var sređen = ProzorPamet.Sredi(new Rect(100, 50, 1240, 900), laptop);
        Proveri.Da(sređen is not null, "prozor se prihvata");
        Proveri.Blizu(1240, sređen!.Value.Width, 0.01, "širina staje");
        Proveri.Blizu(728, sređen.Value.Height, 0.01, "visina je skraćena na ekran");
        Proveri.Da(sređen.Value.Bottom <= laptop.Bottom, "donja ivica (statusna traka) je na ekranu");

        var usko = ProzorPamet.Sredi(new Rect(1000, 40, 1240, 760), laptop);
        Proveri.Blizu(1366 - 1240, usko!.Value.X, 0.01, "prozor je pomeren levo da stane");

        // Two monitors: the desktop is wide, so a window on the second one keeps its place.
        var dva = new Rect(0, 0, 3840, 1080);
        var naDrugom = ProzorPamet.Sredi(new Rect(1920, 50, 1200, 760), dva);
        Proveri.Blizu(1920, naDrugom!.Value.X, 0.01, "na dva monitora se ne pomera");
        Proveri.Blizu(1200, naDrugom.Value.Width, 0.01, "i ne skraćuje");
        return Task.CompletedTask;
    }

    /// <summary>
    /// FPS in the one case that used to have no game at all: the window itself elevated, nobody helping. ETW
    /// gives frame events only to administrators, so that window becomes its own counter - and only then: with a
    /// service or helper there must be one ETW session, not two.
    /// </summary>
    public static Task Kadrovi()
    {
        Proveri.Da(ProzorVm.SamMeriKadrove(imaPomocnika: false, admin: true), "povišen prozor meri kadrove sam");
        Proveri.Da(!ProzorVm.SamMeriKadrove(imaPomocnika: true, admin: true),
            "uz uslugu ili pomoćnika prozor ne pravi drugu sesiju");
        Proveri.Da(!ProzorVm.SamMeriKadrove(imaPomocnika: false, admin: false), "bez prava se ne meri");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The chart scale: a narrow range must fill the chart instead of being drawn in a window twice as tall. The
    /// step used to jump straight from 2 to 5, so 51,6-58,4 °C got a 50-70 window (seen on screen, 19. 11. 2026).
    /// </summary>
    public static Task Skala()
    {
        var (donja, gornja, korak) = Takt.Prikaz.Grafikon.Skala(51.6, 58.4, nenegativno: true);
        Proveri.Blizu(50, donja, 0.001, "donja granica");
        Proveri.Blizu(60, gornja, 0.001, "gornja je 60, ne 70");
        Proveri.Blizu(2.5, korak, 0.001, "korak 2,5");

        var nula = Takt.Prikaz.Grafikon.Skala(0, 2, nenegativno: true);
        Proveri.Blizu(0, nula.Donja, 0.001, "nula ostaje donja granica za procente");

        var ravno = Takt.Prikaz.Grafikon.Skala(55, 55, nenegativno: true);
        Proveri.Da(ravno.Gornja > ravno.Donja, "i ravna linija dobija prozor");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The window keeps asking the service (or the helper) while it reads with its own rights: right after an
    /// update, or at logon, the service is not up yet and the window used to stay "Ograničen nadzor" until it was
    /// closed and opened again (seen 19. 11. 2026).
    /// </summary>
    public static Task TrazenjeVeze()
    {
        Proveri.Da(ProzorVm.VrediTrazi(probno: false, imaPomocnika: false, trazi: false, disposed: false),
            "bez veze se pita ponovo");
        Proveri.Da(!ProzorVm.VrediTrazi(false, imaPomocnika: true, trazi: false, disposed: false),
            "kad veza postoji, ne pita se");
        Proveri.Da(!ProzorVm.VrediTrazi(true, false, trazi: false, disposed: false), "probni podaci ne traže vezu");
        Proveri.Da(!ProzorVm.VrediTrazi(false, false, trazi: true, disposed: false),
            "dok se pomoćnik diže, ne pita se ponovo");
        Proveri.Da(!ProzorVm.VrediTrazi(false, false, trazi: false, disposed: true), "zatvoren prozor ne pita");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Header and footer must tell the same story. „Potpuni nadzor · usluga“ above and „običan korisnik“ below
    /// was the lie a report pointed at (19. 11. 2026): the footer asked only this window, never the helper.
    /// </summary>
    public static Task Prava()
    {
        var usluga = ProzorVm.OpisStanja(pravi: true, usluga: true, pomocnik: true, drajver: true, senzora: 125,
            admin: false);
        Proveri.Jednako("Potpuni nadzor · usluga", usluga.Stanje, "zaglavlje: usluga");
        Proveri.Jednako("usluga", usluga.Prava, "podnožje: usluga, ne „običan korisnik“");

        var bezDrajvera = ProzorVm.OpisStanja(true, usluga: true, pomocnik: true, drajver: false, 60, admin: false);
        Proveri.Jednako("Potpuni nadzor · usluga, bez drajvera", bezDrajvera.Stanje, "zaglavlje: usluga bez drajvera");
        Proveri.Jednako("usluga", bezDrajvera.Prava, "podnožje: usluga i kad drajver fali");

        var pomocnik = ProzorVm.OpisStanja(true, usluga: false, pomocnik: true, drajver: true, 125, admin: false);
        Proveri.Jednako("pomoćnik", pomocnik.Prava, "podnožje: pomoćnik");

        var sam = ProzorVm.OpisStanja(true, false, false, drajver: true, 40, admin: true);
        Proveri.Jednako("Potpuni nadzor · administrator", sam.Stanje, "zaglavlje: administrator");
        Proveri.Jednako("administrator", sam.Prava, "podnožje: administrator");

        var obican = ProzorVm.OpisStanja(true, false, false, drajver: true, 40, admin: false);
        Proveri.Jednako("običan korisnik", obican.Prava, "„običan korisnik“ samo kad niko ne pomaže");

        var probni = ProzorVm.OpisStanja(false, false, false, drajver: true, 0, admin: false);
        Proveri.Jednako("Probni podaci", probni.Stanje, "zaglavlje: probni podaci");
        return Task.CompletedTask;
    }

    public static Task PokretanjeSaWindowsom()
    {
        Proveri.Jednako("\"C:\\Program Files\\BronxSoft Takt\\Takt.exe\" --u-traci",
            Pokretanje.Linija("C:\\Program Files\\BronxSoft Takt\\Takt.exe"),
            "putanja pod navodnicima i --u-traci");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The tray menu opens the settings; opening them twice (or opening them and then clicking the menu again)
    /// must not close them - that is what made the menu look like it opens the console.
    /// </summary>
    public static Task Podesavanja()
    {
        using var vm = new ProzorVm(System.Windows.Threading.Dispatcher.CurrentDispatcher, probno: true);

        Proveri.Da(!vm.PodesavanjaOtvorena, "na startu su zatvorena");
        vm.PrikaziPodesavanja();
        Proveri.Da(vm.PodesavanjaOtvorena, "meni trake ih otvara");
        vm.PrikaziPodesavanja();
        Proveri.Da(vm.PodesavanjaOtvorena, "ponovni poziv iz menija ih ne zatvara");

        vm.PreklopiPodesavanja();
        Proveri.Da(!vm.PodesavanjaOtvorena, "dugme u zaglavlju ih zatvara");
        vm.PreklopiPodesavanja();
        Proveri.Da(vm.PodesavanjaOtvorena, "i ponovo otvara");
        return Task.CompletedTask;
    }

    private static readonly ProzorPamet.Ekran Prvi = new(@"\\.\DISPLAY1", true, new Rect(0, 0, 1920, 1080), new Rect(0, 0, 1920, 1032), 1920, 1080);
    private static readonly ProzorPamet.Ekran Drugi = new(@"\\.\DISPLAY2", false, new Rect(1920, 0, 1920, 1080), new Rect(1920, 0, 1920, 1032), 1920, 1080);

    /// <summary>
    /// Two monitors (2. 12. 2026): the window maximized on the second one kept the restored rectangle of the first
    /// (209, 32) and opened maximized on the main monitor. The monitor is remembered apart and wins; the settings can
    /// also pin the window and the Scene to a monitor.
    /// </summary>
    public static Task DvaEkrana()
    {
        IReadOnlyList<ProzorPamet.Ekran> dva = [Prvi, Drugi];
        var naPrvom = new Rect(209, 32, 1431, 851);

        // Where it was last time: the second monitor, so the rectangle moves there, same distance from the corner.
        var cilj = ProzorPamet.Ciljni("", Drugi.Ime, dva);
        Proveri.Jednako(Drugi.Ime, cilj?.Ime, "pamti se ekran, ne samo pravougaonik");
        var premesten = ProzorPamet.Smesti(naPrvom, cilj!, dva, new Size(1240, 760));
        Proveri.Blizu(1920 + 209, premesten.X, 0.01, "prozor je prenet na drugi ekran");
        Proveri.Blizu(32, premesten.Y, 0.01, "na istoj visini");

        // Already on the monitor it aims at: left where it is.
        var tu = ProzorPamet.Smesti(new Rect(2000, 40, 1200, 760), Drugi, dva, new Size(1240, 760));
        Proveri.Blizu(2000, tu.X, 0.01, "prozor koji je već tu ostaje na mestu");

        // Chosen: the main monitor, whatever the last place was.
        Proveri.Jednako(Prvi.Ime, ProzorPamet.Ciljni(ProzorPamet.NaGlavnom, Drugi.Ime, dva)?.Ime, "izabran glavni ekran");
        var nazad = ProzorPamet.Smesti(new Rect(2129, 32, 1431, 851), Prvi, dva, new Size(1240, 760));
        Proveri.Blizu(209, nazad.X, 0.01, "sa drugog na glavni, isto mesto u uglu");

        // A chosen monitor unplugged since: the last place, and on one monitor nothing is aimed at a missing one.
        Proveri.Jednako(Prvi.Ime, ProzorPamet.Ciljni(@"\\.\DISPLAY3", Prvi.Ime, dva)?.Ime, "nepriključen ekran - poslednje mesto");
        Proveri.Da(ProzorPamet.Ciljni("", Drugi.Ime, [Prvi]) is null, "drugi ekran isključen - pravougaonik odlučuje kao pre");
        Proveri.Da(ProzorPamet.Ciljni("", "", dva) is null, "prvi put - Windows bira");

        // Nothing saved but a monitor chosen: centred on it, inside its work area.
        var sredina = ProzorPamet.Smesti(null, Drugi, dva, new Size(1240, 760));
        Proveri.Blizu(1920 + (1920 - 1240) / 2.0, sredina.X, 0.01, "bez sačuvanog mesta - na sredini izabranog");
        var preveliki = ProzorPamet.Smesti(new Rect(1920, 500, 1900, 1000), Drugi, dva, new Size(1240, 760));
        Proveri.Da(preveliki.Bottom <= 1032 && preveliki.Height <= 1032, "donja traka ostaje iznad trake zadataka");

        // The Scene: by default the other monitor; "isti" stays; a chosen one is taken unless the window is on it.
        Proveri.Jednako(Drugi.Ime, ProzorPamet.EkranScene("", Prvi.Ime, dva)?.Ime, "Scena ide na drugi ekran");
        Proveri.Da(ProzorPamet.EkranScene("", Drugi.Ime, dva) is null, "prozor već na drugom - ostaje");
        Proveri.Da(ProzorPamet.EkranScene(ProzorPamet.IstiKaoProzor, Prvi.Ime, dva) is null, "isti ekran kao prozor");
        Proveri.Jednako(Prvi.Ime, ProzorPamet.EkranScene(Prvi.Ime, Drugi.Ime, dva)?.Ime, "izabran ekran za Scenu");
        Proveri.Da(ProzorPamet.EkranScene("", Prvi.Ime, [Prvi]) is null, "jedan ekran - ništa se ne pomera");
        Proveri.Jednako(Drugi.Ime, ProzorPamet.EkranAutomatskeScene("", Prvi.Ime, Prvi.Ime, dva)?.Ime, "automatska Scena ide dalje od igre");
        Proveri.Jednako(Prvi.Ime, ProzorPamet.EkranAutomatskeScene("", Drugi.Ime, Drugi.Ime, dva)?.Ime, "igra na drugom monitoru");
        Proveri.Da(ProzorPamet.EkranAutomatskeScene(Prvi.Ime, Drugi.Ime, Prvi.Ime, dva) is null, "izabrani ekran igre se ne prekriva");
        Proveri.Da(ProzorPamet.EkranAutomatskeScene("", Prvi.Ime, Prvi.Ime, [Prvi]) is null, "automatska Scena preskače jedan ekran");
        Proveri.Da(ProzorPamet.EkranAutomatskeScene("", Prvi.Ime, null, dva) is null, "nepoznat ekran igre se preskače");

        Proveri.Jednako("Ekran 2 - desno (1920×1080)", PodesavanjaVm.NazivEkrana(Drugi, dva), "naziv ekrana");
        Proveri.Jednako("Ekran 1 - glavni (1920×1080)", PodesavanjaVm.NazivEkrana(Prvi, dva), "naziv glavnog");
        var levo = Drugi with { Okvir = new Rect(-1920, 0, 1920, 1080) };
        Proveri.Jednako("Ekran 2 - levo (1920×1080)", PodesavanjaVm.NazivEkrana(levo, [Prvi, levo]), "ekran levo");

        // The settings: the choices exist only with two monitors, and a choice is saved at once.
        var podesavanja = new Takt.Sistem.Podesavanja();
        var vm = new PodesavanjaVm(podesavanja, () => "", _ => { }) { Ekrani = dva };
        Proveri.Da(vm.ViseEkrana, "izbor se vidi sa dva ekrana");
        Proveri.Jednako(3, vm.OpcijeProzora.Length, "poslednje mesto + dva ekrana");
        vm.IzabraniEkranProzora = vm.OpcijeProzora[2];
        Proveri.Jednako(Drugi.Ime, podesavanja.ProzorNaEkranu, "izabran drugi ekran za prozor");
        vm.IzabraniEkranScene = vm.OpcijeScene[1];
        Proveri.Jednako(ProzorPamet.IstiKaoProzor, podesavanja.ScenaNaEkranu, "Scena na istom ekranu");
        Proveri.Da(!new PodesavanjaVm(new Takt.Sistem.Podesavanja(), () => "", _ => { }) { Ekrani = [Prvi] }.ViseEkrana,
            "sa jednim ekranom izbora nema");
        return Task.CompletedTask;
    }
}
