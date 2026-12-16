namespace Takt;

/// <summary>One entry of "what is new": the date, what was added and what was polished.</summary>
public sealed record Unos(string Faza, string Datum, string[] Nove, string[] Dorade)
{
    /// <summary>Counted from the history, never written by hand. See <see cref="Izmene"/>.</summary>
    public string Broj { get; internal set; } = "";

    /// <summary>
    /// The number Windows can hold (four parts): 1.0.Y.Z for a release, 0.Y.Z before it. It goes to
    /// &lt;Version&gt; in the project files and to the Setup's file version; <see cref="Broj"/> goes everywhere else.
    /// </summary>
    public string BrojFajla { get; internal set; } = "";

    /// <summary>Marks the release where date-free version numbers begin; later entries inherit the format.</summary>
    public bool OdOveBezDatuma { get; init; }

    public IEnumerable<string> Izmene => Nove.Concat(Dorade);

    public string Oznaka => BrojFaze is not null ? Broj : $"{Broj} {Takt.Tekst.T(Faza)}";

    /// <summary>
    /// The phase as a number: "" is phase 0 (the 1.0 release, 11. 12. 2026), "1" phase 1 and so on; null for the
    /// old "alfa" entries.
    /// </summary>
    public int? BrojFaze => Faza.Length == 0 ? 0 : int.TryParse(Faza, out var f) && f > 0 ? f : null;

    /// <summary>Place in <see cref="Izmene.Spisak"/> (0 = newest); the English items are found by it.</summary>
    public int Redni { get; internal set; }

    /// <summary>The new things in the program's language (English from Izmene.en.cs).</summary>
    public IReadOnlyList<string> NovePrikaz => Takt.Tekst.JeEngleski && Takt.Izmene.Engleski(Redni) is { } en ? en.Nove : Nove;

    public IReadOnlyList<string> DoradePrikaz => Takt.Tekst.JeEngleski && Takt.Izmene.Engleski(Redni) is { } en ? en.Dorade : Dorade;

    /// <summary>"2. 12. 2026." in Serbian, "2 Dec 2026" in English.</summary>
    public string DatumPrikaz => Takt.Tekst.JeEngleski ? DatumNaEngleskom(Datum) : Datum;

    public static string DatumNaEngleskom(string datum) =>
        DateTime.TryParseExact(datum.Replace(" ", ""), "d.M.yyyy.", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d)
            ? d.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)
            : datum;
}

