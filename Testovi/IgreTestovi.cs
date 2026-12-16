using Takt.Merenje;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Testovi;

/// <summary>Frames, the game on screen, the session report and the clip light.</summary>
public static class IgreTestovi
{
    public static Task SesijaIntervalIUpis()
    {
        var senzori = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Procesor, "CPU", "Opterećenje jezgra 1"), Jedinica.Procenat), 0, new Prsten(4)),
            new(new Senzor(new SenzorKljuc(Grupa.Grafika, "GPU", "Zauzeće VRAM"), Jedinica.Procenat), 1, new Prsten(4)),
        };
        var kanali = KanalVm.Napravi(senzori);
        var pocetak = new DateTime(2026, 12, 1, 20, 0, 0);
        double?[] vrednosti = [100, 99];
        foreach (var kanal in kanali)
            kanal.Osvezi(new Snimak(pocetak, vrednosti), vrednosti, vrednosti, pocetak);

        var uzorak = new Protokol.Igra(7, "Probna igra", null, 60, 17, 20, 50, 0);
        var izvor = Guid.NewGuid();
        void Snimi(SnimacSesije snimac, int perioda)
        {
            var igra = new IgraVm();
            for (int s = 0; s <= 70; s += perioda)
            {
                igra.Postavi(uzorak with { Brojac = new(izvor, s / 5 * 2) });
                snimac.Uzmi(igra, kanali, pocetak.AddSeconds(s));
            }
            igra.Postavi(null);
            snimac.Uzmi(igra, kanali, pocetak.AddSeconds(85));
        }

        foreach (int perioda in new[] { 1, 2, 5 })
        {
            var snimac = new SnimacSesije(Spisak.NoviFajl($"sesije-interval-{perioda}"))
                { CitajDrajver = () => null, MeriPozadinu = _ => "" };
            Snimi(snimac, perioda);
            var izvestaj = snimac.Ucitaj().Single();
            Proveri.Jednako(60, izvestaj.VramPunSekundi, $"VRAM sekunde sa intervalom {perioda}");
            Proveri.Jednako(60, izvestaj.JezgroNa100Sekundi, $"CPU sekunde sa intervalom {perioda}");
            Proveri.Jednako(24, izvestaj.Zastoji, $"zastoji sa intervalom {perioda}");
            Proveri.Jednako(izvestaj.Zastoji, izvestaj.Kriva!.Zastoji.Sum(), "krivulja i ukupan broj zastoja se slažu");
        }

        var zauzetaPutanja = Spisak.NoviFajl("sesija-bez-upisa");
        File.WriteAllText(zauzetaPutanja, "fajl na putanji foldera");
        var neuspesan = new SnimacSesije(zauzetaPutanja) { CitajDrajver = () => null, MeriPozadinu = _ => "" };
        bool sacuvana = false;
        string? greska = null;
        neuspesan.Zavrsena += _ => sacuvana = true;
        neuspesan.CuvanjeNijeUspelo += ime => greska = ime;
        Snimi(neuspesan, 5);
        Proveri.Da(!sacuvana && !neuspesan.Snima && greska == uzorak.Ime, "neuspešan upis završava snimanje i prijavljuje grešku");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Ten seconds at 60 FPS with nine 80 ms frames, one of them in the last second: 60 FPS, one stall now, and
    /// a 1 % low far below the average (nine of ~590 frames is more than 1 %). One slow frame alone would not move
    /// the 1 % low - that is the definition, not a fault.
    /// </summary>
    public static Task Kadrovi()
    {
        var merac = new MeracKadrova();
        int[] spori = [100, 150, 200, 250, 300, 350, 400, 450, 590];
        double t = 0;
        for (int i = 0; i < 600; i++)
        {
            t += spori.Contains(i) ? 80 : 1000.0 / 60;
            merac.Zabelezi(1234, t);
        }

        var igra = merac.Stanje(sada: t).Single();
        Proveri.Jednako(9, igra.Brojac!.Ukupno, "brojač vidi i zastoje pre poslednje sekunde");
        Proveri.Jednako(igra.Brojac, merac.Stanje(sada: t).Single().Brojac, "isto očitavanje ne dodaje zastoje");
        Proveri.Jednako(igra.Brojac, Protokol.Citaj(Protokol.Igre([igra]))!.Igre!.Single().Brojac,
            "brojač prolazi kroz protokol");
        Proveri.Da(igra.Fps is >= 56 and <= 61, $"oko 60 kadrova u poslednjoj sekundi (dobijeno {igra.Fps})");
        Proveri.Blizu(80, igra.NajviseMs, 0.5, "najduži kadar je onaj od 80 ms");
        Proveri.Jednako(1, igra.Zastoji, "jedan kadar od 80 ms u poslednjoj sekundi je zastoj");
        Proveri.Blizu(12.5, igra.Low1, 0.2, "1% low je 1000 / 80 ms kad je više od 1 % kadrova sporo");

        // Events arrive about a second late, so a program counts as drawing for 2,5 s after its last frame.
        Proveri.Jednako(1, merac.Stanje(sada: t + 1500).Count, "kadrovi kasne, pa program ostaje još malo");
        Proveri.Jednako(0, merac.Stanje(sada: t + 3000).Count, "program koji ne crta 2,5 s nije više na spisku");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The game is the program in front that draws and covers its whole screen; Takt itself in front does not end
    /// it; a window (Viber while chatting, RadioBOSS) is not a game, nor a full-screen browser or video player, nor a
    /// program the user marked "Nije igra".
    /// </summary>
    public static Task Birac()
    {
        var birac = new BiracIgre();
        var igra = new Protokol.Igra(10, "Hellblade2-Win64-Shipping", null, 58, 17, 25, 41, 0);
        var takt = new Protokol.Igra(20, "Takt", null, 2, 500, 500, 0, 0);
        var pregledac = new Protokol.Igra(30, "chrome", null, 60, 16, 17, 55, 0);
        var viber = new Protokol.Igra(40, "Viber", null, 48, 20, 60, 5, 0);
        var radio = new Protokol.Igra(50, "radioboss", null, 42, 24, 40, 27, 0);
        var drugar = new Protokol.Igra(60, "undergrand_companion", null, 60, 16, 17, 55, 0);

        Proveri.Jednako(10, birac.Izaberi([igra, takt], 10, _ => true)?.Pid, "igra preko celog ekrana, u prvom planu");
        Proveri.Jednako(10, birac.Izaberi([igra, takt], 20, _ => false)?.Pid, "klik na Takt (drugi ekran) ne prekida igru");
        Proveri.Jednako(null, birac.Izaberi([takt], 20, _ => false)?.Pid, "kad igra prestane da crta, nema igre");

        // 19-21. 11. 2026: 24 Viber and 6 RadioBOSS "sessions", and the Scene opened over them by itself.
        Proveri.Jednako(null, new BiracIgre().Izaberi([viber], 40, _ => false)?.Pid, "Viber u prozoru nije igra");
        Proveri.Jednako(null, new BiracIgre().Izaberi([radio], 50, _ => false)?.Pid, "RadioBOSS u prozoru nije igra");
        Proveri.Jednako(null, new BiracIgre().Izaberi([igra], 10, _ => false)?.Pid, "ni igra u prozoru (samo ceo ekran)");
        Proveri.Jednako(null, new BiracIgre().Izaberi([pregledac], 30, _ => true)?.Pid, "pregledač preko celog ekrana je video, ne igra");

        // "Nije igra": by the name the session list shows, also while the program is already the game.
        var nisuIgre = new List<string>();
        var sa = new BiracIgre(() => nisuIgre);
        Proveri.Jednako(60, sa.Izaberi([drugar], 60, _ => true)?.Pid, "nepoznat program preko celog ekrana je igra");
        nisuIgre.Add("undergrand_companion");
        Proveri.Jednako(null, sa.Izaberi([drugar], 60, _ => true)?.Pid, "posle „Nije igra“ više nije, ni dok već crta");
        nisuIgre.Add("Hellblade2");
        Proveri.Jednako(null, sa.Izaberi([igra], 10, _ => true)?.Pid, "„Nije igra“ po skraćenom imenu važi i za pravo ime procesa");

        Proveri.Jednako("Hellblade2", IgraVm.LepoIme("Hellblade2-Win64-Shipping"), "ime bez repa endžina");

        // First real game (18. 11. 2026): the shortened name was compared with the raw one, so every reading looked
        // like a new game and the frame chart held one point. Five readings of one game must leave five points.
        var vm = new IgraVm();
        for (int i = 0; i < 5; i++) vm.Postavi(igra with { NajviseMs = 20 + i });
        Proveri.Jednako(5, vm.Frametime.Broj, "grafikon kadrova raste dok igra traje");
        Proveri.Da(vm.FrametimeTekst.StartsWith("prosek"), "vreme kadra piše da je prosek, jer grafikon crta najduži");

        Proveri.Jednako("jezgro 6", KanalVm.ImeJezgra("Opterećenje jezgra 6"), "natpis jezgra u nominativu");
        return Task.CompletedTask;
    }

    /// <summary>
    /// "Ovo je igra" (30. 11. 2026): WinUAE in a window is a game once marked, the mark wins over "Nije igra" and over
    /// the everyday list, and it still has to be in front. The settings list shows each program once, says what
    /// Takt thinks of it, and keeps its rows while they only change numbers.
    /// </summary>
    public static Task OvoJeIgra()
    {
        var amiga = new Protokol.Igra(70, "winuae64", null, 50, 20, 22, 48, 0);
        var pregledac = new Protokol.Igra(30, "chrome", null, 60, 16, 17, 55, 0);
        var takt = new Protokol.Igra(20, "Takt", null, 2, 500, 500, 0, 0);
        List<string> su = [], nisu = ["winuae64"];
        var birac = new BiracIgre(() => nisu, () => su);

        Proveri.Jednako(null, birac.Izaberi([amiga], 70, _ => false)?.Pid, "WinUAE u prozoru, neoznačen: nije igra");
        su.Add("winuae64");
        Proveri.Jednako(70, birac.Izaberi([amiga], 70, _ => false)?.Pid, "„Ovo je igra“: i u prozoru, i preko „Nije igra“");
        Proveri.Jednako(70, birac.Izaberi([amiga, takt], 20, _ => false)?.Pid, "klik na Takt je ne prekida");
        Proveri.Jednako(null, new BiracIgre(null, () => su).Izaberi([amiga], 20, _ => false)?.Pid, "mora biti napred da bi počela");
        su.Add("chrome");
        Proveri.Jednako(30, new BiracIgre(null, () => su).Izaberi([pregledac], 30, _ => false)?.Pid, "oznaka važi i za svakodnevni program");

        int oznaceno = 0;
        var vm = new IgreVm((_, _) => oznaceno++, _ => { });
        vm.Osvezi(null, null, [], []);
        Proveri.Da(vm.NemaIzvora, "bez usluge kaže zašto nema spiska");

        var dva = new Protokol.Igra(71, "winuae64", null, 25, 40, 44, 20, 0);
        vm.Osvezi([amiga, dva, pregledac, takt], 70, ["winuae64"], ["Viber"]);
        Proveri.Jednako("chrome, winuae64", string.Join(", ", vm.Crtaju.Select(r => r.Ime)), "jedan red po programu, bez Takta, najbrži prvi");
        var red = vm.Crtaju.Single(r => r.Ime == "winuae64");
        var hrom = vm.Crtaju.Single(r => r.Ime == "chrome");
        Proveri.Jednako("igra sada", red.Stanje, "igra koju Takt sada prati");
        Proveri.Da(!red.MozeIgra && red.MozeNije, "označena: nudi samo „Nije igra“");
        Proveri.Jednako("svakodnevni program", hrom.Stanje, "pregledač");
        Proveri.Da(hrom.MozeIgra && !hrom.MozeNije, "pregledač nudi samo „Ovo je igra“");
        Proveri.Da(vm.ImaSuIgre && vm.ImaNisuIgre, "oba spiska se vide");

        vm.Osvezi([amiga with { Fps = 49 }], null, ["winuae64"], []);
        Proveri.Da(ReferenceEquals(red, vm.Crtaju.Single(r => r.Ime == "winuae64")), "red ostaje isti objekat (dugme se ne pomera ispod miša)");
        Proveri.Jednako("uvek igra", red.Stanje, "označena, a ne prati se sada");
        Proveri.Da(!vm.ImaNisuIgre, "prazan spisak se skriva");

        // WinUAE pauses when Takt is clicked: it stays on the list half an hour, and can still be marked.
        var sad = new DateTime(2026, 11, 30, 22, 40, 0);
        vm.Osvezi([amiga, pregledac], null, [], [], sad);
        vm.Osvezi([pregledac], null, [], [], sad.AddSeconds(5));
        var pauza = vm.Crtaju.Single(r => r.Ime == "winuae64");
        Proveri.Jednako("crtao do 22:40", pauza.Stanje, "pauziran program ostaje na spisku");
        Proveri.Da(pauza.MozeIgra && pauza.Fps == Format.Nema, "i dalje može „Ovo je igra“");
        vm.Osvezi([pregledac], null, [], [], sad.AddMinutes(31));
        Proveri.Da(vm.Crtaju.All(r => r.Ime != "winuae64"), "posle pola sata nestaje");

        vm.OvoJeIgra("x");
        Proveri.Jednako(1, oznaceno, "dugme ide do prozora koji čuva spisak");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Power of a session (30. 11. 2026): the processor's and the graphics card's watts over the time played, the
    /// price by the user's kWh, and the graphics driver of that session.
    /// </summary>
    public static async Task SesijaStruja()
    {
        var senzori = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Procesor, "Ryzen", "Potrošnja paketa"), Jedinica.Vat), 0, new Prsten(4)),
            new(new Senzor(new SenzorKljuc(Grupa.Grafika, "RX 6600", "Potrošnja"), Jedinica.Vat), 1, new Prsten(4)),
        };
        var kanali = KanalVm.Napravi(senzori);
        double?[] v = [60, 140];
        foreach (var k in kanali) k.Osvezi(new Snimak(DateTime.Now, v), v, v, DateTime.Now);

        var snimac = new SnimacSesije(Spisak.NoviFajl("sesije-struja")) { CitajDrajver = () => "AMD Adrenalin 26.11.2" };
        IzvestajSesije? izvestaj = null;
        snimac.Zavrsena += i => izvestaj = i;
        var igra = new IgraVm();
        var t = new DateTime(2026, 11, 30, 20, 0, 0);
        for (int s = 0; s < 3610; s++)
        {
            igra.Postavi(new Protokol.Igra(7, "Alan Wake 2", null, 50, 20, 22, 40, 0));
            snimac.Uzmi(igra, kanali, t.AddSeconds(s));
        }
        await Task.Delay(200);
        for (int s = 3610; s < 3630; s++) { igra.Postavi(null); snimac.Uzmi(igra, kanali, t.AddSeconds(s)); }

        Proveri.Da(izvestaj is not null, "izveštaj postoji");
        Proveri.Blizu(200, izvestaj!.EnergijaWh ?? 0, 1, "200 W kroz sat = 200 Wh");
        Proveri.Blizu(200, izvestaj.SnagaW ?? 0, 0.5, "prosečna snaga");
        Proveri.Jednako("AMD Adrenalin 26.11.2", izvestaj.Drajver, "drajver te sesije");
        IzvestajSesije.CenaKwh = 12;
        IzvestajSesije.ValutaKwh = "RSD";
        Proveri.Da(izvestaj.StrujaTekst!.Contains("200 Wh") && izvestaj.StrujaTekst.Contains("≈ 2,40 RSD"),
            $"struja i cena (bilo: „{izvestaj.StrujaTekst}“)");
        Proveri.Da(izvestaj.Redovi.Any(r => r.StartsWith("Drajver grafičke")), "drajver je u izveštaju");

        // An old report (before 30. 11.) reads without the new fields.
        var star = System.Text.Json.JsonSerializer.Deserialize<IzvestajSesije>(
            """{"Igra":"Dead Space","Pocetak":"2026-11-18T21:00:00","TrajanjeSekundi":600,"ProsekFps":60,"Low1":48,"Stucanja":0,"VramPunSekundi":0,"NajJezgroProcenat":0,"JezgroNa100Sekundi":0}""");
        Proveri.Da(star is { EnergijaWh: null, Drajver: null, StrujaTekst: null }, "stari izveštaj se čita, bez struje");

        Proveri.Jednako("560.94", DrajverGrafike.Nvidia("32.0.15.6094"), "NVIDIA broj iz Windowsovog");
    }

    /// <summary>
    /// One game across its sessions (30. 11. 2026): the chosen one against the average of the others, and the
    /// session where the graphics driver changed.
    /// </summary>
    public static Task PoredjenjeSesija()
    {
        IzvestajSesije S(string igra, int dan, double fps, double gpu, string drajver) =>
            new(igra, new DateTime(2026, 11, dan, 20, 0, 0), 3600, fps, fps * 0.7, 0, 70, null, gpu, null, null, 0, null, 0, 0,
                300, 200, drajver);

        var a = S("Alan Wake 2", 20, 50, 70, "AMD Adrenalin 26.10.2");
        var b = S("Alan Wake 2", 24, 52, 72, "AMD Adrenalin 26.10.2");
        var c = S("Alan Wake 2", 29, 47, 76, "AMD Adrenalin 26.11.2");
        var x = S("Dead Space", 28, 90, 60, "AMD Adrenalin 26.11.2");
        var vm = new SesijeVm([c, x, b, a]);

        Proveri.Da(ReferenceEquals(c, vm.Izabrana) && vm.ImaPoredjenje, "najnovija je izabrana i ima sa čim da se poredi");
        Proveri.Jednako(3, vm.IstaIgra.Count, "samo sesije iste igre");
        Proveri.Da(vm.IstaIgra[0] is { Ova: true, NoviDrajver: true } && !vm.IstaIgra[1].NoviDrajver, "označena ova i novi drajver");
        Proveri.Da(vm.Poredjenje[1] == "Prosečan FPS: 47 FPS, za 4 manje (prosek 51)", $"FPS prema proseku (bilo: „{vm.Poredjenje[1]}“)");
        Proveri.Da(vm.Poredjenje.Any(r => r.Contains("26.10.2 → 26.11.2")), "rečenica o novom drajveru");

        // One entry per game on the left (30. 11. 2026): the game played last first, with its count and total time.
        Proveri.Jednako("Alan Wake 2, Dead Space", string.Join(", ", vm.Igre.Select(i => i.Ime)), "jedna stavka po igri");
        Proveri.Jednako("3 sesije · 3 h 0 min", vm.Igre[0].Kratko, "broj sesija i ukupno vreme");
        Proveri.Da(vm.Igre[0].Pregled[1].StartsWith("Prosečno 50 FPS"), $"prosek po vremenu igranja (bilo: „{vm.Igre[0].Pregled[1]}“)");
        Proveri.Da(vm.Igre[0].Pregled.Any(r => r.StartsWith("Struja: 900 Wh")), "struja svih sesija igre");

        vm.Izabrana = vm.IstaIgra[2].Sesija;
        Proveri.Da(vm.IstaIgra[2].Ova && ReferenceEquals(a, vm.Izabrana), "klik na red pokazuje tu sesiju");
        Proveri.Jednako(5, vm.BrojZa("alan wake 2") + vm.BrojZa("Dead Space") + 1, "broj sesija za „Nije igra“");

        vm.IzabranaIgra = vm.Igre[1];
        Proveri.Da(ReferenceEquals(x, vm.Izabrana) && !vm.ImaPoredjenje, "igra sa jednom sesijom nema poređenje");
        return Task.CompletedTask;
    }

    /// <summary>Ten seconds to start, the game plays, stops: after fifteen seconds the report is saved.</summary>
    public static Task Sesija()
    {
        var folder = Spisak.NoviFajl("sesije");
        var snimac = new SnimacSesije(folder);
        var igra = new IgraVm();
        IzvestajSesije? zavrsena = null;
        snimac.Zavrsena += i => zavrsena = i;

        var t = new DateTime(2026, 11, 18, 21, 0, 0);
        for (int s = 0; s < 120; s++)
        {
            igra.Postavi(new Protokol.Igra(5, "Dead Space", null, 60, 16.7, s == 50 ? 90 : 18, 48, s == 50 ? 1 : 0));
            snimac.Uzmi(igra, [], t.AddSeconds(s));
        }

        Proveri.Da(snimac.Snima, "sesija se snima dok igra radi");
        Proveri.Da(snimac.Snima, "sesija se snima");
        Proveri.Da(snimac.Tekst.StartsWith("snima sesiju"), "Scena kaže da se snima");

        for (int s = 120; s < 140; s++)
        {
            igra.Postavi(null);
            snimac.Uzmi(igra, [], t.AddSeconds(s));
        }

        Proveri.Da(!snimac.Snima, "sesija se završava 15 s posle igre");
        Proveri.Jednako("", snimac.Tekst, "kad se ne snima, ni tekst ne kaže da snima (jedan gospodar)");
        Proveri.Da(zavrsena is not null, "izveštaj je napravljen");
        Proveri.Jednako("Dead Space", zavrsena!.Igra, "ime igre");
        Proveri.Blizu(60, zavrsena.ProsekFps, 0.01, "prosečan FPS");
        Proveri.Blizu(48, zavrsena.Low1, 0.01, "1% low sesije je prosek najgorih 1 % sekundi");
        Proveri.Jednako(1, zavrsena.Zastoji, "jedan zastoj");
        Proveri.Da(zavrsena.TrajanjeSekundi is >= 100 and <= 120, $"trajanje bez prvih 10 s čekanja ({zavrsena.TrajanjeSekundi})");

        var sacuvane = snimac.Ucitaj();
        Proveri.Jednako(1, sacuvane.Count, "izveštaj je sačuvan i čita se");
        Proveri.Jednako("Dead Space", sacuvane[0].Igra, "isti izveštaj");

        // A game shorter than a minute is not a session.
        var kratak = new SnimacSesije(Spisak.NoviFajl("sesije-kratke"));
        for (int s = 0; s < 40; s++) { igra.Postavi(new Protokol.Igra(6, "Kratko", null, 60, 16, 18, 50, 0)); kratak.Uzmi(igra, [], t.AddSeconds(s)); }
        for (int s = 40; s < 60; s++) { igra.Postavi(null); kratak.Uzmi(igra, [], t.AddSeconds(s)); }
        Proveri.Jednako(0, kratak.Ucitaj().Count, "kraće od minuta se ne čuva");

        // "Nije igra" removes only that program's sessions (hard delete in the test, the Recycle Bin in the program).
        Proveri.Jednako(0, snimac.Obrisi("Viber", uKorpu: false), "tuđe sesije ostaju");
        Proveri.Jednako(1, snimac.Ucitaj().Count, "Dead Space je još tu");
        Proveri.Jednako(1, snimac.Obrisi("dead space", uKorpu: false), "brišu se sesije tog programa");
        Proveri.Jednako(0, snimac.Ucitaj().Count, "i nema ih više");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The session's 1 % low is the average of the worst one percent of its seconds. The old code took the 5th
    /// percentile - a "worst 5 % of seconds" - so the report and the screen showed two numbers for one game.
    /// </summary>
    public static Task Low1Sesije()
    {
        Proveri.Jednako(0.0, IzvestajSesije.Najgorih1Procenat([]), "bez uzoraka nema 1% low");
        Proveri.Blizu(20, IzvestajSesije.Najgorih1Procenat([20, 60, 60, 60, 60]), 0.01,
            "1 % od pet uzoraka je jedan uzorak, i to najgori");

        var sto = Enumerable.Repeat(60.0, 95).Concat([10, 11, 12, 13, 14]).ToList();
        Proveri.Blizu(10, IzvestajSesije.Najgorih1Procenat(sto), 0.01, "1 % od sto je jedan, i to najgori (ne peti)");

        var cetiristo = Enumerable.Repeat(60.0, 396).Concat(Enumerable.Repeat(10.0, 4)).ToList();
        Proveri.Blizu(10, IzvestajSesije.Najgorih1Procenat(cetiristo), 0.01, "1 % od četiristo su četiri najgora");
        return Task.CompletedTask;
    }

    /// <summary>
    /// A loading screen or a menu stops frames for a few seconds, and the game card used to vanish from the Scene
    /// each time (three seconds of patience). Fifteen seconds is the same patience the session recorder has.
    /// </summary>
    public static Task NeNestaje()
    {
        Proveri.Da(PomocnikKlijent.IgreSveze(TimeSpan.FromSeconds(5)), "pet sekundi bez kadrova je pauza");
        Proveri.Da(PomocnikKlijent.IgreSveze(TimeSpan.FromSeconds(14)), "i četrnaest je još pauza");
        Proveri.Da(!PomocnikKlijent.IgreSveze(TimeSpan.FromSeconds(20)), "posle dvadeset igra je otišla");
        return Task.CompletedTask;
    }

    /// <summary>
    /// A maximized window covers the monitor rectangle on a screen without a taskbar, but it is not full screen: a
    /// maximized browser used to count as a game because of that (found 19. 11. 2026).
    /// </summary>
    public static Task Pokrivanje()
    {
        // 1920 x 1080 monitor; Takt's own maximized window measures -8,-8 to 1928,1088.
        Proveri.Da(!BiracIgre.Pokriva(-8, -8, 1928, 1088, 0, 0, 1920, 1080, maksimizovan: true),
            "maksimizovan prozor nije ceo ekran");
        Proveri.Da(BiracIgre.Pokriva(-8, -8, 1928, 1088, 0, 0, 1920, 1080, maksimizovan: false),
            "isti prozor bez maksimizacije jeste ceo ekran (borderless)");
        Proveri.Da(!BiracIgre.Pokriva(100, 100, 1000, 700, 0, 0, 1920, 1080, maksimizovan: false),
            "prozor u sredini nije ceo ekran");
        Proveri.Da(!BiracIgre.Pokriva(0, 0, 1920, 1000, 0, 0, 1920, 1080, maksimizovan: false),
            "ni prozor koji ne pokriva donju ivicu");
        return Task.CompletedTask;
    }

    /// <summary>A temperature over the hot limit lights the clip, which stays on until clicked.</summary>
    public static Task Clip()
    {
        var senzori = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Grafika, "GPU", "Opterećenje"), Jedinica.Procenat), 0, new Prsten(30)),
            new(new Senzor(new SenzorKljuc(Grupa.Grafika, "GPU", "Temperatura"), Jedinica.Celzijus), 1, new Prsten(30)),
            new(new Senzor(new SenzorKljuc(Grupa.Grafika, "GPU", "Zauzeće VRAM"), Jedinica.Procenat), 2, new Prsten(30)),
        };
        var gpu = KanalVm.Napravi(senzori).Single(k => k.Naslov == "GPU");

        var t = DateTime.Now;
        void Citaj(double opt, double temp, double vram)
        {
            double?[] v = [opt, temp, vram];
            for (int i = 0; i < senzori.Count; i++) senzori[i].Prsten.Dodaj(v[i]);
            gpu.Osvezi(new Snimak(t, v), v, v, t);
            t = t.AddSeconds(1);
        }

        for (int i = 0; i < 5; i++) Citaj(50, 70, 60);
        Proveri.Da(!gpu.Clip, "70 °C nije razlog za lampicu");

        Citaj(99, 93, 60);
        Proveri.Da(gpu.Clip, "93 °C (preko 90) pali lampicu");
        Proveri.Da(gpu.ClipOpis.Contains("Temperatura"), "lampica kaže šta i kada");

        Citaj(50, 70, 60);
        Proveri.Da(gpu.Clip, "lampica ostaje upaljena i kad se ohladi");

        gpu.UgasiClip();
        Proveri.Da(!gpu.Clip, "klik je gasi");

        Citaj(50, 70, 97);
        Proveri.Da(gpu.Clip && gpu.ClipOpis.Contains("VRAM"), "pun VRAM pali lampicu");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The session over time (30. 11. 2026): ten-second slices, an empty slice where the game was away, the minute
    /// with the most stutters, the balloon's lines - and a recorded session carries its curve and what was in the
    /// background.
    /// </summary>
    public static async Task KrivaSesije()
    {
        var sakupljac = new SakupljacKrive();
        for (int s = 0; s < 30; s++) sakupljac.Dodaj(s, 60, 40, 70, 65, 80, 0);
        for (int s = 50; s < 70; s++) sakupljac.Dodaj(s, 30, 10, 72, 66, 97, s % 3 == 0 ? 1 : 0);
        var kriva = sakupljac.Gotova()!;
        Proveri.Jednako(7, kriva.Duzina, "70 s = sedam isečaka od 10 s");
        Proveri.Da(kriva.Fps[3] is null && kriva.Fps[4] is null, "rupa gde igra nije bila na ekranu");
        Proveri.Blizu(60, kriva.Fps[0] ?? 0, 0.01, "prosek isečka");
        Proveri.Jednako(97f, kriva.Vram[6], "najveći VRAM isečka");
        Proveri.Jednako(7, kriva.Zastoji.Sum(), "zastoji po isečcima");

        var t = new DateTime(2026, 11, 30, 20, 0, 0);
        var najgori = kriva.NajgoriMinut(t);
        Proveri.Da(najgori is not null && najgori.Contains("20:01") && najgori.Contains("VRAM pun"), $"najgori minut (bilo: „{najgori}“)");
        Proveri.Jednako("igra nije bila na ekranu", Takt.Prikaz.KrivaGrafikon.Balon(kriva, 3)[0], "balon u rupi");
        Proveri.Da(Takt.Prikaz.KrivaGrafikon.Balon(kriva, 6).Any(r => r.Contains("VRAM 97 %")), "balon kaže VRAM");

        var probna = ProzorVm.ProbnaSesija(t);
        Proveri.Da(probna.Kriva is { Duzina: 420 } && probna.Kriva.Fps.Any(f => f is null), "probna sesija ima krivu sa rupom");

        // A recorded session: the background is measured once at the start and goes into the report.
        var snimac = new SnimacSesije(Spisak.NoviFajl("sesije-kriva"))
        {
            CitajDrajver = () => null,
            MeriPozadinu = _ => "Viber 1,0 GB VRAM",
        };
        IzvestajSesije? izvestaj = null;
        snimac.Zavrsena += i => izvestaj = i;
        var igra = new IgraVm();
        for (int s = 0; s < 200; s++)
        {
            igra.Postavi(new Protokol.Igra(7, "Alan Wake 2", null, 50, 20, 22, 40, 0));
            snimac.Uzmi(igra, [], t.AddSeconds(s));
            if (s == 20) await Task.Delay(100);
        }
        Proveri.Jednako("U pozadini: Viber 1,0 GB VRAM", snimac.Pozadina, "Scena vidi pozadinu dok igra traje");
        for (int s = 200; s < 220; s++) { igra.Postavi(null); snimac.Uzmi(igra, [], t.AddSeconds(s)); }

        Proveri.Da(izvestaj?.Kriva is { Duzina: 20 }, $"izveštaj nosi krivu (bilo: {izvestaj?.Kriva?.Duzina})");
        Proveri.Da(izvestaj!.Redovi.Any(r => r == "Na početku igre u pozadini: Viber 1,0 GB VRAM"), "pozadina u izveštaju");
        Proveri.Jednako("", snimac.Pozadina, "posle igre Scena više ne piše pozadinu");

        var procitan = System.Text.Json.JsonSerializer.Deserialize<IzvestajSesije>(System.Text.Json.JsonSerializer.Serialize(izvestaj));
        Proveri.Da(procitan?.Kriva?.Duzina == 20 && procitan.Kriva.Fps[1] is not null, "kriva se čuva i čita iz fajla");
    }

    /// <summary>
    /// "Pre igre" (30. 11. 2026): the programs over the thresholds, without Windows' own and the game, summed by
    /// name, and the counters' instance names.
    /// </summary>
    public static Task PozadinaIgre()
    {
        var vram = new Dictionary<string, double> { ["Viber"] = 1009, ["msedge"] = 922, ["dwm"] = 4425, ["AlanWake2"] = 6000, ["Slack"] = 90 };
        var gpu = new Dictionary<string, double> { ["msedge"] = 4 };
        var cpu = new Dictionary<string, double> { ["Docker Desktop"] = 8, ["Slack"] = 1 };
        var programi = Sistem.PozadinaIgre.Izaberi(vram, gpu, cpu, "AlanWake2");
        Proveri.Jednako("msedge, Viber, Docker Desktop", string.Join(", ", programi.Select(p => p.Ime)),
            "bez dwm-a, igre i sitnih; najteži prvi");
        Proveri.Jednako("Edge 922 MB VRAM, 4 % GPU · Viber 1,0 GB VRAM · Docker Desktop 8 % CPU", Sistem.PozadinaIgre.Opis(programi), "opis");
        Proveri.Jednako(6016, Sistem.PozadinaIgre.PidIzInstance("pid_6016_luid_0x00000000_0x0001432f_phys_0"), "pid iz imena brojača");

        // 2. 12. 2026: Viber "72,2 GB" on an 8 GB card. More than the whole card is not believed.
        var nemoguce = Sistem.PozadinaIgre.Izaberi(new Dictionary<string, double> { ["Viber"] = 73_933, ["AMDRSServ"] = 1300 },
            new Dictionary<string, double>(), new Dictionary<string, double>(), null, 8176);
        Proveri.Jednako("AMD Software 1,3 GB VRAM", Sistem.PozadinaIgre.Opis(nemoguce), "VRAM veći od kartice se ne prikazuje");
        Proveri.Da(Sistem.PozadinaIgre.KarticaMb() is null or > 0, "memorija kartice iz registra (ili ništa)");
        Proveri.Jednako(null, Sistem.PozadinaIgre.PidIzInstance("_Total"), "ukupno nije program");
        return Task.CompletedTask;
    }

    /// <summary>Week by week (30. 11. 2026): Monday to Sunday, the week before only when it is really the one before.</summary>
    public static Task Nedelje()
    {
        IzvestajSesije S(string igra, int mesec, int dan, double sati, double? wh = null) =>
            new(igra, new DateTime(2026, mesec, dan, 20, 0, 0), sati * 3600, 60, 40, 6, 70, null, 70, null, null, 0, null, 0, 0,
                wh, wh is { } w ? w / sati : null);

        var sesije = new[]
        {
            S("Dead Space", 11, 30, 1, 160), S("Alan Wake 2", 11, 29, 3, 600), S("Alan Wake 2", 11, 24, 2),
            S("re4", 11, 23, 0.5), S("Diablo III", 11, 2, 1),
        };
        var nedelje = NedeljaSesija.Napravi(sesije);
        Proveri.Jednako("30. 11. - 6. 12. 2026., 23. 11. - 29. 11. 2026., 2. 11. - 8. 11. 2026.",
            string.Join(", ", nedelje.Select(n => n.Naslov)), "nedelje od ponedeljka, najnovija prva");
        Proveri.Jednako(3, nedelje[1].Sesije.Count, "nedelja ide do nedelje uveče (29. 11. je nedelja)");
        Proveri.Da(nedelje[0].Prethodna == nedelje[1] && nedelje[1].Prethodna is null, "prethodna samo kad je baš prethodna");
        Proveri.Jednako("Alan Wake 2, re4", string.Join(", ", nedelje[1].Igre.Select(i => i.Ime)), "igre po vremenu");
        Proveri.Blizu(5.0 / 5.5, nedelje[1].Igre[0].Udeo, 0.001, "udeo u nedelji");
        Proveri.Da(nedelje[1].Pregled.Any(r => r.StartsWith("Najteža za računar: Alan Wake 2 (prosečno 200 W")), "najteža igra po snazi");
        Proveri.Da(nedelje[0].Pregled.Any(r => r.Contains("manje nego prethodne nedelje")), "poređenje sa prethodnom");
        Proveri.Jednako("1 igra, 3 igre, 5 igara, 11 igara, 21 igra",
            string.Join(", ", new[] { 1, 3, 5, 11, 21 }.Select(NedeljaSesija.BrojIgara)), "padeži");

        var vm = new SesijeVm(sesije);
        Proveri.Da(vm.PoIgrama && vm.IzabranaNedelja == vm.Nedelje[0], "kreće po igrama, nedelja izabrana");
        vm.Pogled = SesijeVm.Pogledi[1];
        Proveri.Da(vm.PoNedeljama, "prekidač na nedelje");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The frame-event session stopped from outside (30. 11. 2026: a test run stopped the service's, and no game
    /// was seen until a restart) is started again by itself. Needs the right to start ETW sessions (administrator
    /// or "Performance Log Users"); without it the test only checks that tests use their own session name.
    /// </summary>
    public static async Task KadroviPonovo()
    {
        Proveri.Da(MeracKadrova.ImeSesije.StartsWith("BronxSoftTakt-kadrovi-test-", StringComparison.Ordinal),
            $"testovi imaju svoje ime sesije (bilo: {MeracKadrova.ImeSesije})");
        Proveri.Da(new MeracKadrova("pomocnik").NazivSesije != new MeracKadrova().NazivSesije && new MeracKadrova("prozor").NazivSesije != new MeracKadrova("pomocnik").NazivSesije,
            "usluga, pomoćnik i prozor imaju svaki svoju sesiju");

        // Two counters at once (the service and a helper) must not stop each other.
        using var pomocnik = new MeracKadrova("pomocnik");

        using var merac = new MeracKadrova();
        merac.Pokreni();
        if (merac.Greska is not null)
        {
            Console.WriteLine("      (bez prava na ETW sesije: ponovno pokretanje nije probano)");
            return;
        }

        using (var tudja = Microsoft.Diagnostics.Tracing.Session.TraceEventSession.GetActiveSession(MeracKadrova.ImeSesije))
            tudja?.Stop();

        var rok = DateTime.UtcNow.AddSeconds(20);
        while (merac.Ponovo == 0 && DateTime.UtcNow < rok)
        {
            merac.Stanje();
            await Task.Delay(250);
        }
        Proveri.Jednako(1, merac.Ponovo, "sesija se sama pokrenula ponovo");
        pomocnik.Pokreni();
        await Task.Delay(1500);
        merac.Stanje();
        pomocnik.Stanje();
        Proveri.Jednako(1, merac.Ponovo, "pomoćnik ne gasi sesiju usluge");
        Proveri.Jednako(0, pomocnik.Ponovo, "ni usluga pomoćnikovu");
        Proveri.Da(Microsoft.Diagnostics.Tracing.Session.TraceEventSession.GetActiveSessionNames().Contains(MeracKadrova.ImeSesije),
            "i Windows je opet ima");
    }

    /// <summary>
    /// The start and the exit of the program in the log (1. 12. 2026): the reason of a clean exit, and a run that
    /// vanished without a word reported at the next start.
    /// </summary>
    public static Task ZivotPrograma()
    {
        var fajl = Spisak.NoviFajl("radi.txt");
        Sistem.ZivotPrograma.Fajl = fajl;
        var log = Putanje.Greske;

        Sistem.ZivotPrograma.Pocni("sa prozorom");
        Proveri.Da(File.Exists(fajl), "dok radi, postoji znak života");
        Proveri.Da(File.ReadAllText(log).Contains("Prozor: pokrenut"), "početak je u dnevniku");

        // Killed from outside: no Kraj. The next start says so.
        var poruka = Sistem.ZivotPrograma.PrethodniNijeUredan();
        Proveri.Da(poruka is not null && poruka.Contains("nije uredno ugašen"), $"nestanak bez zapisa (bilo: „{poruka}“)");

        Sistem.ZivotPrograma.Pocni("sa Windowsom, u traci");
        Sistem.ZivotPrograma.Razlog("„Izlaz“ iz menija ikonice pored sata");
        Sistem.ZivotPrograma.Razlog("proces je završen mimo uobičajenog gašenja");
        Sistem.ZivotPrograma.Kraj(0);
        Sistem.ZivotPrograma.Kraj(0);
        var linije = File.ReadAllLines(log).Where(l => l.Contains("Prozor: ugašen")).ToList();
        Proveri.Jednako(1, linije.Count, "kraj se upisuje jednom");
        Proveri.Da(linije[0].Contains("„Izlaz“ iz menija"), $"prvi razlog ostaje (bilo: „{linije[0]}“)");
        Proveri.Da(!File.Exists(fajl) && Sistem.ZivotPrograma.PrethodniNijeUredan() is null, "uredan kraj briše znak života");
        return Task.CompletedTask;
    }

    /// <summary>
    /// 1. 12. 2026: a window hidden in the tray while maximized, and a game starts - the Scene showed it without
    /// the focus, WPF threw, and every "Otvori Takt" from the tray threw after it. The window now comes up, and
    /// ShowActivated is back on. Runs on its own STA thread, like a window needs.
    /// </summary>
    public static Task SkrivenUvecan()
    {
        Exception? greska = null;
        bool vidljiv = false, aktiviraSe = false, staroPuca = false;
        var nit = new Thread(() =>
        {
            try
            {
                var stari = new System.Windows.Window { WindowState = System.Windows.WindowState.Maximized, ShowActivated = false };
                try { stari.Show(); } catch (InvalidOperationException) { staroPuca = true; }
                stari.Close();

                var prozor = new System.Windows.Window { Width = 200, Height = 100, WindowState = System.Windows.WindowState.Maximized };
                Takt.Prikaz.GlavniProzor.PrikaziBezFokusa(prozor);
                vidljiv = prozor.IsVisible;
                aktiviraSe = prozor.ShowActivated;
                prozor.Close();
            }
            catch (Exception ex)
            {
                greska = ex;
            }
        });
        nit.SetApartmentState(ApartmentState.STA);
        nit.Start();
        nit.Join();

        Proveri.Da(staroPuca, "WPF zaista ne prikazuje uvećan prozor bez fokusa (stara greška)");
        Proveri.Da(greska is null, $"bez greške (bilo: {greska?.Message})");
        Proveri.Da(vidljiv && aktiviraSe, "prozor je prikazan i posle opet uzima fokus");
        return Task.CompletedTask;
    }

    /// <summary>
    /// "FPS radi" in the footer (2. 12. 2026): every state of frame counting, and the status travels from the
    /// service in the "igre" message.
    /// </summary>
    public static Task FpsStanje()
    {
        var dobro = new Protokol.StanjeKadrova(true, 0.4);
        Proveri.Jednako("FPS: radi", ProzorVm.OceniKadrove(false, true, true, dobro).Tekst, "događaji stižu");
        Proveri.Jednako("FPS se ne meri", ProzorVm.OceniKadrove(false, false, false, null).Tekst, "bez usluge");
        Proveri.Da(!ProzorVm.OceniKadrove(false, false, false, null).Lose, "bez usluge nije greška, samo činjenica");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, false, null).Lose, "usluga ćuti");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, true, new(false, 3)) is { Lose: true, Tekst: "FPS: merenje ne radi" }, "sesija mrtva");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, true, new(true, 81)) is { Lose: false, Tekst: "FPS: čeka događaje" }, "81 s tišine nije pad ETW sesije");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, true, new(true, -1)) is { Lose: false, Tekst: "FPS: čeka događaje" }, "prvi događaj još nije stigao");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, true, new(true, 300)) is { Lose: false, Tekst: "FPS: čeka događaje" }, "duga tišina nije greška");
        Proveri.Da(ProzorVm.OceniKadrove(false, true, true, new(false, 300)).Lose, "mrtva sesija ostaje greška i tokom tišine");

        var poruka = Protokol.Citaj(Protokol.Igre([], new Protokol.StanjeKadrova(true, 1.5)));
        Proveri.Da(poruka?.Kadrovi is { Radi: true, PreSekundi: 1.5 }, "stanje stiže kroz cev");
        Proveri.Da(Protokol.Citaj(Protokol.Igre([]))?.Kadrovi is null, "stara usluga bez stanja se čita");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Names compared in either language (2. 12. 2026): the VRAM percentage, the core load, the board's numbered
    /// temperatures and the meters' sensors were found only by their Serbian names.
    /// </summary>
    public static Task PoredjenjeImenaNaEngleskom()
    {
        try
        {
            Tekst.Postavi(Tekst.Engleski);
            Proveri.Da(Tekst.Isto("VRAM used", "VRAM zauzeto") && Tekst.Isto("VRAM zauzeto", "VRAM zauzeto"), "isto ime na oba jezika");
            Proveri.Da(Tekst.Isto("Core 1 temperature", "Temperatura jezgra 1"), "ime sa brojem kroz šablon");
            Proveri.Jednako("6", Tekst.PoSablonu("Core 6 load", "Opterećenje jezgra {0}"), "broj iz engleskog šablona");
            Proveri.Jednako("core 6", KanalVm.ImeJezgra("Core 6 load"), "jezgro na engleskom");
            Proveri.Da(KanalVm.JeJezgro(new SenzorKljuc(Grupa.Procesor, "Ryzen", "Core 6 load")), "jezgro bez putanje, na engleskom");

            // The board's empty input: "Temperature 3" at a steady 85 °C - no hot colour, no clip light.
            var ploca = new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Hladjenje, "Ploča", "Temperature 3"), Jedinica.Celzijus), 0, new Prsten(8));
            Proveri.Da(ploca.Pragovi() is null, "nepovezan ulaz na ploči ne gori ni na engleskom");
        }
        finally
        {
            Tekst.Postavi(Tekst.Srpski);
            Format.PostaviKulturu();
        }
        Proveri.Jednako("jezgro 6", KanalVm.ImeJezgra("Opterećenje jezgra 6"), "i dalje na srpskom");
        return Task.CompletedTask;
    }

    /// <summary>
    /// "What is new" in English (2. 12. 2026): every entry of the history has its English items, as many as the
    /// Serbian ones, so a new version cannot go out in Serbian only. And the **bold** marks are drawn, not shown.
    /// </summary>
    public static Task IstorijaNaEngleskom()
    {
        var en = Izmene.SviEngleski;
        Proveri.Jednako(Izmene.Spisak.Length, en.Count, "svaki unos istorije ima engleski");
        for (int i = 0; i < Izmene.Spisak.Length && i < en.Count; i++)
        {
            var u = Izmene.Spisak[i];
            Proveri.Jednako(u.Nove.Length, en[i].Nove.Length, $"{u.Oznaka}: broj novih stvari na engleskom");
            Proveri.Jednako(u.Dorade.Length, en[i].Dorade.Length, $"{u.Oznaka}: broj dorada na engleskom");
        }

        try
        {
            Tekst.Postavi(Tekst.Engleski);
            Proveri.Da(Izmene.Spisak[0].NovePrikaz.SequenceEqual(en[0].Nove), "na engleskom se prikazuje engleski");
            Proveri.Jednako("17 Nov 2026", Izmene.Spisak[^1].DatumPrikaz, "datum na engleskom");
        }
        finally
        {
            Tekst.Postavi(Tekst.Srpski);
            Format.PostaviKulturu();
        }
        Proveri.Da(Izmene.Spisak[0].NovePrikaz.SequenceEqual(Izmene.Spisak[0].Nove), "na srpskom srpski");

        var delovi = Takt.Prikaz.Bogat.Delovi("**Izbor ekrana** (Podešavanja): `Testovi --meri` radi");
        Proveri.Da(delovi.Count == 2 && delovi[0] is ("Izbor ekrana", true) && delovi[1].Deo == " (Podešavanja): Testovi --meri radi",
            "zvezdice postaju podebljano, a obrnuti navodnici nestaju");
        Proveri.Da(Takt.Prikaz.Bogat.Delovi("a ** b").All(d => !d.Debelo), "jedna zvezdica ne podebljava ostatak");
        return Task.CompletedTask;
    }
}
