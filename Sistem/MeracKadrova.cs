using System.Diagnostics;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

namespace Takt.Sistem;

/// <summary>
/// Frames per second of every program that draws, from Windows' own events (ETW) - the same events PresentMon
/// reads, and like it nothing is put into the game: no injection, no overlay, so anti-cheat has nothing to see.
/// Each "Present" of DXGI (DirectX 10-12, also Vulkan/OpenGL games presented through DXGI) and of Direct3D 9 is
/// one frame. Needs administrator, so the service and the helper run it, never the window.
/// </summary>
public sealed class MeracKadrova : IDisposable
{
    /// <summary>Microsoft-Windows-DXGI; event 42 = Present start, 55 = PresentMultiplaneOverlay start.</summary>
    public static readonly Guid Dxgi = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

    /// <summary>Microsoft-Windows-D3D9; event 1 = Present start (older games and emulators).</summary>
    public static readonly Guid D3d9 = new("783ACA0A-790E-4D7F-8451-AA850511C6B9");

    /// <summary>
    /// The session's name. Tests get their own (TAKT_KADROVI): on 30. 11. 2026 a test run took the service's session
    /// by its name and stopped it on exit - the user is in "Performance Log Users", so even an unelevated test may -
    /// and the service counted no frame, and saw no game, until it was restarted.
    /// </summary>
    public static string ImeSesije => Environment.GetEnvironmentVariable("TAKT_KADROVI") is { Length: > 0 } ime
        ? ime : "BronxSoftTakt-kadrovi";

    /// <summary>
    /// This counter's own session: the service's is <see cref="ImeSesije"/>, the helper and an elevated window add
    /// their role. On 1. 12. 2026 a helper started while the service was being reinstalled kept running beside it,
    /// both under one name - each start closed the other's session, every five seconds.
    /// </summary>
    public string NazivSesije { get; }

    /// <param name="uloga">Null for the service; "pomocnik" or "prozor" otherwise.</param>
    public MeracKadrova(string? uloga = null) => NazivSesije = uloga is null ? ImeSesije : $"{ImeSesije}-{uloga}";

    /// <summary>How often the session is checked to still exist (someone may stop it from outside).</summary>
    public static readonly TimeSpan Provera = TimeSpan.FromSeconds(30);

    private readonly object _brava = new();
    private readonly Dictionary<int, Proces> _procesi = [];
    private TraceEventSession? _sesija;
    private Thread? _nit;
    private volatile bool _gasi;
    private volatile bool _nestala;
    private long _poslednjiTik;
    private DateTime _provereno = DateTime.UtcNow;

    /// <summary>How many times the session had to be started again (for a test and the log).</summary>
    public int Ponovo { get; private set; }

    /// <summary>Why measuring does not run (no administrator, Windows refused), or null.</summary>
    public string? Greska { get; private set; }

    private sealed class Proces
    {
        public readonly Queue<double> Kadrovi = new();      // time of each frame, ms, last ~10 s
        public string Ime = "";
        public string? Putanja;
        public readonly Guid IzvorZastoja = Guid.NewGuid();
        public double ZastojiObradjeniDo = double.NegativeInfinity;
        public int UkupnoZastoja;
    }

    public void Pokreni()
    {
        try
        {
            _sesija = NovaSesija();
            _nit = new Thread(Citaj) { IsBackground = true, Name = "Takt kadrovi" };
            _nit.Start();
            Dnevnik.Upisi("Kadrovi: merenje FPS-a radi (ETW, DXGI i D3D9).");
        }
        catch (Exception ex)
        {
            Greska = "FPS se ne meri: " + ex.Message;
            Dnevnik.Greska("Kadrovi: pokretanje", ex);
            _sesija?.Dispose();
            _sesija = null;
        }
    }

    /// <summary>Whether counting works now, for the window's "FPS radi".</summary>
    public Protokol.StanjeKadrova Zdravlje()
    {
        long tik = Volatile.Read(ref _poslednjiTik);
        bool radi = Greska is null && _sesija is not null && _nit is { IsAlive: true } && !_nestala;
        return new Protokol.StanjeKadrova(radi, tik == 0 ? -1 : Math.Round((Environment.TickCount64 - tik) / 1000.0, 1));
    }

    private TraceEventSession NovaSesija()
    {
        // A session left over from a crashed run keeps the name: close it first.
        try { TraceEventSession.GetActiveSession(NazivSesije)?.Dispose(); } catch { }

        var sesija = new TraceEventSession(NazivSesije) { StopOnDispose = true };
        sesija.EnableProvider(Dxgi, TraceEventLevel.Informational, ulong.MaxValue);
        sesija.EnableProvider(D3d9, TraceEventLevel.Informational, ulong.MaxValue);
        sesija.Source.AllEvents += NaDogadjaj;
        return sesija;
    }

