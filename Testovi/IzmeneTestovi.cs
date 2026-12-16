using System.Text.RegularExpressions;

namespace Takt.Testovi;

public static class IzmeneTestovi
{
    public static Task Verzija()
    {
        var koren = new DirectoryInfo(AppContext.BaseDirectory);
        while (koren is not null && !File.Exists(Path.Combine(koren.FullName, "Takt.csproj")))
            koren = koren.Parent;

        Proveri.Da(koren is not null, "Takt.csproj nije nađen iznad testova");

        var tekst = File.ReadAllText(Path.Combine(koren!.FullName, "Takt.csproj"));
        var nadjeno = Regex.Match(tekst, @"<Version>([^<]+)</Version>");
        Proveri.Da(nadjeno.Success, "<Version> nije nađen u Takt.csproj");

        Proveri.Jednako(nadjeno.Groups[1].Value.Trim(), Izmene.Trenutna.BrojFajla,
            "verzija u Takt.csproj (četiri dela) i prva u Istoriji");
        var puna = Regex.Match(tekst, @"<InformationalVersion>([^<]+)</InformationalVersion>");
        Proveri.Jednako(puna.Groups[1].Value.Trim(), Izmene.Trenutna.Broj, "puna verzija u Takt.csproj i prva u Istoriji");

        // New releases use 1.F.Y.Z; older published dates are preserved.
        var faza = Izmene.Trenutna.BrojFaze;
        Proveri.Da(faza is >= 1, "trenutna verzija ima broj faze");

        // The number is the sum of the history: it is never written by hand.
        int novih = Izmene.Spisak.Sum(u => u.Nove.Length);
        int dorada = Izmene.Spisak.Sum(u => u.Dorade.Length);
        var dan = Izmene.Datum(Izmene.Trenutna.Datum);
        Proveri.Da(dan is not null, "datum prve verzije se čita");
        Proveri.Jednako($"1.{faza}.{novih}.{dorada}", Izmene.Trenutna.Broj, "broj je zbir cele istorije, bez datuma");
        Proveri.Jednako($"1.{faza}.{novih}.{dorada}", Izmene.Trenutna.BrojFajla, "broj za Windows ima četiri dela");
        var izdanje = Izmene.Spisak.First(u => u.Faza == "");
        Proveri.Jednako("1.0.58.130.1211.2026", izdanje.Broj, "objavljeno izdanje 1.0 zadržava svoj broj");
        Proveri.Da(Izmene.Spisak.Any(u => u.Broj == "1.1.70.140.1512.2026"), "raniji broj faze 1 ostaje isti");
        Proveri.Da(Izmene.Spisak.Any(u => u.Broj == "1.1.71.141"), "prvo izdanje bez datuma ostaje u istoriji");
        var alfa = Izmene.Spisak.First(u => u.Faza == "alfa");
        Proveri.Da(alfa.Broj.StartsWith("0.") && alfa.Broj == alfa.BrojFajla, "stare verzije ostaju 0.Y.Z");
        Proveri.Da(novih > 0, "istorija ima bar jednu novu stvar");

        Proveri.Da(Izmene.Spisak.Length >= 1, "istorija nije prazna");
        Proveri.Da(Izmene.Tekst.Contains(Izmene.Trenutna.Broj), "tekst istorije sadrži broj verzije");
        return Task.CompletedTask;
    }

    /// <summary>Every line of the help is "srpski | english", with both halves (11. 12. 2026).</summary>
    public static Task Pomoc()
    {
        Proveri.Da(Takt.Pomoc.Spisak.Length >= 8, "pomoć ima odeljke");
        foreach (var odeljak in Takt.Pomoc.Spisak)
            foreach (var red in odeljak.Stavke.Prepend(odeljak.Naslov))
            {
                var delovi = red.Split(" | ");
                Proveri.Jednako(2, delovi.Length, $"jedan „ | “ u redu: {red[..Math.Min(40, red.Length)]}");
                Proveri.Da(delovi.All(d => d.Trim().Length > 0), $"obe polovine: {red[..Math.Min(40, red.Length)]}");
                Proveri.Da(delovi[0].Count(c => c == '*') == delovi[1].Count(c => c == '*'),
                    $"isto podebljano na oba jezika: {red[..Math.Min(40, red.Length)]}");
            }
        try
        {
            Tekst.Postavi(Tekst.Engleski);
            Proveri.Jednako("WHAT TAKT IS", Takt.Pomoc.Spisak[0].NaslovPrikaz, "naslov na engleskom");
            Proveri.Da(Takt.Pomoc.Trazi("stability and compatibility").Any(o => o.NaslovPrikaz == "STABILITY AND COMPATIBILITY"), "engleska pretraga stabilnosti");
            Tekst.Postavi(Tekst.Srpski);
            Proveri.Jednako("ŠTA JE TAKT", Takt.Pomoc.Spisak[0].NaslovPrikaz, "naslov na srpskom");
            Proveri.Da(Takt.Pomoc.Trazi("stabilnost i kompatibilnost").Any(o => o.NaslovPrikaz == "STABILNOST I KOMPATIBILNOST"), "srpska pretraga stabilnosti");
        }
        finally { Tekst.Postavi(Tekst.Srpski); }
        return Task.CompletedTask;
    }

    /// <summary>"1 sessions" and "21 sensor" in English (11. 12. 2026).</summary>
    public static Task Mnozina()
    {
        try
        {
            Tekst.Postavi(Tekst.Engleski);
            Proveri.Jednako("1 session", Takt.Vm.SesijeVm.BrojSesija(1), "jedna sesija");
            Proveri.Jednako("21 sessions", Takt.Vm.SesijeVm.BrojSesija(21), "21 sesija");
            Proveri.Jednako("1 drive", Takt.Vm.KanalVm.BrojDiskova(1), "jedan disk");
            Proveri.Jednako("2 games", Takt.Vm.NedeljaSesija.BrojIgara(2), "dve igre");
            Proveri.Jednako("1350 rpm", Takt.Merenje.Format.Vrednost(1350, Takt.Merenje.Jedinica.Obrtaj), "obrtaji na engleskom");
            Proveri.Jednako("2 Dec", Takt.Merenje.Format.Dan(new DateTime(2026, 12, 2)), "datum na engleskom");
            Tekst.Postavi(Tekst.Srpski);
            Proveri.Jednako("1 sesija", Takt.Vm.SesijeVm.BrojSesija(1), "jedna sesija");
            Proveri.Jednako("3 sesije", Takt.Vm.SesijeVm.BrojSesija(3), "tri sesije");
            Proveri.Jednako("12 sesija", Takt.Vm.SesijeVm.BrojSesija(12), "dvanaest sesija");
            Proveri.Jednako("22 diska", Takt.Vm.KanalVm.BrojDiskova(22), "22 diska");
            Proveri.Jednako("2. 12.", Takt.Merenje.Format.Dan(new DateTime(2026, 12, 2)), "datum na srpskom");
        }
        finally { Tekst.Postavi(Tekst.Srpski); }
        return Task.CompletedTask;
    }
}
