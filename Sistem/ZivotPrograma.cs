using System.Globalization;

namespace Takt.Sistem;

/// <summary>
/// When the window program started and why it stopped, in the log (1. 12. 2026: Takt was found closed one
/// morning and nothing said why - no crash in Windows' logs, no line of its own). Every start and every exit
/// write a line with the reason (the tray's "Izlaz", X, Windows shutting down, a crash). A program killed from
/// outside cannot write anything, so a small file is touched every minute while Takt runs and removed on a clean
/// exit: if it is still there at the next start, the log says the last run ended without a word, and about when.
/// </summary>
public static class ZivotPrograma
{
    public static readonly TimeSpan Otkucaj = TimeSpan.FromMinutes(1);

    private static string _fajl = Path.Combine(Putanje.Podaci, "radi.txt");
    private static DateTime _pocetak;
    private static Timer? _sat;
    private static string? _razlog;
    private static bool _zavrseno;

    /// <summary>The file the heartbeat goes to; a test points it elsewhere.</summary>
    public static string Fajl
    {
        get => _fajl;
        set => _fajl = value;
    }

    /// <summary>The run started: says how, and what the file left by the run before says.</summary>
    public static void Pocni(string kako, DateTime? sada = null)
    {
        _pocetak = sada ?? DateTime.Now;
        _razlog = null;
        _zavrseno = false;

        if (PrethodniNijeUredan() is { } poruka) Dnevnik.Upisi(poruka);
        Dnevnik.Upisi($"Prozor: pokrenut {Izmene.Trenutna.Oznaka} ({kako}), proces {Environment.ProcessId}.");

        Otkucaj_();
        _sat?.Dispose();
        _sat = new Timer(_ => Otkucaj_(), null, Otkucaj, Otkucaj);
    }

    /// <summary>Why the program is about to stop; the first reason given wins (a crash during shutdown stays a shutdown).</summary>
    public static void Razlog(string razlog) => _razlog ??= razlog;

    /// <summary>The run ends: one line with the reason and how long it ran; the heartbeat file goes.</summary>
    public static void Kraj(int kod, DateTime? sada = null)
    {
        if (_zavrseno) return;
        _zavrseno = true;
        _sat?.Dispose();
        _sat = null;

        var trajanje = (sada ?? DateTime.Now) - _pocetak;
        Dnevnik.Upisi($"Prozor: ugašen - {_razlog ?? "razlog nepoznat"}, kod {kod}, radio {Trajanje(trajanje)}.");
        try { File.Delete(_fajl); } catch { /* the next start will only report it once */ }
    }

    /// <summary>
    /// The heartbeat file of a run that never reached <see cref="Kraj"/>: "started at …, last seen at …". Null when
    /// the last run ended cleanly. Public for a test.
    /// </summary>
    public static string? PrethodniNijeUredan()
    {
        try
        {
            if (!File.Exists(_fajl)) return null;
            var delovi = File.ReadAllText(_fajl).Split('|');
            var poslednji = File.GetLastWriteTime(_fajl);
            string pokrenut = delovi.Length >= 2 && DateTime.TryParse(delovi[1], CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var p) ? $"{p:d. M. HH:mm}" : "?";
            return $"Prozor: prethodni put (pokrenut {pokrenut}) nije uredno ugašen - nestao je bez zapisa " +
                   $"(ugašen spolja, pao bez traga ili je računar ugašen naglo), posle {poslednji:d. M. HH:mm}, " +
                   $"a pre {poslednji.Add(Otkucaj):HH:mm}.";
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Prethodni rad", ex);
            return null;
        }
    }

    private static int _otkucaja;

    /// <summary>
    /// "Memorija: radni skup 250 MB, privatno 180 MB, .NET 45 MB" two minutes after the start and then every
    /// hour (2. 12. 2026): how much the window holds, and how much of it is our own objects.
    /// </summary>
    public static string MemorijaTekst()
    {
        using var ja = System.Diagnostics.Process.GetCurrentProcess();
        long net = GC.GetTotalMemory(false);
        return $"Memorija: radni skup {ja.WorkingSet64 / 1048576} MB, privatno {ja.PrivateMemorySize64 / 1048576} MB, " +
               $".NET {net / 1048576} MB (GC {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}).";
    }

    private static void Otkucaj_()
    {
        if (++_otkucaja is 2 || _otkucaja % 60 == 2)
        {
            try { Dnevnik.Upisi(MemorijaTekst()); } catch { }
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_fajl)!);
            File.WriteAllText(_fajl, $"{Environment.ProcessId}|{_pocetak.ToString("O", CultureInfo.InvariantCulture)}");
        }
        catch
        {
            // A heartbeat that fails once costs nothing; the next minute tries again.
        }
    }

    private static string Trajanje(TimeSpan t) => t.TotalHours >= 1
        ? $"{(int)t.TotalHours} h {t.Minutes} min"
        : t.TotalMinutes >= 1 ? $"{t.Minutes} min" : $"{t.Seconds} s";
}
