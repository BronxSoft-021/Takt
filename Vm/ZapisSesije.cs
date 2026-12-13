using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>One sensor as the recording knows it: the key that finds it again, and the names for the CSV.</summary>
public sealed record SenzorZapisa(string Kljuc, Grupa Grupa, string Uredjaj, string Ime, Jedinica Jedinica);

/// <summary>One second of the game: frames, and every sensor's value (null where it said nothing).</summary>
public sealed record RedZapisa(float Sekunda, float? Fps, float? Low, int Zastoji, float? NajviseMs, float?[] Vrednosti)
{
    public float? Vrednost(int kolona) => kolona >= 0 && kolona < Vrednosti.Length ? Vrednosti[kolona] : null;
}

/// <summary>
/// A game session second by second (14. 12. 2026): every sensor the console has, the frames and the stutters,
/// saved beside the report as "*.snimak.gz". The console plays it back ("Pusti na pultu"), and it is the source of
/// the CSV export. A three-hour game is a few megabytes; only the newest <see cref="Cuvaj"/> recordings are kept,
/// the reports themselves stay.
/// </summary>
public sealed class ZapisSesije
{
    public const string Nastavak = ".snimak.gz";
    public const int Cuvaj = 40;
    private const string Potpis = "TAKT-SNIMAK 1";

    private sealed record Zaglavlje(DateTime Pocetak, string Igra, List<SenzorZapisa> Senzori);

    public ZapisSesije(DateTime pocetak, string igra, IReadOnlyList<SenzorZapisa> senzori, IReadOnlyList<RedZapisa> redovi)
    {
        Pocetak = pocetak;
        Igra = igra;
        Senzori = senzori;
        Redovi = redovi;
    }

    public DateTime Pocetak { get; }
    public string Igra { get; }
    public IReadOnlyList<SenzorZapisa> Senzori { get; }

    /// <summary>In time order.</summary>
    public IReadOnlyList<RedZapisa> Redovi { get; }

    public double Trajanje => Redovi.Count == 0 ? 0 : Redovi[^1].Sekunda;

