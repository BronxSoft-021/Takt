namespace Takt;

/// <summary>
/// "What is new" in English: <see cref="Izmene.Spisak"/> entry by entry, in the same order (newest first), the new
/// things and then the polish, item by item. A test checks that every entry has as many items as the Serbian one,
/// so a new version cannot go out with its history in Serbian only (2. 12. 2026).
/// </summary>
public static partial class Izmene
{
    private static readonly (string[] Nove, string[] Dorade)[] PoEngleski =
    [
        ([
            "**Setup installs PawnIO too**: the “Install PawnIO (recommended)” option downloads the free driver from its author, checks it and installs it without questions. It is offered only when the driver is missing or older than 2.1.0.",
        ], []),
        ([], [
            "The automatic Scene opens on a separate display without switching focus when a game starts.",
        ]),
        ([
            "Electricity price in any three-letter currency (EUR, USD, RSD and others); session and weekly estimates use the local rate without currency conversion.",
        ], [
            "GPU rendering is experimental; Help explains symptoms, compatibility mode and stability testing. User selections are preserved, and versions now use 1.F.Y.Z without the date.",
        ]),
        ([], [
            "Fixed false FPS alerts: an active ETW session without events shows a waiting state, while actual measurement failures still trigger a warning.",
        ]),
        ([
            "Independent Windows service control: status, enable and disable background monitoring completely.",
            "Compatibility mode and separate controls for GPU sensors, FPS measurement and GPU rendering.",
        ], [
            "Upgrades preserve previously disabled or manual service startup.",
            "The log records the active monitoring mode and PawnIO driver version for diagnostics.",
        ]),
        ([], [
            "Fix: the temperature number did not show in the tray icon.",
        ]),
        ([
            "Processor temperature in the tray icon: the number is the temperature of the whole processor (Tctl/Tdie on a Ryzen, the package on an Intel), yellow when warm, on a red tile when hot; under the mouse the processor's name too. It is turned off under Settings, Window and tray.",
        ], []),
        ([], [
            "The console grows with the window: it stopped at 560 pixels, so with the MASTER channel added the last strip was cut off on the right.",
            "Fix: in English the fans strip said “Hlađenje” without full monitoring.",
        ]),
        ([], [
            "MASTER channel: the watts column is drawn now (it stood empty beside its own number), and the strip says “Whole computer”, because “Processor + graphics” did not fit in a narrower window.",
        ]),
        ([
            "**Phase 1**: the version is now written as 1.F.Y.Z.DDMM.YYYY. F is the phase, Y counts every new thing since the start, Z every polish, and the release date comes last (day, then month).",
            "**Why it stuttered**: for every stall Takt remembers whether VRAM was full, whether the game was reading from its drive, whether a core was at 100 %, whether memory was nearly full and whether a part was at its heat limit. The session report names a cause when the stalls clearly leaned on it, with advice on what helps, and says what held the frames (graphics card, processor or a limit).",
            "**Play on the console**: every session is also recorded second by second, and a button in the report plays it on the console. The meters, the lights and the Game channel move as they did then, at 1×, 10× and 60×, with a slider to jump anywhere.",
            "**Export CSV**: a session as a table for Excel, one row per second with frames, stalls and every sensor.",
            "**Session label**: a short note (“FSR on”, “new driver”) on a session, shown in the game's table and in a comparison of the sessions with that label against the rest.",
            "**MASTER channel** at the end of the console: the total power of the processor and the graphics card in watts, and the hottest part of the computer.",
            "**Console profiles** “Work” and “Gaming”: each remembers its own muted channels and the channel in solo. The console can switch to “Gaming” by itself while a game runs (Settings, Window and tray).",
            "**Computer report** (Settings, About): one text file with the version, the monitoring state, every sensor and the end of the log, without the user's or the computer's name, for trying Takt on another computer.",
            "**Help with search**: 21 sections (first steps, profiles, master, why it stuttered, playback, settings, questions, terms…) and a search field that ignores accents and marks what it found.",
        ], [
            "Fix: in the English program three lines of the session report (hottest processor, hottest graphics card, busiest core) were in Serbian.",
            "The help is more accurate: “Open the Scene when a game starts” is under Window and tray, not Games.",
            "Every new part is translated into English.",
        ]),
        ([
            "**Takt 1.0**: the program is out of alpha. The version is now written as 1.0.Y.Z.MMDD.YYYY: Y counts every new thing since the start, Z every polish, and the release date comes last.",
            "**Help**: the “?” button in the header (and the “Help →” link in Settings) explains the console, the clip lights, the Scene, FPS and games, sessions, the on-demand display, full monitoring, the tray, the keys and the data.",
            "**Setup in English and Serbian**: the Setup asks for a language first, and its choices and messages follow it.",
        ], [
            "English is complete: the “Enable full monitoring” button, “Loading sensors…”, the Scene's title, the average frame under the FPS, the balloon after a game, the sample data (device, sensor and game names), rpm instead of o/min and dates written the English way (“2 Dec”).",
            "Fix: English said “1 sessions” and “21 sensor”. The number and the noun now agree in both languages (sessions, games, drives, sensors, stalls).",
            "Fix: in the sample data in English the processor was split into two channels (CPU 1 and CPU 2).",
            "Settings, Driver: the PawnIO driver's state shows its version too, and the “Open pawnio.eu” button is always there. The service and the helper write the driver's version to the log.",
        ]),
        ([
            "**On-demand display** (Ctrl+Shift+F10): FPS, 1% low, GPU temperature and VRAM usage appear for five seconds at the top of the active display. The panel passes clicks through and can also be opened from the main window or the system tray menu.",
        ], []),
        ([], [
            "Game reports measure time under heavy load in seconds and use a cumulative stall counter.",
            "Takt reports when a game report could not be saved.",
            "The installer puts Takt and its service in the same folder under Program Files.",
            "The installer waits for the service to start and reports a startup failure.",
        ]),
        ([
            "**“What is new” on a click on the version** at the bottom right: the history opens over the window and closes with ×, Esc or a click beside it. In Settings a “What is new →” link replaces the whole history.",
        ], [
            "The history is in English too when English is chosen, with dates written the English way.",
            "The version label is a real pill instead of a stretched circle, and highlighted words are bold instead of showing asterisks.",
        ]),
        ([
            "**Display choice** (Settings, “Window and tray”, shown only with two displays or more): the window opens where it was last time, on the main display or on a chosen one, and the Scene on the other display than the window’s, on the same one or on a chosen one. A display that is no longer plugged in is skipped.",
        ], [
            "Fix: a window maximized on the second display opened on the main one the next time. Takt now remembers the display too, not only the window’s place.",
            "The installer starts the service right after registering it and writes every step to the log; a click into the installer’s black window no longer stops it.",
        ]),
        ([
            "**“FPS: working” in the status bar**: Takt always shows whether it receives frames from Windows (“FPS: working”, “FPS: counting stopped”, “FPS: no frames”…, red when something is wrong, explained on hover). If no frames arrive for over a minute while something runs full screen, it also warns from the tray. Until now such a fault looked only like “the game was not recognized”.",
        ], [
            "English: every sensor name comparison works in both languages. In English an unconnected board temperature input (a steady 80-90 °C) lit the red lamp, the console meters picked their sensor by guessing, and the clip lamp messages stayed in Serbian.",
            "Less memory: the window is now drawn by the processor instead of the graphics card and holds about 130 MB less (measured: 209 → 71 MB of private memory, the same processor work). The old way: Settings, “Draw through the graphics card”.",
            "If Settings say “Start with Windows” but the registry entry is missing, Takt puts it back (it was lost to an interrupted test run, so Takt did not start with Windows). The log also records how much memory Takt holds.",
        ]),
        ([], [
            "Fix: in English the VRAM usage was missing (124 sensors instead of 125), and with it the full-VRAM lamp and “VRAM full” in the session report. The lamp for a core at 100 % now works in English too.",
            "In English the channel titles “Drives” and “Fans” and the PawnIO driver description are translated as well.",
            "The “Always a game” and “Never a game” lists in Settings have tidy chips with a small ×, instead of stretched ones.",
        ]),
        ([], [
            "Fix: “In the background at the start of the game” no longer shows impossible VRAM amounts (Viber “72.2 GB” on an 8 GB card). Windows’ counter is sometimes wrong, so a value larger than the whole card’s memory is not shown.",
        ]),
        ([], [
            "Fix: with Takt in the tray and its window maximized before, the Scene did not open when a game started (an error in the window), and “Open Takt” from the tray then crashed with an error dialog. Both open now.",
        ]),
        ([], [
            "Fix: the service and the helper (the “Enable full monitoring” button) no longer stop each other’s frame counting. When both ran at once they took it from each other every few seconds, so FPS and games were not reliable.",
        ]),
        ([], [
            "The error log (greske.log) now records when Takt started and why it closed (“Quit” from the tray, X, Windows shutting down, a crash). If something closes it without a trace, the next start says the last run did not end cleanly and roughly when it disappeared.",
        ]),
        ([], [
            "Fix: games are recognized again. Windows’ frame counting could be stopped from outside (a test run of the program stopped it) and the service did not notice, so from then on it saw no game. It now starts it again within seconds.",
        ]),
        ([
            "**Session curve**: in Sessions, above the table, a chart of the chosen session over time - FPS and 1% low, the graphics card temperature, stutters as ticks at the bottom and a red band where VRAM was full. Hover shows the values of that moment, and the report also says when the stutters were worst. Recorded from this version on.",
            "**What runs in the background**: when a game starts, Takt measures which other programs hold graphics memory or processor time (e.g. “Viber 1.0 GB VRAM · Edge 478 MB VRAM”). The Scene shows it under the FPS, and the session report keeps it.",
            "**By week**: in Sessions a “By game | By week” switch. For every week: how much was played and on how many days, compared with the week before, the longest session, electricity in dinars, the game hardest on the computer, stutters, and that week’s games with a time bar.",
        ], []),
        ([], [
            "Settings, “Games”: a program that drew in the last half hour stays on the list after it stops (WinUAE pauses as soon as you click Takt), so it can still be marked “This is a game”.",
        ]),
        ([
            "**Sessions by game**: the left side now has one row per game (number of sessions, total time, when last played), and the right side an overview of the game (total played, average FPS by playing time, best and weakest session, hottest graphics card, electricity, driver) and a table of all its sessions. Clicking a row shows that session’s report next to the table (under it in a narrow window).",
        ], [
            "The electricity of a short session is written in Wh (“29 Wh”), not “0.03 kWh”.",
        ]),
        ([
            "**Electricity per session**: the session report says how much the processor and the graphics card used during the game and what it cost (“0.42 kWh · average 180 W · ≈ 5 din”). The kWh price is set in Settings, “Games” (12 din by default: EPS green zone, higher tariff, taxes in).",
            "**The same game over time**: under the session report, how that session compares with the other sessions of the same game (average FPS, 1% low, hottest graphics card) and a table of all its sessions. Every new session also remembers the graphics driver, so you can see when a game got faster or slower after a new driver.",
            "**History on the chart**: above the chart in the solo panel you choose Live, 1 h, Day or 7 days. Longer ranges are read from the history (needs “Keep history” on in Settings; if it is off, the chart says so).",
        ], [
            "The session report in the English window now sees the hotspot and full VRAM too (it looked for them by their Serbian names).",
        ]),
        ([
            "**“This is a game”**: a game running in a window (WinUAE, StarCraft…) is not recognized by Takt on its own, because a game is only what covers the whole screen. Start it, then mark it in Settings, “Games”, with “This is a game”: from then on it gets a session, the Scene and the game drive in a window too.",
        ], [
            "The “Games” section also shows which programs are drawing right now and what Takt thinks of them, and programs marked “Not a game” are now on the list and can be taken off it (they could not before).",
        ]),
        ([
            "**Right click on the “Drives” strip** chooses what the meters show: temperature, read speed, write speed, lifetime (SMART) or usage. It changes at once, and the choice is remembered.",
            "**Game drive**: while a game runs, the “Drives” strip shows only the drive the game was started from, with four meters side by side: temperature, read, write and lifetime. When the game ends (after the same 15 s as the Scene), all drives come back.",
        ], [
            "Read and write speed arrive every second, from Windows’ counters. The drive itself is not asked anything, so a sleeping drive stays asleep (until now the speed was a ten-minute average).",
            "The drive meter choice in Settings applies at once, not after a restart.",
        ]),
        ([], [
            "**The Scene comes up from the tray when a game starts.** If Takt was hidden in the tray (X) or minimized to the taskbar, the Scene used to switch on “blind” and nothing appeared. Now the window shows, and when the game ends it goes back where it was: to the tray or the taskbar.",
            "**Also after starting with Windows**: with “Switch to the Scene when a game starts” on, Takt follows games from the start (through the service, without asking for an administrator). Before, nothing followed games until you first opened the window.",
        ]),
        ([
            "**“Not a game” button** in the session list: a program that is not a game is no longer recorded by Takt and no longer starts the Scene. It asks whether to move its saved sessions to the Recycle Bin.",
        ], [
            "**A game is only what covers the whole screen.** Until now any window that drew was enough: Viber (48 frames while you chat), RadioBOSS and Slack were recorded in three days as 30 “game sessions”, and the Scene switched itself on over them. Browsers and video players are not games even full screen (that is a film, not a game).",
            "**The Scene that switches itself on now really waits 15 s** before deciding the game is over, as it said. Until now it switched off at every one-second break (Alt+Tab, loading) and straight back on, and Esc was forgotten at every break.",
        ]),
        ([
            "**The Scene switches itself on when a game starts**: a new setting “Switch to the Scene when a game starts” (off by default). Takt already knows which game is in front, so the Scene opens when the game starts drawing and closes when it stops (15 s of tolerance, the same as the session recorder). The focus goes back to the game, or it would stay behind the Scene and stop drawing.",
        ], [
            "Esc (or the button in the Scene) is respected until that game ends - the Scene will not come back on its own until the next one starts.",
            "The setting is in Settings next to “Window and tray” and works in both languages; a test keeps the rule.",
            "**The Scene goes to the second display when there is one**: with two plugged in it opens on the one the window is not on (the game keeps its display, the console is watched on the other) and goes back where it was when it closes. With **one** display nothing moves - most people have one, and a window that jumps is worse than a Scene on the same display.",
            "Translation finished in the extras too: **limits the drive reports itself** (“Warning limit”, “Critical limit”, “Spare blocks limit” - recognized in both languages, so in the English window a limit is no longer drawn as a measurement), the fan curve check messages and the device name in sample data.",
        ]),
        ([
            "**English**: a choice in Settings (Serbian / English). Every text in the code is written in Serbian and is the key; the English comes from a table, and text missing from the table stays Serbian - you can see what is missing, nothing is blank. Numbers follow the language: **52,8 °C** or **52.8 °C** (the culture goes with the language, not with Windows).",
        ], [
            "Translated so far: channel titles and descriptions, empty states (“needs the driver”, “no sensors”), the state in the header and status bar (“Full monitoring · service”), the whole Settings screen, the rights (“administrator”, “ordinary user”) and the “Fans” channel. Still to do: the Scene, the sensor table, the sessions screen, the reports and this history.",
            "The language takes effect after a restart (like the driver); the switch is in Settings and saves the choice at once.",
            "**Sensor names and tables are translated too**: “Core 5 load”, “CPU temperature”, “VRAM used”, “Lifetime”, “Power-on hours”, the “Sensor / Now / Min / Avg / Max” headers, the header buttons (“Sessions”), leaving the Scene and the session report. Patterns with numbers are translated with the number put in (“Core {0} load”), so numbers follow the language too.",
            "Still missing: the Sessions screen (column titles), tooltips and this history (it stays in Serbian). Text missing from the table shows in Serbian - you can see what is missing.",
            "Finished: **the Sessions screen** (title, explanation, empty state), the header **tooltips** (Solo, Mute, rhythm, helper, Scene, Settings), the **chiplet** (“CCD1 temperature” instead of “Temperatura CCD1”) and the **sensor count** in the status bar (“124 sensors”).",
            "Drives no longer mix apples and oranges: one drive’s table has **three clear sections** - “Temperatures” (read now), “Health and SMART” (lifetime, wear, spare blocks - read every 10 minutes) and “Space (partition)” (usage, free space - that belongs to the partition, not the drive); limits the drive reports itself are still a section of their own. Until now “lifetime 93 %” sat right above “usage 54 %” and read as the same kind of number.",
            "**The drive strip measures one quantity**: until now a drive without a thermometer fell back to usage, so a “99 %” bar stood next to a “45 °C” one. Now you choose in Settings - **Temperature** (default), Usage or Lifetime - and all bars are the same quantity; a drive without it has no bar, and the strip says “no thermometer”.",
            "A fix of that same strip: the chosen quantity was compared with the **untranslated** name (“Temperatura”) while the service sends “Temperature” in English - so the strip found no thermometer and stayed empty. Now the name is looked up in the language the sensors arrive in; a test keeps that case.",
            "**Translation finished in depth**: the warnings (“Asking for administrator rights…”, “The helper did not answer…”, “The PawnIO driver is missing…”), the messages in Settings (deleting history, starting with Windows, driver state), drive health verdicts with numbers (“Failing: sectors waiting for repair”, “{0} CRC errors…”), the name of hidden sensors (“3 sensors without a value”), the helper’s answers, the tray menu (“Open Takt / Settings / Quit”), empty states and channel tooltips, and the whole Settings screen and channel descriptions.",
            "**The Scene opens on F1 too**: the header button says “Scene F1”, but the program listened only for **F11** - so the key on the label did nothing and the Scene seemed broken. Now both work (F1 and F11), Esc leaves, and the tooltip says exactly what it does. Checked on the installed version.",
        ]),
        ([
            "Drive health: only the numbers that decide are read (reallocated and pending sectors, uncorrectable, CRC errors, spare blocks, lifetime, power-on hours, temperatures) and a verdict is given - Healthy / Warning / Failing, with one sentence on what is happening. The full SMART table is never shown.",
            "`Testovi --zdravlje`: prints the verdict for every drive, the same as the program shows (as administrator).",
        ], [
            "SMART is read by the service or the helper (the window as an ordinary user cannot) and the verdict comes through the pipe; the “Drives” channel gets a line under its name, and the status bar says the whole sentence when something is wrong.",
            "A drive that does not answer (USB bridge, no administrator) reports “no health data”, never “healthy”.",
            "The health line follows the **chosen** drive of the group (before, the group took the verdict of the first or worst drive, so an ST12000VE was shown with the NVMe’s).",
            "SMART is read every **10 minutes**, not every minute: the query can wake a sleeping hard drive, and four drives woken every minute only spin their platters and use up power-on hours for nothing. The first query after connecting is immediate.",
            "A measured fix: the library asked the drives **every second**, and one question takes 1.2–1.6 s (six drives) - a reading took **750 ms** (75 % of a core). Now drives are asked every 10 minutes: a reading takes **15 ms** (1.5 %).",
            "The “Activity”, “Write activity” and “Read activity” bars are **gone** from the drives: they came from the same SMART counters, so with a question every 10 minutes they would be a frozen lie. Temperature, usage and free space stay.",
            "The status bar no longer lies about the rights: it said “ordinary user” while the header said “Full monitoring · service”. Now header and status bar come from **the same switch**: “service”, “helper”, “administrator” or - only when nobody helps - “ordinary user”.",
            "FPS no longer disappears when **the window itself is elevated**: frame counting was only in the service and the helper, so the window with the most rights saw no game. Now an elevated window counts frames itself - and only then, since with a service or helper there is one counting session, not two.",
            "The service reports to Windows **at once** and opens the engine (driver, drives) in the background: start used to block until everything was open - **9 s** measured to “Running”, and with sleeping drives that would pass the 30 s Windows gives, and Windows would say the service did not start.",
            "The word **“stutter”** is used consistently (a frame clearly longer than its neighbours: over 50 ms and 2.5 × the median). Saved reports are still read.",
            "**One “1% low”**, not two: the session report took the 5th percentile of seconds and called it 1% low, so the screen and the report gave two numbers for the same game. Now the report also uses the average of the worst **1 %** of seconds, each second computed from its frames.",
            "The window no longer stays without the service: if it opens while the service is still starting (after installing, at sign-in), it asks the pipe **every 5 s** and switches to full monitoring on its own - before, it stayed on “Limited monitoring” until it was closed and opened again.",
            "The chart no longer floats in empty space: the scale step jumped from 2 to 5, so a 51.6–58.4 °C line was drawn in a 50–70 window (its bottom third). Now the step goes 1, 2, **2.5**, 5, 10 - the same line gets 50–60. The chart height is capped at **300 px**, so in a big window the sensor table gets the room instead of empty space.",
            "**One culture for the whole program**: the rows and the chart axis forced Serbian (52,8) and everything else followed Windows - on this machine en-GB, so the report said “52.8 °C” next to a screen saying “52,8 °C”. Now the culture is set at start (window, service, tests) and everything writes the same separator.",
            "The recording dot and the session timer have **one owner**: before, they came from two places, so after the game stopped the dot was off while the text still said “recording session 1:42:10”.",
            "A game no longer disappears after **three** seconds without frames: a pause, a menu or loading removed it from the Scene. Now it waits **15 s**, as long as the session recorder before it stops recording.",
            "Descriptions no longer promise what is not measured: “thermal throttling” is gone (the program does not read those flags), and instead of “temperatures that drive the fans” they say what is really shown - speed, board temperatures and a warning when a fan stops.",
            "The message after saving the settings tells the truth: everything applies **at once** except sample data (which needs a restart), and the service takes its changes within half a minute - before, it said “the rest after a restart” even for things that apply at once.",
            "Next to “1% low” the frame time now says **“average”**: under the longest-frame chart stood an unlabelled average that read as if it were the longest.",
            "“Hottest” is computed **only among temperatures**: a drive without a thermometer falls back to usage in percent, and 76 % is not “hotter” than 45 °C - until now the bigger number won, whatever its unit.",
            "A meter draws a bar only when its unit has a scale (%, °C, rpm); volts, watts, megahertz and megabytes show only the number, since 1.2 V on a 0–100 scale was a sliver that looked like a share.",
            "The board’s numbered temperatures (“Temperature 1…6”) are **inputs of the chip** (Nuvoton NCT6798D) and nobody knows what they measure - they light no lamp or colour (as before), and a channel stuck at the same high value (“Temperature 6” = 80.0 °C, min = avg = max) is an empty input and **is no longer shown**.",
            "On a **smaller screen** (a 1366×768 laptop, a projector) the window is now shortened to fit: a saved 1240×760 window stayed bigger than the screen and the right edge and status bar fell off. A window completely off screen is still discarded (monitor unplugged), and with two monitors nothing moves.",
            "A channel no longer stays empty when the machine **names its sensors differently** (e.g. “CPU Total” instead of “CPU load”): without the exact name, the meter takes the first sensor of the right unit (% on the left, °C on the right) - until now the console said “needs monitoring” while the solo panel had 32 cores.",
            "**Moving to another computer**: `Napravi prenos.bat` builds `dist-prenos` (~209 MB) with .NET inside, so the program runs where .NET 10 is not installed. The ordinary install still needs the .NET 10 Desktop Runtime (x64); the PawnIO driver is installed separately in both cases.",
            "**A real Windows Setup**: `Napravi instalaciju.bat` builds `setup\\Takt-Setup-<version>.exe` (**58 MB**, with .NET inside). It installs into Program Files, registers the service, makes Start menu and (optionally) desktop shortcuts, appears in “Programs and Features” and can uninstall; history and settings stay. If PawnIO is not installed, it offers to open pawnio.eu at the end. Checked: install, upgrade over a running service and removal.",
            "**A maximized window is not “full screen”**: on a monitor without a taskbar its rectangle covers the whole screen, so a maximized browser was reported as a game. Now maximizing is recognized and only real borderless or full screen counts.",
            "**RAM from one source only**: Windows’ own numbers (no driver, stable keys) are the only source, and the library’s memory is off - the same number cannot appear twice. (The merge first dropped sensors by name, so five of six drives lost their temperature: 125 sensors became 93. Restored; a test now keeps that case.)",
            "**The database is cleaned of lone samples**: a sensor that **is no longer listed** and left exactly one sample (old +3.3 V rails) is deleted at start, in the window and in the service; sensors read now keep everything, including their first sample.",
        ]),
        ([], [
            "The meter ramp: green up to 60 % of the scale, yellow around 80 %, red only near the top - half load no longer looks like an alarm. The part’s own limits still move yellow to the warning limit.",
            "The core row is right again: the library’s “Max core” (and average) no longer enter the thread row - a core is recognized by its name ending in a number, so the rule works after translation too.",
            "The small core ticks use the same ramp as the meters (green → red) instead of amber - one picture, one colour language.",
        ]),
        ([
            "The mouse wheel no longer jumps: the console and the settings page glide to the new place in about 0.2 s, and a second wheel turn continues from where it was.",
            "Meters go green → yellow → red by height; when a part reports its own limits, yellow starts at the warning limit and red at the critical one, so a cool part never looks hot just because it is high on the scale.",
        ], [
            "A new palette: cooler and deeper tones (blue-grey instead of brown-grey), brighter text, a quieter line; amber stays the accent, and the meters now carry the colour.",
            "The board’s supply voltages (+3.3 V, +5 V, +12 V, −12 V, 3VSB…) are no longer shown: they are rough estimates of the Super I/O chip, rarely within ±10 %, and only crowded the “Fans” channel. The processor’s and graphics card’s voltages stay - the parts report those themselves.",
        ]),
        ([
            "A sensor gets a stable name - the library’s path, e.g. `/amdcpu/0/temperature/2` - so the history survives renaming and translation.",
        ], [
            "The old history moves from names to the new key at the first start, with nothing lost or doubled (checked on a copy of the real database: 176 sensors and 109,631 samples stayed the same).",
            "The key also travels through the pipe, so the service and the helper write history under the same key; an older helper without the key is still accepted.",
            "Cores are recognized by their path, not their name - translation can no longer lose them from the row under the processor.",
            "`Testovi --prebaci <folder>`: moves a database to the new keys without the service (for a copy, or while the service is not running).",
        ]),
        ([], [
            "The longest-frame chart in the Scene now grows while the game runs (the first time with a real game it was cleared every second, so it had one point), and the game icon is no longer read again every second.",
            "Under the CPU channel it says “core 6: 74 %”, and the same in the session report.",
        ]),
        ([], [
            "Fans and board temperatures are now shown (e.g. 7 fans on an ASUS TUF B550): Takt asked for the sensor list before the first reading, and the board reports them only after it.",
            "The “Fans” channel takes fans that spin (not empty 0 rpm headers) and under its name says “Motherboard” instead of the chip’s long name.",
            "Unnamed board temperatures (“Temperature 3”) are not coloured yellow or red and light no lamp: an unconnected input often shows 80-90 °C.",
            "Board voltages in Serbian (CPU voltage, CMOS battery, +3 V standby…).",
        ]),
        ([
            "Scene (button or F11, Esc leaves): a big console over the whole second display, to watch from the corner of your eye while playing; the game on top, five big channels below with one extra line each (busiest core, VRAM, hottest drive).",
            "Game FPS: the service counts frames from Windows’ events (nothing is injected into the game), and the Scene shows FPS, 1% low, frame time and a chart of the longest frame of every second, where a stutter shows as a spike.",
            "Game sessions: every game longer than a minute is recorded by itself and afterwards Takt makes a report (duration, FPS, 1% low, stutters, highest temperatures, how full VRAM was, busiest core) - the “Sessions” button.",
            "Clip lamps: a red lamp above a channel lights when a temperature passes its limit, jumps suddenly, VRAM fills up, a core stays at 100 % for long or a fan stops, and stays lit until you click it.",
        ], [
            "Processor: “CCD1 (Tdie)” is now “CCD1 temperature”, and “Bus Speed” is “Bus clock”.",
            "An empty channel with full monitoring says “no sensors” (e.g. a board without fans) instead of asking for monitoring again.",
            "The drive name without trailing spaces.",
        ]),
        ([
            "Takt installs as a real program in C:\\Program Files\\BronxSoft Takt (window and service together, always the same version), and the desktop and Start menu shortcuts open the installed Takt, not the development copy; “Instaliraj Takt.bat” builds and installs everything with one click.",
        ], [
            "The service (TaktSluzba.exe) has the same icon as Takt.",
        ]),
        ([], [
            "The service is installed in Program Files and runs from there, not from a folder any program can write to - so nobody can slip it their own code.",
            "The service keeps its history and log in the locked folder C:\\ProgramData\\BronxSoft Takt, no longer in the user’s folder.",
            "The service follows “Keep history”, the number of days, the refresh rate and “Delete history” from the settings, without a restart (within half a minute).",
            "Takt can run only once: a second start (e.g. the desktop icon while the program is in the tray) only opens the first one’s window.",
        ]),
        ([], [
            "“Settings” from the tray menu can no longer open the program instead of the settings: the first click opens them and every next one leaves them open (before, they closed and showed the console again, because the menu called the same button that works as a toggle).",
            "A console built after the settings opened no longer overtakes them, and after starting the helper you stay where you were - in the settings or on the same channel.",
        ]),
        ([], [
            "Every start leaves one line of truth in `greske.log`: “Source: real sensors (helper), 129 sensors, state: Full monitoring · helper, driver: installed.” - enough to check a “no temperature” report without guessing.",
        ]),
        ([
            "The program knows whether the PawnIO driver is installed and says so: the header says “…without the driver” (yellow), and the status bar explains that the processor temperature, power, voltage and fans need the driver from pawnio.eu - an administrator alone does not help.",
            "Settings get a “DRIVER (PAWNIO)” section with the state (installed / not installed), an explanation and a button that opens pawnio.eu (only on your click - the program opens and sends nothing by itself).",
        ], [
            "An empty channel now says “needs the driver” when the driver is missing and “needs monitoring” when it is a matter of rights; the channel’s explanation names what is really missing.",
            "The helper also writes the driver state to `greske.log` (“sent 129 sensors, administrator: True, PawnIO driver: not installed”) - so nobody has to ask later why there is no temperature.",
        ]),
        ([
            "A tray icon by the clock with a menu (Open, Settings, Quit); X hides the program to the tray instead of closing it, and the first time a balloon says so.",
            "Starting with Windows (`Takt.exe --u-traci`, an HKCU Run entry without an administrator) and remembering the window’s place, size and maximized state.",
        ], [
            "Sample runs and screenshots (`--probno`, `--snimak`) do not touch the saved window place or the user’s settings.",
        ]),
        ([
            "The `TaktSluzba` service: a Windows service that reads the sensors as administrator, fills the history even when the window is closed, and serves the window through the same pipe - one install, one UAC, no question before every game.",
            "Install and removal with one command (`TaktSluzba.exe --instaliraj` / `--ukloni`), with no extra installer; `--konzola` does the same as the service, in a console.",
        ], [
            "The window knows who serves it: “Full monitoring · service” in the header, and then it does not write the history a second time (the service does).",
            "The pipe is shared by the service and the helper, with rights that let an ordinary user read (read only - Windows refuses writing to a one-way pipe).",
        ]),
        ([
            "Diagnostics `Testovi --meri`: how long one sensor reading, one console tick and one database write take - a number to compare after every change.",
        ], [
            "The table in the solo panel gets updates every two seconds, the meters and chart on every tick: changing text is the most expensive thing in the window.",
            "The chart and meters draw from a cache (frozen brushes and pens, the segment background once) instead of making new ones every second.",
            "An empty channel now says “needs monitoring” and its tooltip explains what it needs (before it said only “monitoring”).",
            "The library’s controllers are off until fan control is done - their HID/serial threads spin for nothing.",
        ]),
        ([
            "All drives are one channel on the console, “Drives”, with one narrow temperature meter per drive and the hottest drive below; in the solo panel the drive is chosen with the buttons Disk 1, Disk 2…",
        ], [
            "The console scrolls with the mouse wheel when it does not fit the window.",
        ]),
        ([
            "Console: the computer is a mixing desk, and the processor, graphics card, memory, every drive and the fans are channels, each with two VU meters (e.g. load and temperature) and a peak that holds and then slowly falls.",
            "Solo panel: the chosen channel on the right, with a chart, bars for all processor threads and a sensor table (Now, Min, Avg, Max).",
            "S and M buttons on every channel: S puts it on the right, M folds it into a narrow strip, and the program remembers it.",
            "A new measurement: the commit charge (how much memory is promised from RAM and the pagefile together), as the RAM channel’s second meter.",
            "A header with the reading rhythm (♩ 1 s), the monitoring state and a settings button; the settings open in place of the solo panel.",
        ], [
            "Flat buttons with slightly rounded corners instead of raised pills.",
            "Messages and warnings quietly in the status bar instead of a yellow strip across the whole window.",
            "Fewer font sizes and corner radii, no cards inside cards: everything looks calmer.",
        ]),
        ([
            "A drive’s temperature turns yellow and red by the limits the drive itself reports, and those limits are listed under their own title “Limits reported by the device”.",
        ], [
            "A drive’s “critical limit” (e.g. 84 °C) is no longer red as if the drive were hot - it is a limit, not a measurement.",
            "Drive sensors in Serbian: Temperature, Sensor temperature 1, Spare blocks, Wear, Total read and written, Read and write speed, Activity.",
            "Total read and written is shown in GB and TB (it was wrongly in MB/s), and the drive’s read and write speed is now shown.",
        ]),
        ([
            "A new look: the program icon in the header, icons in the left column, a coloured state label (real sensors, full monitoring, sample data), raised buttons and a clear “What is new”.",
            "The tiles on top also show the sensor’s name, and the list is grouped by kind (Temperatures, Clocks, Power…) with a fill bar; a high temperature turns yellow and a too-high one red.",
            "The chart: hover shows the value and how long ago it was read, below it says how far back it goes (“2 min ago”), and next to min and max stand the average and the current value.",
            "Sensors that never gave a number (they need the driver) are collected under the list: “30 more sensors without a value”, one click shows them all.",
            "Changing the refresh rate (1, 2 or 5 s) applies at once, without a restart.",
        ], [
            "The “Processor” tile without the driver shows the load instead of “—”.",
            "Cores go in order 1, 2, 3 … 10, 11, 12, not 1, 10, 11, 12, 2.",
            "Memory from a gigabyte up is shown in GB (15.3 GB instead of 15698 MB).",
            "The processor’s voltage and power without the driver are “—”: the library then gave a made-up 1.550 V.",
            "Sample runs and screenshots no longer change the saved settings, even when “Save” is pressed.",
            "“Delete history” asks first, deletes even when keeping history is off, and says if it failed.",
            "The helper gets up to 10 seconds to answer, and its connection with the window has explicitly written rights.",
            "A slow sensor reading no longer starts a second reading over the first.",
            "Screenshots (--snimak) have no white strip at the bottom.",
        ]),
        ([
            "The window opens at once and the sensors are read in the background - the program no longer stops at “Not responding” while it looks for the driver, the helper or the database.",
            "The graphics card in Serbian: Temperature, Hotspot, VRAM used, Load, Core and memory clock, Power, Fan, Voltage - and VRAM used in percent, computed from used and total.",
            "The chart has a soft fill under the line and round axes (30, 40, 50, 60, 70), so values read at a glance.",
        ], [
            "The history is written outside the lock the window waits on: a database write can no longer freeze the picture.",
            "Starting the helper runs on a background thread, so even Windows’ permission question does not block the window.",
        ]),
        ([
            "Full monitoring: a helper starts as administrator and reads the processor temperature, power, voltage, fans and SMART, while the window stays an ordinary user.",
            "An “Enable full monitoring” button in the warning strip and a “Real sensors · helper” label in the header.",
        ], [
            "The chart opens the first sensor that has a value by itself, narrow-range axes get decimals, and the chosen pill and the checkbox are readable on the dark background.",
        ]),
        ([
            "The first form of the program: screens for the processor, graphics, memory, drives and cooling, with values, minimum and maximum and a chart of the latest samples.",
            "Reading real sensors through LibreHardwareMonitor: temperature, clock, load, power, voltage, fans, SMART.",
            "History in an SQLite database: written once a minute, and anything older than the chosen number of days deleted.",
            "Sample data for running without an administrator and for screenshots, and a fan curve with a check (not yet sent to the hardware).",
        ], []),
    ];

    /// <summary>The English items of entry <paramref name="redni"/>, or null when there are none (a test makes sure there are).</summary>
    internal static (string[] Nove, string[] Dorade)? Engleski(int redni) =>
        redni >= 0 && redni < PoEngleski.Length ? PoEngleski[redni] : null;

    /// <summary>For the test: how many English entries there are, and their items.</summary>
    public static IReadOnlyList<(string[] Nove, string[] Dorade)> SviEngleski => PoEngleski;
}
