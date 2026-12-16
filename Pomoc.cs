namespace Takt;

/// <summary>
/// The text of "Pomoć" (help): what each part of the program does and why. Every line is "srpski | english", as
/// in Netmetar, so the two languages cannot drift apart (a test checks both halves). When the program changes,
/// change this text too: it must describe what the program really does. **bold** is drawn bold (Prikaz/Bogat).
/// From 14. 12. 2026 the help has a search (<see cref="Trazi"/>) and covers every part in detail.
/// </summary>
public static class Pomoc
{
    public sealed record Odeljak(string Naslov, string[] Stavke)
    {
        public string NaslovPrikaz => Deo(Naslov);
        public IEnumerable<string> StavkePrikaz => Stavke.Select(Deo);
    }

    /// <summary>The half of "srpski | english" in the program's language.</summary>
    public static string Deo(string red)
    {
        var delovi = red.Split(" | ", 2);
        return Tekst.JeEngleski && delovi.Length == 2 ? delovi[1].Trim() : delovi[0].Trim();
    }

    public static readonly Odeljak[] Spisak =
    [
        new("ŠTA JE TAKT | WHAT TAKT IS",
        [
            "Takt pokazuje kako se računar drži dok igraš: procesor, grafička karta, memorija, diskovi i hlađenje, FPS igre i izveštaj posle svake igre, sa objašnjenjem zašto je seckalo. | Takt shows how the computer holds up while you play: the processor, graphics card, memory, drives and cooling, the game's FPS and a report after every game, with an explanation of why it stuttered.",
            "Najbolje radi na **drugom ekranu**: igra je na jednom, Takt na drugom, i gleda se krajičkom oka. | It works best on a **second display**: the game on one, Takt on the other, read out of the corner of your eye.",
            "Ništa ne šalje na internet i ništa ne ubacuje u igru. Ako hardver ne da neku vrednost, piše „—“, nikad izmišljen broj. | It sends nothing to the internet and injects nothing into the game. When the hardware gives no value, it shows “—”, never a made-up number.",
            "Polje za pretragu iznad ovog teksta traži po svim odeljcima, i bez kvačica: „secka“ nalazi „seckalo“. | The search field above this text looks through every section, and ignores accents: “secka” finds “seckalo”.",
        ]),
        new("PRVI KORACI | FIRST STEPS",
        [
            "**1.** Instaliraj Takt (Setup). Instalacija stavlja program u Program Files i pravi prečice. Ako izabereš servis u pozadini, on broji kadrove i čita senzore koji traže administratora, čak i bez prozora. | **1.** Install Takt (Setup). Setup puts the program in Program Files and makes shortcuts. If you select the background service, it counts frames and reads sensors that require administrator rights, even without the window.",
            "**2.** U instalaciji ostavi štiklirano „Instaliraj PawnIO (preporučeno)“: skida besplatni drajver od autora i instalira ga. Opcija se vidi samo kad drajver nedostaje ili je stariji od 2.1.0; može i ručno, sa pawnio.eu. Bez njega nema temperature procesora, potrošnje, ventilatora ni SMART-a diskova. | **2.** Leave “Install PawnIO (recommended)” ticked in Setup: it downloads the free driver from its author and installs it. The option shows only when the driver is missing or older than 2.1.0; you can also get it from pawnio.eu. Without it there is no processor temperature, power, fans or drive SMART.",
            "**3.** Pokreni igru. Posle deset sekundi Takt počinje da snima sesiju; kad igru ugasiš, javi se balon i izveštaj je pod „Sesije“. | **3.** Start a game. After ten seconds Takt starts recording the session; when you quit the game a balloon appears and the report is under “Sessions”.",
            "**4.** Za drugi ekran uključi „Prelazi u Scenu kad igra počne“ (Podešavanja, Prozor i traka) i izaberi ekran za Scenu. | **4.** For a second display turn on “Open the Scene when a game starts” (Settings, Window and tray) and choose the Scene's display.",
            "Tačka u zaglavlju pokazuje nivo nadzora. Dole desno „FPS: radi“ znači da ETW prima grafičke događaje, a „FPS: čeka događaje“ da je sesija aktivna, ali trenutno miruje. | The dot in the header shows the monitoring level. “FPS: working” at the bottom right means ETW is receiving graphics events, while “FPS: waiting for events” means the session is active but currently idle.",
        ]),
        new("PULT | THE CONSOLE",
        [
            "Svaki deo računara je **kanal**, kao na mikseti: CPU, GPU (svaka grafička karta), RAM, Diskovi, Ventilatori i na kraju **MASTER**. Svaki kanal ima jedan ili dva VU merača (npr. opterećenje i temperatura). | Each part of the computer is a **channel**, as on a mixing console: CPU, GPU (each graphics card), RAM, Drives, Fans and at the end **MASTER**. Each channel has one or two VU meters (e.g. load and temperature).",
            "Merač je narandžast i zelen dok je sve u redu, žut i crven tek iznad granice dela. Vrh merača drži najvišu vrednost dve sekunde, pa polako pada. | A meter is orange and green while all is well, yellow and red only above the part's limit. The peak holds the highest value for two seconds and then falls slowly.",
            "Klik na kanal ili **S** (solo) otvara kanal desno: velika vrednost, grafikon i tabela svih senzora tog dela sa najmanjom, prosečnom i najvećom vrednošću. **M** (utišaj) skupi kanal u usku traku i skloni ga sa Scene. | A click on a channel or **S** (solo) opens it on the right: a large value, a chart and a table of all the part's sensors with their minimum, average and maximum. **M** (mute) folds the channel into a narrow strip and takes it off the Scene.",
            "Ispod CPU kanala je red **jezgara**: svako jezgro (nit) ima svoju crticu, pa se vidi kad jedno jezgro radi na 100 % iako je ukupno opterećenje nisko. To je najčešće usko grlo strategija i emulatora. | Under the CPU channel is a row of **cores**: each core (thread) has its own bar, so you see when one core runs at 100 % while the total load is low. That is the usual bottleneck of strategy games and emulators.",
            "Grafikon pokazuje poslednja 2 minuta (Uživo), a uz uključenu istoriju i 1 h, dan i 7 dana. Pod mišem piše vrednost tog trenutka. Klik na red tabele bira senzor koji grafikon crta. | The chart shows the last 2 minutes (Live), and with history turned on also 1 h, a day and 7 days. Under the mouse it shows the value at that moment. A click on a table row chooses the sensor the chart draws.",
            "Kanal Diskovi ima po jedan merač za svaki disk. **Desni klik** na njega bira šta se meri: temperatura, brzina čitanja, brzina upisa, životni vek ili zauzeće. Dok igra radi, kanal pokazuje samo disk sa kog je igra pokrenuta. | The Drives channel has one meter per drive. A **right click** on it picks what is measured: temperature, read rate, write rate, lifetime or usage. While a game runs, it shows only the drive the game was started from.",
            "Ispod kanala diska stoji kratka ocena zdravlja iz SMART podataka (zdrav, upozorenje, kvar), uz temperaturu i sate rada. | Under a drive's channel is a short health verdict from its SMART data (healthy, warning, failing), with its temperature and hours of use.",
            "Bled kanal nema senzore bez potpunog nadzora; u njegovom solo panelu piše šta treba (vidi „Potpuni nadzor“). Senzor koji nikad nije dao vrednost je sakriven, a „Još N senzora bez vrednosti“ ispod tabele ih pokazuje. | A faded channel has no sensors without full monitoring; its solo panel says what is needed (see “Full monitoring”). A sensor that never gave a value is hidden, and “N more sensors without a value” under the table shows them.",
            "Točkić miša pomera pult levo-desno kad svi kanali ne staju u prozor. | The mouse wheel scrolls the console left and right when not all channels fit in the window.",
        ]),
        new("PROFILI PULTA | CONSOLE PROFILES",
        [
            "Gore, pored dugmeta „Sesije“, su dva profila: **Rad** i **Igranje**. Kao scene na mikseti, svaki pamti svoje utišane kanale (M) i kanal koji je u solu (S). | At the top, next to the “Sessions” button, there are two profiles: **Work** and **Gaming**. Like scenes on a mixing console, each remembers its own muted channels (M) and the channel in solo (S).",
            "Primer: u „Radu“ su utišani GPU i Ventilatori, a u solu je CPU; u „Igranju“ je sve uključeno, a u solu je GPU. Klik na profil odmah prebaci pult. | For example: in “Work” the GPU and Fans are muted and the CPU is in solo; in “Gaming” everything is on and the GPU is in solo. A click on a profile switches the console at once.",
            "Uz „Pult prelazi na profil „Igranje“ dok igra traje“ (Podešavanja, Prozor i traka) pult sam pređe na „Igranje“ kad igra počne, a 15 s posle igre se vrati na profil od pre nje. Profil izabran rukom za vreme igre ostaje. | With “The console takes the “Gaming” profile while a game runs” (Settings, Window and tray) the console switches to “Gaming” by itself when a game starts, and 15 s after the game goes back to the profile it had before. A profile chosen by hand during the game stays.",
        ]),
        new("MASTER KANAL | THE MASTER CHANNEL",
        [
            "Poslednji kanal desno je **MASTER**, kao na mikseti: levi merač je **ukupna potrošnja** procesora i grafičke karte u vatima, desni **najtopliji deo** računara (procesor, grafička ili disk). | The last channel on the right is **MASTER**, as on a mixing console: the left meter is the **total power** of the processor and the graphics card in watts, the right one the **hottest part** of the computer (processor, graphics card or a drive).",
            "Skala vati raste sama do najviše viđene vrednosti. Master se računa iz ostalih senzora i ne upisuje se u istoriju; vidi se samo kad delovi daju potrošnju ili temperaturu (treba PawnIO). Može da se utiša kao svaki kanal. | The watt scale grows by itself up to the highest value seen. The master is worked out from the other sensors and is not written to the history; it shows only when the parts give power or temperature (PawnIO is needed). It can be muted like any channel.",
        ]),
        new("CLIP LAMPICE | CLIP LIGHTS",
        [
            "Crvena lampica iznad kanala zasvetli kad: temperatura pređe granicu dela, temperatura skoči 15 °C za 10 s, VRAM je pun (95 % i više), jedno jezgro je na 100 % duže od 10 s ili ventilator kućišta stane. | The red light over a channel comes on when: a temperature crosses the part's limit, a temperature jumps 15 °C in 10 s, VRAM is full (95 % or more), one core is at 100 % for more than 10 s, or a case fan stops.",
            "Ventilator grafičke karte ne pali lampicu: on namerno stoji dok je kartica hladna. Ni brojane temperature ploče („Temperatura 3“) je ne pale, jer se ne zna šta mere. | The graphics card's fan does not light it: it stops on purpose while the card is cool. Nor do the board's numbered temperatures (“Temperature 3”), because nobody knows what they measure.",
            "Lampica **ostaje upaljena** i kad se stanje smiri, da ne propustiš ono što se desilo dok si igrao. Klik na nju kaže kada i šta, i gasi je. | The light **stays on** after things calm down, so you do not miss what happened while you played. A click on it says when and what, and turns it off.",
        ]),
        new("SCENA | THE SCENE",
        [
            "**Scena** je veliki pult preko celog ekrana, za drugi monitor dok igraš: gore igra sa velikim FPS-om, 1% low i najdužim kadrom svake sekunde, ispod kanali sa krupnim brojevima. Utišani kanali se na Sceni ne vide. | The **Scene** is a large console over the whole screen, for the second display while you play: the game at the top with large FPS, 1% low and the longest frame of each second, the channels below with large numbers. Muted channels are not on the Scene.",
            "Otvara se dugmetom „Scena“, tasterom **F1** ili **F11**; **Esc** izlazi, a klik na kanal izlazi sa tim kanalom u solo. | It opens with the “Scene” button, **F1** or **F11**; **Esc** leaves it, and a click on a channel leaves it with that channel in solo.",
            "Uz „Prelazi u Scenu kad igra počne“ (Podešavanja, Prozor i traka) Scena se otvara na odvojenom monitoru bez preuzimanja fokusa i gasi se 15 s po završetku igre. Na jednom monitoru koristi F1 ili F11 za ručnu Scenu ili Ctrl+Shift+F10 za prikaz na zahtev. | With “Open the Scene when a game starts” (Settings, Window and tray), the Scene opens on a separate display without taking focus and closes 15 s after the game ends. With one display, use F1 or F11 for the manual Scene or Ctrl+Shift+F10 for the on-demand display.",
            "Na Sceni piše i šta je bilo u pozadini kad je igra počela: programi koji drže memoriju grafičke ili procesor. Na kartici od 8 GB i to se oseti kao seckanje. | The Scene also says what was in the background when the game started: programs holding the graphics card's memory or the processor. On an 8 GB card even that is felt as stutter.",
        ]),
        new("FPS I IGRE | FPS AND GAMES",
        [
            "Kadrove broji **servis ili pomoćnik** iz Windowsovih događaja (ETW), kao PresentMon. Takt ništa ne ubacuje u igru; ipak, kompatibilnost sa svakom igrom i anti-cheat sistemom nije garantovana. | Frames are counted by the **service or helper** using Windows events (ETW), as PresentMon does. Takt injects nothing into the game; however, compatibility with every game and anti-cheat system is not guaranteed.",
            "**FPS** je broj kadrova u sekundi. **1% low** je prosek najsporijih kadrova i bolje od proseka pokazuje seckanje. **Najduži kadar** svake sekunde (u ms) crta se na grafikonu igre. | **FPS** is frames per second. **1% low** is the average of the slowest frames and shows stutter better than the average does. The **longest frame** of each second (in ms) is drawn on the game's chart.",
            "**Zastoj** je kadar duži od 50 ms i duži od 2,5 puta običnog kadra: vidi se kao trzaj. | A **stall** is a frame longer than 50 ms and 2.5 times longer than a usual frame: it is seen as a hitch.",
            "Igra je program u prvom planu koji crta bar 5 FPS **preko celog ekrana** i nije svakodnevni program (pregledač, plejer, Viber…). Igru u prozoru (WinUAE, StarCraft…) pokreni, pa je u Podešavanjima, Igre, označi sa „Ovo je igra“; program koji nije igra označi sa „Nije igra“. | A game is a program in front that draws at least 5 FPS **over the whole screen** and is not an everyday program (browser, player, Viber…). Start a game that runs in a window (WinUAE, StarCraft…), then mark it with “This is a game” under Settings, Games; mark a program that is not a game with “Not a game”.",
            "Dole desno **„FPS: radi“** znači da ETW prima događaje. „FPS: čeka događaje“ je neutralno stanje, a crveno označava nedostupno merenje; pod mišem piše detaljnije. | At bottom right **“FPS: working”** means ETW is receiving events. “FPS: waiting for events” is a neutral state, while red indicates unavailable measurement; hover for details.",
        ]),
        new("SESIJE | SESSIONS",
        [
            "Svaka igra duža od minuta dobija **izveštaj**: trajanje, prosečan FPS, 1% low, zastoji, najviše temperature, pun VRAM, najopterećenije jezgro, šta je bilo u pozadini, struja i drajver grafičke karte. Posle igre se javi balon iz trake. | Every game longer than a minute gets a **report**: length, average FPS, 1% low, stalls, top temperatures, full VRAM, the busiest core, what was in the background, power and the graphics driver. A balloon from the tray appears after the game.",
            "Sesija počinje kad igra crta deset sekundi, a završava se 15 s posle poslednjeg kadra: Alt+Tab i ekran za učitavanje je ne prekidaju. | A session starts when a game has drawn for ten seconds and ends 15 s after the last frame: an Alt+Tab or a loading screen does not split it.",
            "Dugme „Sesije“ pokazuje izveštaje **po igri** (pregled igre, kriva izabrane sesije kroz vreme, tabela svih sesija te igre i izveštaj izabrane) i **po nedeljama** (koliko si igrao i šta). | The “Sessions” button shows the reports **by game** (the game's overview, the chosen session's curve over time, a table of all its sessions and the chosen one's report) and **by week** (how much you played and what).",
            "Izveštaj se poredi sa prosekom ostalih sesija iste igre (FPS, 1% low, temperatura grafike), a novi drajver grafičke od prošle sesije je označen žuto. | The report is compared with the average of the game's other sessions (FPS, 1% low, graphics temperature), and a new graphics driver since the last session is marked in yellow.",
            "Potrošnja struje je procena za procesor i grafičku kartu, ne ceo računar. Cena u svim izveštajima računa se prema trenutnoj ceni i valuti u Podešavanjima, Igre; stari izveštaji čuvaju potrošnju u Wh i ne čuvaju staru tarifu. | Energy use is estimated for the CPU and GPU, not the whole computer. Costs in all reports use the current rate and currency under Settings, Games; older reports store energy in Wh, not historical tariffs.",
            "„Nije igra“ pored imena igre skida program sa spiska igara i nudi da njegove sesije prebaci u Korpu za otpatke. | “Not a game” next to the game's name takes the program off the list of games and offers to move its sessions to the Recycle Bin.",
        ]),
        new("ZAŠTO JE SECKALO | WHY IT STUTTERED",
        [
            "Za svaki zastoj Takt zapamti šta se tog trenutka dešavalo: da li je **VRAM** bio pun, da li je igra **čitala sa diska**, da li je neko **jezgro** bilo na 100 %, da li je **radna memorija** bila skoro puna i da li je neki deo bio na **granici toplote**. | For every stall Takt remembers what was happening at that moment: whether the **VRAM** was full, whether the game was **reading from its drive**, whether a **core** was at 100 %, whether the **memory** was nearly full and whether a part was at its **heat limit**.",
            "Posle igre, u izveštaju sesije, odeljak **„Zašto je seckalo“** imenuje uzrok samo kad su se zastoji jasno vezali za njega, npr. „24 od 31 zastoja bilo je dok je VRAM bio pun“, uz savet šta pomaže. VRAM koji je pun celo veče ne objašnjava jedan minut seckanja, pa se tada ne imenuje. | After the game, in the session's report, the **“Why it stuttered”** section names a cause only when the stalls clearly leaned on it, e.g. “24 of 31 stalls came while VRAM was full”, with advice on what helps. A VRAM that is full all evening does not explain one minute of stutter, so it is then not named.",
            "Kad se zastoji ne poklapaju ni sa čim što Takt meri, uzrok je obično sama igra (prevođenje shadera, učitavanje) ili drajver. | When the stalls match nothing Takt measures, the cause is usually the game itself (shader compilation, loading) or the driver.",
            "Isti odeljak kaže i **šta je držalo kadrove**: grafička na punoj snazi (kako i treba), jedno jezgro procesora (usko grlo je procesor) ili ni jedno ni drugo (verovatno V-Sync ili limit kadrova u igri). | The same section also says **what held the frames**: the graphics card at full power (as it should be), one processor core (the processor is the bottleneck) or neither (probably V-Sync or a frame limit in the game).",
            "Izveštaj pokazuje i najgori minut („Najviše zastoja oko 21:14“), a kriva sesije pokazuje gde je to bilo. Ovo imaju sesije snimljene od verzije 1.1. | The report also shows the worst minute (“Most stalls around 21:14”), and the session's curve shows where it was. Sessions recorded from version 1.1 on have this.",
        ]),
        new("REPRODUKCIJA I CSV | PLAYBACK AND CSV",
        [
            "Svaka sesija se snima i **sekundu po sekundu**: svi senzori pulta, FPS, 1% low, zastoji i najduži kadar. Čuva se 40 najnovijih snimaka; izveštaji ostaju svi. | Every session is also recorded **second by second**: every sensor of the console, FPS, 1% low, stalls and the longest frame. The 40 newest recordings are kept; all reports stay.",
            "**„▶ Pusti na pultu“** u izveštaju sesije pušta igru na pultu: merači, clip lampice, MASTER i kanal Igra se pomeraju kao tada. Traka iznad pulta ima pusti/stani (**razmak**), brzinu 1×, 10× i 60×, klizač za skok bilo gde i „Nazad na uživo“ (**Esc**). | **“▶ Play on the console”** in a session's report plays the game on the console: the meters, clip lights, MASTER and the Game channel move as they did then. The bar above the console has play/pause (**space**), speed 1×, 10× and 60×, a slider to jump anywhere and “Back to live” (**Esc**).",
            "Merenja uživo idu i dalje u pozadini (istorija, usluga). Ako igra počne za vreme reprodukcije, pult se sam vrati na uživo; dok se igra snima, reprodukcija čeka. | Live readings go on in the background (history, service). If a game starts during playback, the console goes back to live by itself; while a game is being recorded, playback waits.",
            "**„Izvezi CSV“** pravi tabelu za Excel: jedan red u sekundi, vreme, FPS, 1% low, zastoji, najduži kadar i svi senzori kao „Uređaj · Senzor (jedinica)“. Decimalni znak je po jeziku programa, a kolone razdvaja tačka-zarez. | **“Export CSV”** makes a table for Excel: one row per second, the time, FPS, 1% low, stalls, the longest frame and every sensor as “Device · Sensor (unit)”. The decimal mark follows the program's language, and columns are separated by semicolons.",
        ]),
        new("OZNAKE SESIJA | SESSION LABELS",
        [
            "U izveštaju sesije polje **„Oznaka“** prima kratak opis: „FSR uključen“, „novi drajver“, „posle čišćenja prašine“. Enter ili klik pored čuva. | In a session's report the **“Label”** field takes a short note: “FSR on”, “new driver”, “after dusting”. Enter or a click elsewhere saves it.",
            "Oznaka se vidi u tabeli igre (narandžasto, u koloni „Drajver / oznaka“), a poređenje kaže kako stoje sesije sa tom oznakom prema ostalima. Tako se vidi da li je podešavanje pomoglo. | The label is shown in the game's table (orange, in the “Driver / label” column), and the comparison says how the sessions with that label stand against the rest. That way you see whether a setting helped.",
        ]),
        new("PRIKAZ NA ZAHTEV | ON-DEMAND DISPLAY",
        [
            "**Ctrl+Shift+F10** na pet sekundi pokaže FPS, 1% low, temperaturu grafike i zauzeće VRAM-a na vrhu aktivnog ekrana, i preko igre. Panel propušta klikove do igre. | **Ctrl+Shift+F10** shows FPS, 1% low, GPU temperature and VRAM usage for five seconds at the top of the active display, over the game too. The panel passes clicks through to the game.",
            "Isto otvara dugme „Prikaz na zahtev“ i meni pored sata. Vidi se preko igara u prozoru bez ivica (borderless); preko igre u pravom punom ekranu Windows ga ne pušta. | The “On-demand display” button and the tray menu open the same. It shows over games in a borderless window; over a game in exclusive full screen Windows does not let it through.",
        ]),
        new("POTPUNI NADZOR | FULL MONITORING",
        [
            "Za potpuni nadzor potrebni su administratorski izvor (servis ili pomoćnik) i **drajver PawnIO**. Tačka u zaglavlju pokazuje nivo nadzora; namerno isključeni senzori neće davati podatke. | Full monitoring requires an elevated source (service or helper) and the **PawnIO driver**. The header dot shows the monitoring level; deliberately disabled sensors will not provide data.",
            "**Servis** (BronxSoft Takt, Windows servis) meri i kad je prozor zatvoren. Prozor se normalno pokreće bez administratora. Ako servis nije aktivan, dugme „Uključi potpuni nadzor“ može pokrenuti administratorskog pomoćnika koji traje dok prozor koristi njegovu vezu. | The **service** (BronxSoft Takt, a Windows service) monitors even when the window is closed. The window normally runs without elevation. If the service is inactive, “Enable full monitoring” can start an elevated helper that lasts while the window uses its connection.",
            "**PawnIO** je besplatan drajver sa pawnio.eu (treba 2.1.0 ili noviji). Bez njega nema temperature procesora, potrošnje, napona, ventilatora ni SMART-a diskova, ni uz administratora. Takt ga ne instalira sam; Podešavanja, Drajver, kažu da li je tu i koja je verzija. | **PawnIO** is a free driver from pawnio.eu (2.1.0 or newer). Without it there is no processor temperature, power, voltage, fans or drive SMART, not even as an administrator. Takt does not install it by itself; Settings, Driver, say whether it is there and which version.",
            "Takt koristi PawnIO, a ne stari WinRing0 koji Windows Defender prijavljuje kao ranjiv drajver. | Takt uses PawnIO, not the old WinRing0 that Windows Defender reports as a vulnerable driver.",
        ]),
        new("PODEŠAVANJA | SETTINGS",
        [
            "**Osvežavanje**: koliko sekundi između dva čitanja (1, 2 ili 5). Ređe čitanje znači manje posla za procesor; važi odmah. | **Refresh**: how many seconds between two readings (1, 2 or 5). Reading less often means less work for the processor; it applies at once.",
            "**Diskovi**: šta pokazuje merač na traci diskova (isto bira desni klik na traku). **Jezik**: srpski ili engleski, važi posle ponovnog pokretanja. | **Drives**: what the drive strip's meter shows (a right click on the strip picks the same). **Language**: Serbian or English, applies after a restart.",
            "**Istorija**: jedan red u minuti, 1 do 90 dana. **Probni podaci**: izmišljena merenja za pregled i slike ekrana; tvoji podaci se tada ne diraju. | **History**: one row per minute, 1 to 90 days. **Sample data**: made-up readings for a preview and screenshots; your data is not touched then.",
            "**Prozor i traka**: X sklanja u traku, temperatura procesora u ikonici, Scena i profil „Igranje“ sa igrom, pokretanje ikonice sa Windowsom i izbor ekrana. | **Window and tray**: X hides to the tray, processor temperature in the tray icon, automatic Scene and Gaming profile, tray startup with Windows, and display selection.",
            "**Servis u pozadini**: prikazuje stvarno stanje servisa i režim pokretanja; dugmad za uključivanje i isključivanje traže administratorsku dozvolu. Isključen servis ostaje isključen nakon restarta i nadogradnje. | **Background service**: shows the actual service state and startup mode; enabling or disabling requires administrator permission. A disabled service stays disabled after a reboot and upgrade.",
            "**Stabilnost i kompatibilnost**: zasebno podešava GPU senzore, FPS/ETW i eksperimentalno GPU iscrtavanje. Vidi poseban odeljak pomoći za simptome i redosled testiranja. | **Stability and compatibility**: separately controls GPU sensors, FPS/ETW and experimental GPU rendering. See the dedicated help section for symptoms and the testing sequence.",
            "**Igre**: programi koji crtaju sada ili su crtali u poslednjih pola sata, sa „Ovo je igra“ i „Nije igra“, spiskovi „Uvek igra“ i „Nikad igra“. | **Games**: programs drawing now or in the last half hour, with “This is a game” and “Not a game”, and the “Always a game” and “Never a game” lists.",
            "**Cena struje**: unesi troslovni kod valute (npr. RSD, EUR, USD, GBP ili BAM) i cenu jednog kWh sa svog računa, sa porezima. Promenom valute prethodna cena se briše da ne bi bila pogrešno obračunata. Nema automatske konverzije valuta; ako je cena prazna, prikazuje se samo energija. | **Electricity price**: enter your three-letter currency code (e.g. RSD, EUR, USD, GBP or BAM) and the tax-inclusive price per kWh from your bill. Changing currency clears the old price to prevent incorrect estimates. There is no automatic currency conversion; with the price blank, only energy use is shown.",
            "**Drajver**: stanje i verzija PawnIO-a i veza na pawnio.eu. **O programu**: verzija, prava, folder podataka, „Šta je novo“, pomoć i izveštaj o računaru. Dugme „Sačuvaj“ upisuje izbore. | **Driver**: the state and version of PawnIO and a link to pawnio.eu. **About**: the version, rights, data folder, “What is new”, the help and the computer report. The “Save” button writes the choices.",
        ]),
        new("STABILNOST I KOMPATIBILNOST | STABILITY AND COMPATIBILITY",
        [
            "**GPU iscrtavanje (eksperimentalno)** koristi grafičku kartu za crtanje Taktovog interfejsa. Može da učini animacije i grafikone fluidnijim, ali korist za Takt može biti mala; preporučeno je da ostane isključeno. | **GPU rendering (experimental)** uses the graphics card to draw Takt's own interface. It may make animations and charts smoother, but the benefit for Takt can be small; leaving it off is recommended.",
            "Kada je isključeno, Takt koristi softversko iscrtavanje preko procesora. GPU senzori, FPS, grafikoni, Scena i istorija ostaju dostupni ako su njihove funkcije uključene. Promena važi posle potpunog izlaska i ponovnog pokretanja Takta. | When off, Takt uses CPU-based software rendering. GPU sensors, FPS, charts, Scene and history remain available if their own features are enabled. The change takes effect after fully exiting and restarting Takt.",
            "**Mogući simptomi nestabilnosti grafike:** nestanak AMD Software ili druge ikonice drajvera iz trake, treperenje, crn ekran, zastoj, greška pri iscrtavanju, zatvaranje aplikacije ili reset grafičkog drajvera. Simptomi mogu imati više uzroka; sami po sebi ne dokazuju da ih je izazvao Takt. | **Possible graphics instability symptoms:** AMD Software or another driver tray icon disappearing, flicker, a black screen, a freeze, rendering errors, an application closing or a graphics driver reset. Symptoms can have multiple causes; they do not prove that Takt caused them.",
            "**Očitavaj senzore grafičke karte** upravlja očitavanjem GPU senzora, nezavisno od iscrtavanja. Ako ih isključiš, temperatura GPU-a, VRAM i ostale vrednosti grafike mogu biti nedostupne, uključujući izveštaje. | **Read graphics card sensors** controls GPU sensor polling independently of rendering. Turning it off may make GPU temperature, VRAM and other GPU readings unavailable, including in reports.",
            "**Meri FPS preko Windows ETW-a** uključuje praćenje grafičkih događaja. Bez njega nema automatskog prepoznavanja igara, automatske Scene sa igrom i snimanja novih sesija. Raniji izveštaji i snimci ostaju. | **Measure FPS using Windows ETW** enables graphics event monitoring. Without it, automatic game detection, automatic Scene when a game starts and recording new sessions are unavailable. Earlier reports and recordings remain.",
            "**Režim kompatibilnosti** privremeno isključuje GPU iscrtavanje, GPU senzore i ETW, ali čuva pojedinačne izbore. Procesor, memorija, diskovi i drugi dostupni senzori nastavljaju da rade. Posle promene režima, senzora ili ETW-a restartuj računar ili i servis i prozor Takta. | **Compatibility mode** temporarily disables GPU rendering, GPU sensors and ETW while preserving the individual selections. CPU, memory, drives and other available sensors continue to work. After changing the mode, sensors or ETW, reboot the computer or restart both the service and the Takt window.",
            "**Test stabilnosti:** prvo potpuno isključi Takt i servis, pa proveri računar u uobičajenom radu. Ako je stabilan, probaj Takt sa uključenim režimom kompatibilnosti. Zatim po potrebi uključi GPU senzore i FPS, jedno po jedno, uz restart i poređenje pod sličnim opterećenjem. Nema potrebe da ponovo uključuješ eksperimentalno GPU iscrtavanje ako softversko radi dobro. | **Stability test:** first fully exit Takt and disable its service, then test the computer under normal use. If stable, try Takt with compatibility mode enabled. Then, if needed, enable GPU sensors and FPS one at a time, restarting and comparing under similar workloads. There is no need to re-enable experimental GPU rendering if software rendering works well.",
            "Ako se problem ponovi, zabeleži vreme, igru, verziju grafičkog drajvera i PawnIO, aktivne opcije i dnevnik greske.log; može pomoći i Windows istorija pouzdanosti. Nemoj menjati više stavki odjednom. | If the problem returns, note the time, game, graphics driver and PawnIO versions, enabled options and greske.log; Windows Reliability History may help too. Do not change several settings at once.",
            "**FPS: čeka događaje** nije greška niti dokaz pada drajvera. Aktivan ETW može da miruje na statičnom ekranu. Crveno „FPS: merenje ne radi“ znači da je merenje nedostupno; ako se ne oporavi, proveri servis ili ponovo pokreni Takt. | **FPS: waiting for events** is not an error or proof of a graphics driver crash. An active ETW session may be idle on a static screen. Red “FPS: counting stopped” means monitoring is unavailable; if it does not recover, check the service or restart Takt.",
        ]),
        new("TRAKA PORED SATA | THE TRAY",
        [
            "**X** podrazumevano sklanja Takt u traku pored sata. Ako u Podešavanjima isključiš „Zatvori u traku“, X zaista gasi prozor; isto radi „Izlaz“ iz menija ikonice. Servis je odvojen i može nastaviti nadzor. | **X** hides Takt to the tray by default. If you disable “Close to tray” in Settings, X really closes the window; “Quit” from the tray menu does the same. The separate service may continue monitoring.",
            "Ikonica pokazuje **temperaturu celog procesora** brojem (Tctl/Tdie kod Ryzena, paket kod Intela), a pod mišem i naziv procesora. Broj je žut kad je toplo, a pločica crvena kad je vruće. Bez drajvera nema temperature, pa stoji obična ikonica. Isključuje se u Podešavanjima, Prozor i traka. | The icon shows **the temperature of the whole processor** as a number (Tctl/Tdie on a Ryzen, the package on an Intel), and under the mouse the processor's name too. The number turns yellow when warm and the tile red when hot. Without the driver there is no temperature, so the plain icon stays. It is turned off under Settings, Window and tray.",
            "Dvoklik na ikonicu otvara prozor. „Pokreni ikonicu Takta sa Windowsom“ upravlja samo ikonicom, ne servisom. Za potpuno isključivanje: isključi servis, isključi pokretanje ikonice i izaberi „Izlaz“. | Double-click the icon to open the window. “Start the Takt tray icon with Windows” controls the tray icon only, not the service. To turn Takt off completely, disable the service, disable tray startup and choose “Quit”.",
            "Takt pamti mesto, veličinu i ekran prozora. U Podešavanjima, Prozor i traka, može da se izabere da se uvek otvara na glavnom ili na određenom ekranu. | Takt remembers the window's place, size and display. Under Settings, Window and tray, it can be set to always open on the main display or on a chosen one.",
        ]),
        new("TASTERI | KEYS",
        [
            "**F1** ili **F11**: Scena uključena ili isključena. **Esc**: izlaz iz Scene, zatvaranje pomoći ili „Šta je novo“, kraj reprodukcije. | **F1** or **F11**: the Scene on or off. **Esc**: leave the Scene, close the help or “What is new”, end a playback.",
            "**Razmak** za vreme reprodukcije: pusti ili zaustavi. **Ctrl+Shift+F10**: prikaz na zahtev, iz bilo kog programa. | **Space** during a playback: play or pause. **Ctrl+Shift+F10**: the on-demand display, from any program.",
        ]),
        new("IZVEŠTAJ O RAČUNARU | COMPUTER REPORT",
        [
            "Takt je napravljen i proban na jednom računaru (AMD procesor i grafička). Ako na tvom nešto ne radi, fali temperatura ili je naziv čudan, Podešavanja, O programu, **„Izveštaj o računaru →“** sačuva jedan tekstualni fajl. | Takt was built and tested on one computer (AMD processor and graphics). If something does not work on yours, a temperature is missing or a name looks odd, Settings, About, **“Computer report →”** saves one text file.",
            "U fajlu su verzija Takta i Windowsa, procesor, stanje nadzora i drajvera, svi senzori sa trenutnom, najmanjom i najvećom vrednošću, kanali pulta i kraj dnevnika. Ime korisnika i računara su zamenjeni sa „<…>“. | The file has the versions of Takt and Windows, the processor, the state of monitoring and the driver, every sensor with its current, lowest and highest value, the console's channels and the end of the log. The user and computer names are replaced with “<…>”.",
            "Pošalji ga uz opis problema na GitHub (BronxSoft-021/Takt, Issues, „Hardware report“). Pre slanja ga otvori i pogledaj: to je običan tekst. | Send it with a description of the problem on GitHub (BronxSoft-021/Takt, Issues, “Hardware report”). Open it and read it before sending: it is plain text.",
        ]),
        new("ČESTA PITANJA | QUESTIONS",
        [
            "**Nema temperature procesora.** Fali PawnIO drajver ili usluga ne radi. Drajver instalira Setup („Instaliraj PawnIO“) ili ga skini sa pawnio.eu. Podešavanja, Drajver, kažu šta je; posle instalacije drajvera pokreni Takt ponovo. | **No processor temperature.** The PawnIO driver is missing or the service is not running. Setup installs the driver (“Install PawnIO”), or get it from pawnio.eu. Settings, Driver, say which; after installing the driver start Takt again.",
            "**FPS piše „—“.** Proveri da li je FPS uključen, da li je igra prepoznata (igru u prozoru označi sa „Ovo je igra“) i stanje merenja dole desno. Kadrove broji servis, administratorski pomoćnik ili prozor pokrenut kao administrator. | **FPS shows “—”.** Check whether FPS is enabled, whether the game was recognised (mark a windowed game as “This is a game”), and the monitoring status at bottom right. Frames are counted by the service, elevated helper or a window running as administrator.",
            "**Program koji nije igra se snima kao igra** (pregledač preko celog ekrana, video). U „Sesije“ klikni „Nije igra“ pored njegovog imena. | **A program that is not a game is recorded as one** (a full-screen browser, a video). In “Sessions” click “Not a game” next to its name.",
            "**Takt se ugasio sam.** Pogledaj greske.log u folderu podataka. Zapis o neurednom gašenju znači da nije zabeležen normalan izlaz; uzrok može biti gašenje spolja, restart računara ili pad. Servis može nastaviti rad nezavisno od prozora. | **Takt closed by itself.** Look at greske.log in the data folder. An unclean shutdown means a normal exit was not logged; the cause could be external termination, a computer restart or a crash. The service can continue independently of the window.",
            "**Antivirus ili SmartScreen pita za Takt.** Takt nije potpisan sertifikatom, pa Windows može pitati „Da li si siguran“. Izvorni kod je javan na GitHub-u, a drajver je PawnIO, ne WinRing0. | **An antivirus or SmartScreen asks about Takt.** Takt is not signed with a certificate, so Windows may ask “Are you sure”. The source code is public on GitHub, and the driver is PawnIO, not WinRing0.",
            "**Da li Takt usporava igru?** Ne ubacuje ništa u igru, a čitanje senzora jednom u sekundi je malo posla; uz „Osvežavanje“ od 2 ili 5 s još manje. | **Does Takt slow the game down?** It injects nothing into the game, and reading the sensors once a second is little work; with a “Refresh” of 2 or 5 s even less.",
        ]),
        new("POJMOVI | TERMS",
        [
            "**VRAM**: memorija grafičke karte. Kad se napuni, igra prebacuje teksture preko sporije veze i to se oseti kao seckanje. | **VRAM**: the graphics card's memory. When it fills up, the game moves textures over a slower link and that is felt as stutter.",
            "**Hotspot**: najtoplija izmerena tačka čipa grafičke karte, obično viša od obične temperature. Dozvoljena granica zavisi od konkretnog modela GPU-a. | **Hotspot**: the hottest measured point of the graphics chip, usually higher than the main temperature reading. The allowed limit depends on the specific GPU model.",
            "**Frametime**: vreme jednog kadra u milisekundama (16,7 ms = 60 FPS). Ravna linija je glatka igra, šiljci su trzaji. | **Frametime**: the time of one frame in milliseconds (16.7 ms = 60 FPS). A flat line is a smooth game, spikes are hitches.",
            "**Usko grlo**: deo koji ograničava kadrove. Kad grafička radi na 90 % i više, sve je kako treba; kad jedno jezgro dugo stoji na 100 %, a grafička ne radi punom snagom, koči procesor. | **Bottleneck**: the part that limits the frames. When the graphics card works at 90 % or more, all is as it should be; when one core stays at 100 % for long while the card is not at full power, the processor holds it back.",
            "**Commit**: memorija koju su programi zatražili od Windowsa (RAM i pagefile zajedno). **SMART**: podaci koje disk sam vodi o svom zdravlju. | **Commit**: memory programs have asked Windows for (RAM and the pagefile together). **SMART**: data a drive keeps about its own health.",
            "**Thermal throttling**: deo sam usporava kad je prevruć, da se ne ošteti. Vidi se kao pad takta i FPS-a dok temperatura stoji na granici. | **Thermal throttling**: a part slows itself down when too hot, so it is not damaged. It shows as a drop in clock and FPS while the temperature sits at the limit.",
        ]),
        new("PODACI | DATA",
        [
            "Podešavanja, izveštaji sesija, snimci sesija (*.snimak.gz) i dnevnik grešaka (greske.log) su u %APPDATA%\\BronxSoft Takt; dugme „Otvori folder“ u Podešavanjima ih otvara. Istorija koju piše usluga je u C:\\ProgramData\\BronxSoft Takt. | Settings, session reports, session recordings (*.snimak.gz) and the error log (greske.log) are in %APPDATA%\\BronxSoft Takt; the “Open folder” button in Settings opens it. The history written by the service is in C:\\ProgramData\\BronxSoft Takt.",
            "Istorija čuva jedan red u minuti, 1 do 90 dana (podrazumevano 7), a starije se briše samo. „Obriši istoriju“ pita još jednom pre brisanja. Snimak sesije od tri sata ima nekoliko megabajta. | History keeps one row per minute, 1 to 90 days (7 by default), and older rows are deleted by themselves. “Delete history” asks once more before deleting. A three-hour session recording is a few megabytes.",
            "Nova verzija se instalira preko stare; istorija, sesije i podešavanja ostaju. Dnevnik greske.log može pomoći u dijagnostici, ali ne beleži svaki mogući uzrok problema. | A new version installs over the old one; history, sessions and settings stay. The greske.log file may help diagnose problems but cannot capture every possible cause.",
        ]),
    ];

