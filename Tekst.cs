using System.Globalization;
using Takt.Merenje;

namespace Takt;

/// <summary>
/// The program's two languages. Serbian is the source: every text in the code is written in Serbian and
/// <see cref="T"/> gives the English one from a table - a text missing from the table stays Serbian, which is a
/// visible gap rather than a blank screen. The numbers follow the language too (52,8 and not 52.8).
/// </summary>
public static class Tekst
{
    public const string Srpski = "sr";
    public const string Engleski = "en";

    /// <summary>"sr" or "en"; Serbian unless the user chose English.</summary>
    public static string Jezik { get; private set; } = Srpski;

    public static bool JeEngleski => Jezik == Engleski;

    /// <summary>Called once at start, before anything is shown or written.</summary>
    public static void Postavi(string? jezik)
    {
        Jezik = jezik == Engleski ? Engleski : Srpski;

        // A Serbian program writes 52,8 and 19. 11. 2026; an English one writes 52.8 and 19/11/2026.
        var kultura = CultureInfo.GetCultureInfo(JeEngleski ? "en-GB" : "sr-Latn-RS");
        Format.PostaviKulturu(kultura);
        CultureInfo.CurrentCulture = kultura;
        CultureInfo.CurrentUICulture = kultura;
    }

    /// <summary>
    /// The text in the chosen language. <paramref name="srpski"/> is the key: the Serbian text as written in the
    /// code. Unknown text comes back as it was, so a forgotten line still reads, in Serbian.
    /// </summary>
    public static string T(string srpski) => JeEngleski ? NaEngleskom(srpski) : srpski;

    /// <summary>
    /// A text with a number in it: the table holds the Serbian pattern ("Opterećenje jezgra {0}") and its English
    /// one ("Core {0} load"), and the number is put in after the language is chosen. Numbers follow the culture.
    /// </summary>
    public static string P(string sablon, params object?[] brojevi) => string.Format(T(sablon), brojevi);

    /// <summary>
    /// A count with its noun: Serbian has three forms (1 sesija, 2 sesije, 5 sesija; 21 sesija, 12 sesija), English
    /// two (1 session, 2 sessions). The English forms are given here, not looked up, because one Serbian form
    /// ("{0} sesija") stands for both one and many (11. 12. 2026: "1 sessions", "21 sensor").
    /// </summary>
    public static string Broj(int n, string jedan, string dva, string pet, string engleskiJedan, string engleskiVise)
    {
        if (JeEngleski) return string.Format(Format.Kultura, n == 1 ? engleskiJedan : engleskiVise, n);
        string oblik = n % 10 == 1 && n % 100 != 11 ? jedan
            : n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 ? dva
            : pet;
        return string.Format(Format.Kultura, oblik, n);
    }

    private static string NaEngleskom(string srpski)
    {
        if (TekstEngleski.Nadji(srpski) is { } engleski) return engleski;
        Promasaji.TryAdd(srpski, 0);
        return srpski;
    }

    /// <summary>
    /// Serbian texts asked for in English and not found in the table. The screenshot run writes them to
    /// neprevedeno.txt, so a gap is found before a user sees it.
    /// </summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> Promasaji = new();

    /// <summary>
    /// A name as shown against a Serbian name, in either language (2. 12. 2026: code that compared shown names
    /// with Serbian ones quietly failed in English - the VRAM percentage, the full-VRAM light, the board's empty
    /// inputs). A name with a number at the end ("Temperatura jezgra 1") also matches through its pattern
    /// ("Temperatura jezgra {0}" → "Core 1 temperature").
    /// </summary>
    public static bool Isto(string ime, string srpski)
    {
        if (ime == srpski || ime == T(srpski)) return true;
        int razmak = srpski.LastIndexOf(' ');
        return razmak > 0 && int.TryParse(srpski[(razmak + 1)..], out _) &&
               ime == P(srpski[..razmak] + " {0}", srpski[(razmak + 1)..]);
    }

    /// <summary>
    /// What stands in place of {0} when <paramref name="ime"/> follows the Serbian pattern or its translation
    /// ("Opterećenje jezgra {0}" or "Core {0} load"), or null when it follows neither.
    /// </summary>
    public static string? PoSablonu(string ime, string sablon)
    {
        foreach (var s in JeEngleski ? new[] { sablon, T(sablon) } : [sablon])
        {
            var deo = s.Split("{0}");
            if (deo.Length != 2) continue;
            if (ime.Length > deo[0].Length + deo[1].Length &&
                ime.StartsWith(deo[0], StringComparison.Ordinal) && ime.EndsWith(deo[1], StringComparison.Ordinal))
                return ime[deo[0].Length..^deo[1].Length];
        }
        return null;
    }
}
