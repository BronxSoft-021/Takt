namespace Takt;

/// <summary>
/// The text of "Pomoć" (help): what each part of the program does and why. Every line is "srpski | english", as
/// in Netmetar, so the two languages cannot drift apart (a test checks both halves). When the program changes,
/// change this text too: it must describe what the program really does. **bold** is drawn bold (Prikaz/Bogat).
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
            "Takt pokazuje kako se računar drži dok igraš: procesor, grafička karta, memorija, diskovi i hlađenje, FPS igre i izveštaj posle svake igre. | Takt shows how the computer holds up while you play: the processor, graphics card, memory, drives and cooling, the game's FPS and a report after every game.",
            "Najbolje radi na **drugom ekranu**: igra je na jednom, Takt na drugom, i gleda se krajičkom oka. | It works best on a **second display**: the game on one, Takt on the other, read out of the corner of your eye.",
            "Ništa ne šalje na internet i ništa ne ubacuje u igru. Ako hardver ne da neku vrednost, piše „—“, nikad izmišljen broj. | It sends nothing to the internet and injects nothing into the game. When the hardware gives no value, it shows “—”, never a made-up number.",
        ]),
        new("PULT | THE CONSOLE",
        [
            "Svaki deo računara je **kanal**, kao na mikseti: CPU, GPU (svaka grafička karta), RAM, Diskovi i Ventilatori. Svaki kanal ima jedan ili dva VU merača (npr. opterećenje i temperatura). | Each part of the computer is a **channel**, as on a mixing console: CPU, GPU (each graphics card), RAM, Drives and Fans. Each channel has one or two VU meters (e.g. load and temperature).",
            "Merač je narandžast i zelen dok je sve u redu, žut i crven tek iznad granice dela. Vrh merača drži najvišu vrednost dve sekunde, pa polako pada. | A meter is orange and green while all is well, yellow and red only above the part's limit. The peak holds the highest value for two seconds and then falls slowly.",
            "Klik na kanal ili **S** (solo) otvara kanal desno: velika vrednost, grafikon i tabela svih senzora tog dela sa najmanjom, prosečnom i najvećom vrednošću. **M** (utišaj) skupi kanal u usku traku. | A click on a channel or **S** (solo) opens it on the right: a large value, a chart and a table of all the part's sensors with their minimum, average and maximum. **M** (mute) folds the channel into a narrow strip.",
            "Grafikon pokazuje poslednja 2 minuta (Uživo), a uz uključenu istoriju i 1 h, dan i 7 dana. Pod mišem piše vrednost tog trenutka. | The chart shows the last 2 minutes (Live), and with history turned on also 1 h, a day and 7 days. Under the mouse it shows the value at that moment.",
            "Kanal Diskovi ima po jedan merač za svaki disk. **Desni klik** na njega bira šta se meri: temperatura, brzina čitanja, brzina upisa, životni vek ili zauzeće. Dok igra radi, kanal pokazuje samo disk sa kog je igra pokrenuta. | The Drives channel has one meter per drive. A **right click** on it picks what is measured: temperature, read rate, write rate, lifetime or usage. While a game runs, it shows only the drive the game was started from.",
            "Bled kanal nema senzore bez potpunog nadzora; u njegovom solo panelu piše šta treba (vidi „Potpuni nadzor“). | A faded channel has no sensors without full monitoring; its solo panel says what is needed (see “Full monitoring”).",
        ]),
        new("CLIP LAMPICE | CLIP LIGHTS",
        [
            "Crvena lampica iznad kanala zasvetli kad nešto pređe granicu: temperatura dela, pun VRAM, jezgro procesora na 100 % ili ventilator koji je stao. | A red light over a channel comes on when something crosses a limit: the part's temperature, full VRAM, a processor core at 100 % or a fan that stopped.",
            "Lampica **ostaje upaljena** i kad se stanje smiri, da ne propustiš ono što se desilo dok si igrao. Klik na nju kaže kada i koliko, i gasi je. | The light **stays on** after things calm down, so you do not miss what happened while you played. A click on it says when and how much, and turns it off.",
        ]),
        new("SCENA | THE SCENE",
        [
            "**Scena** je veliki pult preko celog ekrana, za drugi monitor dok igraš: gore igra sa velikim FPS-om, 1% low i najdužim kadrom svake sekunde, ispod kanali sa krupnim brojevima. | The **Scene** is a large console over the whole screen, for the second display while you play: the game at the top with large FPS, 1% low and the longest frame of each second, the channels below with large numbers.",
            "Otvara se dugmetom „Scena“, tasterom **F1** ili **F11**; **Esc** izlazi, a klik na kanal izlazi sa tim kanalom u solo. | It opens with the “Scene” button, **F1** or **F11**; **Esc** leaves it, and a click on a channel leaves it with that channel in solo.",
            "Uz „Prelazi u Scenu kad igra počne“ (Podešavanja, Igre) Scena se pali sama kad igra počne i gasi 15 s posle nje. Na kom ekranu se otvara bira se u „Prozor i traka“ (vidi se uz dva ekrana ili više). | With “Open the Scene when a game starts” (Settings, Games) the Scene comes on by itself when a game starts and goes off 15 s after it. The display it opens on is chosen under “Window and tray” (shown with two displays or more).",
        ]),
        new("FPS I IGRE | FPS AND GAMES",
        [
            "Kadrove broji **usluga** iz Windowsovih događaja (ETW), kao PresentMon. Ništa se ne ubacuje u igru, pa nema sukoba sa zaštitom igara. | Frames are counted by the **service** from Windows' own events (ETW), as PresentMon does. Nothing is injected into the game, so there is no conflict with game protection.",
            "**1% low** je prosek najsporijih kadrova i bolje od proseka pokazuje zastoje. **Zastoj** je kadar duži od 50 ms i duži od 2,5 puta običnog kadra. | **1% low** is the average of the slowest frames and shows stutter better than the average does. A **stall** is a frame longer than 50 ms and 2.5 times longer than a usual frame.",
            "Igra je program u prvom planu koji crta bar 5 FPS **preko celog ekrana** i nije svakodnevni program (pregledač, plejer, Viber…). Igru u prozoru (WinUAE, StarCraft…) označi u Podešavanjima, Igre, sa „Ovo je igra“, a program koji nije igra sa „Nije igra“. | A game is a program in front that draws at least 5 FPS **over the whole screen** and is not an everyday program (browser, player, Viber…). Mark a game that runs in a window (WinUAE, StarCraft…) with “This is a game” under Settings, Games, and a program that is not a game with “Not a game”.",
            "Dole desno **„FPS: radi“** kaže da kadrovi stižu. Crveno („merenje ne radi“, „kadrovi ne stižu“) znači da nešto ne valja; pod mišem piše šta. | At the bottom right **“FPS: working”** says that frames arrive. Red (“counting stopped”, “no frames”) means something is wrong; the mouse shows what.",
        ]),
        new("SESIJE | SESSIONS",
        [
            "Svaka igra duža od minuta dobija **izveštaj**: trajanje, prosečan FPS, 1% low, zastoji, najviše temperature, pun VRAM, najopterećenije jezgro, struja i drajver grafičke karte. Posle igre se javi balon iz trake. | Every game longer than a minute gets a **report**: length, average FPS, 1% low, stalls, top temperatures, full VRAM, the busiest core, power and the graphics driver. A balloon from the tray appears after the game.",
            "Dugme „Sesije“ pokazuje izveštaje **po igri** (sa krivom cele sesije i poređenjem sa ostalim sesijama iste igre) i **po nedeljama**. | The “Sessions” button shows the reports **by game** (with a curve of the whole session and a comparison with the other sessions of the same game) and **by week**.",
            "**Šta je u pozadini**: na početku igre Takt kaže koji drugi programi drže memoriju grafičke karte ili procesor. Na kartici od 8 GB i to se oseti kao zastoj. | **What is in the background**: when a game starts, Takt says which other programs hold the graphics card's memory or the processor. On an 8 GB card even that is felt as stutter.",
            "Struja se računa samo za procesor i grafičku kartu, po ceni iz Podešavanja, Igre. | Power is counted for the processor and the graphics card only, at the price set under Settings, Games.",
        ]),
        new("PRIKAZ NA ZAHTEV | ON-DEMAND DISPLAY",
        [
            "**Ctrl+Shift+F10** na pet sekundi pokaže FPS, 1% low, temperaturu grafike i zauzeće VRAM-a na vrhu aktivnog ekrana, i preko igre. Panel propušta klikove do igre. | **Ctrl+Shift+F10** shows FPS, 1% low, GPU temperature and VRAM usage for five seconds at the top of the active display, over the game too. The panel passes clicks through to the game.",
            "Isto otvara dugme „Prikaz na zahtev“ i meni pored sata. Vidi se preko igara u prozoru bez ivica (borderless); preko igre u pravom punom ekranu Windows ga ne pušta. | The “On-demand display” button and the tray menu open the same. It shows over games in a borderless window; over a game in exclusive full screen Windows does not let it through.",
        ]),
        new("POTPUNI NADZOR | FULL MONITORING",
        [
            "Za sve senzore trebaju dve stvari: **usluga** i **drajver PawnIO**. Tačka u zaglavlju je zelena kad ima sve, žuta kad je nadzor ograničen. | All sensors need two things: the **service** and the **PawnIO driver**. The dot in the header is green when everything is there, yellow when monitoring is limited.",
            "**Usluga** (BronxSoft Takt, Windows servis) čita senzore koji traže administratora i broji kadrove, i kad je prozor zatvoren. Instalira se jednom, sa instalacijom; prozor zato nikad ne traži administratorska prava. Bez usluge dugme „Uključi potpuni nadzor“ podiže pomoćnika dok je prozor otvoren. | The **service** (BronxSoft Takt, a Windows service) reads the sensors that need an administrator and counts frames, even when the window is closed. It is installed once, with the setup; that is why the window never asks for administrator rights. Without the service, “Enable full monitoring” starts a helper while the window is open.",
            "**PawnIO** je besplatan drajver sa pawnio.eu (treba 2.1.0 ili noviji). Bez njega nema temperature procesora, potrošnje, napona, ventilatora ni SMART-a diskova, ni uz administratora. Takt ga ne instalira sam; Podešavanja, Drajver, kažu da li je tu i koja je verzija. | **PawnIO** is a free driver from pawnio.eu (2.1.0 or newer). Without it there is no processor temperature, power, voltage, fans or drive SMART, not even as an administrator. Takt does not install it by itself; Settings, Driver, say whether it is there and which version.",
        ]),
        new("TRAKA PORED SATA | THE TRAY",
        [
            "**X** ne gasi Takt nego ga skloni u traku pored sata, da sesije i lampice rade i dalje. Takt se gasi samo sa „Izlaz“ iz menija ikonice. | **X** does not quit Takt but puts it in the tray next to the clock, so sessions and lights keep working. Takt quits only with “Quit” from the icon's menu.",
            "Dvoklik na ikonicu otvara prozor. Uz „Pokreni sa Windowsom“ Takt se diže u traci, bez prozora i bez ikakvog pitanja. | A double click on the icon opens the window. With “Start with Windows” Takt starts in the tray, without a window and without any question.",
            "Takt pamti mesto, veličinu i ekran prozora. U Podešavanjima, Prozor i traka, može da se izabere da se uvek otvara na glavnom ili na određenom ekranu. | Takt remembers the window's place, size and display. Under Settings, Window and tray, it can be set to always open on the main display or on a chosen one.",
        ]),
        new("TASTERI | KEYS",
        [
            "**F1** ili **F11**: Scena uključena ili isključena. **Esc**: izlaz iz Scene, zatvaranje pomoći ili „Šta je novo“. | **F1** or **F11**: the Scene on or off. **Esc**: leave the Scene, close the help or “What is new”.",
            "**Ctrl+Shift+F10**: prikaz na zahtev, iz bilo kog programa. Točkić miša pomera pult kad kanali ne staju. | **Ctrl+Shift+F10**: the on-demand display, from any program. The mouse wheel scrolls the console when the channels do not fit.",
        ]),
        new("PODACI | DATA",
        [
            "Podešavanja, izveštaji sesija i dnevnik grešaka (greske.log) su u %APPDATA%\\BronxSoft Takt; dugme „Otvori folder“ u Podešavanjima ih otvara. Istorija koju piše usluga je u C:\\ProgramData\\BronxSoft Takt. | Settings, session reports and the error log (greske.log) are in %APPDATA%\\BronxSoft Takt; the “Open folder” button in Settings opens it. The history written by the service is in C:\\ProgramData\\BronxSoft Takt.",
            "Istorija čuva jedan red u minuti, 1 do 90 dana (podrazumevano 7), a starije se briše samo. „Obriši istoriju“ pita još jednom pre brisanja. | History keeps one row per minute, 1 to 90 days (7 by default), and older rows are deleted by themselves. “Delete history” asks once more before deleting.",
            "Nova verzija se instalira preko stare; istorija, sesije i podešavanja ostaju. Ako nešto ne radi kako treba, greske.log kaže zašto. | A new version installs over the old one; history, sessions and settings stay. If something does not work as it should, greske.log says why.",
        ]),
    ];
}
