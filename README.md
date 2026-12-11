# BronxSoft Takt

**A hardware monitor for gamers, for Windows.** Takt sits on your second display while you play and shows how the
computer is holding up: the processor, graphics card, memory, drives and cooling as channels on a mixing console,
the game's FPS with frametime and 1% low, and a report after every game. No internet, no account, no ads.

[**Download the latest version**](https://github.com/BronxSoft-021/Takt/releases/latest) · Windows 10 (2004+) or
11, 64-bit · English and Serbian · MIT licence

*[Srpski je ispod.](#srpski)*

![The console](docs/slike/en/Console.png)

## What it does

- **The console**: every part of the computer is a channel with VU meters - CPU, GPU, RAM, drives and fans. A
  click opens the channel's solo panel with a chart (live, 1 hour, a day or 7 days from the history) and every
  sensor with its minimum, average and maximum.
- **The Scene**: a large console over the whole second display while you play, with big FPS, 1% low and the
  longest frame of every second. It can come on by itself when a game starts (F1 or F11 by hand, Esc to leave).
- **FPS without touching the game**: frames are counted from Windows' own events (ETW), as PresentMon does.
  Nothing is injected into the game, so there is nothing for game protection to object to.
- **Game sessions**: every game longer than a minute gets a report - length, average FPS, 1% low, stalls, top
  temperatures, full VRAM, the busiest core, power in kWh and the graphics driver. With a curve of the whole
  session, each session compared with the others of the same game, and a weekly overview.
- **What is in the background**: when a game starts, Takt says which other programs hold the graphics card's
  memory or the processor (e.g. "Viber 1.0 GB VRAM"). On an 8 GB card that is felt as stutter.
- **Clip lights**: a red light over a channel stays on until you click it, when something crossed a limit while
  you played - temperature, full VRAM, a core at 100 %, a fan that stopped.
- **On-demand display**: **Ctrl+Shift+F10** shows FPS, 1% low, GPU temperature and VRAM for five seconds at the
  top of the active display, over a borderless game too.
- **Game drive**: during a game the drive channel shows only the drive the game runs from (temperature, read,
  write, lifetime). A right click picks what is measured.
- **Background service**: a Windows service reads the sensors that need administrator rights and counts frames,
  so the window itself never asks for them. History is kept in SQLite (7 days by default).
- **Two or more displays**: choose where the window and the Scene open; Takt remembers the display.
- **Help built in**: the **?** button explains every part of the program.

| The Scene | Game sessions |
|---|---|
| ![The Scene](docs/slike/en/Scene.png) | ![Game sessions](docs/slike/en/Sessions.png) |
| **By week** | **Drives** |
| ![By week](docs/slike/en/Weeks.png) | ![Drives](docs/slike/en/Drives.png) |
| **Help** | **Settings** |
| ![Help](docs/slike/en/Help.png) | ![Settings](docs/slike/en/Settings.png) |

The pictures show sample data (`Takt.exe --snimak <folder> --jezik en`).

## Install

1. Download `BronxSoft-Takt-Setup-<version>.exe` from
   [Releases](https://github.com/BronxSoft-021/Takt/releases/latest) and run it. It carries .NET with it, so
   nothing else has to be installed. The Setup asks for a language first.
2. Keep **"Background monitoring (service)"** ticked: without the service there is no CPU temperature, no fans,
   no SMART and no FPS.
3. For the CPU temperature, power and fans you need the free **PawnIO** driver (https://pawnio.eu, 2.1.0 or
   newer). The Setup offers to open that page when the driver is missing. Takt runs without it, with fewer
   sensors, and Settings show whether it is there and which version.
4. The language of the program is chosen in Settings, Language (takes effect after a restart).

The program is not code-signed, so Windows SmartScreen may ask once ("More info" → "Run anyway"). A new version
installs over the old one; history, sessions and settings stay.

## Data and privacy

- `%APPDATA%\BronxSoft Takt\`: settings, game sessions (JSON), the window's history, the error log.
- `C:\ProgramData\BronxSoft Takt\`: the history written by the service.

Takt sends nothing to the internet. When the hardware gives no value it shows "—", never a made-up number.

## Version numbers

From 1.0 the version is **1.0.Y.Z.MMDD.YYYY**: Y counts every new thing since the start, Z every polish and fix,
and the release date comes last (1.0.58.130.1211.2026 = 58 new things, 130 polishes, 11 December 2026). The whole
history is under "What is new" (a click on the version at the bottom right).

Takt has been tested mainly on one computer (Ryzen 5 5600, Radeon RX 6600, ASUS B550). Reports from other
hardware are welcome under [Issues](https://github.com/BronxSoft-021/Takt/issues); `greske.log` in the data
folder says what the program saw.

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
a posle svake igre izveštaj o tome šta se dešavalo. Bez interneta, bez naloga, bez reklama.

[**Skini najnoviju verziju**](https://github.com/BronxSoft-021/Takt/releases/latest) · Windows 10 (2004+) ili 11,
64-bitni · srpski i engleski · MIT licenca

![Pult](docs/slike/sr/Console.png)

## Šta radi

- **Pult**: svaki deo računara je kanal sa VU meračima - CPU, GPU, RAM, diskovi i ventilatori. Klik otvara solo
  panel kanala sa grafikonom (uživo, 1 sat, dan ili 7 dana iz istorije) i svim senzorima sa najmanjom, prosečnom i
  najvećom vrednošću.
- **Scena**: veliki pult preko celog drugog ekrana dok igraš, sa velikim FPS-om, 1% low i najdužim kadrom svake
  sekunde. Može da se pali sama kad igra počne (rukom F1 ili F11, Esc izlazi).
- **FPS bez diranja igre**: kadrovi se broje iz Windowsovih događaja (ETW), kao kod PresentMon-a. Ništa se ne
  ubacuje u igru, pa zaštita igre nema na šta da se buni.
- **Sesije igara**: svaka igra duža od minuta dobija izveštaj - trajanje, prosečan FPS, 1% low, zastoji, najviše
  temperature, pun VRAM, najopterećenije jezgro, struja u kWh i dinarima i drajver grafičke karte. Sa krivom cele
  sesije, poređenjem sa ostalim sesijama iste igre i pregledom po nedeljama.
- **Šta je u pozadini**: kad igra počne, Takt kaže koji drugi programi drže memoriju grafičke karte ili procesor
  (npr. „Viber 1,0 GB VRAM“). Na kartici od 8 GB to se oseti kao zastoj.
- **Clip lampice**: crvena lampica iznad kanala ostaje upaljena dok je ne klikneš, kad je nešto prešlo granicu dok
  si igrao - temperatura, pun VRAM, jezgro na 100 %, ventilator koji je stao.
- **Prikaz na zahtev**: **Ctrl+Shift+F10** na pet sekundi pokaže FPS, 1% low, temperaturu grafike i VRAM na vrhu
  aktivnog ekrana, i preko igre u prozoru bez ivica.
- **Disk igre**: dok igra radi, kanal diskova pokazuje samo disk sa kog je igra pokrenuta (temperatura, čitanje,
  upis, životni vek). Desni klik bira šta se meri.
- **Usluga u pozadini**: Windows usluga čita senzore koji traže administratora i broji kadrove, pa prozor nikad ne
  traži administratorska prava. Istorija se čuva u SQLite bazi (podrazumevano 7 dana).
- **Dva ekrana ili više**: biraš gde se otvaraju prozor i Scena; Takt pamti ekran.
- **Pomoć u programu**: dugme **?** objašnjava svaki deo programa.

| Scena | Sesije igara |
|---|---|
| ![Scena](docs/slike/sr/Scene.png) | ![Sesije](docs/slike/sr/Sessions.png) |
| **Po nedeljama** | **Diskovi** |
| ![Po nedeljama](docs/slike/sr/Weeks.png) | ![Diskovi](docs/slike/sr/Drives.png) |
| **Pomoć** | **Podešavanja** |
| ![Pomoć](docs/slike/sr/Help.png) | ![Podešavanja](docs/slike/sr/Settings.png) |

Slike su sa probnim podacima (`Takt.exe --snimak <folder> --jezik sr`).

## Instalacija

1. Skini `BronxSoft-Takt-Setup-<verzija>.exe` sa strane
   [Releases](https://github.com/BronxSoft-021/Takt/releases/latest) i pokreni ga. Setup nosi .NET u sebi, pa ništa
   drugo ne mora da se instalira. Na početku pita za jezik.
2. Ostavi štiklirano **„Nadzor u pozadini (usluga)“**: bez usluge nema temperature procesora, ventilatora, SMART-a
   ni FPS-a.
3. Za temperaturu procesora, potrošnju i ventilatore treba besplatan drajver **PawnIO** (https://pawnio.eu, 2.1.0
   ili noviji). Setup ponudi da otvori tu stranu ako drajver nije instaliran. Takt radi i bez njega, sa manje
   senzora, a Podešavanja kažu da li je tu i koja je verzija.
4. Jezik programa se bira u Podešavanjima, Jezik (važi posle ponovnog pokretanja).

Program nije digitalno potpisan, pa Windows SmartScreen pri prvom pokretanju može da pita („Više informacija“ →
„Svejedno pokreni“). Nova verzija se instalira preko stare; istorija, sesije i podešavanja ostaju.

## Podaci i privatnost

- `%APPDATA%\BronxSoft Takt\`: podešavanja, sesije igara (JSON), istorija prozora, dnevnik grešaka.
- `C:\ProgramData\BronxSoft Takt\`: istorija koju piše usluga.

Takt ništa ne šalje na internet. Kad hardver ne da vrednost, piše „—“, nikad izmišljen broj.

## Brojevi verzija

Od 1.0 verzija je **1.0.Y.Z.MMDD.GGGG**: Y su sve nove stvari od početka, Z sve dorade i ispravke, a na kraju je
datum izdanja (1.0.58.130.1211.2026 = 58 novih stvari, 130 dorada, 11. decembar 2026). Cela istorija je pod „Šta je
novo“ (klik na verziju dole desno).

Takt je proban uglavnom na jednom računaru (Ryzen 5 5600, Radeon RX 6600, ASUS B550). Iskustva sa drugim hardverom
su dobrodošla pod [Issues](https://github.com/BronxSoft-021/Takt/issues); `greske.log` u folderu sa podacima kaže
šta je program video.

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
