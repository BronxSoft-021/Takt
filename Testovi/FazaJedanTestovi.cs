using Takt.Merenje;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Testovi;

/// <summary>Phase 1 (14. 12. 2026): why it stuttered, the recording and its playback, the master, the help's search.</summary>
public static class FazaJedanTestovi
{
    /// <summary>A cause is named only when the stalls lean on it; a VRAM full all game long also counts.</summary>
    public static Task Uzroci()
    {
        // 100 seconds; VRAM full for 10 of them, and 8 of the 10 stalls in exactly those seconds.
        var s = new SakupljacUzroka();
        for (int i = 0; i < 100; i++)
        {
            bool pun = i is >= 50 and < 60;
            int z = pun && i % 2 == 0 ? 2 : 0;
            if (i is 5 or 80) z = 1;
            s.Dodaj(z, vram: pun, jezgro: false, disk: false, ram: false, toplota: false, grafika: 98, procesor: 40);
        }
        var u = s.Gotovi()!;
        Proveri.Jednako(12, u.Zastoja, "svi zastoji");
        Proveri.Jednako(10, u.Vram, "zastoji uz pun VRAM");
        Proveri.Da(u.VramSekundi is >= 10 and <= 11, "VRAM pun oko 10 s (uz sekundu pre)");
        var recenice = u.Objasnjenje;
        Proveri.Da(recenice[0].StartsWith("10 od 12 zastoja") && recenice[0].Contains("VRAM"), "VRAM je prvi uzrok: " + recenice[0]);
        Proveri.Da(recenice.Any(r => r.Contains("ograničavala grafička")), "grafička na 98 % drži kadrove");
        Proveri.Jednako("ZAŠTO JE SECKALO", u.Naslov, "naslov uz zastoje");

        // Stalls spread evenly over a game where nothing stands out: no cause is invented.
        var ravno = new SakupljacUzroka();
        for (int i = 0; i < 300; i++)
            ravno.Dodaj(i % 30 == 0 ? 1 : 0, vram: i % 10 == 1, jezgro: false, disk: false, ram: false, toplota: false, grafika: 60, procesor: 30);
        var r = ravno.Gotovi()!.Objasnjenje;
        Proveri.Da(r[0].StartsWith("Zastoji se ne poklapaju"), "bez uzroka: " + r[0]);
        Proveri.Da(r.Any(x => x.Contains("V-Sync")), "grafička na 60 %, procesor miran: ograničenje kadrova");

        // No stalls: only what held the frames.
        var glatko = new SakupljacUzroka();
        for (int i = 0; i < 120; i++)
            glatko.Dodaj(0, false, jezgro: i % 2 == 0, false, false, false, grafika: 70, procesor: 30);
        var g = glatko.Gotovi()!;
        Proveri.Jednako("ŠTA JE DRŽALO KADROVE", g.Naslov, "naslov bez zastoja");
        Proveri.Da(g.Objasnjenje.Single().Contains("ograničavao procesor"), "jedno jezgro pola vremena na 100 %: procesor");
        return Task.CompletedTask;
    }

