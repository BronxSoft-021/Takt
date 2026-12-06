using Takt.Testovi;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// The program's own culture: a test must format numbers the way the program does (52,8 and not 52.8).
Takt.Merenje.Format.PostaviKulturu();

// Everything temporary stays inside the test's own output folder.
var radni = Path.Combine(AppContext.BaseDirectory, "privremeno");
if (Directory.Exists(radni)) Directory.Delete(radni, true);
Directory.CreateDirectory(radni);
Environment.SetEnvironmentVariable("TAKT_PODACI", Path.Combine(radni, "podaci"));
Spisak.Radni = radni;

// Our own pipe: the installed service holds the real one ("BronxSoftTakt-nadzor"), and a test must neither talk
// to it nor fight it for the name. Child processes (the helper test) inherit this.
Environment.SetEnvironmentVariable("TAKT_CEV", "BronxSoftTakt-test-" + Environment.ProcessId);
// And our own frame-event session: taking the service's by its name stopped its FPS (30. 11. 2026).
Environment.SetEnvironmentVariable("TAKT_KADROVI", "BronxSoftTakt-kadrovi-test-" + Environment.ProcessId);
// And our own Run value: the user's "BronxSoft Takt" is never touched (a stopped run once deleted it, 2. 12. 2026).
Environment.SetEnvironmentVariable("TAKT_POKRETANJE", "BronxSoft Takt (test " + Environment.ProcessId + ")");

// What the real hardware says right now: Testovi --popis [fajl]. Run as administrator for the full list.
if (args.Length >= 1 && args[0] == "--popis")
    return Popis.Senzora(args.Length >= 2 ? args[1] : Path.Combine(radni, "popis.txt"));

// The sensor list in Serbian and in English, and what differs (a name that merges in one language):
// Testovi --jezici.
if (args.Length >= 1 && args[0] == "--jezici")
{
    List<string> Spisak(string jezik)
    {
        Takt.Tekst.Postavi(jezik);
        using var izvor = new Takt.Sistem.SlozeniIzvor(new Takt.Sistem.LhmIzvor(), new Takt.Sistem.RamIzvor());
        return izvor.Senzori.Select(s => $"{s.Kljuc.Tekst} | {s.Uredjaj} | {s.Ime}").ToList();
    }
    var sr = Spisak("sr");
    var en = Spisak("en");
    Console.WriteLine($"sr: {sr.Count}, en: {en.Count}");
    var kljuceviEn = en.Select(r => r.Split(" | ")[0]).ToHashSet();
    foreach (var r in sr.Where(r => !kljuceviEn.Contains(r.Split(" | ")[0]))) Console.WriteLine("samo sr: " + r);
    var kljuceviSr = sr.Select(r => r.Split(" | ")[0]).ToHashSet();
    foreach (var r in en.Where(r => !kljuceviSr.Contains(r.Split(" | ")[0]))) Console.WriteLine("samo en: " + r);
    return 0;
}

// What holds the graphics card and the processor right now ("Pre igre"): Testovi --pozadina.
if (args.Length >= 1 && args[0] == "--pozadina")
{
    var sat = System.Diagnostics.Stopwatch.StartNew();
    var programi = Takt.Sistem.PozadinaIgre.Izmeri(null);
    foreach (var p in programi) Console.WriteLine($"{p.Ime}: {p.VramMb:0} MB VRAM, {p.GpuProcenat:0.0} % GPU, {p.CpuProcenat:0.0} % CPU");
    Console.WriteLine(Takt.Sistem.PozadinaIgre.Opis(programi));
    Console.WriteLine($"{sat.ElapsedMilliseconds} ms");
    return 0;
}

// How long one reading takes: Testovi --meri [n]. The number to compare after a change.
if (args.Length >= 1 && args[0] == "--meri")
    return MerenjeSenzora.Pokreni(args.Length >= 2 && int.TryParse(args[1], out int merenja) ? merenja : 20);

// Moves an existing history folder onto the stable sensor keys: Testovi --prebaci <folder>.
if (args.Length >= 2 && args[0] == "--prebaci")
    return Prebacivanje.Pokreni(args[1]);

// What each drive says about its own health: Testovi --zdravlje (as administrator for every drive).
if (args.Length >= 1 && args[0] == "--zdravlje")
    return ZdravljeIspis.Pokreni();

bool windows = args.FirstOrDefault() == "--windows";
var filter = windows ? args.ElementAtOrDefault(1) : args.FirstOrDefault();
int pali = 0, ukupno = 0;

foreach (var (ime, test) in Spisak.Svi)
{
    if (windows && !Spisak.WindowsIntegracije.Contains(test)) continue;
    if (filter != null && !ime.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
    ukupno++;
    try
    {
        await test();
        Console.WriteLine($"OK    {ime}");
    }
    catch (Exception ex)
    {
        pali++;
        Console.WriteLine($"PAO   {ime}: {ex.Message}");
    }
}

Console.WriteLine($"\n{ukupno - pali}/{ukupno} prošlo");
return pali == 0 ? 0 : 1;

