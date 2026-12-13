namespace Takt.Vm;

/// <summary>
/// "Zašto je seckalo" (14. 12. 2026): for every stutter, what the computer was doing at that moment - VRAM full, a
/// thread at 100 %, the game reading from its drive, the memory nearly full, a part at its heat limit - and for
/// comparison how much of the whole game each of those lasted. A cause is named only when the stutters lean on it
/// clearly more than the game as a whole did: a VRAM that is full all evening explains nothing about the one
/// minute that stuttered. Saved with the session report; older reports read it as null.
/// </summary>
public sealed record UzrociZastoja(
    int Zastoja, int Sekundi,
    int Vram, int VramSekundi,
    int Jezgro, int JezgroSekundi,
    int Disk, int DiskSekundi,
    int Ram, int RamSekundi,
    int Toplota, int ToplotaSekundi,
    double? GrafikaProsek, double? ProcesorProsek)
{
    /// <summary>Fewer stutters than this are noise: nothing is said about their cause.</summary>
    public const int Najmanje = 3;

    public bool ImaZastoja => Zastoja >= Najmanje;

    /// <summary>The section's title: why it stuttered, or (no stutters) what held the frames.</summary>
    public string Naslov => ImaZastoja ? Tekst.T("ZAŠTO JE SECKALO") : Tekst.T("ŠTA JE DRŽALO KADROVE");

    /// <summary>The causes, the strongest first, then what held the frames; plain sentences.</summary>
    public IReadOnlyList<string> Objasnjenje
    {
        get
        {
            var recenice = new List<string>();
            if (ImaZastoja)
            {
                var uzroci = new (int Broj, int Sekundi, string Tekst)[]
                {
                    (Vram, VramSekundi, "{0} od {1} zastoja bilo je dok je VRAM bio pun (95 % i više): igri ponestaje memorije grafičke. Pomaže niži kvalitet tekstura ili niža rezolucija."),
                    (Disk, DiskSekundi, "{0} od {1} zastoja bilo je dok je igra čitala sa svog diska (učitavanje sveta ili nivoa). Igri na bržem disku (NVMe) to manje smeta."),
                    (Jezgro, JezgroSekundi, "{0} od {1} zastoja bilo je dok je jedno jezgro procesora bilo na 100 %: procesor tada nije stizao. Pomaže manje gužve, senki i daljine pogleda ili ograničenje kadrova."),
                    (Ram, RamSekundi, "{0} od {1} zastoja bilo je dok je radna memorija bila skoro puna (90 % i više): Windows je tada prebacivao na disk. Zatvori programe u pozadini."),
                    (Toplota, ToplotaSekundi, "{0} od {1} zastoja bilo je dok je procesor ili grafička bila na granici toplote: deo tada sam usporava. Proveri hlađenje i prašinu."),
                };

                foreach (var u in uzroci.Where(u => Vazan(u.Broj, u.Sekundi)).OrderByDescending(u => u.Broj))
                    recenice.Add(Tekst.P(u.Tekst, u.Broj, Zastoja));

                if (recenice.Count == 0)
                    recenice.Add(Tekst.T("Zastoji se ne poklapaju ni sa punim VRAM-om, ni sa diskom, ni sa procesorom, ni sa toplotom: najčešće je to sama igra (prevođenje shadera, učitavanje) ili drajver. Ako seče uvek na istom mestu, to je igra."));
            }

            if (Usko() is { } usko) recenice.Add(usko);
            return recenice;
        }
    }

    /// <summary>
    /// A cause counts when at least a quarter of the stutters came with it, and either it lasted much less of the
    /// game than its share of the stutters (it leans on them), or it lasted most of the game anyway.
    /// </summary>
    private bool Vazan(int broj, int sekundi)
    {
        if (Zastoja == 0 || broj < 2) return false;
        double udeo = (double)broj / Zastoja;
        double vreme = Sekundi > 0 ? (double)sekundi / Sekundi : 0;
        return udeo >= 0.25 && (udeo >= 1.5 * vreme || vreme >= 0.5);
    }

    /// <summary>What held the frames: the graphics card (as it should), one thread, or a frame limit.</summary>
    private string? Usko()
    {
        if (Sekundi < 60 || GrafikaProsek is not { } g) return null;
        double jezgro = (double)JezgroSekundi / Sekundi;

        if (g >= 90)
            return Tekst.P("Grafička je radila skoro punom snagom (prosečno {0} %): kadrove je ograničavala grafička, kako i treba.", g.ToString("0"));
        if (jezgro >= 0.3)
            return Tekst.P("Grafička je radila prosečno {0} %, a jedno jezgro je {1} % vremena bilo na 100 %: kadrove je ograničavao procesor.",
                g.ToString("0"), (jezgro * 100).ToString("0"));
        if (g < 75)
            return Tekst.P("Ni grafička (prosečno {0} %) ni procesor nisu bili do kraja opterećeni: kadrove verovatno drži ograničenje (V-Sync ili limit u igri).", g.ToString("0"));
        return null;
    }
}

/// <summary>Gathers <see cref="UzrociZastoja"/> reading by reading.</summary>
public sealed class SakupljacUzroka
{
    /// <summary>The game's drive reads faster than this: it is loading.</summary>
    public const double DiskCita = 30;

    private int _zastoja, _sekundi;
    private readonly int[] _broj = new int[5], _vreme = new int[5];
    private readonly bool[] _pre = new bool[5];
    private double _zbirGrafike, _zbirProcesora;
    private int _grafike, _procesora;

    /// <summary>
    /// One reading. A stutter is counted against what was true at this reading or the one before it: the frames
    /// the service counts belong to the second that just ended, the sensors were read at its end.
    /// </summary>
    public void Dodaj(int zastoji, bool vram, bool jezgro, bool disk, bool ram, bool toplota, double? grafika, double? procesor)
    {
        bool[] sada = [vram, jezgro, disk, ram, toplota];
        _sekundi++;
        _zastoja += zastoji;
        for (int i = 0; i < sada.Length; i++)
        {
            bool tada = sada[i] || _pre[i];
            if (tada) _vreme[i]++;
            if (tada) _broj[i] += zastoji;
            _pre[i] = sada[i];
        }

        if (grafika is { } g) { _zbirGrafike += g; _grafike++; }
        if (procesor is { } p) { _zbirProcesora += p; _procesora++; }
    }

    public UzrociZastoja? Gotovi() => _sekundi == 0 ? null : new UzrociZastoja(
        _zastoja, _sekundi,
        _broj[0], _vreme[0], _broj[1], _vreme[1], _broj[2], _vreme[2], _broj[3], _vreme[3], _broj[4], _vreme[4],
        _grafike > 0 ? Math.Round(_zbirGrafike / _grafike, 1) : null,
        _procesora > 0 ? Math.Round(_zbirProcesora / _procesora, 1) : null);

    public void Ocisti()
    {
        _zastoja = _sekundi = _grafike = _procesora = 0;
        _zbirGrafike = _zbirProcesora = 0;
        Array.Clear(_broj);
        Array.Clear(_vreme);
        Array.Clear(_pre);
    }
}