    /// <summary>The recording is saved, read back, played on another sensor order and exported for Excel.</summary>
    public static Task Zapis()
    {
        var senzori = new List<Senzor>
        {
            new(new SenzorKljuc(Grupa.Procesor, "CPU", "Temperatura procesora", "/cpu/0/t"), Jedinica.Celzijus),
            new(new SenzorKljuc(Grupa.Grafika, "GPU", "Potrošnja", "/gpu/0/w"), Jedinica.Vat),
        };
        var sakupljac = new SakupljacZapisa();
        var pocetak = new DateTime(2026, 12, 14, 21, 0, 0);
        for (int s = 0; s < 30; s++)
            sakupljac.Dodaj(s, 60 + s, 40, s == 10 ? 1 : 0, 25.5, new Snimak(pocetak.AddSeconds(s), [50 + s, s == 5 ? null : 150.25]), senzori);

        // The service came up: a third sensor joins halfway.
        var vise = senzori.Append(new Senzor(new SenzorKljuc(Grupa.Diskovi, "SSD", "Temperatura", "/ssd/1/t"), Jedinica.Celzijus)).ToList();
        for (int s = 30; s < 40; s++)
            sakupljac.Dodaj(s, 90, 70, 0, null, new Snimak(pocetak.AddSeconds(s), [80, 200, 41]), vise);

        var zapis = sakupljac.Gotov(pocetak, "Igra; sa tačkom-zarezom")!;
        var fajl = Spisak.NoviFajl("zapis" + ZapisSesije.Nastavak);
        zapis.Sacuvaj(fajl);
        var procitan = ZapisSesije.Ucitaj(fajl);
        Proveri.Jednako(40, procitan.Redovi.Count, "svi redovi");
        Proveri.Jednako(3, procitan.Senzori.Count, "tri senzora, treći od polovine");
        Proveri.Jednako(39.0, procitan.Trajanje, "trajanje");
        Proveri.Da(procitan.Red(5)!.Vrednost(1) is null, "rupa ostaje rupa");
        Proveri.Blizu(150.25, procitan.Red(6)!.Vrednost(1)!.Value, 0.001, "decimale");
        Proveri.Da(procitan.Red(3)!.Vrednost(2) is null, "treći senzor pre nego što se pojavio");
        Proveri.Jednako(1, procitan.Red(10.4)!.Zastoji, "red za sekundu: poslednji koji nije kasniji");

        // Played on a console whose list is in another order: matched by key.
        var konzola = new List<Senzor> { vise[2], vise[1], vise[0] };
        var r = new ReprodukcijaVm(procitan) { Pozicija = 35 };
        var (snimak, najmanje, najvise) = r.Stanje(konzola);
        Proveri.Jednako(41.0, snimak.Vrednosti[0], "disk na svom mestu");
        Proveri.Jednako(80.0, snimak.Vrednosti[2], "procesor na svom mestu");
        Proveri.Jednako(50.0, najmanje[2], "najmanje u celom snimku");
        Proveri.Jednako(80.0, najvise[2], "najviše u celom snimku");
        Proveri.Jednako(90.0, r.Kadrovi()!.Fps, "kadrovi tog trenutka");
        r.Brzina = "10×";
        r.Napred(1);
        Proveri.Jednako(39.0, r.Pozicija, "10× ide deset puta brže i staje na kraju");
        Proveri.Da(!r.Svira, "na kraju stoji");

        var csv = Spisak.NoviFajl("zapis.csv");
        procitan.IzveziCsv(csv);
        var redovi = File.ReadAllLines(csv);
        Proveri.Jednako(41, redovi.Length, "zaglavlje i jedan red u sekundi");
        Proveri.Da(redovi[0].Contains("CPU · Temperatura procesora (°C)"), "kolona se zove po uređaju i senzoru: " + redovi[0]);
        Proveri.Da(redovi[7].StartsWith("21:00:06;6;66;40;0;25,5;56;150,25;"), "srpski zarez u broju: " + redovi[7]);
        return Task.CompletedTask;
    }

