namespace Takt;

/// <summary>
/// The English side of <see cref="Tekst.T"/>: the Serbian text as written in the code, and what it says in English.
/// A text that is missing here stays Serbian on screen - a visible gap, never a blank label.
/// </summary>
public static class TekstEngleski
{
    public static string? Nadji(string srpski) => Recnik.GetValueOrDefault(srpski);

    private static readonly Dictionary<string, string> Recnik = new(StringComparer.Ordinal)
    {
        ["Uključi potpuni nadzor"] = "Enable full monitoring",
        ["Scena"] = "Scene",
        ["alfa"] = "alpha",
        ["POMOĆ"] = "HELP",
        ["Pomoć"] = "Help",
        ["Pomoć: šta radi svaki deo programa"] = "Help: what each part of the program does",
        ["Pomoć →"] = "Help →",
        ["Isto otvara i dugme „?“ gore desno."] = "The “?” button at the top right opens the same.",
        ["Probna igra"] = "Sample game",
        ["Druga igra"] = "Second game",
        ["Treća igra"] = "Third game",
        ["{0} · prosek {1} FPS · 1% low {2}"] = "{0} · average {1} FPS · 1% low {2}",
        [". Ceo izveštaj je pod „Sesije“."] = ". The full report is under “Sessions”.",
        ["Temperature"] = "Temperatures",
        ["Hotspot"] = "Hotspot",
        ["Zdravlje"] = "Health",
        ["Životni vek (preostalo)"] = "Lifetime (remaining)",
        ["Ventilator kućišta"] = "Case fan",
        ["Ventilator procesora"] = "CPU fan",
        ["NVMe SSD"] = "NVMe SSD",
        ["SATA SSD"] = "SATA SSD",
        ["HDD 2 TB"] = "HDD 2 TB",
        ["Thermal throttling"] = "Thermal throttling",
        ["Instaliran ({0})"] = "Installed ({0})",
        ["Instaliran (verzija nepoznata)"] = "Installed (version unknown)",
        ["Prikaz na zahtev"] = "On-demand display",
        ["Prikaži FPS, temperaturu grafike i VRAM na pet sekundi."] = "Show FPS, GPU temperature and VRAM for five seconds.",
        // ---- Groups: titles and descriptions (GrupaOpis) ----
        ["Procesor"] = "Processor",
        ["Grafička karta"] = "Graphics card",
        ["Memorija"] = "Memory",
        ["Diskovi"] = "Drives",
        ["Hlađenje"] = "Cooling",
        ["Temperatura po jezgrima, opterećenje, takt, potrošnja i napon."] =
            "Temperature per core, load, clock, power and voltage.",
        ["Temperatura i hotspot, VRAM, opterećenje, takt jezgra i memorije, potrošnja i ventilatori."] =
            "Temperature and hotspot, VRAM, load, core and memory clock, power and fans.",
        ["Zauzeće, slobodan RAM, brzina memorije, commit i pagefile."] =
            "Usage, free RAM, memory speed, commit and pagefile.",
        ["Temperature SSD-a, zdravlje, SMART parametri i životni vek."] =
            "Drive temperatures, health, SMART attributes and lifetime.",
        ["Brzina ventilatora i temperature matične ploče. Brojane temperature („Temperatura 3“) su ulazi čipa za koje se ne zna šta mere — ne pale lampicu, a onaj koji stoji na istoj visokoj vrednosti se i ne prikazuje."] =
            "Fan speeds and motherboard temperatures. The numbered ones (\"Temperature 3\") are chip inputs nobody " +
            "can name - they never light the clip light, and one that stands still at a high value is not shown at all.",

        // ---- A group with no sensors: why, and what would bring them ----
        ["Temperatura, takt, potrošnja i napon procesora idu preko PawnIO drajvera, a on se instalira posebno (pawnio.eu). Bez njega se vidi samo opterećenje - i kao administrator."] =
            "Processor temperature, clock, power and voltage need the PawnIO driver, which is installed separately " +
            "(pawnio.eu). Without it only the load is visible - and only as administrator.",
        ["Temperatura, zdravlje i SMART diskova traže PawnIO drajver (pawnio.eu); administratorska prava sama nisu dovoljna."] =
            "Drive temperature, health and SMART need the PawnIO driver (pawnio.eu); administrator rights alone are " +
            "not enough.",
        ["Ventilatori kućišta i procesora i temperature matične ploče traže PawnIO drajver (pawnio.eu). Bez njega ni administrator ne dobija te senzore."] =
            "Case and processor fans and motherboard temperatures need the PawnIO driver (pawnio.eu). Without it even " +
            "an administrator gets none of those sensors.",
        ["Ovaj deo traži PawnIO drajver (pawnio.eu); bez njega ni administrator ne dobija te senzore."] =
            "This part needs the PawnIO driver (pawnio.eu); without it even an administrator gets none of those sensors.",
        ["Temperatura, zdravlje i SMART diskova se čitaju preko drajvera, a on traži administratora. Uključi potpuni nadzor i diskovi će se pojaviti ovde."] =
            "Drive temperature, health and SMART are read through the driver, and it needs administrator. Turn on full " +
            "monitoring and the drives will appear here.",
        ["Ventilatore kućišta i procesora i temperature matične ploče čita Super I/O čip, a do njega se stiže samo preko drajvera. Uključi potpuni nadzor."] =
            "Case and processor fans and motherboard temperatures are read by the Super I/O chip, and only the driver " +
            "reaches it. Turn on full monitoring.",
        ["Ovaj deo računara ne daje nijedan senzor bez drajvera. Uključi potpuni nadzor."] =
            "This part of the computer gives no sensors without the driver. Turn on full monitoring.",
        ["Matična ploča ovog računara ne daje ventilatore ni svoje temperature ni uz potpuni nadzor (čip za ventilatore nije prepoznat ili nijedan ventilator nije priključen na ploču). Ventilator grafičke karte je na kanalu GPU."] =
            "This board gives no fans and no own temperatures even with full monitoring (the fan chip is not " +
            "recognised, or no fan is connected to the board). The graphics card's fan is on the GPU channel.",
        ["Nijedan disk ne daje temperaturu ni SMART (npr. diskovi preko nekih USB kućišta ili RAID-a)."] =
            "No drive gives a temperature or SMART (for example drives behind some USB boxes or RAID).",
        ["Ovaj deo računara ne daje senzore ni uz potpuni nadzor."] =
            "This part of the computer gives no sensors even with full monitoring.",

        // ---- The console (KanalVm) ----
        ["najtopliji"] = "hottest",
        ["traži drajver"] = "needs driver",
        ["traži nadzor"] = "needs monitoring",
        ["nema termometra"] = "no thermometer",
        ["nema senzora"] = "no sensors",
        ["nema diskova"] = "no drives",
        ["Matična ploča"] = "Motherboard",
        ["Vent."] = "Fans",

        // ---- Rights and state (Admin, ProzorVm.OpisStanja) ----
        ["Potpuni nadzor"] = "Full monitoring",
        ["Ograničen nadzor"] = "Limited monitoring",
        ["administrator"] = "administrator",
        ["običan korisnik"] = "standard user",
        ["Probni podaci"] = "Sample data",
        ["Nema podataka"] = "No data",
        ["Učitavam senzore…"] = "Loading sensors…",
        ["usluga"] = "service",
        ["pomoćnik"] = "helper",
        ["bez drajvera"] = "no driver",

        // ---- A game session (IgraVm) ----
        ["bez zastoja u poslednjih 60 s"] = "no stalls in the last 60 s",

        // ---- Settings screen ----
        ["Podešavanja"] = "Settings",
        ["Program ništa ne šalje na internet. Sve što izmeri ostaje u folderu podataka na ovom računaru."] =
            "The program sends nothing to the internet. Everything it measures stays in the data folder on this computer.",
        ["OSVEŽAVANJE"] = "REFRESH",
        ["sekundi između dva čitanja"] = "seconds between two readings",
        ["Važi odmah. Ređe čitanje znači i manje posla za procesor."] =
            "Takes effect at once. A slower reading is also less work for the processor.",
        ["ISTORIJA"] = "HISTORY",
        ["Čuvaj istoriju u bazi (jedan red u minuti)"] = "Keep history in a database (one row per minute)",
        ["dana se čuva, starije se briše"] = "days kept, older is deleted",
        ["PODACI"] = "DATA",
        ["Probni podaci (izmišljena merenja, za pregled i slike ekrana)"] =
            "Sample data (made-up readings, for a look and for screenshots)",
        ["Istorija i probni podaci važe posle ponovnog pokretanja programa."] =
            "History and sample data take effect after the program is restarted.",
        ["JEZIK"] = "LANGUAGE",
        ["Srpski"] = "Serbian",
        ["Engleski"] = "English",
        ["Jezik važi posle ponovnog pokretanja programa."] = "The language takes effect after the program is restarted.",
        ["PROZOR I TRAKA"] = "WINDOW AND TRAY",
        ["Zatvori u traku umesto gašenja (X)"] = "Close to the tray instead of quitting (X)",
        ["Temperatura procesora u ikonici pored sata"] = "Processor temperature in the tray icon",
        ["Broj u ikonici je temperatura celog procesora (Tctl/Tdie kod Ryzena, paket kod Intela), ne svakog jezgra. Žut je kad je toplo, a crvena pločica znači vruće."] =
            "The number in the icon is the temperature of the whole processor (Tctl/Tdie on a Ryzen, the package on an Intel), not of each core. It turns yellow when warm, and a red tile means hot.",
        ["Prelazi u Scenu kad igra počne"] = "Open the Scene when a game starts",
        ["Automatska Scena se otvara samo na monitoru na kom nije igra."] = "The automatic Scene opens only on a display separate from the game.",
        ["Pokreni sa Windowsom, u traci (bez prozora)"] = "Start with Windows, in the tray (no window)",
        ["Pokreni ikonicu Takta sa Windowsom"] = "Start the Takt tray icon with Windows",
        ["Prozor Takta će se pokretati sa Windowsom, u traci."] = "The Takt window will start with Windows, in the tray.",
        ["Prozor Takta se više ne pokreće sa Windowsom; servis je nezavisan."] = "The Takt window no longer starts with Windows; the service is independent.",
        ["SERVIS U POZADINI"] = "BACKGROUND SERVICE",
        ["STABILNOST I KOMPATIBILNOST"] = "STABILITY AND COMPATIBILITY",
        ["Režim kompatibilnosti"] = "Compatibility mode",
        ["Isključuje GPU senzore, ETW i GPU iscrtavanje bez promene pojedinačnih izbora."] = "Disables GPU sensors, ETW and GPU rendering without changing your individual selections.",
        ["Očitavaj senzore grafičke karte"] = "Read graphics card sensors",
        ["Meri FPS preko Windows ETW-a"] = "Measure FPS using Windows ETW",
        ["Za primenu restartuj računar (ili servis i prozor Takta). "] = "Restart the computer (or the service and Takt window) to apply. ",
        ["Bez FPS-a nema automatskog prepoznavanja igara, Scene ni snimanja sesija. Ostali senzori ostaju aktivni."] = "With FPS disabled, automatic game detection, Scene and session recording are unavailable. Other sensors remain active.",
        ["FPS: isključeno u podešavanjima"] = "FPS: disabled in settings",
        ["FPS, automatsko prepoznavanje igre i snimanje sesija su isključeni."] = "FPS, automatic game detection and session recording are disabled.",
        ["Sačuvano. Za režim kompatibilnosti, GPU senzore, FPS i crtanje potreban je restart računara ili servisa i prozora Takta."] = "Saved. Compatibility mode, GPU sensors, FPS and rendering require a computer restart or a restart of both the service and Takt window.",
        ["Servis meri i kad nema ikonice. Za potpuno isključivanje zaustavi servis, isključi pokretanje ikonice i izađi iz Takta."] = "The service monitors even without a tray icon. To stop Takt completely, disable the service, disable tray startup and exit Takt.",
        ["Uključi servis"] = "Enable service",
        ["Isključi servis"] = "Disable service",
        ["Osveži status"] = "Refresh status",
        ["Servis radi"] = "Service running",
        ["Servis je zaustavljen"] = "Service stopped",
        ["Servis je u prelaznom ili pauziranom stanju"] = "Service transitioning or paused",
        ["automatsko pokretanje"] = "automatic startup",
        ["pokretanje onemogućeno"] = "startup disabled",
        ["ručno ili drugo pokretanje"] = "manual or other startup",
        ["Servis nije instaliran."] = "Service not installed.",
        ["Status servisa nije dostupan."] = "Service status unavailable.",
        ["Instalirani servis nije pronađen."] = "Installed service not found.",
        ["Promena servisa nije potvrđena. Proveri status i pokušaj ponovo."] = "Service change not confirmed. Check status and try again.",
        ["Promena servisa je završena. Ponovo pokreni prozor Takta za novi izvor podataka."] = "Service change complete. Restart the Takt window to use the new data source.",
        ["Promena servisa je otkazana."] = "Service change cancelled.",
        ["Ikonica pored sata vraća prozor; bez nje se sakriveni prozor ne može vratiti. Ako traka ne uspe, X gasi program."] =
            "The icon by the clock brings the window back; without it a hidden window cannot be restored. If the tray " +
            "fails, X quits the program.",
        ["DRAJVER (PAWNIO)"] = "DRIVER (PAWNIO)",
        ["O PROGRAMU"] = "ABOUT",
        ["Verzija"] = "Version",
        ["Prava"] = "Rights",
        ["Podaci"] = "Data",
        ["ŠTA JE NOVO"] = "WHAT IS NEW",
        ["Obriši istoriju"] = "Delete history",
        ["Da, obriši sve"] = "Yes, delete all",
        ["Sakrij senzore bez vrednosti"] = "Hide sensors without a value",
        ["Senzori koje biblioteka navodi, ali na ovom računaru još nisu dali broj - obično traže drajver ili potpuni nadzor."] =
            "Sensors the library lists that have not given a number on this computer yet - they usually need the " +
            "driver or full monitoring.",

        // ---- The tray ----
        ["Prikaži Takt"] = "Show Takt",
        ["Podešavanja…"] = "Settings…",
        ["Izlaz"] = "Quit",
        // ---- Sensor names: processor ----
        ["Opterećenje procesora"] = "CPU load",
        ["Najopterećenije jezgro"] = "Busiest core",
        ["Temperatura procesora"] = "CPU temperature",
        ["Napon procesora"] = "CPU voltage",
        ["Napon SoC-a"] = "SoC voltage",
        ["Prosečan takt"] = "Average clock",
        ["Prosečan efektivni takt"] = "Average effective clock",
        ["Takt magistrale"] = "Bus clock",
        ["Potrošnja paketa"] = "Package power",
        ["Temperatura paketa"] = "Package temperature",
        ["Opterećenje jezgra {0}"] = "Core {0} load",
        ["Takt jezgra {0}"] = "Core {0} clock",
        ["Takt jezgra {0} (efektivni)"] = "Core {0} clock (effective)",
        ["Napon jezgra {0} (VID)"] = "Core {0} voltage (VID)",
        ["Potrošnja jezgra {0}"] = "Core {0} power",
        ["Temperatura jezgra {0}"] = "Core {0} temperature",

        // ---- Sensor names: graphics card ----
        ["Temperatura"] = "Temperature",
        ["Opterećenje"] = "Load",
        ["Takt jezgra"] = "Core clock",
        ["Napon jezgra"] = "Core voltage",
        ["Temperatura VRAM"] = "VRAM temperature",
        ["Takt memorije"] = "Memory clock",
        ["VRAM zauzeto"] = "VRAM used",
        ["VRAM ukupno"] = "VRAM total",
        ["Ventilator"] = "Fan",
        ["Potrošnja"] = "Power",
        ["Zauzeće VRAM"] = "VRAM usage",

        // ---- Sensor names: drives ----
        ["Rezervni blokovi"] = "Spare blocks",
        ["Zauzeće"] = "Usage",
        ["Slobodan prostor"] = "Free space",
        ["Ukupan prostor"] = "Total space",
        ["Životni vek"] = "Lifetime",
        ["Istrošenost"] = "Wear",
        ["Ukupno pročitano"] = "Total read",
        ["Ukupno upisano"] = "Total written",
        ["Aktivnost čitanja"] = "Read activity",
        ["Aktivnost upisa"] = "Write activity",
        ["Aktivnost"] = "Activity",
        ["Brzina čitanja"] = "Read rate",
        ["Brzina upisa"] = "Write rate",
        ["Radni sati"] = "Power-on hours",
        ["Broj uključivanja"] = "Power-on count",
        ["Temperatura senzora {0}"] = "Sensor {0} temperature",

        // ---- Sensor names: board ----
        ["Ventilator {0}"] = "Fan {0}",
        ["Temperatura {0}"] = "Temperature {0}",
        ["Napon {0}"] = "Voltage {0}",
        ["Pumpa {0}"] = "Pump {0}",
        ["Napon procesora (ploča)"] = "CPU voltage (board)",
        ["Baterija CMOS-a"] = "CMOS battery",
        ["+3 V u mirovanju"] = "+3 V standby",
        ["+3,3 V"] = "+3.3 V",
        ["Terminacija procesora"] = "CPU termination",

        // ---- Sensor names: memory (Windows) ----
        ["Zauzeto"] = "Used",
        ["Slobodno"] = "Free",
        ["Ukupno"] = "Total",
        ["Pagefile (procena)"] = "Pagefile (estimate)",
        ["Brzina memorije"] = "Memory speed",
        ["Zauzeće commit-a"] = "Commit usage",

        ["DISKOVI"] = "DRIVES",
        ["Merač na traci diskova pokazuje:"] = "The drive strip measures:",
        ["Menja se odmah; isto bira i desni klik na traku diskova. Za vreme igre traka pokazuje samo disk sa kog je igra pokrenuta."] =
            "Changes at once; a right click on the drive strip picks the same. During a game the strip shows only the drive the game was started from.",
        ["Životni vek (SMART)"] = "Lifetime (SMART)",
        ["IGRE"] = "GAMES",
        ["{0} · prosečno {1} W · ≈ {2} din"] = "{0} · average {1} W · ≈ {2} din",
        ["{0} · prosečno {1} W"] = "{0} · average {1} W",
        ["poslednja {0} · prosek {1} FPS"] = "last {0} · average {1} FPS",
        ["Igrano {0}, {1}"] = "Played {0}, {1}",
        ["Igrano ukupno {0} u {1}, od {2} do {3}"] = "Played {0} in all, in {1}, from {2} to {3}",
        ["Prosečno {0} FPS, 1% low {1} FPS (po vremenu igranja)"] = "Average {0} FPS, 1% low {1} FPS (by time played)",
        ["Najbolja sesija {0} ({1} FPS), najslabija {2} ({3} FPS)"] = "Best session {0} ({1} FPS), weakest {2} ({3} FPS)",
        ["Grafička najtoplija {0} °C ({1})"] = "Graphics card hottest {0} °C ({1})",
        ["Struja: {0} ≈ {1} din"] = "Power: {0} ≈ {1} din",
        ["Struja: {0}"] = "Energy: {0}",
        ["(u {0} koje je mere)"] = "(in the {0} that measure it)",
        ["Sesija {0}"] = "Session {0}",
        ["Klikni za izveštaj te sesije"] = "Click for that session's report",
        ["{0} sesija"] = "{0} sessions",
        ["{0} sesije"] = "{0} sessions",
        ["Struja (procesor + grafička): {0}"] = "Power (processor + graphics card): {0}",
        ["Drajver grafičke: {0}"] = "Graphics driver: {0}",
        ["1% low"] = "1% low",
        ["Grafička najtoplija"] = "Graphics card hottest",
        ["Novi drajver grafičke od prošle sesije: {0} → {1}"] = "New graphics driver since the last session: {0} → {1}",
        ["kao i obično"] = "as usual",
        ["Prema proseku ostalih sesija ove igre ({0}):"] = "Against the average of this game's other sessions ({0}):",
        ["Prosečan FPS"] = "Average FPS",
        ["za {0} više"] = "{0} more",
        ["za {0} manje"] = "{0} less",
        ["prosek {0}"] = "average {0}",
        ["Kada"] = "When",
        ["Potrošeno"] = "Used",
        ["Trajanje"] = "Length",
        ["Drajver"] = "Driver",
        ["Novi drajver od prethodne sesije"] = "A new driver since the session before",
        ["Cena struje mora biti broj, na primer 12 ili 12,5."] = "The price must be a number, for example 12 or 12.5.",
        ["Cena struje je sačuvana; izveštaji sesija računaju po njoj."] = "The price is saved; session reports use it.",
        ["Cena struje za izveštaj sesije:"] = "Electricity price for the session report:",
        ["Valuta:"] = "Currency:",
        ["Unesi troslovni kod valute, na primer EUR, USD ili RSD."] = "Enter a three-letter currency code, for example EUR, USD or RSD.",
        ["Valuta je promenjena. Unesi novu cenu po kWh; nema automatske konverzije."] = "Currency changed. Enter a new price per kWh; there is no automatic conversion.",
        ["Unesi kod valute (RSD, EUR, USD, GBP, BAM...) i cenu 1 kWh sa porezima. Promena valute briše prethodnu cenu; nema konverzije. Prazna cena prikazuje samo potrošnju CPU-a i GPU-a."] = "Enter your currency code (RSD, EUR, USD, GBP, BAM...) and the tax-inclusive price per kWh. Changing currency clears the previous price; no conversion occurs. An empty price shows CPU and GPU energy use only.",
        ["din/kWh"] = "din/kWh",
        ["Sa porezima, sa tvog računa. Podrazumevano 12: EPS zelena zona, viša tarifa. Računa se samo procesor i grafička karta, ne ceo računar."] =
            "Taxes included, from your bill. The default 12 is EPS' green zone, higher tariff. Only the processor and the graphics card are counted, not the whole computer.",
        ["Uživo"] = "Live",
        ["1 h"] = "1 h",
        ["Dan"] = "Day",
        ["7 dana"] = "7 days",
        ["Istorija je isključena: uključi „Čuvaj istoriju“ u Podešavanjima. Čuva se jedan red u minuti."] =
            "History is off: turn on \"Keep history\" in the settings. One row a minute is kept.",
        ["Za ovaj raspon još nema zapisa (čuva se jedan red u minuti, {0} dana)."] =
            "No records for this range yet (one row a minute is kept, for {0} days).",
        ["nema tog merenja"] = "no such reading",
        ["Igra je program koji crta preko celog ekrana. Igru u prozoru (WinUAE, StarCraft…) pokreni, pa je ovde označi sa „Ovo je igra“."] =
            "A game is a program that draws over the whole screen. Start a game that runs in a window (WinUAE, StarCraft…), then mark it here with \"This is a game\".",
        ["Crtaju sada ili su crtali u poslednjih pola sata:"] = "Drawing now or in the last half hour:",
        ["crtao do {0}"] = "drew until {0}",
        ["Spisak daje usluga (potpuni nadzor); bez nje Takt ne broji kadrove."] =
            "The list comes from the service (full monitoring); without it Takt does not count frames.",
        ["Nijedan program nije crtao u poslednjih pola sata."] = "No program has drawn in the last half hour.",
        ["Ovo je igra"] = "This is a game",
        ["Uvek igra (i u prozoru):"] = "Always a game (in a window too):",
        ["Nikad igra:"] = "Never a game:",
        ["Skini sa spiska (važi opšte pravilo: igra je ono što je preko celog ekrana)"] =
            "Remove from the list (the usual rule applies: a game is what covers the whole screen)",
        ["igra sada"] = "the game now",
        ["uvek igra"] = "always a game",
        ["nije igra"] = "not a game",
        ["svakodnevni program"] = "everyday program",
        ["igra samo preko celog ekrana"] = "a game only in full screen",
        ["Na početku igre u pozadini: {0}"] = "In the background when the game started: {0}",
        ["Najviše zastoja oko {0} ({1} u minuti)"] = "Most stutters around {0} ({1} in a minute)",
        ["VRAM pun"] = "VRAM full",
        ["U pozadini: {0}"] = "In the background: {0}",
        ["Kriva se snima od verzije 0.51; ova sesija je starija."] = "The curve is recorded since version 0.51; this session is older.",
        ["grafička °C"] = "graphics °C",
        ["zastoji"] = "stutters",
        ["igra nije bila na ekranu"] = "the game was not on screen",
        ["grafička {0} °C"] = "graphics {0} °C",
        ["procesor {0} °C"] = "processor {0} °C",
        ["bez zastoja"] = "no stutters",
        ["zastoji: {0}"] = "stutters: {0}",
        ["Po igrama"] = "By game",
        ["Po nedeljama"] = "By week",
        ["ova nedelja"] = "this week",
        ["{0} igra"] = "{0} game",
        ["{0} igre"] = "{0} games",
        ["{0} igara"] = "{0} games",
        ["{0} · prosek {1} FPS"] = "{0} · average {1} FPS",
        ["Igrano ukupno {0} u {1}, {2}"] = "Played {0} in all in {1}, {2}",
        ["Koliko i prethodne nedelje ({0})"] = "As much as the week before ({0})",
        ["{0} više nego prethodne nedelje ({1})"] = "{0} more than the week before ({1})",
        ["{0} manje nego prethodne nedelje ({1})"] = "{0} less than the week before ({1})",
        ["Najduža sesija: {0}, {1} ({2})"] = "Longest session: {0}, {1} ({2})",
        ["Zastoja ukupno {0}; najviše ih ima {1} ({2} na sat)"] = "{0} stutters in all; most in {1} ({2} an hour)",
        ["Najteža za računar: {0} (prosečno {1} W, grafička do {2} °C)"] = "Hardest on the computer: {0} (average {1} W, graphics up to {2} °C)",
        ["Najviše greje grafičku: {0} (do {1} °C)"] = "Heats the graphics card most: {0} (up to {1} °C)",
        ["jednog dana"] = "on one day",
        ["{0} dana"] = "on {0} days",
        ["IGRE TE NEDELJE"] = "GAMES THAT WEEK",
        ["Pod mišem su vrednosti tog trenutka. Klik na red tabele ispod bira drugu sesiju."] = "Under the mouse are the values of that moment. A click on a row of the table below picks another session.",
        ["kroz vreme"] = "over time",
        ["Programi koji su na početku igre držali memoriju grafičke karte ili procesor. Zatvori ih pre igre i igra dobija više VRAM-a."] = "Programs that held the graphics card's memory or the processor when the game started. Close them before playing and the game gets more VRAM.",
        ["{0} {1}, preko granice"] = "{0} {1}, over the limit",
        ["{0} skočila za {1} °C za 10 s"] = "{0} rose {1} °C in 10 s",
        ["VRAM pun ({0})"] = "VRAM full ({0})",
        ["{0} na 100 % duže od 10 s (usko grlo)"] = "{0} at 100 % for over 10 s (bottleneck)",
        ["{0} je stao"] = "{0} stopped",
        ["FPS: probni"] = "FPS: sample",
        ["Probni podaci: igra je izmišljena."] = "Sample data: the game is made up.",
        ["FPS se ne meri"] = "FPS not measured",
        ["Kadrove broji usluga (ili potpuni nadzor). Bez nje nema FPS-a, sesija ni Scene na početku igre."] = "Frames are counted by the service (or full monitoring). Without it there is no FPS, no sessions and no Scene when a game starts.",
        ["FPS: usluga ne javlja"] = "FPS: service silent",
        ["Usluga ne šalje stanje kadrova. Igre se možda neće prepoznati; ponovo pokreni Takt ili računar."] = "The service sends no frame status. Games may not be recognised; restart Takt or the computer.",
        ["FPS: merenje ne radi"] = "FPS: counting stopped",
        ["Windowsovo merenje kadrova ne radi. Usluga pokušava da ga pokrene ponovo; dok ne uspe, igre se ne prepoznaju."] = "Windows' frame counting is not running. The service is trying to start it again; until it does, games are not recognised.",
        ["FPS: kadrovi ne stižu"] = "FPS: no frames",
        ["Windows ne šalje nijedan kadar već {0} s, a nešto se crta na ekranu. Igre se ne prepoznaju dok kadrovi ne krenu."] = "Windows has sent no frame for {0} s while something is drawn on screen. Games are not recognised until frames come again.",
        ["FPS: radi"] = "FPS: working",
        ["FPS: čeka događaje"] = "FPS: waiting for events",
        ["ETW sesija radi, ali trenutno nema grafičkih događaja. To je normalno na mirnom ekranu i nije dokaz pada drajvera."] = "The ETW session is running, but there are no graphics events at the moment. This is normal on a static screen and is not evidence of a driver crash.",
        ["ETW sesija prima grafičke događaje. FPS je dostupan kada se prepoznaju kadrovi."] = "The ETW session is receiving graphics events. FPS is available when frames are recognised.",
        ["Usluga broji kadrove: igre se prepoznaju i snimaju."] = "The service counts frames: games are recognised and recorded.",
        ["Važi posle ponovnog pokretanja Takta."] = "Takes effect when Takt is started again.",
        ["Crtaj preko grafičke karte"] = "Draw through the graphics card",
        ["GPU iscrtavanje (eksperimentalno)"] = "GPU rendering (experimental)",
        ["Preporučeno: isključeno. Softversko iscrtavanje ne utiče na GPU senzore ni FPS merenje. Ako primetiš nestabilnost grafičkog drajvera, ostavi ovu opciju isključenu."] = "Recommended: off. Software rendering does not disable GPU sensors or FPS measurement. If you notice graphics driver instability, leave this option off.",
        ["Isključeno: prozor crta procesor i drži oko 130 MB memorije manje, za isti rad procesora. Važi posle ponovnog pokretanja."] = "Off: the processor draws the window, which then holds about 130 MB less memory for the same processor work. Takes effect after a restart.",
        ["Ekran {0} - glavni ({1})"] = "Display {0} - main ({1})",
        ["Ekran {0} - {1} ({2})"] = "Display {0} - {1} ({2})",
        ["desno"] = "right",
        ["levo"] = "left",
        ["gore"] = "above",
        ["dole"] = "below",
        ["preklopljen"] = "overlapping",
        ["Gde je bio poslednji put"] = "Where it was last time",
        ["Drugi ekran od prozora"] = "The other display than the window's",
        ["Isti ekran kao prozor"] = "The window's display",
        ["Važi sledeći put kad se prozor otvori."] = "Takes effect the next time the window opens.",
        ["Prozor se otvara na:"] = "The window opens on:",
        ["Scena se otvara na:"] = "The Scene opens on:",
        ["Ekran koji više nije priključen se preskače: prozor se otvara gde je bio poslednji put."] = "A display that is no longer plugged in is skipped: the window opens where it was last time.",
        ["Šta je novo →"] = "What is new →",
        ["Šta je novo"] = "What is new",
        ["Isto otvara i klik na verziju dole desno."] = "Clicking the version at the bottom right opens it too.",
        ["Zatvori (Esc)"] = "Close (Esc)",
        ["Disk igre"] = "Game drive",
        ["čita"] = "read",
        ["piše"] = "write",
        ["vek"] = "life",
        ["čita {0} · piše {1}"] = "read {0} · write {1}",
        ["Traka diskova pokazuje"] = "The drive strip shows",
        ["Za vreme igre: samo disk igre"] = "During a game: the game's drive only",

        // ---- Table captions (SenzorVm.Vrsta) ----
        ["Zdravlje i SMART"] = "Health and SMART",
        ["Prostor (particija)"] = "Space (volume)",
        ["Opterećenje i zauzeće"] = "Load and usage",
        ["Takt"] = "Clock",
        ["Ventilatori"] = "Fans",
        ["Napon"] = "Voltage",
        ["Struja"] = "Current",
        ["Količina"] = "Amount",
        ["Protok"] = "Throughput",
        ["Ostalo"] = "Other",
        ["Granice koje prijavljuje uređaj"] = "Limits reported by the device",

        // ---- Counts and labels (KanalVm, ProzorVm, IgraVm) ----
        ["{0} disk"] = "{0} drive",
        ["{0} diska"] = "{0} drives",
        ["{0} diskova"] = "{0} drives",

        ["jezgro {0}"] = "core {0}",
        ["Jezgro"] = "Core",
        ["Jezgra ({0} niti)"] = "Cores ({0} threads)",
        ["{0} senzor"] = "{0} sensor",
        ["{0} senzora"] = "{0} sensors",
        ["{0} zastoj u poslednjih 60 s"] = "{0} stall in the last 60 s",
        ["{0} zastoja u poslednjih 60 s"] = "{0} stalls in the last 60 s",

        // ---- A game session (SnimacSesije) ----
        ["Sesija: {0}"] = "Session: {0}",
        ["Čuvanje izveštaja nije uspelo. Detalji su u dnevniku."] = "The report could not be saved. See the log for details.",
        ["snima sesiju {0}"] = "recording session {0}",
        ["Trajanje: {0}, od {1}"] = "Duration: {0}, from {1}",
        ["Prosečno {0} FPS, 1% low {1} FPS"] = "Average {0} FPS, 1% low {1} FPS",
        ["Bez zastoja"] = "No stalls",
        ["Zastoji: {0}"] = "Stalls: {0}",
        ["Procesor najtopliji {0} °C u {1}"] = "CPU hottest {0} °C at {1}",
        ["Grafička najtoplija {0} °C u {1}"] = "GPU hottest {0} °C at {1}",
        ["VRAM pun (95 % i više): {0} - tada igra najčešće secka"] = "VRAM full (95 % or more): {0} - that is when games stutter most",
        ["VRAM nijednom pun"] = "VRAM never full",
        ["Najopterećenije: {0} do {1} %"] = "Busiest: {0} up to {1} %",
        [", na 100 % ukupno {0} (usko grlo)"] = ", at 100 % for {0} (bottleneck)",
        // ---- Table and scene labels ----
        ["Senzor"] = "Sensor",
        ["Sada"] = "Now",
        ["Najmanje"] = "Min",
        ["Prosek"] = "Avg",
        ["Najviše"] = "Max",
        ["Sesije"] = "Sessions",
        ["Izađi iz Scene  (Esc)"] = "Leave the Scene  (Esc)",
        ["Najduži kadar svake sekunde (ms) — zastoj je šiljak"] = "Longest frame of each second (ms) — a stall is the spike",
        ["Računar"] = "This computer",
        ["Scena  F1"] = "Scene  F1",

        // ---- Chart labels ----
        ["pre {0} s"] = "{0} s ago",
        ["pre {0} min"] = "{0} min ago",
        ["pre {0} h"] = "{0} h ago",
        ["pre {0} h {1} min"] = "{0} h {1} min ago",
        ["sada"] = "now",

        // ---- Warnings and messages (ProzorVm) ----
        ["Adresa nije otvorena. Ukucaj je u pregledač: {0}"] = "The address was not opened. Type it in a browser: {0}",
        ["Program ne može da čita senzore: "] = "The program cannot read the sensors: ",
        ["Tražim administratorska prava…"] = "Asking for administrator rights…",
        ["Pomoćnik se nije javio. Razlog je u greske.log; program nastavlja bez njega."] =
            "The helper did not answer. The reason is in greske.log; the program continues without it.",
        ["Prikazani su probni podaci, ne stvarna merenja. U podešavanjima isključi „Probni podaci“."] =
            "Sample data are shown, not real readings. Turn off \"Sample data\" in the settings.",
        [" Uključi potpuni nadzor ili probne podatke u podešavanjima."] =
            " Turn on full monitoring or sample data in the settings.",
        ["Nedostaje PawnIO drajver, pa nema temperature procesora, potrošnje, napona ni ventilatora. "] =
            "The PawnIO driver is missing, so there is no CPU temperature, power, voltage or fans. ",
        [" i pokreni Takt ponovo."] = " and start Takt again.",
        [" i uključi potpuni nadzor."] = " and turn on full monitoring.",
        ["Temperatura procesora, potrošnja, ventilatori i diskovi traže potpuni nadzor (administrator)."] =
            "CPU temperature, power, fans and drives need full monitoring (administrator).",
        ["Istorija je obrisana. Usluga briše i svoju u roku od pola minuta."] =
            "The history is deleted. The service deletes its own within half a minute.",

        // ---- Settings messages ----
        ["Windows nije prihvatio upis; pokušaj ponovo ili proveri zaštitu."] =
            "Windows did not accept the change; try again or check the protection settings.",
        ["Takt će se pokretati sa Windowsom, u traci."] = "Takt will start with Windows, in the tray.",
        ["Takt se više ne pokreće sa Windowsom."] = "Takt no longer starts with Windows.",
        ["Preko njega se čitaju temperatura procesora, potrošnja, napon, ventilatori i SMART diskova."] =
            "It is what reads the CPU temperature, power, voltage, fans and drive SMART.",
        ["Bez njega se, i kao administrator, vide samo opterećenje, grafička karta i ono što Windows sam daje. "] =
            "Without it, even as administrator, only the load, the graphics card and what Windows gives by itself are visible. ",
        ["Preuzmi ga sa pawnio.eu i pokreni Takt ponovo; program ga ne donosi sa sobom jer nije naš da se deli."] =
            "Download it from pawnio.eu and start Takt again; the program does not carry it, as it is not ours to share.",
        ["Brišu se sva sačuvana merenja iz baze, i to ne može da se vrati. Klikni još jednom za potvrdu."] =
            "Every saved reading is deleted from the database, and that cannot be undone. Click once more to confirm.",
        ["Sačuvano. Sve važi odmah osim probnih podataka — oni traže ponovno pokretanje programa. Usluga, ako je instalirana, svoje izmene prihvati u roku od pola minuta."] =
            "Saved. Everything applies at once except sample data - they need the program restarted. The service, if installed, takes its own changes within half a minute.",
        ["Instaliran"] = "Installed",
        ["Nije instaliran"] = "Not installed",

        // ---- Hidden sensors (EkranVm) ----
        ["Još {0} senzor bez vrednosti"] = "{0} sensor without a value",
        ["Još {0} senzora bez vrednosti"] = "{0} sensors without a value",

        // ---- The helper's answers (Pomocnik) ----
        ["Pomoćnik ne može da se pokrene: putanja programa nije poznata."] =
            "The helper cannot start: the program path is unknown.",
        ["Pomoćnik se pokreće. Ako Windows pita za dozvolu, pritisni „Da“."] =
            "The helper is starting. If Windows asks for permission, press \"Yes\".",
        ["Pokretanje je otkazano — program ostaje na čitanju bez administratora."] =
            "The start was cancelled - the program stays on reading without administrator.",
        ["Pomoćnik nije pokrenut: "] = "The helper was not started: ",

        // ---- Limits a part reports about itself (Granice) ----
        ["Granica upozorenja"] = "Warning limit",
        ["Kritična granica"] = "Critical limit",
        ["Granica rezervnih blokova"] = "Spare blocks limit",

        // ---- Disk verdicts (Zdravlje) ----
        ["Zdrav"] = "Healthy",
        ["Kvar"] = "Failing",
        ["SMART se čita kao administrator (usluga ili pomoćnik)."] = "SMART is read as administrator (service or helper).",
        ["Kvar: sektori čekaju popravku"] = "Failing: sectors waiting for repair",
        ["{0} sektora se više ne čita ispravno i čeka zamenu - sačuvaj važne fajlove odmah."] =
            "{0} sectors can no longer be read and are waiting to be replaced - save important files now.",
        ["{0} neispravnih sektora - podaci su već izgubljeni na tim mestima; menjaj disk."] =
            "{0} bad sectors - data is already lost there; replace the drive.",
        ["Kvar: greške u podacima"] = "Failing: data errors",
        ["{0} grešaka u integritetu podataka (NVMe). Sačuvaj važno i planiraj zamenu."] =
            "{0} data integrity errors (NVMe). Save what matters and plan a replacement.",
        ["Kvar: drajv prijavljuje kritično stanje"] = "Failing: the drive reports a critical state",
        ["NVMe kritično upozorenje (maska {0}) - proveri Samsung Magician / proizvođački alat."] =
            "NVMe critical warning (mask {0}) - check Samsung Magician or the vendor's tool.",
        ["Kvar: životni vek potrošen"] = "Failing: lifetime used up",
        ["Ostalo je {0} % upisanih podataka predviđenih za ovaj disk - zameni ga."] =
            "{0} % of the writes this drive was made for are left - replace it.",
        ["Kvar: pregrijan"] = "Failing: overheated",
        ["{0} °C je na kritičnoj granici ({1} °C)."] = "{0} °C is at the critical limit ({1} °C).",
        ["Upozorenje: preraspoređeni sektori"] = "Warning: reallocated sectors",
        ["Upozorenje: greške u prenosu"] = "Warning: transfer errors",
        ["{0} CRC grešaka - obično loš SATA kabl ili konektor, ne sam disk."] =
            "{0} CRC errors - usually a bad SATA cable or connector, not the drive itself.",

        // ---- Sessions screen ----
        ["Sesije igara"] = "Game sessions",
        ["Takt sam snima svaku igru duže od minuta (kad usluga meri kadrove) i posle nje pravi izveštaj."] =
            "Takt records every game longer than a minute by itself (when the service counts frames) and writes a report afterwards.",
        ["Još nema nijedne sesije. Pokreni igru: posle deset sekundi Takt počinje da snima, a kad je ugasiš, izveštaj se pojavi ovde."] =
            "No sessions yet. Start a game: after ten seconds Takt begins recording, and when you close it the report appears here.",
        ["Nije igra"] = "Not a game",
        ["Ovaj program nije igra: Takt ga više neće snimati niti zbog njega paliti Scenu."] =
            "This program is not a game: Takt will no longer record it or open the Scene for it.",
        ["„{0}“ više neće biti igra: Takt ga neće snimati niti zbog njega paliti Scenu.\n\nDa li da njegove sačuvane sesije ({1}) prebacim u Korpu za otpatke?"] =
            "“{0}” will no longer count as a game: Takt will not record it or open the Scene for it.\n\nMove its saved sessions ({1}) to the Recycle Bin?",

        // ---- Tool tips (the console and the header) ----
        ["Solo: ovaj kanal desno"] = "Solo: this channel on the right",
        ["Utišaj: skupi kanal (pamti se)"] = "Mute: fold this channel (remembered)",
        ["Vrati kanal"] = "Restore the channel",
        ["Ritam čitanja senzora; menja se u podešavanjima"] = "Sensor reading rate; changed in the settings",
        ["Pokreće pomoćnika kao administratora (Windows pita za dozvolu). Prozor ostaje običan korisnik."] =
            "Starts the helper as administrator (Windows asks for permission). The window stays a standard user.",
        ["Izveštaji o odigranim sesijama: trajanje, FPS, zastoji, temperature"] =
            "Reports of played sessions: duration, FPS, stalls, temperatures",
        ["Veliki pult preko celog ekrana, za drugi monitor dok igraš (F1 ili F11, Esc izlazi)"] =
            "A large console across the whole screen, for a second monitor while you play (Esc leaves)",        ["Kvar: neispravni sektori"] = "Failing: bad sectors",
        ["Upozorenje: životni vek se troši"] = "Warning: lifetime running out",
        ["Upozorenje: disk je istrošen"] = "Warning: the drive is worn",
        ["Upozorenje: malo rezervnih blokova"] = "Warning: few spare blocks",
        ["Upozorenje: topao disk"] = "Warning: the drive runs hot",
        ["Nema podataka o zdravlju"] = "No health data",
        ["{0} sektora je disk zamenio rezervnim. Nije kvar, ali prati da broj ne raste."] =
            "{0} sectors were replaced by spares. Not a failure, but watch that the number does not grow.",
        ["Ostalo je {0} % - vreme je da se pravi rezervna kopija i gleda novi disk."] =
            "{0} % is left - time for a backup and a look at a new drive.",
        ["Istrošenost {0} % - blizu je kraju predviđenog života."] =
            "{0} % worn - close to the end of its design life.",
        ["Rezervnih blokova {0} (granica {1}) - disk počinje da troši zamenu."] =
            "{0} spare blocks (limit {1}) - the drive is starting to use them up.",
        ["{0} °C je na granici upozorenja ({1} °C)."] = "{0} °C is at the warning limit ({1} °C).",
        ["životni vek {0} %"] = "lifetime {0} %",
        ["istrošenost {0} %"] = "wear {0} %",
        ["{0} h rada"] = "{0} h on",        ["Otvori Takt"] = "Open Takt",
        ["{0}: nedostaje PawnIO drajver ({1}). Bez njega ni administrator ne vidi temperaturu, potrošnju ni napon. Klikni za objašnjenje."] =
            "{0}: the PawnIO driver is missing ({1}). Without it even an administrator sees no temperature, power or voltage. Click for the explanation.",
        ["{0}: ovaj deo ne daje senzore ni uz potpuni nadzor. Klikni za objašnjenje."] =
            "{0}: this part gives no sensors even with full monitoring. Click for the explanation.",
        ["{0}: ovaj deo traži potpuni nadzor (administrator i drajver). Klikni za objašnjenje."] =
            "{0}: this part needs full monitoring (administrator and driver). Click for the explanation.",        ["Otvori pawnio.eu"] = "Open pawnio.eu",
        ["Sačuvaj"] = "Save",
        ["Otvori folder"] = "Open folder",        ["Kriva mora imati bar dve tačke."] = "A curve needs at least two points.",
        ["Temperatura u krivoj mora biti između 0 i 120 °C."] = "The temperature in a curve must be between 0 and 120 °C.",
        ["Brzina ventilatora mora biti između 0 i 100 %."] = "The fan speed must be between 0 and 100 %.",
        ["Temperature u krivoj moraju rasti."] = "Temperatures in a curve must rise.",
        ["Brzina ventilatora ne sme da padne kad temperatura raste."] = "The fan speed must not fall as the temperature rises.",
        // 14. 12. 2026: why it stuttered, playback, CSV, labels, master, profiles, computer report, help search.
        ["Zbir računara: koliko procesor i grafička troše zajedno i koliko je topao najtopliji deo (procesor, grafička ili disk)."] = "The computer in sum: how much the processor and the graphics card draw together and how hot the hottest part is (processor, graphics card or a drive).",
        ["Pult prelazi na profil „Igranje“ dok igra traje"] = "The console takes the “Gaming” profile while a game runs",
        ["Profili „Rad“ i „Igranje“ (gore, pored dugmeta Sesije) pamte svaki svoje utišane kanale i kanal u solu. Kad se igra završi, pult se vraća na profil od pre igre."] = "The “Work” and “Gaming” profiles (at the top, next to the Sessions button) each remember their own muted channels and the channel in solo. When the game ends, the console goes back to the profile it had before.",
        ["Izveštaj o računaru →"] = "Computer report →",
        ["Jedan tekstualni fajl sa verzijom, stanjem nadzora, svim senzorima i krajem dnevnika, bez imena korisnika i računara. Pošalji ga kad nešto ne radi na tvom računaru."] = "One text file with the version, the monitoring state, every sensor and the end of the log, without the user's or the computer's name. Send it when something does not work on your computer.",
        ["izvestaj"] = "report",
        ["Tekst"] = "Text",
        ["Izveštaj o računaru"] = "Computer report",
        ["Drajver / oznaka"] = "Driver / label",
        ["▶ Pusti na pultu"] = "▶ Play on the console",
        ["Pult pokazuje ovu igru sekundu po sekundu, kao tada: merače, clip lampice i kanal Igra."] = "The console shows this game second by second, as it was: the meters, the clip lights and the Game channel.",
        ["Tabela za Excel: jedan red u sekundi, kadrovi, zastoji i svi senzori."] = "A table for Excel: one row per second, frames, stalls and every sensor.",
        ["Oznaka:"] = "Label:",
        ["Npr. „FSR uključen“ ili „novi drajver“. Enter čuva; sesije sa istom oznakom se porede sa ostalima."] = "E.g. “FSR on” or “new driver”. Enter saves; sessions with the same label are compared with the rest.",
        ["Pusti na pultu"] = "Play on the console",
        ["CSV tabela"] = "CSV table",
        ["Izvoz nije uspeo: "] = "The export failed: ",
        ["Izvezi CSV"] = "Export CSV",
        ["Profil pulta: svaki pamti svoje utišane kanale (M) i kanal u solu (S)."] = "Console profile: each remembers its own muted channels (M) and the channel in solo (S).",
        ["Nazad na uživo"] = "Back to live",
        ["Pult ponovo pokazuje trenutna merenja (i Esc)."] = "The console shows the current readings again (Esc too).",
        ["Pusti / zaustavi (razmak)"] = "Play / pause (space)",
        ["Traži po celoj pomoći (Ctrl+F). Kvačice ne smetaju: „secka“ nalazi „seckalo“."] = "Searches the whole help (Ctrl+F). Accents do not matter: “secka” finds “seckalo”.",
        ["Pretraži pomoć…"] = "Search the help…",
        ["Ništa nije nađeno. Probaj jednu reč, npr. „VRAM“, „disk“ ili „Scena“."] = "Nothing found. Try a single word, e.g. “VRAM”, “drive” or “Scene”.",
        ["{0} od {1} zastoja bilo je dok je VRAM bio pun (95 % i više): igri ponestaje memorije grafičke. Pomaže niži kvalitet tekstura ili niža rezolucija."] = "{0} of {1} stalls came while VRAM was full (95 % or more): the game runs out of graphics memory. Lower texture quality or a lower resolution helps.",
        ["{0} od {1} zastoja bilo je dok je igra čitala sa svog diska (učitavanje sveta ili nivoa). Igri na bržem disku (NVMe) to manje smeta."] = "{0} of {1} stalls came while the game was reading from its drive (loading the world or a level). A game on a faster drive (NVMe) minds it less.",
        ["{0} od {1} zastoja bilo je dok je jedno jezgro procesora bilo na 100 %: procesor tada nije stizao. Pomaže manje gužve, senki i daljine pogleda ili ograničenje kadrova."] = "{0} of {1} stalls came while one processor core was at 100 %: the processor could not keep up. Fewer crowds, shadows and view distance, or a frame limit, help.",
        ["{0} od {1} zastoja bilo je dok je radna memorija bila skoro puna (90 % i više): Windows je tada prebacivao na disk. Zatvori programe u pozadini."] = "{0} of {1} stalls came while memory was nearly full (90 % or more): Windows was moving things to disk. Close the programs in the background.",
        ["{0} od {1} zastoja bilo je dok je procesor ili grafička bila na granici toplote: deo tada sam usporava. Proveri hlađenje i prašinu."] = "{0} of {1} stalls came while the processor or the graphics card was at its heat limit: the part then slows itself down. Check the cooling and the dust.",
        ["Procesor + grafička"] = "Processor + graphics",
        ["Ukupna potrošnja"] = "Total power",
        ["Ceo računar"] = "Whole computer",
        ["Najtopliji deo"] = "Hottest part",
        ["izveštaj o računaru"] = "computer report",
        ["Jezik"] = "Language",
        ["Izvor"] = "Source",
        ["senzora"] = "sensors",
        ["Stanje"] = "State",
        ["da"] = "yes",
        ["ne"] = "no",
        ["SENZORI"] = "SENSORS",
        ["grupa | uređaj | ime | sada | najmanje | najviše | ključ"] = "group | device | name | now | lowest | highest | key",
        ["PULT"] = "CONSOLE",
        ["prazan"] = "empty",
        ["DNEVNIK (poslednjih 80 redova)"] = "LOG (last 80 lines)",
        ["Dok se igra snima, reprodukcija čeka da se igra završi."] = "While a game is being recorded, playback waits for it to end.",
        ["Za ovu sesiju nema snimka sekundu po sekundu."] = "This session has no second-by-second recording.",
        ["Snimak sesije ne može da se pročita. Detalji su u dnevniku."] = "The session recording cannot be read. The details are in the log.",
        ["FSR uključen"] = "FSR on",
        ["Rad"] = "Work",
        ["Igranje"] = "Gaming",
        ["Reprodukcija: {0}, {1}"] = "Playback: {0}, {1}",
        ["Sa oznakom „{0}“ ({1}): prosečno {2} FPS, 1% low {3}. Ostale ({4}): {5} FPS, 1% low {6}."] = "With the label “{0}” ({1}): {2} FPS on average, 1% low {3}. The rest ({4}): {5} FPS, 1% low {6}.",
        ["ZAŠTO JE SECKALO"] = "WHY IT STUTTERED",
        ["ŠTA JE DRŽALO KADROVE"] = "WHAT HELD THE FRAMES",
        ["Zastoji se ne poklapaju ni sa punim VRAM-om, ni sa diskom, ni sa procesorom, ni sa toplotom: najčešće je to sama igra (prevođenje shadera, učitavanje) ili drajver. Ako seče uvek na istom mestu, to je igra."] = "The stalls match neither full VRAM, nor the drive, nor the processor, nor heat: most often it is the game itself (shader compilation, loading) or the driver. If it always hitches at the same spot, it is the game.",
        ["Grafička je radila skoro punom snagom (prosečno {0} %): kadrove je ograničavala grafička, kako i treba."] = "The graphics card worked at nearly full power ({0} % on average): the graphics card limited the frames, as it should.",
        ["Grafička je radila prosečno {0} %, a jedno jezgro je {1} % vremena bilo na 100 %: kadrove je ograničavao procesor."] = "The graphics card worked at {0} % on average, and one core was at 100 % for {1} % of the time: the processor limited the frames.",
        ["Ni grafička (prosečno {0} %) ni procesor nisu bili do kraja opterećeni: kadrove verovatno drži ograničenje (V-Sync ili limit u igri)."] = "Neither the graphics card ({0} % on average) nor the processor was fully loaded: a limit probably holds the frames (V-Sync or a cap in the game).",
        ["Vreme"] = "Time",
        ["Sekunda"] = "Second",
        ["Zastoji"] = "Stalls",
        ["Najduži kadar (ms)"] = "Longest frame (ms)",
        ["Procesor najtopliji {0} °C u {1}"] = "Processor hottest {0} °C at {1}",
        ["Grafička najtoplija {0} °C u {1}"] = "Graphics card hottest {0} °C at {1}",
        ["Najopterećenije: {0} do {1} %"] = "Busiest: {0} up to {1} %",
        [", na 100 % ukupno {0} (usko grlo)"] = ", at 100 % for {0} in all (bottleneck)",
    };
}
