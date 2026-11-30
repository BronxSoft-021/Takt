# BronxSoft Takt

Merač računara za igrače, u BronxSoft porodici. Takt stoji na drugom ekranu dok igraš i pokazuje kako se računar
drži: procesor, grafička karta, memorija, diskovi i hlađenje kao kanali na mikseti, FPS igre sa frametime-om i
1% low, a posle svake igre izveštaj o tome šta se dešavalo. Bez interneta, bez naloga, bez reklama.

*English below.*

![Pult](docs/slike/CPU.png)

## Šta ima

- **Pult**: pet kanala sa VU meračima (CPU, GPU, RAM, diskovi, ventilatori). Klik na kanal otvara solo panel sa
  grafikonom (uživo, 1 h, dan, 7 dana iz istorije) i tabelom svih senzora sa najmanjom, prosečnom i najvećom
  vrednošću.
- **Scena**: ceo drugi ekran za vreme igre, sa velikim FPS-om, 1% low, najdužim kadrom svake sekunde i pultom.
  Može da se pali sama kad igra počne.
- **FPS bez ubacivanja u igru**: kadrovi se broje iz Windowsovih događaja (ETW), kao kod PresentMon-a. Takt ništa
  ne ubacuje u igru.
- **Sesije igara**: svaka igra duža od minuta dobija izveštaj sa trajanjem, prosečnim FPS-om, 1% low, zastojima,
  najvišim temperaturama, punim VRAM-om, najopterećenijim jezgrom, strujom u kWh i dinarima i drajverom grafičke.
  - **Kriva sesije**: cela igra na jednom grafikonu (FPS, 1% low, temperatura grafičke, zastoji, pun VRAM).
  - **Ista igra kroz vreme**: svaka sesija prema proseku ostalih sesija te igre, sa oznakom kad se promenio drajver.
  - **Po nedeljama**: koliko je igrano, struja, najteža igra za računar, zastoji.
- **Šta je u pozadini**: kad igra počne, Takt kaže koji drugi programi drže memoriju grafičke karte ili
  procesor (npr. „Viber 1,0 GB VRAM · Edge 478 MB VRAM“). Na kartici od 8 GB to se oseti kao zastoj.
- **Disk igre**: dok igra radi, traka diskova pokazuje samo disk sa kog je igra pokrenuta (temperatura, čitanje,
  upis, životni vek). Desni klik na traku bira šta se meri.
- **Clip lampice**: crvena lampica iznad kanala ostaje upaljena dok je ne klikneš, kad nešto pređe granicu
  (temperatura, pun VRAM, jezgro na 100 %, ventilator koji je stao).
- **Usluga u pozadini**: Windows usluga čita senzore koji traže administratora i broji kadrove, pa prozor
  nikad ne traži administratorska prava. Istorija se čuva u SQLite bazi (podrazumevano 7 dana).
- Srpski i engleski.

| Scena | Sesije |
|---|---|
| ![Scena](docs/slike/Scena.png) | ![Sesije](docs/slike/Sesije.png) |
| **Po nedeljama** | **Diskovi** |
| ![Po nedeljama](docs/slike/Nedelje.png) | ![Diskovi](docs/slike/Diskovi.png) |

Slike su napravljene sa probnim podacima (`Takt.exe --snimak <folder>`).

## Instalacija

1. Skini `BronxSoft-Takt-Setup-<verzija>.exe` sa strane
   [Releases](https://github.com/BronxSoft-021/Takt/releases) i pokreni ga. Setup nosi sve što treba, pa .NET
   ne mora da bude instaliran.
2. Ostavi štiklirano „Nadzor u pozadini (usluga)“: bez usluge nema temperature procesora, ventilatora, SMART-a
   ni FPS-a.
3. Za temperaturu procesora i ventilatore treba besplatan drajver **PawnIO** (https://pawnio.eu). Setup ponudi
   da otvori tu stranu ako drajver nije instaliran. Bez njega Takt radi, samo sa manje senzora.

Program nije digitalno potpisan, pa Windows SmartScreen pri prvom pokretanju može da pita („Više informacija“ →
„Svejedno pokreni“). Nova verzija se instalira preko stare; istorija, sesije i podešavanja ostaju.

Uslovi: Windows 10 (2004 ili noviji) ili Windows 11, 64-bitni. Takt je u alfa fazi: proban je na jednom
računaru (Ryzen 5 5600, Radeon RX 6600).

## Podaci

- `%APPDATA%\BronxSoft Takt\`: podešavanja, sesije igara (JSON), istorija prozora, dnevnik grešaka.
- `C:\ProgramData\BronxSoft Takt\`: istorija koju piše usluga.

Takt ništa ne šalje na internet.

## Iz izvornog koda

C# / .NET 10, WPF.

```
dotnet build Takt.csproj
dotnet run --project Testovi\Testovi.csproj
```

`Napravi instalaciju.bat` pravi Setup (traži Inno Setup). `Takt.exe --probno` pokazuje probne podatke bez
pravog hardvera, a `Testovi --popis` ispisuje šta pravi hardver daje (kao administrator za pun spisak).

## Licence

Kod programa je pod MIT licencom (`LICENSE`). Senzori se čitaju preko biblioteke LibreHardwareMonitor (MPL 2.0),
a kadrovi preko Microsoft TraceEvent-a (MIT). Spisak svih delova i tekstovi licenci su u `Licence.txt`.

---

## English

BronxSoft Takt is a hardware monitor for gamers. It sits on the second screen while you play and shows how the
computer is holding up: the processor, graphics card, memory, disks and cooling as channels on a mixing console,
the game's FPS with frametime and 1% low, and a report after every game. No internet, no account, no ads.

- **Console**: five channels with VU meters. A channel opens a solo panel with a chart (live, 1 h, day, 7 days
  from the history) and every sensor's min, average and max.
- **Scene**: the whole second screen during a game, with large FPS, 1% low, the longest frame of every second
  and the console. Can open by itself when a game starts.
- **FPS without touching the game**: frames are counted from Windows' own events (ETW), as PresentMon does.
  Nothing is injected into the game.
- **Game sessions**: every game longer than a minute gets a report with duration, average FPS, 1% low,
  stutters, top temperatures, full VRAM, the busiest core, power in kWh and the graphics driver. It includes
  a curve of the whole session, each session compared with the others of the same game, and a weekly overview.
- **What is in the background**: when a game starts, Takt says which other programs hold the graphics card's
  memory or the processor.
- **Game drive**: during a game the disk strip shows only the drive the game runs from.
- **Clip lights**: a red light over a channel stays on until clicked, when a limit was crossed.
- **Background service**: a Windows service reads the sensors that need administrator rights and counts
  frames, so the window never asks for them. History is kept in SQLite (7 days by default).
- Serbian and English.

**Install**: download `BronxSoft-Takt-Setup-<version>.exe` from
[Releases](https://github.com/BronxSoft-021/Takt/releases) and run it (it carries .NET with it). Keep the
background service ticked. For the CPU temperature and fans, install the free **PawnIO** driver
(https://pawnio.eu); without it Takt runs with fewer sensors. The program is not code-signed, so SmartScreen
may ask once. Windows 10 (2004+) or 11, 64-bit. Takt is in alpha: tested on one computer (Ryzen 5 5600,
Radeon RX 6600).

**Licence**: MIT for the program's own code. Sensors through LibreHardwareMonitor (MPL 2.0), frames through
Microsoft TraceEvent (MIT); everything used is listed in `Licence.txt`.