    /// <summary>The master adds the power of the processor and the graphics card and takes the hottest part.</summary>
    public static Task Master()
    {
        var senzori = new List<Senzor>
        {
            new(new SenzorKljuc(Grupa.Procesor, "CPU", "Potrošnja paketa"), Jedinica.Vat),
            new(new SenzorKljuc(Grupa.Procesor, "CPU", "Temperatura procesora"), Jedinica.Celzijus),
            new(new SenzorKljuc(Grupa.Grafika, "GPU", "Potrošnja"), Jedinica.Vat),
            new(new SenzorKljuc(Grupa.Grafika, "GPU", "Temperatura"), Jedinica.Celzijus),
            new(new SenzorKljuc(Grupa.Grafika, "GPU", "Hotspot"), Jedinica.Celzijus),
            new(new SenzorKljuc(Grupa.Diskovi, "SSD", "Temperatura"), Jedinica.Celzijus),
        };
        var m = MasterKanal.Napravi(senzori, 10)!;
        var t = new DateTime(2026, 12, 14, 21, 0, 0);
        var (s, najmanje, najvise) = m.Dopuni(new Snimak(t, [65, 71, 180, 64, 95, 45]), new double?[6], new double?[6]);
        Proveri.Jednako(8, s.Vrednosti.Length, "dve vrednosti posle izvora");
        Proveri.Jednako(245.0, s.Vrednosti[6], "procesor + grafička");
        Proveri.Jednako(71.0, s.Vrednosti[7], "najtopliji deo, bez hotspota");
        (_, najmanje, najvise) = m.Dopuni(new Snimak(t.AddSeconds(1), [40, 60, null, 50, 80, 75]), najmanje, najvise);
        Proveri.Jednako(40.0, najmanje[6], "najmanja potrošnja");
        Proveri.Jednako(75.0, najvise[7], "disk je postao najtopliji");
        Proveri.Jednako(2, m.Snaga.Prsten.Broj, "jedan upis u grafikon po čitanju");
        m.Dopuni(new Snimak(t.AddSeconds(1), [40, 60, null, 50, 80, 75]), najmanje, najvise);
        Proveri.Jednako(2, m.Snaga.Prsten.Broj, "isto čitanje drugi put ne ulazi u grafikon");
        Proveri.Da(m.Kanal.Meraci.All(x => x.ImaSkalu), "oba merača mastera imaju stubac (i vati)");
        Proveri.Da(!new MeracVm(new SenzorVm(senzori[0], 0, new Prsten(10)), "W").ImaSkalu,
            "vati procesora i dalje bez stupca");

        Proveri.Da(MasterKanal.Napravi([new(new SenzorKljuc(Grupa.Memorija, "RAM", "Zauzeće"), Jedinica.Procenat)], 10) is null,
            "bez potrošnje i temperature nema mastera");
        return Task.CompletedTask;
    }

    /// <summary>The help's search: every word, accents do not matter, a matching title brings the whole section.</summary>
    public static Task PretragaPomoci()
    {
        Proveri.Jednako(Pomoc.Spisak.Length, Pomoc.Trazi("").Count, "prazna pretraga: sve");
        var secka = Pomoc.Trazi("SECKA");
        Proveri.Da(secka.Any(o => o.Naslov.StartsWith("ZAŠTO JE SECKALO")), "„secka“ nalazi „seckalo“");
        var vram = Pomoc.Trazi("vram pun");
        Proveri.Da(vram.Count > 0 && vram.All(o => o.Stavke.All(st => Pomoc.Normalno(Pomoc.Deo(st)).Contains("vram") &&
                                                                    Pomoc.Normalno(Pomoc.Deo(st)).Contains("pun"))),
            "samo redovi sa obe reči");
        var master = Pomoc.Trazi("master kanal");
        Proveri.Da(master.Any(o => o.Naslov.StartsWith("MASTER") && o.Stavke.Length == Pomoc.Spisak.First(x => x.Naslov.StartsWith("MASTER")).Stavke.Length),
            "naslov nađen: ceo odeljak");
        Proveri.Jednako(0, Pomoc.Trazi("qqqzzz").Count, "ništa");

        var delovi = Prikaz.Bogat.Istaknuto("Zašto je seckalo", ["secka"]);
        Proveri.Jednako(3, delovi.Count, "pre, nađeno, posle");
        Proveri.Jednako(("secka", true), delovi[1], "istaknuto mesto, sa kvačicama kakve jesu");
        return Task.CompletedTask;
    }

    /// <summary>The computer report leaves the user's and the computer's names out.</summary>
    public static Task Bezlicno()
    {
        var profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var tekst = $"Greška u {profil}\\AppData\\Roaming\\BronxSoft Takt na {Environment.MachineName}, korisnik {Environment.UserName}.";
        var cisto = ProzorVm.Bezlicno(tekst);
        Proveri.Da(cisto.Contains("%USERPROFILE%\\AppData"), "putanja profila: " + cisto);
        if (Environment.UserName.Length >= 3)
            Proveri.Da(!cisto.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase), "nema imena korisnika");
        if (Environment.MachineName.Length >= 3)
            Proveri.Da(!cisto.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase), "nema imena računara");
        return Task.CompletedTask;
    }
}
