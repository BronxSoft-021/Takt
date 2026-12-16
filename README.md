# BronxSoft Takt

**A hardware monitor for gamers, for Windows.** Takt sits on your second display while you play and shows how the
computer is holding up: the processor, graphics card, memory, drives and cooling as channels on a mixing console,
the game's FPS with frametime and 1% low, and after every game a report that says **why it stuttered**. No
internet, no account, no ads.

[**Download the latest version**](https://github.com/BronxSoft-021/Takt/releases/latest) · Windows 10 (2004+) or
11, 64-bit · English and Serbian · MIT licence

*[Srpski je ispod.](#srpski)*

![The console](docs/slike/en/Console.png)

## What it does

### While you play
- **The console**: every part of the computer is a channel with VU meters - CPU (with a row of cores), GPU, RAM,
  drives, fans and a **MASTER** channel with the total power of the processor and graphics card and the hottest
  part. A click opens the channel's solo panel with a chart (live, 1 hour, a day or 7 days from the history) and
  every sensor with its minimum, average and maximum.
- **Console profiles**: "Work" and "Gaming", like scenes on a mixing desk - each remembers its own muted channels
  and solo. The console can switch to "Gaming" by itself while a game runs.
- **The Scene**: a large console over the whole second display, with big FPS, 1% low and the longest frame of
  every second. It can come on by itself when a game starts (F1 or F11 by hand, Esc to leave).
- **FPS without touching the game**: frames are counted from Windows' own events (ETW), as PresentMon does.
  Nothing is injected into the game, so there is nothing for anti-cheat to object to.
- **Clip lights**: a red light over a channel stays on until you click it, when something crossed a limit while
  you played - temperature, full VRAM, a core at 100 %, a fan that stopped.
- **On-demand display**: **Ctrl+Shift+F10** shows FPS, 1% low, GPU temperature and VRAM for five seconds at the
  top of the active display, over a borderless game too.

### After the game
- **Why it stuttered**: for every stall Takt remembers what the computer was doing at that moment - VRAM full, the
  game reading from its drive, a core at 100 %, memory nearly full, a part at its heat limit - and the report
  names the cause only when the stalls clearly lean on it ("87 of 107 stalls came while VRAM was full"), with
  advice on what helps. It also says what held the frames: the graphics card, one processor core or a frame limit.
- **Game sessions**: every game longer than a minute gets a report - length, average FPS, 1% low, stalls, top
  temperatures, full VRAM, the busiest core, what was in the background, power in kWh and the graphics driver,
  with a curve of the whole session, a comparison with the other sessions of the same game and a weekly overview.
- **Play it back on the console**: every session is also recorded second by second. "▶ Play on the console" moves
  the meters, clip lights and the Game channel exactly as they moved then, at 1×, 10× or 60×, with a slider.
- **Export CSV**: the session as a table for Excel, one row per second with frames, stalls and every sensor.
- **Session labels**: tag a session "FSR on" or "new driver", and Takt compares the labelled sessions with the rest.

### Around it
- **Background service**: a Windows service reads the sensors that need administrator rights and counts frames,
  so the window itself never asks for them. History is kept in SQLite (7 days by default).
- **Two or more displays**: choose where the window and the Scene open; Takt remembers the display.
- **Help with search**: the **?** button opens a detailed help (first steps, every screen, questions, terms) with
  a search field that ignores accents.
- **Computer report**: one text file with every sensor and the monitoring state, without your user or computer
  name, for reporting how Takt runs on your hardware.

| Why it stuttered | Playback on the console |
|---|---|
| ![Why it stuttered](docs/slike/en/Stutter.png) | ![Playback](docs/slike/en/Playback.png) |
| **The Scene** | **Game sessions** |
| ![The Scene](docs/slike/en/Scene.png) | ![Game sessions](docs/slike/en/Sessions.png) |
| **MASTER channel** | **Drives** |
| ![MASTER](docs/slike/en/Master.png) | ![Drives](docs/slike/en/Drives.png) |
| **By week** | **Help with search** |
| ![By week](docs/slike/en/Weeks.png) | ![Help](docs/slike/en/HelpSearch.png) |

The pictures show sample data (`Takt.exe --snimak <folder> --jezik en`).

## Install

1. Download `BronxSoft-Takt-Setup-<version>.exe` from
   [Releases](https://github.com/BronxSoft-021/Takt/releases/latest) and run it. It carries .NET with it, so
   nothing else has to be installed. The Setup asks for a language first.
2. Keep **"Background monitoring (service)"** ticked: without the service there is no CPU temperature, no fans,
   no SMART and no FPS.
3. For the CPU temperature, power and fans you need the free **PawnIO** driver (https://pawnio.eu, 2.1.0 or
   newer). When it is missing, the Setup offers **"Install PawnIO (recommended)"**: it downloads the official
   installer from its author's GitHub, checks its SHA-256 and installs it. Takt runs without it, with fewer
   sensors, and Settings show whether it is there and which version.
4. The language of the program is chosen in Settings, Language (takes effect after a restart).

The program is not code-signed, so Windows SmartScreen may ask once ("More info" → "Run anyway"). A new version
installs over the old one; history, sessions and settings stay.

## Try it on your hardware

Takt has been tested mainly on one computer (Ryzen 5 5600, Radeon RX 6600, ASUS B550). Intel processors, NVIDIA
cards and laptops have not been tried yet. If you run it on one of those - or anything looks wrong - open
Settings, About, **"Computer report →"**, read the text file it saves, and attach it to a
[hardware report](https://github.com/BronxSoft-021/Takt/issues/new?template=hardware-report.yml). The file has
the sensor list and the end of the log; your user name and computer name are replaced with `<…>`.

## Data and privacy

- `%APPDATA%\BronxSoft Takt\`: settings, game sessions (JSON), their second-by-second recordings (`*.snimak.gz`,
  the newest 40 are kept), the window's history, the error log.
- `C:\ProgramData\BronxSoft Takt\`: the history written by the service.

Takt sends nothing to the internet. (The Setup goes online only to download PawnIO, if you leave that ticked.) When the hardware gives no value it shows "—", never a made-up number.

## Version numbers

The version is **1.F.Y.Z**: F is the phase, Y counts every new thing since the start, Z every polish and fix.
From 1.1.71.141 the release date is shown separately in "What is new" (click the version at the bottom right).
Older releases keep their originally published date suffixes.

## Building from source

C# / .NET 10, WPF.

```
dotnet build Takt.csproj
dotnet run --project Testovi\Testovi.csproj
```

`Napravi instalaciju.bat` builds the Setup (needs Inno Setup). `Takt.exe --probno` shows sample data without real
hardware, `Takt.exe --snimak <folder> [--jezik en|sr]` saves every screen as PNG, and `Testovi --popis` lists
what the real hardware gives (as an administrator for the full list).

## Licence

The program's own code is under the MIT licence (`LICENSE`). Sensors are read through LibreHardwareMonitor
(MPL 2.0), frames through Microsoft TraceEvent (MIT). Every part used and its licence is in `Licence.txt`.

---

<a id="srpski"></a>

# BronxSoft Takt (srpski)

**Merač računara za igrače, za Windows.** Takt stoji na drugom ekranu dok igraš i pokazuje kako se računar drži:
procesor, grafička karta, memorija, diskovi i hlađenje kao kanali na mikseti, FPS igre sa frametime-om i 1% low,
a posle svake igre izveštaj koji kaže **zašto je seckalo**. Bez interneta, bez naloga, bez reklama.

[**Skini najnoviju verziju**](https://github.com/BronxSoft-021/Takt/releases/latest) · Windows 10 (2004+) ili 11,
64-bitni · srpski i engleski · MIT licenca

![Pult](docs/slike/sr/Console.png)

## Šta radi

### Dok igraš
- **Pult**: svaki deo računara je kanal sa VU meračima - CPU (sa redom jezgara), GPU, RAM, diskovi, ventilatori i
  kanal **MASTER** sa ukupnom potrošnjom procesora i grafičke i najtoplijim delom. Klik otvara solo panel kanala sa
  grafikonom (uživo, 1 sat, dan ili 7 dana iz istorije) i svim senzorima sa najmanjom, prosečnom i najvećom
  vrednošću.
- **Profili pulta**: „Rad“ i „Igranje“, kao scene na mikseti - svaki pamti svoje utišane kanale i solo. Pult može
  sam da pređe na „Igranje“ dok igra traje.
- **Scena**: veliki pult preko celog drugog ekrana, sa velikim FPS-om, 1% low i najdužim kadrom svake sekunde.
  Može da se pali sama kad igra počne (rukom F1 ili F11, Esc izlazi).
- **FPS bez diranja igre**: kadrovi se broje iz Windowsovih događaja (ETW), kao kod PresentMon-a. Ništa se ne
  ubacuje u igru, pa zaštita igre (anti-cheat) nema na šta da se buni.
- **Clip lampice**: crvena lampica iznad kanala ostaje upaljena dok je ne klikneš, kad je nešto prešlo granicu dok
  si igrao - temperatura, pun VRAM, jezgro na 100 %, ventilator koji je stao.
- **Prikaz na zahtev**: **Ctrl+Shift+F10** na pet sekundi pokaže FPS, 1% low, temperaturu grafike i VRAM na vrhu
  aktivnog ekrana, i preko igre u prozoru bez ivica.

### Posle igre
- **Zašto je seckalo**: za svaki zastoj Takt zapamti šta je računar tada radio - pun VRAM, igra čita sa diska,
  jezgro na 100 %, skoro puna memorija, deo na granici toplote - a izveštaj imenuje uzrok samo kad se zastoji
  jasno vežu za njega („87 od 107 zastoja bilo je dok je VRAM bio pun“), uz savet šta pomaže. Kaže i šta je
  držalo kadrove: grafička, jedno jezgro procesora ili ograničenje kadrova.
- **Sesije igara**: svaka igra duža od minuta dobija izveštaj - trajanje, prosečan FPS, 1% low, zastoji, najviše
  temperature, pun VRAM, najopterećenije jezgro, šta je bilo u pozadini, struja u kWh i dinarima i drajver
  grafičke karte, sa krivom cele sesije, poređenjem sa ostalim sesijama iste igre i pregledom po nedeljama.
- **Reprodukcija na pultu**: svaka sesija se snima i sekundu po sekundu. „▶ Pusti na pultu“ pomera merače, clip
  lampice i kanal Igra tačno kao tada, brzinom 1×, 10× ili 60×, sa klizačem.
- **Izvoz u CSV**: sesija kao tabela za Excel, jedan red u sekundi sa kadrovima, zastojima i svim senzorima.
- **Oznake sesija**: označi sesiju „FSR uključen“ ili „novi drajver“, a Takt poredi označene sesije sa ostalima.

### Oko toga
- **Usluga u pozadini**: Windows usluga čita senzore koji traže administratora i broji kadrove, pa prozor nikad ne
  traži administratorska prava. Istorija se čuva u SQLite bazi (podrazumevano 7 dana).
- **Dva ekrana ili više**: biraš gde se otvaraju prozor i Scena; Takt pamti ekran.
- **Pomoć sa pretragom**: dugme **?** otvara detaljnu pomoć (prvi koraci, svaki ekran, česta pitanja, pojmovi) sa
  poljem za pretragu koje ne mari za kvačice.
- **Izveštaj o računaru**: jedan tekstualni fajl sa svim senzorima i stanjem nadzora, bez imena korisnika i
  računara, za javljanje kako Takt radi na tvom hardveru.

| Zašto je seckalo | Reprodukcija na pultu |
|---|---|
| ![Zašto je seckalo](docs/slike/sr/Stutter.png) | ![Reprodukcija](docs/slike/sr/Playback.png) |
| **Scena** | **Sesije igara** |
| ![Scena](docs/slike/sr/Scene.png) | ![Sesije](docs/slike/sr/Sessions.png) |
| **Kanal MASTER** | **Diskovi** |
| ![MASTER](docs/slike/sr/Master.png) | ![Diskovi](docs/slike/sr/Drives.png) |
| **Po nedeljama** | **Pomoć sa pretragom** |
| ![Po nedeljama](docs/slike/sr/Weeks.png) | ![Pomoć](docs/slike/sr/HelpSearch.png) |

Slike su sa probnim podacima (`Takt.exe --snimak <folder> --jezik sr`).

## Instalacija

1. Skini `BronxSoft-Takt-Setup-<verzija>.exe` sa strane
   [Releases](https://github.com/BronxSoft-021/Takt/releases/latest) i pokreni ga. Setup nosi .NET u sebi, pa ništa
   drugo ne mora da se instalira. Na početku pita za jezik.
2. Ostavi štiklirano **„Nadzor u pozadini (usluga)“**: bez usluge nema temperature procesora, ventilatora, SMART-a
   ni FPS-a.
3. Za temperaturu procesora, potrošnju i ventilatore treba besplatan drajver **PawnIO** (https://pawnio.eu, 2.1.0
   ili noviji). Ako ga nema, Setup nudi **„Instaliraj PawnIO (preporučeno)“**: skida zvanični instalater sa
   GitHub-a autora, proverava SHA-256 i instalira ga. Takt radi i bez njega, sa manje senzora, a Podešavanja kažu
   da li je tu i koja je verzija.
4. Jezik programa se bira u Podešavanjima, Jezik (važi posle ponovnog pokretanja).

Program nije digitalno potpisan, pa Windows SmartScreen pri prvom pokretanju može da pita („Više informacija“ →
„Svejedno pokreni“). Nova verzija se instalira preko stare; istorija, sesije i podešavanja ostaju.

## Probaj na svom hardveru

Takt je proban uglavnom na jednom računaru (Ryzen 5 5600, Radeon RX 6600, ASUS B550). Intel procesori, NVIDIA
kartice i laptopovi još nisu probani. Ako ga pokreneš na nečem od toga - ili ti nešto izgleda pogrešno - otvori
Podešavanja, O programu, **„Izveštaj o računaru →“**, pročitaj tekstualni fajl koji sačuva i priloži ga uz
[prijavu hardvera](https://github.com/BronxSoft-021/Takt/issues/new?template=hardware-report.yml). U fajlu su
spisak senzora i kraj dnevnika; ime korisnika i računara su zamenjeni sa `<…>`.

## Podaci i privatnost

- `%APPDATA%\BronxSoft Takt\`: podešavanja, sesije igara (JSON), njihovi snimci sekundu po sekundu
  (`*.snimak.gz`, čuva se 40 najnovijih), istorija prozora, dnevnik grešaka.
- `C:\ProgramData\BronxSoft Takt\`: istorija koju piše usluga.

Takt ništa ne šalje na internet. (Setup ide na internet samo da skine PawnIO, ako to ostaviš štiklirano.) Kad hardver ne da vrednost, piše „—“, nikad izmišljen broj.

## Brojevi verzija

Verzija je **1.F.Y.Z**: F je faza, Y su sve nove stvari od početka, Z sve dorade i ispravke.
Od 1.1.71.141 datum izdanja prikazuje se posebno u „Šta je novo“ (klik na verziju dole desno).
Stara izdanja zadržavaju svoje originalne oznake sa datumom.

## Iz izvornog koda

C# / .NET 10, WPF.

```
dotnet build Takt.csproj
dotnet run --project Testovi\Testovi.csproj
```

`Napravi instalaciju.bat` pravi Setup (traži Inno Setup). `Takt.exe --probno` pokazuje probne podatke bez pravog
hardvera, `Takt.exe --snimak <folder> [--jezik en|sr]` snima sve ekrane kao PNG, a `Testovi --popis` ispisuje šta
pravi hardver daje (kao administrator za pun spisak).

## Licence

Kod programa je pod MIT licencom (`LICENSE`). Senzori se čitaju preko biblioteke LibreHardwareMonitor (MPL 2.0), a
kadrovi preko Microsoft TraceEvent-a (MIT). Spisak svih delova i njihovih licenci je u `Licence.txt`.