    /// <summary>
    /// The sections that match a search, in the program's language: a section whose title matches comes whole,
    /// otherwise only its lines that hold every word of the search. Accents do not count ("secka" finds "seckalo").
    /// </summary>
    public static IReadOnlyList<Odeljak> Trazi(string? upit)
    {
        var reci = Normalno(upit ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (reci.Length == 0) return Spisak;

        bool Ima(string red)
        {
            var n = Normalno(Deo(red).Replace("**", ""));
            return reci.All(r => n.Contains(r, StringComparison.Ordinal));
        }

        var nadjeno = new List<Odeljak>();
        foreach (var o in Spisak)
        {
            if (Ima(o.Naslov)) nadjeno.Add(o);
            else if (o.Stavke.Where(Ima).ToArray() is { Length: > 0 } stavke) nadjeno.Add(o with { Stavke = stavke });
        }
        return nadjeno;
    }

    /// <summary>Lower case without accents, one character for one ("Čćšžđ" → "ccszd"), so positions stay the same.</summary>
    public static string Normalno(string tekst)
    {
        var sb = new System.Text.StringBuilder(tekst.Length);
        foreach (var z in tekst.ToLowerInvariant())
            sb.Append(z switch { 'č' or 'ć' => 'c', 'š' => 's', 'ž' => 'z', 'đ' => 'd', _ => z });
        return sb.ToString();
    }
}
