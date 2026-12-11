using System.Globalization;

namespace Takt.Merenje;

/// <summary>Numbers and units as the user reads them: decimal comma in Serbian, decimal point in English.</summary>
public static class Format
{
    /// <summary>The culture of the chosen language: rows, chart labels and every interpolation must agree.</summary>
    public static CultureInfo Kultura { get; private set; } = CultureInfo.GetCultureInfo("sr-Latn-RS");

    /// <summary>
    /// Called once at start (window, service, tests): the text and the numbers speak the same language. Without this
    /// the rows read "52,8 °C" and a report line reads "52.8 °C" - the same number told two ways.
    /// </summary>
    public static void PostaviKulturu(CultureInfo? kultura = null)
    {
        if (kultura is not null) Kultura = kultura;

        CultureInfo.DefaultThreadCurrentCulture = Kultura;
        CultureInfo.DefaultThreadCurrentUICulture = Kultura;
        CultureInfo.CurrentCulture = Kultura;
        CultureInfo.CurrentUICulture = Kultura;
    }

    /// <summary>"2. 12." in Serbian, "2 Dec" in English (11. 12. 2026: dates were Serbian in both languages).</summary>
    public static string Dan(DateTime d) => Takt.Tekst.JeEngleski ? d.ToString("d MMM", CultureInfo.InvariantCulture) : d.ToString("d. M.", Kultura);

    /// <summary>"2. 12. 2026." or "2 Dec 2026".</summary>
    public static string DanGodina(DateTime d) => Takt.Tekst.JeEngleski ? d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : d.ToString("d. M. yyyy.", Kultura);

    /// <summary>"2. 12. 21:05" or "2 Dec 21:05".</summary>
    public static string DanVreme(DateTime d) => Dan(d) + " " + d.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>"2. 12. 2026. 21:05" or "2 Dec 2026 21:05".</summary>
    public static string DanGodinaVreme(DateTime d) => DanGodina(d) + " " + d.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Shown instead of a number the hardware did not give.</summary>
    public const string Nema = "—";

    public static string Oznaka(Jedinica jedinica) => jedinica switch
    {
        Jedinica.Celzijus => "°C",
        Jedinica.Procenat => "%",
        Jedinica.Megaherc => "MHz",
        Jedinica.Obrtaj => Takt.Tekst.JeEngleski ? "rpm" : "o/min",
        Jedinica.Volt => "V",
        Jedinica.Vat => "W",
        Jedinica.Amper => "A",
        Jedinica.Megabajt => "MB",
        Jedinica.MegabajtUSekundi => "MB/s",
        Jedinica.Kadrovi => "FPS",
        Jedinica.Milisekunda => "ms",
        _ => "",
    };

    public static string Vrednost(double? vrednost, Jedinica jedinica)
    {
        if (vrednost is null) return Nema;
        var (broj, oznaka) = Delovi(vrednost.Value, jedinica);
        return oznaka.Length == 0 ? broj : $"{broj} {oznaka}";
    }

    /// <summary>
    /// Number and unit apart, the way a row shows them in two sizes. Memory of a gigabyte or more reads as
    /// "15,3 GB" and not "15698 MB" - the same thing, but a person reads it at a glance.
    /// </summary>
    public static (string Broj, string Oznaka) Delovi(double vrednost, Jedinica jedinica)
    {
        // A disk's lifetime totals run into terabytes: "37,42 TB", not "38318,1 GB".
        if (jedinica == Jedinica.Megabajt && Math.Abs(vrednost) >= 1_048_576)
            return ((vrednost / 1_048_576).ToString("F2", Kultura), "TB");

        if (UGigabajte(vrednost, jedinica))
            return ((vrednost / 1024).ToString("F1", Kultura), "GB");

        return (Broj(vrednost, jedinica), Oznaka(jedinica));
    }

    /// <summary>True when a memory amount is large enough to be shown in GB.</summary>
    public static bool UGigabajte(double vrednost, Jedinica jedinica) =>
        jedinica == Jedinica.Megabajt && Math.Abs(vrednost) >= 1024;

    public static string Broj(double vrednost, Jedinica jedinica)
        => Broj(vrednost, jedinica, 0);

    /// <summary>
    /// Same number, but never with fewer decimals than asked: a chart axis over a narrow range needs
    /// "48,6 / 48,4 / 48,2" even when the unit itself is shown as whole numbers.
    /// </summary>
    public static string Broj(double vrednost, Jedinica jedinica, int najmanjeDecimala)
    {
        int decimale = Math.Max(Decimale(jedinica), najmanjeDecimala);
        return vrednost.ToString("F" + decimale, Kultura);
    }

    private static int Decimale(Jedinica jedinica) => jedinica switch
    {
        Jedinica.Procenat => 0,
        Jedinica.Obrtaj => 0,
        Jedinica.Megaherc => 0,
        Jedinica.Megabajt => 0,
        Jedinica.MegabajtUSekundi => 1,
        Jedinica.Kadrovi => 0,
        Jedinica.Milisekunda => 1,
        Jedinica.Volt => 3,
        Jedinica.Amper => 2,
        _ => 1,
    };
}