    /// <summary>The row at <paramref name="sekunda"/>: the last one that is not later.</summary>
    public RedZapisa? Red(double sekunda)
    {
        if (Redovi.Count == 0) return null;
        int lo = 0, hi = Redovi.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (Redovi[mid].Sekunda <= sekunda) lo = mid; else hi = mid - 1;
        }
        return Redovi[lo];
    }

    public void Sacuvaj(string fajl)
    {
        var privremeni = fajl + ".tmp";
        try
        {
            using (var tok = File.Create(privremeni))
            using (var gz = new GZipStream(tok, CompressionLevel.Optimal))
            using (var pisac = new StreamWriter(gz, new UTF8Encoding(false)))
            {
                pisac.WriteLine(Potpis);
                pisac.WriteLine(JsonSerializer.Serialize(new Zaglavlje(Pocetak, Igra, [.. Senzori])));
                var red = new StringBuilder();
                foreach (var r in Redovi)
                {
                    red.Clear();
                    red.Append(Broj(r.Sekunda)).Append('\t').Append(Broj(r.Fps)).Append('\t').Append(Broj(r.Low))
                       .Append('\t').Append(r.Zastoji).Append('\t').Append(Broj(r.NajviseMs));
                    foreach (var v in r.Vrednosti) red.Append('\t').Append(Broj(v));
                    pisac.WriteLine(red);
                }
            }
            File.Move(privremeni, fajl, overwrite: true);
        }
        finally
        {
            File.Delete(privremeni);
        }
    }

    public static ZapisSesije Ucitaj(string fajl)
    {
        using var tok = File.OpenRead(fajl);
        using var gz = new GZipStream(tok, CompressionMode.Decompress);
        using var citac = new StreamReader(gz, Encoding.UTF8);
        if (citac.ReadLine() != Potpis) throw new InvalidDataException("Nije Taktov snimak sesije.");
        var zaglavlje = JsonSerializer.Deserialize<Zaglavlje>(citac.ReadLine() ?? "")
                        ?? throw new InvalidDataException("Snimak nema zaglavlje.");

        var redovi = new List<RedZapisa>();
        while (citac.ReadLine() is { } linija)
        {
            var d = linija.Split('\t');
            if (d.Length < 5) continue;
            var vrednosti = new float?[d.Length - 5];
            for (int i = 5; i < d.Length; i++) vrednosti[i - 5] = Procitaj(d[i]);
            redovi.Add(new RedZapisa(Procitaj(d[0]) ?? 0, Procitaj(d[1]), Procitaj(d[2]),
                int.TryParse(d[3], CultureInfo.InvariantCulture, out var z) ? z : 0, Procitaj(d[4]), vrednosti));
        }
        return new ZapisSesije(zaglavlje.Pocetak, zaglavlje.Igra, zaglavlje.Senzori, redovi);
    }

    /// <summary>
    /// The session as a table for Excel: one row per second, the time of day, frames, stutters, then every sensor
    /// as "Device · Sensor (unit)". Semicolons and the decimal mark of the program's language, so Excel in that
    /// language opens it in columns without asking.
    /// </summary>
    public void IzveziCsv(string fajl)
    {
        var kultura = Format.Kultura;
        string sep = ";";
        var sb = new StringBuilder();
        sb.Append(Tekst.T("Vreme")).Append(sep).Append(Tekst.T("Sekunda")).Append(sep).Append("FPS").Append(sep).Append("1% low")
          .Append(sep).Append(Tekst.T("Zastoji")).Append(sep).Append(Tekst.T("Najduži kadar (ms)"));
        foreach (var s in Senzori)
            sb.Append(sep).Append(Csv($"{s.Uredjaj} · {s.Ime} ({Format.Oznaka(s.Jedinica)})"));
        sb.AppendLine();

        foreach (var r in Redovi)
        {
            sb.Append(Pocetak.AddSeconds(r.Sekunda).ToString("HH:mm:ss", CultureInfo.InvariantCulture)).Append(sep)
              .Append(r.Sekunda.ToString("0", kultura)).Append(sep)
              .Append(r.Fps?.ToString("0.#", kultura)).Append(sep)
              .Append(r.Low?.ToString("0.#", kultura)).Append(sep)
              .Append(r.Zastoji).Append(sep)
              .Append(r.NajviseMs?.ToString("0.#", kultura));
            for (int i = 0; i < Senzori.Count; i++)
                sb.Append(sep).Append(r.Vrednost(i)?.ToString("0.##", kultura));
            sb.AppendLine();
        }

        // A BOM, or Excel reads "Opterećenje" as "OpterÄ‡enje".
        File.WriteAllText(fajl, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Csv(string tekst) =>
        tekst.Contains(';') || tekst.Contains('"') ? "\"" + tekst.Replace("\"", "\"\"") + "\"" : tekst;

    private static string Broj(float? v) => v is { } x && float.IsFinite(x) ? x.ToString("0.##", CultureInfo.InvariantCulture) : "";

    private static float? Procitaj(string s) =>
        s.Length > 0 && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
}

/// <summary>Gathers a <see cref="ZapisSesije"/> second by second while a game is recorded.</summary>
public sealed class SakupljacZapisa
{
    private readonly Dictionary<string, int> _kolone = new(StringComparer.Ordinal);
    private readonly List<SenzorZapisa> _senzori = [];
    private readonly List<RedZapisa> _redovi = [];
    private IReadOnlyList<Senzor>? _poslednjaLista;
    private int[] _mapa = [];

    /// <summary>
    /// One reading. The source's list can change during a game (the service came up): new sensors get new columns,
    /// earlier rows simply have nothing in them.
    /// </summary>
    public void Dodaj(double sekunda, double? fps, double? low, int zastoji, double? najviseMs, Snimak? snimak, IReadOnlyList<Senzor>? senzori)
    {
        float?[] vrednosti = [];
        if (snimak is not null && senzori is not null)
        {
            if (!ReferenceEquals(senzori, _poslednjaLista))
            {
                _poslednjaLista = senzori;
                _mapa = new int[senzori.Count];
                for (int i = 0; i < senzori.Count; i++)
                {
                    var s = senzori[i];
                    var kljuc = s.Kljuc.Tekst;
                    if (!_kolone.TryGetValue(kljuc, out int kolona))
                    {
                        kolona = _senzori.Count;
                        _kolone[kljuc] = kolona;
                        _senzori.Add(new SenzorZapisa(kljuc, s.Grupa, s.Uredjaj, s.Ime, s.Jedinica));
                    }
                    _mapa[i] = kolona;
                }
            }

            vrednosti = new float?[_senzori.Count];
            for (int i = 0; i < _mapa.Length; i++)
                if (snimak.Ovo(i) is { } v && double.IsFinite(v)) vrednosti[_mapa[i]] = (float)v;
        }

        _redovi.Add(new RedZapisa((float)Math.Round(sekunda, 1), (float?)fps, (float?)low, zastoji, (float?)najviseMs, vrednosti));
    }

    public int Broj => _redovi.Count;

    public ZapisSesije? Gotov(DateTime pocetak, string igra) =>
        _redovi.Count == 0 || _senzori.Count == 0 ? null : new ZapisSesije(pocetak, igra, [.. _senzori], [.. _redovi]);

    public void Ocisti()
    {
        _kolone.Clear();
        _senzori.Clear();
        _redovi.Clear();
        _poslednjaLista = null;
        _mapa = [];
    }
}
