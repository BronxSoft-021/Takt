using Takt.Merenje;
using Takt.Prikaz;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Testovi;

/// <summary>The console: which channels exist, which meters they carry, how the VU peak moves.</summary>
public static class PultTestovi
{
    private static List<SenzorVm> Senzori(IIzvorSenzora izvor) =>
        izvor.Senzori.Select((s, i) => new SenzorVm(s, i, new Prsten(10))).ToList();

    public static Task Kanali()
    {
        using var izvor = new LazniIzvor();
        var kanali = KanalVm.Napravi(Senzori(izvor));

        Proveri.Jednako("CPU, GPU, RAM, Diskovi, Vent.", string.Join(", ", kanali.Select(k => k.Naslov)), "redosled kanala");
        Proveri.Da(kanali.All(k => !k.Prazan), "probni podaci daju svakom kanalu bar jedan merač");

        var cpu = kanali[0];
        Proveri.Jednako("Opterećenje procesora", cpu.Levi?.Senzor.Ime, "CPU levo: opterećenje");
        Proveri.Jednako("Temperatura jezgra 1", cpu.Desni?.Senzor.Ime, "CPU desno: temperatura");
        Proveri.Jednako("Zauzeće commit-a", kanali[2].Desni?.Senzor.Ime, "RAM desno: commit");
        Proveri.Jednako("1", kanali[4].Levi?.Oznaka, "ventilatori: prvi i drugi");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The hottest disk means the hottest **temperature**. A disk without a thermometer falls back to its used space
    /// in percent, and 76 % used is not "hotter" than 45 °C - comparing bare numbers across units was the lie.
    /// </summary>
    public static Task Najtopliji()
    {
        var senzori = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, "Hladniji", "Temperatura"), Jedinica.Celzijus), 0, new Prsten(4)),
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, "Topliji", "Temperatura"), Jedinica.Celzijus), 1, new Prsten(4)),
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, "Topliji", "Zauzeće"), Jedinica.Procenat), 2, new Prsten(4)),
        };

        var diskovi = KanalVm.Napravi(senzori).Single(k => k.Naslov == "Diskovi");
        double?[] vrednosti = [45, 52, 76];
        diskovi.Osvezi(new Snimak(DateTime.Now, vrednosti), vrednosti, vrednosti, DateTime.Now);

        Proveri.Jednako(52.0, diskovi.Glavni?.Broj, "glavni je najtoplija temperatura, ne 76 % zauzeća");
        Proveri.Jednako("najtopliji", diskovi.DrugiTekst, "reč stoji uz temperaturu");

        // No thermometer anywhere: the group has drives but no meter, and it says so.
        var bez = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, "Jedan", "Zauzeće"), Jedinica.Procenat), 0, new Prsten(4)),
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, "Dva", "Zauzeće"), Jedinica.Procenat), 1, new Prsten(4)),
        };
        var grupa = KanalVm.Napravi(bez).Single(k => k.Naslov == "Diskovi");
        double?[] procenti = [40, 76];
        grupa.Osvezi(new Snimak(DateTime.Now, procenti), procenti, procenti, DateTime.Now);
        Proveri.Jednako("nema termometra", grupa.DrugiTekst, "bez termometra kaže zašto nema stuba");
        return Task.CompletedTask;
    }

    /// <summary>
    /// A meter needs a scale. Volts, watts, megahertz and megabytes have no natural top, so their meter draws no
    /// column and leaves only the number - a 1,2 V sensor on a 0-100 scale was a sliver pretending to be a share.
    /// </summary>
    public static Task BezSkale()
    {
        var vati = new MeracVm(
            new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Procesor, "CPU", "Potrošnja procesora"), Jedinica.Vat), 0, new Prsten(4)),
            "W");
        Proveri.Da(!vati.ImaSkalu, "vati nemaju skalu");
        vati.Osvezi(DateTime.Now);
        Proveri.Jednako(0.0, vati.Udeo, "bez skale nema stuba");

        var opterecenje = new MeracVm(
            new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Procesor, "CPU", "Opterećenje procesora"), Jedinica.Procenat), 0, new Prsten(4)),
            "%");
        Proveri.Da(opterecenje.ImaSkalu, "procenat ima skalu");

        var obrtaji = new MeracVm(
            new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Hladjenje, "Ploča", "Ventilator 1"), Jedinica.Obrtaj), 0, new Prsten(4)),
            "1");
        Proveri.Da(obrtaji.ImaSkalu, "obrtaji imaju skalu");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Six disks used to be six strips and pushed the rest off the console. Now they are one group: one meter
    /// per disk, the hottest one in the readout, and the solo panel switches between them.
    /// </summary>
    public static Task GrupaDiskova()
    {
        var senzori = new List<SenzorVm>();
        double[] temperature = [41, 35, 52, 38, 44, 36];
        for (int i = 0; i < temperature.Length; i++)
        {
            senzori.Add(new(new Senzor(new SenzorKljuc(Grupa.Diskovi, $"Disk model {i}", "Temperatura"), Jedinica.Celzijus), senzori.Count, new Prsten(4)));
            senzori.Add(new(new Senzor(new SenzorKljuc(Grupa.Diskovi, $"Disk model {i}", "Aktivnost"), Jedinica.Procenat), senzori.Count, new Prsten(4)));
        }

        var kanali = KanalVm.Napravi(senzori);
        Proveri.Jednako(1, kanali.Count(k => k.Naslov.StartsWith("Disk")), "šest diskova je jedan kanal");

        var diskovi = kanali.Single(k => k.Naslov == "Diskovi");
        Proveri.Jednako(6, diskovi.Meraci.Count, "po jedan merač za svaki disk");
        Proveri.Jednako("1 2 3 4 5 6", string.Join(" ", diskovi.Meraci.Select(m => m.Oznaka)), "merači su numerisani");
        Proveri.Da(diskovi.Meraci.All(m => m.Senzor.Ime == "Temperatura"), "merač diska je njegova temperatura");
        Proveri.Jednako("6 diskova", diskovi.Kratko, "ispod imena koliko ih je");
        Proveri.Da(diskovi.ImaIzbor, "solo panel nudi izbor diska");

        var vrednosti = new double?[senzori.Count];
        for (int i = 0; i < temperature.Length; i++) { vrednosti[2 * i] = temperature[i]; vrednosti[2 * i + 1] = 5; }
        diskovi.Osvezi(new Snimak(DateTime.Now, vrednosti), vrednosti, vrednosti, DateTime.Now);

        Proveri.Jednako(52.0, diskovi.Glavni?.Broj, "veliki broj je najtopliji disk");
        Proveri.Jednako("Disk model 0", diskovi.Uredjaj, "solo kreće od prvog diska");

        diskovi.IzabraniPodkanal = diskovi.Podkanali[2];
        Proveri.Jednako("Disk model 2", diskovi.Uredjaj, "izbor menja uređaj u zaglavlju");
        Proveri.Da(diskovi.Detalj.Senzori.All(s => s.Uredjaj == "Disk model 2"), "i tabelu");

        Proveri.Jednako("2 diska", KanalVm.BrojDiskova(2), "dva diska");
        Proveri.Jednako("1 disk", KanalVm.BrojDiskova(1), "jedan disk");
        Proveri.Jednako("12 diskova", KanalVm.BrojDiskova(12), "dvanaest");
        return Task.CompletedTask;
    }

    /// <summary>Without the driver there are no disks and no fans: their strips still stand, pale, as places.</summary>
    public static Task PraznaMesta()
    {
        var senzori = new List<SenzorVm>
        {
            new(new Senzor(new SenzorKljuc(Grupa.Procesor, "AMD Ryzen 5 5600", "Opterećenje procesora"), Jedinica.Procenat), 0, new Prsten(4)),
        };
        var kanali = KanalVm.Napravi(senzori);

        Proveri.Jednako("CPU, GPU, RAM, Diskovi, Vent.", string.Join(", ", kanali.Select(k => k.Naslov)), "mesta za sve delove");
        Proveri.Da(!kanali[0].Prazan && !kanali[0].DvaMeraca, "CPU sa jednim meračem");
        Proveri.Da(kanali.Skip(1).All(k => k.Prazan), "ostali su prazna mesta");
        Proveri.Jednako("Ryzen 5 5600", kanali[0].Kratko, "kratko ime uređaja");
        Proveri.Jednako("RX 6600", KanalVm.Skrati("AMD Radeon RX 6600"), "kratko ime grafičke");

        // An empty strip names the key that is actually missing, not always administrator rights.
        Proveri.Jednako(PawnIo.JeTu ? "traži nadzor" : "traži drajver", kanali[1].DrugiTekst,
            "prazno mesto kaže šta mu treba");
        Proveri.Da(kanali[1].OpisKanala.Contains("Klikni za objašnjenje"), "tooltip upućuje na objašnjenje");
        return Task.CompletedTask;
    }

    /// <summary>The ramp: green to 60 %, amber around 80 %, red at the top; the part's own limits move the amber.</summary>
    public static Task Rampa()
    {
        Proveri.Blizu(0, VuMerac.Polozaj(0, null, null), 0.01, "dno je zeleno");
        Proveri.Da(VuMerac.Polozaj(0.5, null, null) < 25, "pola skale je još zeleno");
        Proveri.Blizu(20, VuMerac.Polozaj(0.60, null, null), 0.01, "na 60 % tek počinje da žuti");
        Proveri.Blizu(75, VuMerac.Polozaj(0.85, null, null), 0.01, "na 85 % je narandžasto");
        Proveri.Blizu(100, VuMerac.Polozaj(1, null, null), 0.01, "vrh je crven");

        // With the part's limits: amber starts at the warm limit, red at the hot one.
        Proveri.Blizu(50, VuMerac.Polozaj(0.8, 0.8, 0.95), 0.01, "toplo je žuto");
        Proveri.Blizu(100, VuMerac.Polozaj(0.95, 0.8, 0.95), 0.01, "vruće je crveno");
        Proveri.Da(VuMerac.Polozaj(0.7, 0.8, 0.95) < 50, "ispod toplog još nije žuto");

        Proveri.Jednako(0, VuMerac.Upaljeno(0, 20), "ništa upaljeno na nuli");
        Proveri.Jednako(20, VuMerac.Upaljeno(1, 20), "sve upaljeno na vrhu");
        return Task.CompletedTask;
    }

    /// <summary>The peak holds two seconds, then falls one segment (of twenty) per second; a higher value lifts it at once.</summary>
    public static Task Vrh()
    {
        var senzor = new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Procesor, "CPU", "Opterećenje procesora"), Jedinica.Procenat), 0, new Prsten(4));
        var merac = new MeracVm(senzor, "%");
        var t = new DateTime(2026, 11, 18, 12, 0, 0);

        senzor.Osvezi(80, 80, 80); merac.Osvezi(t);
        Proveri.Blizu(0.8, merac.Vrh, 1e-9, "vrh skače odmah");

        senzor.Osvezi(20, 20, 80); merac.Osvezi(t.AddSeconds(1));
        Proveri.Blizu(0.8, merac.Vrh, 1e-9, "vrh stoji prve dve sekunde");
        Proveri.Blizu(0.2, merac.Udeo, 1e-9, "merač pada odmah");

        senzor.Osvezi(20, 20, 80); merac.Osvezi(t.AddSeconds(3));
        Proveri.Blizu(0.7, merac.Vrh, 1e-9, "posle zadržavanja pada 1/20 u sekundi");

        senzor.Osvezi(90, 20, 90); merac.Osvezi(t.AddSeconds(4));
        Proveri.Blizu(0.9, merac.Vrh, 1e-9, "nova najviša vrednost diže vrh");

        senzor.Osvezi(null, 20, 90); merac.Osvezi(t.AddSeconds(5));
        Proveri.Jednako(0.0, merac.Udeo, "bez vrednosti merač je prazan, ne izmišlja");
        Proveri.Da(!merac.ImaVrednost, "i to zna");
        return Task.CompletedTask;
    }

    public static Task Segmenti()
    {
        Proveri.Jednako(0, VuMerac.Upaljeno(0, 20), "nula ne pali ništa");
        Proveri.Jednako(1, VuMerac.Upaljeno(0.01, 20), "bilo šta iznad nule pali prvi segment");
        Proveri.Jednako(10, VuMerac.Upaljeno(0.5, 20), "pola");
        Proveri.Jednako(20, VuMerac.Upaljeno(1, 20), "puno");

        // Temperature: 20-100 °C on the scale; a 50 °C reading is 3/8 of the way up.
        var senzor = new SenzorVm(new Senzor(new SenzorKljuc(Grupa.Grafika, "GPU", "Temperatura"), Jedinica.Celzijus), 0, new Prsten(4));
        var merac = new MeracVm(senzor, "°C");
        senzor.Osvezi(50, 50, 50);
        merac.Osvezi(DateTime.Now);
        Proveri.Blizu(0.375, merac.Udeo, 1e-9, "50 °C na skali 20-100");
        Proveri.Blizu(0.875, merac.Vruce ?? 0, 1e-9, "granica 90 °C na skali");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The split that keeps the window cheap: a reading is taken silently, and the window is told separately.
    /// Without it every sensor raised a dozen notifications per second, whether or not anyone was looking.
    /// </summary>
    public static Task TihoIPaObavesti()
    {
        var senzor = new SenzorVm(
            new Senzor(new SenzorKljuc(Grupa.Procesor, "CPU", "Test"), Jedinica.Procenat), 0, new Prsten(4));

        int promena = 0;
        senzor.PropertyChanged += (_, _) => promena++;

        senzor.Postavi(42, 0, 100);
        Proveri.Jednako(0, promena, "Postavi ne diže obaveštenja");
        Proveri.Jednako<double?>(42, senzor.Broj, "vrednost je ipak primljena");

        senzor.Obavesti();
        Proveri.Da(promena >= 10, $"Obavesti diže sve kolone (bilo {promena})");
        Proveri.Jednako("42 %", senzor.Vrednost, "tekst je izračunat");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The strip's number and the small line under it are on screen all the time; they must be fresh even when
    /// the long table waits for its two seconds. Otherwise a channel would freeze the moment it is not selected.
    /// </summary>
    public static Task BezTabele()
    {
        using var izvor = new LazniIzvor();
        var kanali = KanalVm.Napravi(Senzori(izvor));
        var cpu = kanali[0];

        int n = izvor.Senzori.Count;
        var snimak = new Snimak(DateTime.Now, Enumerable.Repeat<double?>(50, n).ToArray());
        var najmanje = Enumerable.Repeat<double?>(0, n).ToArray();
        var najvise = Enumerable.Repeat<double?>(100, n).ToArray();

        cpu.Osvezi(snimak, najmanje, najvise, DateTime.Now, obavestiTabelu: false);

        Proveri.Jednako<double?>(50, cpu.Levi?.Senzor.Broj, "merač dobija vrednost i bez tabele");
        Proveri.Jednako("50 %", cpu.Levi?.Senzor.Vrednost, "levi broj na traci je osvežen");
        Proveri.Jednako("50,0 °C", cpu.DrugiTekst, "desni broj na traci je osvežen");

        // The fan channel has two meters and one big number: the second fan must still be readable under it.
        var vent = kanali[4];
        vent.Osvezi(snimak, najmanje, najvise, DateTime.Now, obavestiTabelu: false);
        Proveri.Da(!string.IsNullOrWhiteSpace(vent.DrugiTekst),
            $"ventilatori: drugi broj ispod velikog (bilo: „{vent.DrugiTekst}“)");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The disk strip's right-click choices and the game's drive (22. 11. 2026): the speed meters have a scale that
    /// grows, the group can show write speed, and during a game the strip is one drive with four meters while the
    /// others stay inside for the solo panel. A rebuilt strip keeps muted, solo and a lit clip.
    /// </summary>
    public static Task DiskIgre()
    {
        SenzorVm S(int i, string disk, string ime, Jedinica j, string ident) =>
            new(new Senzor(new SenzorKljuc(Grupa.Diskovi, disk, ime, ident), j), i, new Prsten(4));

        var senzori = new List<SenzorVm>
        {
            S(0, "SSD 870", "Temperatura", Jedinica.Celzijus, "/ssd/1/temperature/0"),
            S(1, "SSD 870", "Brzina čitanja", Jedinica.MegabajtUSekundi, "/ssd/1/takt/citanje"),
            S(2, "SSD 870", "Brzina upisa", Jedinica.MegabajtUSekundi, "/ssd/1/takt/upis"),
            S(3, "SSD 870", "Životni vek", Jedinica.Procenat, "/ssd/1/level/0"),
            S(4, "970 EVO Plus", "Temperatura", Jedinica.Celzijus, "/nvme/3/temperature/0"),
            S(5, "970 EVO Plus", "Brzina čitanja", Jedinica.MegabajtUSekundi, "/nvme/3/takt/citanje"),
            S(6, "970 EVO Plus", "Brzina upisa", Jedinica.MegabajtUSekundi, "/nvme/3/takt/upis"),
            S(7, "970 EVO Plus", "Životni vek", Jedinica.Procenat, "/nvme/3/level/0"),
            S(8, "ST12000", "Temperatura", Jedinica.Celzijus, "/hdd/0/temperature/0"),
        };
        double?[] v = [34, 2, 0.5, 97, 46, 850, 12, 99, 38];
        var snimak = new Snimak(DateTime.Now, v);

        Proveri.Jednako(3, DiskBrzina.IzIdenta("/nvme/3/temperature/0"), "broj diska iz putanje biblioteke");
        Proveri.Jednako(0, DiskBrzina.IzIdenta("/hdd/0/takt/upis"), "hdd 0");
        Proveri.Jednako<int?>(null, DiskBrzina.IzIdenta("/amdcpu/0/load/1"), "procesor nije disk");
        Proveri.Jednako<int?>(null, DiskBrzina.IzIdenta(null), "bez putanje");

        var upis = KanalVm.Napravi(senzori, metar: "Brzina upisa").Single(k => k.Naslov == "Diskovi");
        upis.Osvezi(snimak, v, v, DateTime.Now);
        Proveri.Jednako(2, upis.Meraci.Count, "upis: merač za svaki disk koji ga ima (HDD bez brzine nema)");
        Proveri.Da(upis.Meraci.All(m => m.ImaSkalu), "brzina ima stub");
        Proveri.Jednako(12.0, upis.Glavni?.Broj, "glavni broj je najbrži upis");
        Proveri.Jednako(3, upis.Podkanali[1].BrojDiska, "drugi disk je PhysicalDrive3");

        var nvme = upis.Podkanali.Single(p => p.BrojDiska == 3);
        upis.Utisan = true;
        var igra = KanalVm.DiskaIgre(upis.Podkanali, nvme);
        igra.PreuzmiOd(upis);
        igra.Osvezi(snimak, v, v, DateTime.Now);
        Proveri.Jednako("°C, čita, piše, vek", string.Join(", ", igra.Meraci.Select(m => m.Oznaka)), "četiri merača diska igre");
        Proveri.Jednako(46.0, igra.Glavni?.Broj, "veliki broj je temperatura diska igre");
        Proveri.Jednako("970 EVO Plus", igra.Kratko, "ispod naslova: ime diska, ne broj diskova");
        Proveri.Jednako(3, igra.Podkanali.Count, "ostali diskovi ostaju za solo");
        Proveri.Da(ReferenceEquals(nvme, igra.IzabraniPodkanal), "solo pokazuje disk igre");
        Proveri.Da(igra.Utisan, "utišana traka ostaje utišana");
        Proveri.Da(igra.Dodatak.Contains("850"), $"Scena: brzine ispod broja (bilo: „{igra.Dodatak}“)");
        Proveri.Jednako("", igra.DrugiTekst, "nema „najtopliji“ za jedan disk");

        var merac = igra.Meraci[1];
        Proveri.Da(merac.SkalaDo >= 850, $"skala brzine raste do najbržeg (bilo: {merac.SkalaDo})");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The real counters on this computer, without administrator: the system drive has a disk number, and its
    /// read and write speed come back as numbers (zero is fine) on the second question.
    /// </summary>
    public static async Task BrojaciWindowsa()
    {
        var broj = DiskBrzina.BrojDiska(Environment.SystemDirectory);
        Proveri.Da(broj is not null, "sistemski disk ima broj");

        using var brzina = new DiskBrzina();
        brzina.Uzmi(broj!.Value);
        await Task.Delay(400);
        var (citanje, upis) = brzina.Uzmi(broj.Value);
        Proveri.Da(citanje is >= 0 && upis is >= 0, $"brzine diska {broj}: čita {citanje}, piše {upis}");
        Console.WriteLine($"      disk {broj} (sistem): čita {citanje:0.00} MB/s, piše {upis:0.00} MB/s");
    }

    /// <summary>
    /// The solo chart over an hour, a day, a week (30. 11. 2026): one row a minute fills an hour of 30-second points
    /// without holes, a computer that was off leaves a break, and the window reads the service's database without
    /// writing to it.
    /// </summary>
    public static Task IstorijaNaGrafiku()
    {
        var sat = Enumerable.Range(0, 61).Select(m => ((long)m * 60, 50.0 + m % 3)).ToList();
        var tacke = IstorijaGrafika.UTacke(sat, 0, 3600, 120);
        Proveri.Da(tacke.All(t => t is not null), "sat iz reda u minuti nema rupa");

        var pola = sat.Where(u => u.Item1 <= 1800).ToList();
        tacke = IstorijaGrafika.UTacke(pola, 0, 3600, 120);
        Proveri.Da(tacke[50] is not null && tacke[119] is null, "ugašen računar ostavlja prekid");

        var dan = Enumerable.Range(0, 1441).Select(m => ((long)m * 60, (double)m)).ToList();
        tacke = IstorijaGrafika.UTacke(dan, 0, 86_400, 120);
        Proveri.Blizu(5.5, tacke[0] ?? -1, 0.6, "tačka dana je prosek svojih 12 minuta");

        var fajl = Spisak.NoviFajl("istorija") + ".db";
        using (var baza = new Takt.Podaci.Baza(fajl))
            foreach (var (vreme, vrednost) in sat) baza.Upisi(vreme, "/amdcpu/0/temperature/2", vrednost);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        var procitano = Takt.Podaci.Baza.CitajSamo(fajl, "/amdcpu/0/temperature/2", 600, 1200);
        Proveri.Jednako(11, procitano.Count, "čita samo traženi raspon, bez upisa");
        Proveri.Jednako(0, Takt.Podaci.Baza.CitajSamo(fajl + ".nema", "x", 0, 1).Count, "baze još nema: prazno, bez greške");
        Proveri.Jednako(4, IstorijaGrafika.Opcije.Length, "uživo, sat, dan, nedelja");
        Proveri.Jednako(720, new IstorijaGrafika { Raspon = IstorijaGrafika.Opcije[2] }.Perioda, "dan: 12 min po tački");
        return Task.CompletedTask;
    }
}