    /// <summary>
    /// Reads the events until the program closes. When the session ends without being asked to - another
    /// program stopped it, or took its name - it is started again: before 30. 11. 2026 the thread simply ended,
    /// and from then on no game was ever seen.
    /// </summary>
    private void Citaj()
    {
        while (!_gasi)
        {
            var sesija = _sesija;
            try
            {
                sesija?.Source.Process();
            }
            catch (Exception ex)
            {
                Dnevnik.Greska("Kadrovi: čitanje događaja", ex);
            }

            if (_gasi) break;
            Dnevnik.Upisi("Kadrovi: Windowsova sesija događaja je prekinuta spolja; pokrećem je ponovo.");
            try { sesija?.Dispose(); } catch { }

            for (int i = 0; i < 10 && !_gasi; i++) Thread.Sleep(500);
            if (_gasi) break;
            try
            {
                _sesija = NovaSesija();
                lock (_brava)
                {
                    _procesi.Clear();
                    _poslednjiDogadjaj = 0;
                    _odPoslednjeg.Reset();
                }
                _nestala = false;
                Ponovo++;
                Dnevnik.Upisi("Kadrovi: merenje FPS-a ponovo radi.");
            }
            catch (Exception ex)
            {
                _sesija = null;
                Dnevnik.Greska("Kadrovi: ponovno pokretanje", ex);
                for (int i = 0; i < 60 && !_gasi; i++) Thread.Sleep(500);
            }
        }
    }

    /// <summary>
    /// Every <see cref="Provera"/>: is the session still in Windows' list? Stopped from outside, it sometimes
    /// leaves the reading thread waiting; stopping the reading lets <see cref="Citaj"/> start it again.
    /// </summary>
    private void ProveriSesiju()
    {
        if (_sesija is not { } sesija || DateTime.UtcNow - _provereno < Provera) return;
        _provereno = DateTime.UtcNow;
        try
        {
            if (!TraceEventSession.GetActiveSessionNames().Contains(NazivSesije))
            {
                _nestala = true;
                sesija.Source.StopProcessing();
            }
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Kadrovi: provera sesije", ex);
        }
    }

    private long _svih;
    private readonly HashSet<string> _vrste = [];

    private void NaDogadjaj(TraceEvent dogadjaj)
    {
        Volatile.Write(ref _poslednjiTik, Environment.TickCount64);
        int id = (int)dogadjaj.ID;

        // Which kinds of events arrive at all (first twenty, once): if frames are never counted, the log says
        // whether Windows sends nothing or sends them under other numbers.
        Interlocked.Increment(ref _svih);
        string vrsta = (dogadjaj.ProviderGuid == Dxgi ? "DXGI" : "D3D9") + ":" + id;
        lock (_vrste)
            if (_vrste.Count < 20 && _vrste.Add(vrsta))
                Dnevnik.Upisi($"Kadrovi: prvi događaj {vrsta} ({dogadjaj.EventName}) od procesa {dogadjaj.ProcessID}.");
        bool kadar = (dogadjaj.ProviderGuid == Dxgi && id is 42 or 55) || (dogadjaj.ProviderGuid == D3d9 && id == 1);
        if (!kadar) return;

        Zabelezi(dogadjaj.ProcessID, dogadjaj.TimeStampRelativeMSec);
    }

    // The event clock against the wall clock: the newest event time and when it arrived. Windows hands real-time
    // events over in buffers, about a second late, so "now" is worked out from the events themselves.
    private double _poslednjiDogadjaj;
    private readonly Stopwatch _odPoslednjeg = new();
    private long _dogadjaja;
    private DateTime _brojanoOd = DateTime.UtcNow;

    /// <summary>One frame of one program. Public for a test, which feeds made-up frames.</summary>
    public void Zabelezi(int pid, double ms)
    {
        lock (_brava)
        {
            if (!_procesi.TryGetValue(pid, out var proces))
                _procesi[pid] = proces = new Proces();
            proces.Kadrovi.Enqueue(ms);
            while (proces.Kadrovi.Count > 0 && ms - proces.Kadrovi.Peek() > 10_000) proces.Kadrovi.Dequeue();

            _dogadjaja++;
            if (ms >= _poslednjiDogadjaj)
            {
                _poslednjiDogadjaj = ms;
                _odPoslednjeg.Restart();
            }
        }
    }