/// <summary>
/// What the program shows under "Šta je novo", newest first. Y counts every new thing since the start, Z every
/// polish or fix, and neither ever goes back to zero. Until 1.0 (an entry with a phase, "alfa") the number was
/// 0.Y.Z; from 1.0 on (no phase; user, 11. 12. 2026) it is 1.0.Y.Z.MMDD.YYYY, the last two parts being the
/// entry's date. From 14. 12. 2026 (user) it is 1.F.Y.Z.DDMM.YYYY: F is the phase ("1", "2"... in the entry's
/// Faza), and the date is day first. From 1.1.71.141 onward only 1.F.Y.Z is used; dates stay in the history.
/// A test checks that the first entry matches the version in Takt.csproj.
/// </summary>
public static partial class Izmene
{
    public static readonly Unos[] Spisak = Numerisi(
    [
        new("1", "16. 12. 2026.", [
            "**Setup instalira i PawnIO**: opcija „Instaliraj PawnIO (preporučeno)“ skida besplatni drajver od autora, proverava ga i instalira bez pitanja. Nudi se samo kad drajver nedostaje ili je stariji od 2.1.0.",
        ], []),
        new("1", "16. 12. 2026.", [], [
            "Automatska Scena otvara se na odvojenom monitoru bez prebacivanja fokusa na početku igre.",
        ]),
        new("1", "15. 12. 2026.", [
            "Cena struje u bilo kojoj troslovnoj valuti (EUR, USD, RSD i druge); procene sesija i nedelja računaju se prema lokalnoj tarifi, bez konverzije.",
        ], [
            "GPU iscrtavanje je eksperimentalno; pomoć objašnjava simptome, režim kompatibilnosti i testiranje stabilnosti. Izbori ostaju sačuvani, a verzija se od sada piše kao 1.F.Y.Z, bez datuma.",
        ]) { OdOveBezDatuma = true },
        new("1", "15. 12. 2026.", [], [
            "Ispravka lažnih FPS upozorenja: aktivna ETW sesija bez događaja prikazuje čekanje, a stvarni prekid merenja ostaje upozorenje.",
        ]),
        new("1", "15. 12. 2026.", [
            "Nezavisna kontrola Windows servisa: status, uključivanje i potpuno isključivanje nadzora u pozadini.",
            "Režim kompatibilnosti i zasebne kontrole GPU senzora, FPS merenja i grafičkog iscrtavanja.",
        ], [
            "Nadogradnja zadržava prethodno onemogućeno ili ručno pokretanje servisa.",
            "Dnevnik beleži aktivni režim nadzora i verziju PawnIO drajvera radi dijagnostike.",
        ]),
        new("1", "14. 12. 2026.", [],
        [
            "Ispravka: broj temperature se nije pojavljivao u ikonici pored sata.",
        ]),
        new("1", "14. 12. 2026.",
        [
            "Temperatura procesora u ikonici pored sata: broj je temperatura celog procesora (Tctl/Tdie kod Ryzena, paket kod Intela), žut kad je toplo, na crvenoj pločici kad je vruće; pod mišem i naziv procesora. Isključuje se u Podešavanjima, Prozor i traka.",
        ], []),
        new("1", "14. 12. 2026.", [],
        [
            "Pult se širi sa prozorom: bio je ograničen na 560 tačaka, pa je posle dodavanja kanala MASTER poslednja traka bila odsečena s desne strane.",
            "Ispravka: na engleskom je ispod trake ventilatora bez potpunog nadzora pisalo „Hlađenje“.",
        ]),
        new("1", "14. 12. 2026.", [],
        [
            "Kanal MASTER: stubac sa vatima se sada crta (stajao je prazan pored svog broja), a ispod naslova piše „Ceo računar“, jer se „Procesor + grafička“ na užem prozoru nije videlo celo.",
        ]),
        new("1", "14. 12. 2026.",
        [
            "**Faza 1**: verzija se sada piše kao 1.F.Y.Z.DDMM.GGGG. F je broj faze, Y sve nove stvari od početka, Z sve dorade, a na kraju je datum izdanja (dan pa mesec).",
            "**Zašto je seckalo**: za svaki zastoj Takt pamti da li je VRAM bio pun, da li je igra čitala sa diska, da li je jezgro bilo na 100 %, da li je memorija bila skoro puna i da li je neki deo bio na granici toplote. Izveštaj sesije imenuje uzrok kad su se zastoji jasno vezali za njega, uz savet šta pomaže, i kaže šta je držalo kadrove (grafička, procesor ili ograničenje).",
            "**Pusti na pultu**: svaka sesija se snima i sekundu po sekundu, a dugme u izveštaju pušta je na pultu. Merači, lampice i kanal Igra se pomeraju kao tada, uz brzinu 1×, 10× i 60× i klizač za skok bilo gde.",
            "**Izvezi CSV**: sesija kao tabela za Excel, jedan red u sekundi sa kadrovima, zastojima i svim senzorima.",
            "**Oznaka sesije**: kratak opis („FSR uključen“, „novi drajver“) uz sesiju, u tabeli igre i u poređenju sesija sa tom oznakom prema ostalima.",
            "**MASTER kanal** na kraju pulta: ukupna potrošnja procesora i grafičke u vatima i najtopliji deo računara.",
            "**Profili pulta** „Rad“ i „Igranje“: svaki pamti svoje utišane kanale i kanal u solu. Pult može sam da pređe na „Igranje“ dok igra traje (Podešavanja, Prozor i traka).",
            "**Izveštaj o računaru** (Podešavanja, O programu): jedan tekstualni fajl sa verzijom, stanjem nadzora, svim senzorima i krajem dnevnika, bez imena korisnika i računara, za probu na drugom računaru.",
            "**Pomoć sa pretragom**: 21 odeljak (prvi koraci, profili, master, zašto je seckalo, reprodukcija, podešavanja, česta pitanja, pojmovi…) i polje za pretragu koje ne mari za kvačice i ističe nađeno.",
        ],
        [
            "Ispravka: u engleskom programu tri reda izveštaja sesije (najtopliji procesor, najtoplija grafička, najopterećenije jezgro) bila su na srpskom.",
            "Pomoć je tačnija: opcija „Prelazi u Scenu kad igra počne“ je u odeljku Prozor i traka, a ne Igre.",
            "Svi novi delovi su prevedeni na engleski.",
        ]),
        new("", "11. 12. 2026.",
        [
            "**Takt 1.0**: program je izašao iz alfe. Verzija se sada piše kao 1.0.Y.Z.MMDD.GGGG: Y su sve nove stvari od početka, Z sve dorade, a na kraju je datum izdanja.",
            "**Pomoć**: dugme „?“ u zaglavlju (i veza „Pomoć →“ u Podešavanjima) objašnjava pult, lampice, Scenu, FPS i igre, sesije, prikaz na zahtev, potpuni nadzor, traku pored sata, tastere i podatke.",
            "**Instalacija na engleskom i srpskom**: Setup na početku pita za jezik, a njegovi izbori i poruke su na izabranom jeziku.",
        ],
        [
            "Engleski je dovršen: dugme „Uključi potpuni nadzor“, „Učitavam senzore…“, naslov Scene, prosečan kadar ispod FPS-a, balon posle igre, probni podaci (imena uređaja, senzora i igara), jedinica rpm umesto o/min i datumi na engleski način („2 Dec“).",
            "Ispravka: na engleskom je pisalo „1 sessions“ i „21 sensor“. Broj i imenica se sada slažu na oba jezika (sesije, igre, diskovi, senzori, zastoji).",
            "Ispravka: u probnim podacima na engleskom procesor se delio na dva kanala (CPU 1 i CPU 2).",
            "Podešavanja, Drajver: uz stanje PawnIO drajvera piše i njegova verzija, a dugme „Otvori pawnio.eu“ je uvek tu. Usluga i pomoćnik beleže verziju drajvera u dnevnik.",
        ]),
        new("alfa", "6. 12. 2026.",
        [
            "**Prikaz na zahtev** (Ctrl+Shift+F10): FPS, 1% low, temperatura grafike i zauzeće VRAM-a na pet sekundi na vrhu aktivnog monitora. Panel propušta klikove i može da se otvori iz prozora ili iz menija pored sata.",
        ], []),
        new("alfa", "6. 12. 2026.", [],
        [
            "Izveštaj o igri meri trajanje visokog opterećenja u sekundama i koristi zbirni brojač zastoja.",
            "Takt prijavljuje neuspešno čuvanje izveštaja o igri.",
            "Instalater stavlja Takt i uslugu u isti folder u Program Files.",
            "Instalater čeka da se usluga pokrene i prijavljuje grešku ako ne uspe.",
        ]),
        new("alfa", "2. 12. 2026.",
        [
            "**„Šta je novo“ na klik na verziju** dole desno: istorija se otvara preko prozora i zatvara sa ×, Esc ili klikom pored nje. U Podešavanjima je umesto cele istorije veza „Šta je novo →“.",
        ],
        [
            "Istorija izmena je i na engleskom kad je izabran engleski, sa datumima na engleski način.",
            "Oznaka verzije je prava pilula, a ne razvučen krug, a naglašene reči su podebljane umesto da se vide zvezdice.",
        ]),
        new("alfa", "2. 12. 2026.",
        [
            "**Izbor ekrana** (Podešavanja, „Prozor i traka“, vidi se samo uz dva ekrana ili više): prozor se otvara gde je bio poslednji put, na glavnom ili na izabranom ekranu, a Scena na drugom ekranu od prozora, na istom ili na izabranom. Ekran koji više nije priključen se preskače.",
        ],
        [
            "Ispravka: prozor uvećan na drugom ekranu otvarao se sledeći put na glavnom. Takt sada pamti i ekran, ne samo mesto prozora.",
            "Instalacija pokreće uslugu odmah posle upisa i beleži svaki korak u dnevnik; klik u crni prozor instalacije je više ne zaustavlja.",
        ]),
        new("alfa", "2. 12. 2026.",
        [
            "**„FPS: radi“ u donjoj traci**: Takt stalno pokazuje da li dobija kadrove od Windowsa („FPS: radi“, „FPS: merenje ne radi“, „FPS: kadrovi ne stižu“…, crveno kad nešto ne valja, objašnjenje pod mišem). Ako kadrovi ne stižu duže od minuta dok nešto radi preko celog ekrana, javi se i iz trake. Do sada se kvar videla samo kao „igra nije prepoznata“.",
        ],
        [
            "Engleski: sva poređenja imena senzora rade na oba jezika. Na engleskom je nepovezan ulaz temperature na ploči (stalnih 80-90 °C) palio crvenu lampicu, merači na pultu su birali senzor nagađanjem, a poruke clip lampica su ostajale na srpskom.",
            "Manje memorije: prozor sada crta procesor umesto grafičke karte i drži oko 130 MB manje (izmereno: 209 → 71 MB privatne memorije, isti rad procesora). Staro ponašanje: Podešavanja, „Crtaj preko grafičke karte“.",
            "Ako u Podešavanjima piše „Pokreni sa Windowsom“, a upis u registru nedostaje, Takt ga sam vrati (nestao je zbog jedne prekinute probe programa, pa se Takt nije pokretao sa Windowsom). Dnevnik beleži i koliko memorije Takt drži.",
        ]),
        new("alfa", "2. 12. 2026.",
        [],
        [
            "Ispravka: na engleskom je nedostajalo zauzeće VRAM-a (124 senzora umesto 125), a sa njim i lampica za pun VRAM i „VRAM pun“ u izveštaju sesije. Lampica za jezgro na 100 % sada radi i na engleskom.",
            "Na engleskom su i naslovi kanala „Diskovi“ i „Vent.“ i opis drajvera PawnIO prevedeni.",
            "Spiskovi „Uvek igra“ i „Nikad igra“ u Podešavanjima imaju uredne oznake sa malim ×, umesto izduženih.",
        ]),
        new("alfa", "2. 12. 2026.",
        [],
        [
            "Ispravka: „Na početku igre u pozadini“ više ne prikazuje nemoguće količine VRAM-a (Viber „72,2 GB“ na kartici od 8 GB). Windowsov brojač ponekad pogreši, pa se vrednost veća od memorije cele kartice ne prikazuje.",
        ]),
        new("alfa", "1. 12. 2026.",
        [],
        [
            "Ispravka: kad je Takt bio u traci, a prozor pre toga uvećan, Scena na početku igre se nije otvarala (greška u prozoru), a posle toga „Otvori Takt“ iz trake pucao je sa prozorom o grešci. Sada se oba otvaraju.",
        ]),
        new("alfa", "1. 12. 2026.",
        [],
        [
            "Ispravka: usluga i pomoćnik (dugme „Uključi potpuni nadzor“) više ne gase jedno drugom merenje kadrova. Kad bi oba radila u isto vreme, otimali su se oko njega na svakih nekoliko sekundi, pa FPS i igre nisu bili pouzdani.",
        ]),
        new("alfa", "1. 12. 2026.",
        [],
        [
            "Dnevnik grešaka (greske.log) sada beleži kad je Takt pokrenut i zašto se ugasio („Izlaz“ iz trake, X, gašenje Windowsa, pad). Ako ga nešto ugasi bez traga, pri sledećem pokretanju piše da prethodni put nije uredno ugašen i otprilike kada je nestao.",
        ]),
        new("alfa", "1. 12. 2026.",
        [],
        [
            "Ispravka: igre se opet prepoznaju. Windowsovo merenje kadrova je moglo da se ugasi spolja (ugasila ga je proba programa), a usluga to nije primećivala, pa od tada nije videla nijednu igru. Sada ga sama ponovo pokrene za nekoliko sekundi.",
        ]),
        new("alfa", "30. 11. 2026.",
        [
            "**Kriva sesije**: u Sesijama, iznad tabele, grafikon izabrane sesije kroz vreme - FPS i 1% low, temperatura grafičke, zastoji kao crtice pri dnu i crvena traka gde je VRAM bio pun. Pod mišem su vrednosti tog trenutka, a izveštaj kaže i kada je bilo najviše zastoja. Snima se od ove verzije.",
            "**Šta je u pozadini**: kad igra počne, Takt izmeri koji drugi programi drže memoriju grafičke karte ili procesor (npr. „Viber 1,0 GB VRAM · Edge 478 MB VRAM“). Scena to piše ispod FPS-a, a izveštaj sesije pamti.",
            "**Po nedeljama**: u Sesijama prekidač „Po igrama | Po nedeljama“. Za svaku nedelju: koliko je igrano i koliko dana, prema prethodnoj nedelji, najduža sesija, struja u dinarima, najteža igra za računar, zastoji i igre te nedelje sa trakom vremena.",
        ],
        []),
        new("alfa", "30. 11. 2026.",
        [],
        [
            "Podešavanja, odeljak „Igre“: program koji je crtao u poslednjih pola sata ostaje na spisku i kad stane (WinUAE se pauzira čim klikneš na Takt), pa se i dalje može označiti sa „Ovo je igra“.",
        ]),
        new("alfa", "30. 11. 2026.",
        [
            "**Sesije po igri**: levo je sada jedna stavka po igri (broj sesija, ukupno vreme, kad je poslednji put igrana), a desno pregled igre (ukupno igrano, prosečan FPS po vremenu igranja, najbolja i najslabija sesija, najtoplija grafička, struja, drajver) i tabela svih njenih sesija. Klik na red u tabeli pokazuje izveštaj te sesije pored tabele (na uskom prozoru ispod nje).",
        ],
        [
            "Struja kratke sesije piše se u Wh („29 Wh“), a ne „0,03 kWh“.",
        ]),
        new("alfa", "30. 11. 2026.",
        [
            "**Struja po sesiji**: izveštaj sesije kaže koliko su procesor i grafička karta potrošili kroz igru i koliko je to dinara („0,42 kWh · prosečno 180 W · ≈ 5 din“). Cena kWh se upisuje u Podešavanjima, odeljak „Igre“ (podrazumevano 12 din: EPS zelena zona, viša tarifa, sa porezima).",
            "**Ista igra kroz vreme**: ispod izveštaja sesije stoji kako ta sesija stoji prema ostalim sesijama iste igre (prosečan FPS, 1% low, najtoplija grafička) i tabela svih sesija te igre. Svaka nova sesija pamti i drajver grafičke, pa se vidi kad je posle novog drajvera igra brža ili sporija.",
            "**Istorija na grafikonu**: iznad grafikona u solo panelu bira se Uživo, 1 h, Dan ili 7 dana. Duži rasponi se čitaju iz istorije (traži uključeno „Čuvaj istoriju“ u Podešavanjima; ako je isključeno, grafikon to kaže).",
        ],
        [
            "Izveštaj sesije u engleskom prozoru sad vidi i hotspot i pun VRAM (tražio ih je po srpskim imenima).",
        ]),
        new("alfa", "30. 11. 2026.",
        [
            "**„Ovo je igra“**: igru koja radi u prozoru (WinUAE, StarCraft…) Takt ne prepoznaje sam, jer je igra samo ono što je preko celog ekrana. Pokreni je, pa je u Podešavanjima, odeljak „Igre“, označi sa „Ovo je igra“: od tada dobija sesiju, Scenu i disk igre i kad je u prozoru.",
        ],
        [
            "Odeljak „Igre“ pokazuje i koji programi upravo crtaju i šta Takt misli o njima, a programi označeni sa „Nije igra“ sad se vide na spisku i mogu da se skinu sa njega (ranije nisu mogli).",
        ]),
        new("alfa", "22. 11. 2026.",
        [
            "**Desni klik na traku „Diskovi“** bira šta merači pokazuju: temperaturu, brzinu čitanja, brzinu upisa, životni vek (SMART) ili zauzeće. Menja se odmah, a izbor se pamti.",
            "**Disk igre**: dok igra radi, traka „Diskovi“ pokazuje samo disk sa kog je igra pokrenuta, sa četiri merača jedan do drugog: temperatura, čitanje, upis i životni vek. Kad se igra završi (posle istih 15 s kao Scena), vraćaju se svi diskovi.",
        ],
        [
            "Brzina čitanja i upisa stiže svake sekunde, iz Windowsovih brojača. Disk se ništa ne pita, pa uspavan disk ostaje uspavan (ranije je brzina bila prosek od deset minuta).",
            "Izbor merača diskova u Podešavanjima važi odmah, a ne posle ponovnog pokretanja programa.",
        ]),
        new("alfa", "21. 11. 2026.",
        [],
        [
            "**Scena se podiže iz trake kad igra počne.** Ako je Takt bio sakriven u traci (X) ili spušten na taskbar, Scena se ranije uključila „naslepo“ i ništa se nije pojavilo. Sad se prozor pokaže, a kad igra završi, vrati se tamo gde je bio: u traku ili na taskbar.",
            "**I posle pokretanja sa Windowsom**: kad je uključeno „Prelazi u Scenu kad igra počne“, Takt od starta prati igre (iz usluge, bez pitanja za administratora). Ranije ništa nije pratilo igre dok prvi put ne otvoriš prozor.",
        ]),
        new("alfa", "21. 11. 2026.",
        [
            "**Dugme „Nije igra“** u listi sesija: program koji nije igra Takt više ne snima i zbog njega ne pali Scenu. Pita da li da njegove sačuvane sesije prebaci u Korpu za otpatke.",
        ],
        [
            "**Igra je samo ono što je preko celog ekrana.** Do sada je bio dovoljan bilo koji prozor koji crta: Viber (48 kadrova dok se dopisuješ), RadioBOSS i Slack su za tri dana snimljeni kao 30 „sesija igara“, a Scena se palila sama preko njih. Pregledači i video plejeri nisu igra ni preko celog ekrana (to je film, ne igra).",
            "**Scena koja se pali sama sad zaista čeka 15 s** pre nego što zaključi da je igra gotova, kako je i pisalo. Do sada se gasila na svaki prekid od sekunde (Alt+Tab, učitavanje) i odmah opet palila, a Esc se zaboravljao na svakom prekidu.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
            "**Scena se pali sama kad igra počne**: nova postavka „Prelazi u Scenu kad igra počne“ (podrazumevano isključena). `BiracIgre` već zna koja je igra u prvom planu, pa se Scena otvori kad igra počne da crta, a zatvori kad prestane (15 s tolerancije, isto kao snimač sesija). Fokus se vraća igri, jer bi inače ostala iza Scene i prestala da crta.",
        ],
        [
            "Esc (ili dugme u Sceni) poštuje se do kraja te igre — Scena se neće sama vratiti dok ne krene sledeća.",
            "Postavka je u Podešavanjima uz „Prozor i traka“, radi u oba jezika; test „scena: sama se pali kad igra počne, Esc se poštuje“ čuva pravilo.",
            "**Scena ide na drugi ekran kad ga ima**: ako su priključena dva, otvara se na onom gde prozor nije (igra zadrži svoj ekran, pult se gleda na drugom) i vraća se tamo gde je bio kad se zatvori. Sa **jednim** ekranom ništa se ne pomera — većina ljudi ima jedan, a prozor koji skače je gori od Scene na istom ekranu.",
            "Prevod dovršen i u dodacima: **granice koje disk sam prijavljuje** („Warning limit“, „Critical limit“, „Spare blocks limit“ — a `Granice.JeGranica` ih prepoznaje u oba jezika, pa u engleskom prozoru granica više nije nacrtana kao merenje), poruke provere krive ventilatora i ime uređaja u probnim podacima.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
            "**Engleski jezik**: izbor u Podešavanjima (Srpski / Engleski). Svaki tekst u kodu je napisan na srpskom i predstavlja ključ; `Tekst.T` uzima engleski iz tabele (`Tekst.en.cs`), a tekst kojeg u tabeli nema ostaje srpski — vidi se gde fali, ništa nije prazno. Brojevi prate jezik: **52,8 °C** ili **52.8 °C** (kultura ide uz jezik, ne uz Windows).",
        ],
        [
            "Prevedeno za sada: naslovi i opisi kanala, prazna stanja („traži drajver“, „nema senzora“), stanje u zaglavlju i podnožju („Potpuni nadzor · usluga“), ceo ekran Podešavanja, imena prava („administrator“, „običan korisnik“) i kanal „Vent.“. Ostaje: Scena, tabela senzora, ekran sesija, izveštaji i `Izmene`.",
            "Jezik važi posle ponovnog pokretanja programa (kao drajver); prekidač je u Podešavanjima i odmah upisuje izbor.",
            "**Prevedena su i imena senzora i tabele**: „Core 5 load“, „CPU temperature“, „VRAM used“, „Lifetime“, „Power-on hours“, zaglavlja „Sensor / Now / Min / Avg / Max“, dugmad u zaglavlju („Sessions“), izlaz iz Scene i izveštaj sesije. Šabloni sa brojevima idu kroz `Tekst.P` („Core {0} load“), pa i brojevi prate jezik.",
            "Šta još fali: ekran Sesija (naslovi kolona), tooltipovi i `Izmene` (dnevnik izmena ostaje na srpskom). Tekst kojeg u tabeli nema prikazuje se na srpskom — vidi se gde fali.",
            "Dovršeno: **ekran Sesija** (naslov, objašnjenje, prazno stanje), **tooltipovi** u zaglavlju (Solo, Utišaj, ritam, pomoćnik, Scena, Podešavanja), **čiplet** („CCD1 temperature“ umesto „Temperatura CCD1“) i **broj senzora** u podnožju („124 sensors“).",
            "Diskovi više ne mešaju babe i žabe: tabela jednog diska ima **tri jasne sekcije** — „Temperature“ (ono što se čita sada), „Zdravlje i SMART“ (životni vek, istrošenost, rezervni blokovi — čitaju se na 10 minuta) i „Prostor (particija)“ (zauzeće, slobodan prostor — to pripada particiji, ne disku); granice koje disk sam prijavljuje su i dalje zasebna sekcija. Do sada je „životni vek 93 %“ stajao odmah iznad „zauzeće 54 %“ i čitao se kao ista vrsta broja.",
            "**Traka diskova meri jednu veličinu**: do sada je disk bez termometra padao na zauzeće, pa je stub od „99 %“ stajao pored stuba od „45 °C“. Sada se bira u Podešavanjima — **Temperatura** (podrazumevano), Zauzeće ili Životni vek — i svi stubovi su ista veličina; disk koji nema izabranu veličinu nema stub, a traka kaže „nema termometra“.",
            "Ispravka te iste trake: izabrana veličina se upoređivala sa **neprevedenim** imenom („Temperatura“) dok usluga na engleskom šalje „Temperature“ — pa traka nije našla nijedan termometar i ostala prazna. Sada se traži ime u jeziku u kojem senzori dolaze; test „traka diskova radi i na engleskom“ čuva taj slučaj.",
            "**Prevod dovršen po dubini**: prevedene su i poruke upozorenja („Tražim administratorska prava…“, „Pomoćnik se nije javio…“, „Nedostaje PawnIO drajver…“), poruke u Podešavanjima (brisanje istorije, pokretanje sa Windowsom, stanje drajvera), presude o zdravlju diskova sa brojevima („Failing: sectors waiting for repair“, „{0} CRC errors…“), ime skrivenih senzora („3 sensors without a value“), odgovori pomoćnika, meni u traci („Open Takt / Settings / Quit“), prazna stanja i tooltipovi kanala, kao i ceo ekran Podešavanja i opisi kanala do kraja.",
            "**Scena se otvara i na F1**: dugme u zaglavlju piše „Scene F1“, a program je slušao samo **F11** (od 0.33.39) — pa je taster sa natpisa bio mrtav i izgledalo je da Scena ne radi. Sada rade oba (F1 i F11), Esc izlazi, a tooltip kaže tačno šta radi. Provereno na instaliranoj verziji: ulaz u Scenu i izlaz rade.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
            "Zdravlje diskova: čitaju se samo brojke koje odlučuju (preraspoređeni i sektori na čekanju, neispravni, CRC greške, rezervni blokovi, životni vek, sati rada, temperature) i daje se presuda — Zdrav / Upozorenje / Kvar, sa jednom rečenicom šta se dešava. Puna SMART tabela se nikad ne prikazuje.",
            "`Testovi --zdravlje`: ispiše presudu za svaki disk, isto što program pokaže (kao administrator).",
        ],
        [
            "SMART čita usluga ili pomoćnik (prozor kao običan korisnik ne može) i šalje presudu kroz cev; kanal „Diskovi“ dobija red ispod imena, a statusna traka kaže celu rečenicu kad nešto nije u redu.",
            "Disk koji ne odgovori (USB most, nema administratora) prijavljuje „nema podataka o zdravlju“, nikad „zdrav“.",
            "Red zdravlja prati **izabrani** disk u grupi (ranije je grupa uzimala presudu prvog/najgoreg diska, pa je uz ST12000VE pisalo da je NVMe).",
            "SMART se čita na **10 minuta**, ne svakog minuta: upit ume da probudi hard disk koji spava, a četiri diska buđena svakog minuta samo vrte ploče i troše sat rada bez potrebe. Prvi upit posle povezivanja je odmah.",
            "Ispravka koja se meri: LHM je pitao diskove **svake sekunde**, a jedno pitanje traje 1,2–1,6 s (šest diskova) — čitanje je bilo **750 ms** (75 % jezgra). Sada se diskovi pitaju na 10 minuta: čitanje je **15 ms** (1,5 %).",
            "Trake „Aktivnost“, „Aktivnost upisa“ i „Aktivnost čitanja“ su **sklonjene** sa diskova: brojale su se iz istih SMART brojača, pa bi uz pitanje na 10 minuta bile zamrznuta laž. Ostaju temperatura, zauzeće i slobodan prostor.",
            "Podnožje više ne laže o pravima: pisalo je „običan korisnik“ i kad je gore stajalo „Potpuni nadzor · usluga“. Sada zaglavlje i podnožje dolaze iz **istog prekidača** (`ProzorVm.OpisStanja`): „usluga“, „pomoćnik“, „administrator“ ili — samo kad niko ne pomaže — „običan korisnik“.",
            "FPS više ne nestaje kad je **prozor sam povišen**: merenje kadrova je bilo samo u usluzi i pomoćniku, pa je baš najviše prava imao prozor koji igru ne vidi. Sada povišen prozor meri kadrove sam — i samo tada, jer uz uslugu ili pomoćnika postoji jedna ETW sesija, ne dve.",
            "Usluga se Windowsu javi **odmah**, a motor (drajver, diskovi) otvara u pozadini: `OnStart` je blokirao dok se sve ne otvori — mereno **9 s** do „Running“, a sa uspavanim diskovima to bi prešlo 30 s koliko SCM daje i Windows bi rekao da usluga nije pokrenuta.",
            "Reč **„zastoj“** umesto „štucanje“: štucanje je hiccup, a u programskom svetu se meša i sa prazninom u podacima. Zastoj je kadar znatno duži od susednih (preko 50 ms i 2,5 × medijana). Sačuvani izveštaji se i dalje čitaju (stari ključ u JSON-u).",
            "**Jedan „1 % low“**, ne dva: izveštaj sesije je uzimao 5. percentil sekundi („najgorih 5 % sekundi“) i zvao ga 1 % low, pa su ekran i izveštaj davali dva broja za istu igru. Sada je i u izveštaju prosek najgorih **1 %** sekundi, gde je svaka sekunda računata iz kadrova.",
            "Prozor više ne ostaje bez usluge: ako se podigne dok se usluga još diže (posle instalacije, na prijavi), pita cev **svakih 5 s** i sam pređe na potpuni nadzor — ranije je tako ostajao na „Ograničen nadzor“ do zatvaranja i ponovnog otvaranja.",
            "Grafikon više ne stoji u praznom: korak skale je skakao sa 2 na 5, pa se linija od 51,6–58,4 °C crtala u prozoru 50–70 (donja trećina). Sada korak ide 1, 2, **2,5**, 5, 10 — ista linija dobija 50–60. Visina grafikona je ograničena na **300 px**, pa u velikom prozoru tabela senzora dobija prostor umesto praznine.",
            "**Jedna kultura za ceo program**: redovi i osa grafikona forsiraju srpski (52,8), a sve ostalo je pratilo Windows — na ovoj mašini en-GB, pa je izveštaj pisao „52.8 °C“ pored ekrana koji piše „52,8 °C“. Sada se kultura postavlja na startu (prozor, usluga, testovi) i sve interpolacije pišu zapetu.",
            "Tačka snimanja i tajmer sesije imaju **jednog gospodara** (`SnimacSesije`): ranije su dolazili iz dva mesta, pa je posle prestanka igre tačka bila ugašena, a tekst je još pisao „snima sesiju 1:42:10“.",
            "Igra ne nestaje više posle **tri** sekunde bez kadrova: pauza, meni ili učitavanje su je brisali sa Scene. Sada čeka **15 s**, isto koliko i snimač sesije pre nego što prekine snimanje.",
            "Opisi više ne obećavaju ono što se ne meri: „thermal throttling“ je izbačen (program ne čita te zastavice), a umesto „temperature koje pokreću ventilatore“ piše šta se stvarno vidi — brzina, temperature ploče i upozorenje kad ventilator stane.",
            "Poruka posle čuvanja podešavanja govori istinu: sve važi **odmah** osim probnih podataka (oni traže ponovno pokretanje), a usluga svoje izmene prihvati u roku od pola minuta — ranije je pisalo „ostalo posle ponovnog pokretanja“ i za stvari koje važe odmah.",
            "Uz „1 % low“ vreme kadra sada piše **„prosek“**: ispod grafikona najdužeg kadra stajao je neoznačen prosek i čitao se kao da je najduži.",
            "„Najtopliji“ se računa **samo među temperaturama**: disk bez termometra pada na zauzeće u procentima, a 76 % nije „toplije“ od 45 °C — do sada je pobeđivao veći broj, ma koje jedinice bio.",
            "Merač crta stub samo kad jedinica ima skalu (%, °C, o/min); za volte, vate, megaherce i megabajte ostaje samo broj, jer je 1,2 V na skali 0–100 bio komadić koji izgleda kao udeo.",
            "Brojane temperature matične ploče („Temperatura 1…6“) su **ulazi čipa** Nuvoton NCT6798D i ne zna se šta mere — ne pale lampicu ni boju (i pre ovoga), a kanal koji stoji na istoj visokoj vrednosti („Temperatura 6“ = 80,0 °C, najmanje = prosek = najviše) je prazan ulaz i **više se ne prikazuje**.",
            "Na **manjem ekranu** (laptop 1366×768, projektor) prozor se sada skrati da stane: ranije je sačuvan prozor od 1240×760 ostajao veći od ekrana i desna ivica i statusna traka su ispadale. Prozor koji je potpuno van ekrana se i dalje odbacuje (monitor je odkačen), a sa dva monitora se ništa ne pomera.",
            "Kanal više ne ostaje prazan kad mašina **drugačije zove** svoje senzore (npr. „CPU Total“ umesto „Opterećenje procesora“): ako tačnog imena nema, merač uzima prvi senzor odgovarajuće jedinice (% levo, °C desno) — do sada je pult pokazivao „traži nadzor“ dok solo panel ima 32 jezgra.",
            "**Prenos na drugi računar**: `Napravi prenos.bat` pravi `dist-prenos` (~209 MB) sa .NET-om u sebi, pa program radi i tamo gde .NET 10 nije instaliran. Obična instalacija i dalje traži .NET 10 Desktop Runtime (x64); PawnIO drajver se u oba slučaja instalira posebno.",
            "**Pravi Windows Setup**: `Napravi instalaciju.bat` pravi `setup\\Takt-Setup-<verzija>.exe` (**58 MB**, sa .NET-om u sebi). Instalira u Program Files, registruje uslugu, pravi prečice u Start meniju i (po želji) na radnoj površini, upisuje se u „Programi i funkcije“ i ume da se ukloni; istorija i podešavanja ostaju. Ako PawnIO nije instaliran, na kraju ponudi da otvori pawnio.eu. Provereno: instalacija, nadgradnja preko upaljene usluge i uklanjanje.",
            "**Maksimizovan prozor nije „ceo ekran“**: na monitoru bez trake zadataka njegov pravougaonik pokriva ceo ekran, pa je maksimizovan pregledač bio prijavljivan kao igra. Sada se maksimizacija prepoznaje (`IsZoomed`) i samo pravi borderless/pun ekran važi.",
            "**RAM samo iz jednog izvora**: `RamIzvor` (Windows, bez drajvera, stabilni ključevi) je jedini, a LHM-ova memorija je isključena — ista brojka se ne može pojaviti dva puta. (Spoj izvora prvo je odbacivao senzore po imenu, pa je pet od šest diskova izgubilo temperaturu: 125 senzora je postalo 93. Vraćeno; test sada čuva taj slučaj.)",
            "**Baza se čisti od usamljenih uzoraka**: senzor koji **više nije u spisku** a ostavio je tačno jedan uzorak (stare šine +3,3 V) briše se pri pokretanju, i u prozoru i u usluzi; senzori koji se sada čitaju zadržavaju sve, uključujući prvi uzorak.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
        ],
        [
            "Rampa merača: zeleno do 60 % skale, žuto oko 80 %, crveno tek pri vrhu — pola opterećenja više ne izgleda kao alarm. Granice dela i dalje pomeraju žuto na granicu upozorenja.",
            "Red jezgara je opet tačan: LHM-ov „Najopterećenije jezgro“ (i prosek) više ne ulaze u red niti — jezgro se prepoznaje po tome što ime završava brojem, pa pravilo radi i posle prevoda.",
            "Male crtice jezgara idu istom rampom kao merači (zeleno → crveno) umesto ćilibara — jedna slika, jedan jezik boja.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
            "Točkić miša više ne skače: pult i stranica podešavanja klize do novog mesta u oko 0,2 s, a drugi pokret točkića nastavlja odakle je krenuo (`Prikaz/Glatko.cs`).",
            "Merači idu zeleno → žuto → crveno po visini; kada deo prijavi svoje granice, žuto počinje na granici upozorenja, a crveno na kritičnoj, pa hladan deo nikad ne izgleda vruć samo zato što je visoko na skali.",
        ],
        [
            "Nova paleta: hladniji i dublji tonovi (plavo-sivi umesto braon-sivih), svetliji tekst, tiša linija; ćilibar ostaje akcenat, a boju sada nose merači.",
            "Naponi napajanja sa matične ploče (+3,3 V, +5 V, +12 V, −12 V, 3VSB…) više se ne prikazuju: to su grube procene Super I/O čipa, retko u ±10 %, i samo su gušili kanal „Vent.“. Naponi procesora i grafičke karte ostaju — njih daju sami delovi.",
        ]),
        new("alfa", "19. 11. 2026.",
        [
            "Senzor dobija stabilno ime (`Ident`) — putanju iz biblioteke, npr. `/amdcpu/0/temperature/2` — pa istorija preživljava preimenovanje i budući prevod na engleski.",
        ],
        [
            "Stara istorija se pri prvom pokretanju prebacuje sa imena na novi ključ, bez gubljenja i bez dupliranja redova (provereno na kopiji prave baze: 176 senzora i 109.631 uzorak ostali su isti).",
            "Ključ putuje i kroz cev, pa usluga i pomoćnik pišu istoriju pod istim ključem; stariji pomoćnik bez ključa se i dalje prihvata.",
            "Jezgra se prepoznaju po putanji (`/load/N`), ne po imenu — prevod više ne može da ih izgubi iz reda pod procesorom.",
            "`Testovi --prebaci <folder>`: prebacivanje baze na nove ključeve bez pokretanja usluge (za kopiju ili dok usluga ne radi).",
        ]),
        new("alfa", "18. 11. 2026.",
        [
        ],
        [
            "Grafikon najdužeg kadra u Sceni sada raste dok igra traje (prvi put sa pravom igrom brisao se svake sekunde, pa je imao jednu tačku), a ikonica igre se ne čita iznova svake sekunde.",
            "Ispod CPU kanala piše „jezgro 6: 74 %“ umesto „jezgra 6“, i isto u izveštaju sesije.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
        ],
        [
            "Ventilatori i temperature matične ploče se sada vide (npr. 7 ventilatora na ASUS TUF B550): Takt je tražio spisak senzora pre prvog čitanja, a ploča ih prijavi tek posle njega.",
            "Kanal „Vent.“ uzima ventilatore koji se okreću (ne prazne priključke od 0 o/min) i pod imenom piše „Matična ploča“ umesto dugačkog imena čipa.",
            "Neimenovane temperature ploče („Temperatura 3“) se ne boje žuto ni crveno i ne pale lampicu: neprikačen ulaz često pokazuje 80-90 °C.",
            "Naponi ploče na srpskom (napon procesora, baterija CMOS-a, +3 V u mirovanju…).",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Scena (dugme ili F11, Esc izlazi): veliki pult preko celog drugog ekrana, za gledanje krajičkom oka dok igraš; gore igra, dole pet velikih kanala sa po jednim dodatnim redom (najopterećenije jezgro, VRAM, najtopliji disk).",
            "FPS igre: usluga meri kadrove preko Windows-ovih događaja (bez ubacivanja u igru), a Scena pokazuje FPS, 1% low, vreme kadra i grafikon najdužeg kadra svake sekunde, gde se zastoj vidi kao šiljak.",
            "Sesije igara: svaka igra duža od minuta se snima sama i posle nje Takt pravi izveštaj (trajanje, FPS, 1% low, zastoji, najviše temperature, koliko je VRAM bio pun, najopterećenije jezgro) - dugme „Sesije“.",
            "Clip lampice: crvena lampica iznad kanala se pali kad temperatura pređe granicu, naglo skoči, VRAM se napuni, jezgro dugo stoji na 100 % ili stane ventilator, i ostaje upaljena dok je ne klikneš.",
        ],
        [
            "Procesor: „CCD1 (Tdie)“ je sada „Temperatura CCD1“, a „Bus Speed“ „Takt magistrale“.",
            "Prazan kanal uz potpuni nadzor kaže „nema senzora“ (npr. ploča bez ventilatora), umesto da opet traži nadzor.",
            "Ime diska bez razmaka na kraju.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Takt se instalira kao pravi program u C:\\Program Files\\BronxSoft Takt (prozor i usluga zajedno, uvek ista verzija), a prečice na desktopu i u Start meniju otvaraju instalirani Takt, ne razvojnu kopiju; „Instaliraj Takt.bat“ sve napravi i instalira jednim klikom.",
        ],
        [
            "Usluga (TaktSluzba.exe) ima istu ikonicu kao Takt.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
        ],
        [
            "Usluga se instalira u Program Files i radi odande, a ne iz foldera u koji svaki program može da piše - tako niko ne može da joj podmetne svoj kod.",
            "Usluga čuva istoriju i dnevnik u zaključanom folderu C:\\ProgramData\\BronxSoft Takt, a ne više u korisnikovom folderu.",
            "Usluga sluša „Čuvaj istoriju“, broj dana, osvežavanje i „Obriši istoriju“ iz podešavanja, bez ponovnog pokretanja (u roku od pola minuta).",
            "Takt može da radi samo jednom: drugo pokretanje (npr. ikonica na desktopu dok je program u traci) samo otvori prozor prvog.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
        ],
        [
            "„Podešavanja“ iz menija ikonice više ne mogu da otvore program umesto podešavanja: prvi klik ih otvara, a svaki sledeći ih ostavlja otvorena (ranije su se zatvarala i vraćala pult, jer je meni zvao isto dugme koje radi kao preklopnik).",
            "Pult koji se napravi posle otvaranja podešavanja ih više ne pretekne, a posle pokretanja pomoćnika ostaješ gde si bio — u podešavanjima ili u istom kanalu.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
        ],
        [
            "Svako pokretanje u `greske.log` ostavlja jednu liniju istine: „Izvor: Pravi senzori (pomoćnik), 129 senzora, stanje: Potpuni nadzor · pomoćnik, drajver: instaliran.“ — dovoljno da se prijava „nema temperature“ proveri bez nagađanja.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Program zna da li je PawnIO drajver instaliran i to kaže: zaglavlje piše „…bez drajvera“ (žuto), a statusna traka objašnjava da temperatura procesora, potrošnja, napon i ventilatori traže drajver sa pawnio.eu — administrator sam tu ne pomaže.",
            "Podešavanja dobijaju odeljak „DRAJVER (PAWNIO)“ sa stanjem (instaliran / nije instaliran), objašnjenjem i dugmetom koje otvara pawnio.eu (samo na tvoj klik — program ništa ne otvara i ne šalje sam).",
        ],
        [
            "Prazan kanal sada kaže „traži drajver“ kad drajver fali, a „traži nadzor“ kad je stvar u pravima; objašnjenje u kanalu imenuje ono što stvarno nedostaje.",
            "Pomoćnik u `greske.log` upisuje i stanje drajvera („poslato 129 senzora, administrator: True, PawnIO drajver: nije instaliran“) — da se posle ne pita zašto nema temperature.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Ikonica pored sata sa menijem (Otvori, Podešavanja, Izlaz); X skriva program u traku umesto da ga ugasi, a prvi put to i kaže balonom.",
            "Pokretanje sa Windowsom (`Takt.exe --u-traci`, upis u HKCU Run bez administratora) i pamćenje položaja, veličine i maksimizovanog stanja prozora.",
        ],
        [
            "Probni rad i slike ekrana (`--probno`, `--snimak`) ne diraju sačuvani položaj prozora ni korisnikova podešavanja.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Usluga `TaktSluzba`: Windows servis koji čita senzore kao administrator, puni istoriju i kad je prozor zatvoren, i služi prozor preko iste cevi — jedna instalacija, jedan UAC, bez pitanja pred svaku igru.",
            "Instalacija i uklanjanje jednom komandom (`TaktSluzba.exe --instaliraj` / `--ukloni`), bez dodatnog instalatera; `--konzola` radi isto što i usluga, u konzoli.",
        ],
        [
            "Prozor zna ko ga služi: „Potpuni nadzor · usluga“ u zaglavlju, i tada ne piše istoriju drugi put (to radi usluga).",
            "Cev je zajednička za uslugu i pomoćnika, sa pravima koja puštaju običnog korisnika da čita (samo čitanje — Windows odbija upis na jednosmernu cev).",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Dijagnostika `Testovi --meri`: koliko traje jedno čitanje senzora, jedan otkucaj pulta i jedan upis u bazu — broj za poređenje posle svake izmene.",
        ],
        [
            "Tabela u solo panelu dobija obaveštenja na dve sekunde, a merači i grafikon na svaki otkucaj: promena teksta je najskuplja stvar u prozoru.",
            "Grafikon i merači crtaju iz keša (zamrznute četke i olovke, pozadina segmenata jednom) umesto da prave nove svake sekunde.",
            "Prazan kanal sada kaže „traži nadzor“ i u tooltipu objašnjava šta mu treba (ranije je stajalo samo „nadzor“).",
            "LibreHardwareMonitorovi kontroleri su isključeni dok kontrola ventilatora ne bude urađena — njihove HID/serial niti vrte u prazno.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Svi diskovi su jedan kanal na pultu, „Diskovi“, sa po jednim uskim meračem temperature za svaki disk i najtoplijim diskom ispod; u solo panelu se disk bira dugmićima Disk 1, Disk 2…",
        ],
        [
            "Pult se pomera točkićem miša kad ne stane u prozor.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Pult: računar je miksета, a procesor, grafička karta, memorija, svaki disk i ventilatori su kanali, svaki sa dva VU merača (npr. opterećenje i temperatura) i vrhom koji stoji pa polako pada.",
            "Solo panel: izabrani kanal desno, sa grafikonom, stubićima svih niti procesora i tabelom senzora (Sada, Najmanje, Prosek, Najviše).",
            "Tasteri S i M na svakom kanalu: S ga stavlja desno, M ga skuplja u usku traku, a program to pamti.",
            "Novo merenje: zauzeće commit-a (koliko je memorije obećano od RAM-a i pagefile-a zajedno), kao drugi merač RAM kanala.",
            "Zaglavlje sa ritmom čitanja (♩ 1 s), stanjem nadzora i dugmetom za podešavanja, koja se otvaraju na mestu solo panela.",
        ],
        [
            "Ravna dugmad sa malim zaobljenjem umesto ispupčenih pilula.",
            "Poruke i upozorenja tiho u donjoj traci umesto žute trake preko celog prozora.",
            "Manje veličina slova i zaobljenja, bez kartica u karticama: sve deluje mirnije.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Temperatura diska postaje žuta i crvena po granicama koje prijavljuje sam disk, a te granice stoje pod svojim naslovom „Granice koje prijavljuje uređaj“.",
        ],
        [
            "„Kritična granica“ diska (npr. 84 °C) više nije crvena kao da je disk vruć - to je granica, ne merenje.",
            "Senzori diska su na srpskom: Temperatura, Temperatura senzora 1, Rezervni blokovi, Istrošenost, Ukupno pročitano i upisano, Brzina čitanja i upisa, Aktivnost.",
            "Ukupno pročitano i upisano na disk piše se u GB i TB (bilo je pogrešno u MB/s), a brzina čitanja i upisa diska se sada vidi.",
        ]),
        new("alfa", "18. 11. 2026.",
        [
            "Novi izgled: ikonica programa u zaglavlju, ikonice u levoj koloni, oznaka stanja u boji (pravi senzori, potpuni nadzor, probni podaci), izdignuta dugmad i pregledno „Šta je novo“.",
            "Pločice na vrhu pokazuju i ime senzora, a spisak je podeljen po vrstama (Temperature, Takt, Potrošnja…) sa trakom popunjenosti; visoka temperatura postaje žuta, a previsoka crvena.",
            "Grafikon: pod mišem pokazuje vrednost i koliko je pre očitana, ispod piše koliko unazad seže („pre 2 min“), a uz najmanje i najviše stoje prosek i trenutna vrednost.",
            "Senzori koji nikad nisu dali broj (traže drajver) skupljeni su ispod spiska: „Još 30 senzora bez vrednosti“, jednim klikom se vide svi.",
            "Promena osvežavanja (1, 2 ili 5 s) važi odmah, bez ponovnog pokretanja.",
        ],
        [
            "Pločica „Procesor“ bez drajvera pokazuje opterećenje umesto „—“.",
            "Jezgra idu redom 1, 2, 3 … 10, 11, 12, a ne 1, 10, 11, 12, 2.",
            "Memorija od gigabajta naviše piše se u GB (15,3 GB umesto 15698 MB).",
            "Napon i potrošnja procesora bez drajvera su „—“: biblioteka je tada davala izmišljenih 1,550 V.",
            "Probno pokretanje i slike ekrana više ne menjaju sačuvana podešavanja, ni kad se pritisne „Sačuvaj“.",
            "„Obriši istoriju“ prvo pita, briše i kad je čuvanje istorije isključeno i kaže ako nije uspelo.",
            "Pomoćnik dobija do 10 sekundi da se javi, a njegova veza sa prozorom ima izričito upisana prava.",
            "Sporo čitanje senzora više ne pokreće drugo čitanje preko prvog.",
            "Slike ekrana (--snimak) nemaju belu traku na dnu.",
        ]),
        new("alfa", "17. 11. 2026.",
        [
            "Prozor se otvara odmah, a senzori se čitaju u pozadini — program više ne staje na „Not responding“ dok traži drajver, pomoćnika ili bazu.",
            "Grafička karta na srpskom: Temperatura, Hotspot, Zauzeće VRAM, Opterećenje, Takt jezgra i memorije, Potrošnja, Ventilator, Napon — i Zauzeće VRAM u procentima, izračunato iz zauzetog i ukupnog.",
            "Grafikon ima blagu ispunu ispod linije i okrugle ose (30, 40, 50, 60, 70), pa se vrednosti čitaju na prvi pogled.",
        ],
        [
            "Istorija se upisuje van brave koju prozor čeka: upis u bazu više ne može da zamrzne sliku.",
            "Pokretanje pomoćnika ide sa pozadinske niti, pa ni Windowsovo pitanje za dozvolu ne blokira prozor.",
        ]),
        new("alfa", "17. 11. 2026.",
        [
            "Potpuni nadzor: pomoćnik se pokreće kao administrator i čita temperaturu procesora, potrošnju, napon, ventilatore i SMART, a prozor ostaje običan korisnik.",
            "Dugme „Uključi potpuni nadzor“ u traci upozorenja i oznaka „Pravi senzori · pomoćnik“ u zaglavlju.",
        ],
        [
            "Grafikon sam otvara prvi senzor koji ima vrednost, ose uskog raspona dobijaju decimale, a izabrana pilula i kućica za potvrdu su čitljivi na tamnoj pozadini.",
        ]),
        new("alfa", "17. 11. 2026.",
        [
            "Prvi oblik programa: ekrani za procesor, grafiku, memoriju, diskove i hlađenje, sa vrednostima, najmanjim i najvećim i grafikonom poslednjih uzoraka.",
            "Čitanje pravih senzora preko LibreHardwareMonitor-a: temperatura, takt, opterećenje, potrošnja, napon, ventilatori, SMART.",
            "Istorija u SQLite bazi: upis jednom u minuti i brisanje starijeg od izabranog broja dana.",
            "Probni podaci za rad bez administratora i za slike ekrana, i kriva ventilatora sa proverom (još se ne šalje hardveru).",
        ],
        [
        ]),
    ]);