    /// <summary>
    /// The last second of every program that drew, busiest first (at most eight). Each program is measured over
    /// the second before its own newest frame (events arrive in batches, so the newest second may be half
    /// delivered), and is dropped when it has drawn nothing for 2,5 s. <paramref name="sada"/> is the event clock
    /// (ms) to measure against; by default it is worked out from the newest event.
    /// </summary>
    public List<Protokol.Igra> Stanje(double? sada = null)
    {
        ProveriSesiju();
        var rezultat = new List<Protokol.Igra>();
        lock (_brava)
        {
            double sat = sada ?? (_poslednjiDogadjaj + _odPoslednjeg.Elapsed.TotalMilliseconds);

            foreach (var (pid, proces) in _procesi.ToList())
            {
                while (proces.Kadrovi.Count > 0 && sat - proces.Kadrovi.Peek() > 11_000) proces.Kadrovi.Dequeue();
                if (proces.Kadrovi.Count == 0) { _procesi.Remove(pid); continue; }

                var kadrovi = proces.Kadrovi.ToArray();
                double kraj = kadrovi[^1];
                if (sat - kraj > 2500) continue;                      // stopped drawing
                var sekunda = kadrovi.Where(t => kraj - t < 1000).ToArray();
                if (sekunda.Length == 0) continue;

                if (proces.Ime.Length == 0) (proces.Ime, proces.Putanja) = Ime(pid);
                var igra = Izracunaj(pid, proces.Ime, proces.Putanja, kadrovi, sekunda,
                    proces.ZastojiObradjeniDo, out int noviZastoji);
                proces.ZastojiObradjeniDo = kraj;
                proces.UkupnoZastoja += noviZastoji;
                rezultat.Add(igra with { Brojac = new(proces.IzvorZastoja, proces.UkupnoZastoja) });
            }
        }

        // Once per program and run, a line in the log: proof that frames arrive, without a game at hand.
        foreach (var igra in rezultat.Where(i => i.Fps >= 20))
            if (_zapisani.Add(igra.Ime))
                Dnevnik.Upisi($"Kadrovi: {igra.Ime} crta {igra.Fps:0} FPS.");

        // And for the first ten minutes, how many frame events arrived per minute (zero means Windows sends none).
        if (DateTime.UtcNow - _brojanoOd >= TimeSpan.FromMinutes(1) && _brojanja < 10)
        {
            long n;
            lock (_brava) { n = _dogadjaja; _dogadjaja = 0; }
            Dnevnik.Upisi($"Kadrovi: {n} kadrova u poslednjem minutu ({Interlocked.Exchange(ref _svih, 0)} događaja ukupno), " +
                          $"{rezultat.Count} programa sada crta.");
            _brojanoOd = DateTime.UtcNow;
            _brojanja++;
        }

        return rezultat.OrderByDescending(i => i.Fps).Take(8).ToList();
    }

    private readonly HashSet<string> _zapisani = new(StringComparer.OrdinalIgnoreCase);
    private int _brojanja;

    /// <summary>
    /// The numbers of one program: FPS of the last second, average and longest frame in it, the 1 % low over the
    /// last ten seconds (the frame time only 1 % of frames were slower than, as FPS), and stutters - frames more
    /// than 2,5 times the median and longer than 50 ms. Public for a test.
    /// </summary>
    public static Protokol.Igra Izracunaj(int pid, string ime, string? putanja, double[] kadrovi, double[] sekunda) =>
        Izracunaj(pid, ime, putanja, kadrovi, sekunda, double.PositiveInfinity, out _);

    private static Protokol.Igra Izracunaj(int pid, string ime, string? putanja, double[] kadrovi, double[] sekunda,
        double brojanoDo, out int noviZastoji)
    {
        noviZastoji = 0;
        var razmaci = new List<double>(kadrovi.Length);
        for (int i = 1; i < kadrovi.Length; i++) razmaci.Add(kadrovi[i] - kadrovi[i - 1]);

        var razmaciSekunde = new List<double>(sekunda.Length);
        int prvi = Array.IndexOf(kadrovi, sekunda[0]);
        for (int i = Math.Max(1, prvi); i < kadrovi.Length; i++) razmaciSekunde.Add(kadrovi[i] - kadrovi[i - 1]);

        double prosek = razmaciSekunde.Count > 0 ? razmaciSekunde.Average() : 0;
        double najduzi = razmaciSekunde.Count > 0 ? razmaciSekunde.Max() : 0;

        double low1 = 0;
        int zastoji = 0;
        if (razmaci.Count >= 10)
        {
            var sortirano = razmaci.OrderBy(r => r).ToArray();
            double p99 = sortirano[(int)Math.Min(sortirano.Length - 1, Math.Ceiling(sortirano.Length * 0.99) - 1)];
            low1 = p99 > 0 ? 1000 / p99 : 0;

            double medijana = sortirano[sortirano.Length / 2];
            double granica = Math.Max(50, medijana * 2.5);
            zastoji = razmaciSekunde.Count(r => r > granica);
            for (int i = razmaci.Count - 1; i >= 0 && kadrovi[i + 1] > brojanoDo; i--)
                if (razmaci[i] > granica) noviZastoji++;
        }

        return new Protokol.Igra(pid, ime, putanja, sekunda.Length, Math.Round(prosek, 2), Math.Round(najduzi, 2),
            Math.Round(low1, 1), zastoji);
    }

    private static (string Ime, string? Putanja) Ime(int pid)
    {
        try
        {
            using var proces = Process.GetProcessById(pid);
            string? putanja = null;
            try { putanja = proces.MainModule?.FileName; } catch { /* protected or 32-bit: the name is enough */ }
            return (proces.ProcessName, putanja);
        }
        catch
        {
            return ($"proces {pid}", null);
        }
    }

    public void Dispose()
    {
        _gasi = true;
        try
        {
            _sesija?.Dispose();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Kadrovi: zatvaranje", ex);
        }
        _sesija = null;
        _nit?.Join(TimeSpan.FromSeconds(2));
        _nit = null;
    }
}