    public static Unos Trenutna => Spisak[0];

    /// <summary>The whole history as plain text, for the settings screen.</summary>
    public static string Tekst => string.Join("\n\n", Spisak.SelectMany(u =>
        new[] { $"{u.Oznaka} · {u.Datum}" }.Concat(u.Izmene.Select(i => "• " + i))));

    private static Unos[] Numerisi(Unos[] unosi)
    {
        int novih = 0, dorada = 0;
        bool bezDatuma = false;
        for (int i = unosi.Length - 1; i >= 0; i--)
        {
            bezDatuma |= unosi[i].OdOveBezDatuma;
            novih += unosi[i].Nove.Length;
            dorada += unosi[i].Dorade.Length;
            if (unosi[i].BrojFaze is { } faza && Datum(unosi[i].Datum) is { } dan)
            {
                unosi[i].BrojFajla = $"1.{faza}.{novih}.{dorada}";
                // Phase 0 (1.0) was released as MMDD and keeps its published number; from phase 1 on the date is
                // day first, DDMM (user, 14. 12. 2026).
                unosi[i].Broj = bezDatuma ? unosi[i].BrojFajla : $"1.{faza}.{novih}.{dorada}.{(faza == 0 ? dan.ToString("MMdd") : dan.ToString("ddMM"))}.{dan:yyyy}";
            }
            else unosi[i].Broj = unosi[i].BrojFajla = $"0.{novih}.{dorada}";
            unosi[i].Redni = i;
        }
        return unosi;
    }

    /// <summary>"11. 12. 2026." as a date, or null for anything else.</summary>
    public static DateTime? Datum(string datum) =>
        DateTime.TryParseExact(datum.Replace(" ", ""), "d.M.yyyy.", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : null;
}
