using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Takt.Prikaz;

/// <summary>
/// A TextBlock that shows "**this**" in bold and "`this`" without the backticks - the history is written that way,
/// and until 2. 12. 2026 the asterisks were shown as they are.
/// </summary>
public static class Bogat
{
    public static readonly DependencyProperty TekstProperty = DependencyProperty.RegisterAttached(
        "Tekst", typeof(string), typeof(Bogat), new PropertyMetadata(null, (d, e) =>
        {
            if (d is TextBlock blok) Popuni(blok, e.NewValue as string);
        }));

    public static string? GetTekst(DependencyObject o) => (string?)o.GetValue(TekstProperty);
    public static void SetTekst(DependencyObject o, string? vrednost) => o.SetValue(TekstProperty, vrednost);

    /// <summary>The pieces of the text and whether each is bold. Public for a test.</summary>
    public static IReadOnlyList<(string Deo, bool Debelo)> Delovi(string tekst)
    {
        var delovi = new List<(string, bool)>();
        var komadi = tekst.Replace("`", "").Split("**");
        // An odd number of "**" leaves the last one as it is written, rather than making the rest of the text bold.
        bool upareno = komadi.Length % 2 == 1;
        for (int i = 0; i < komadi.Length; i++)
        {
            if (komadi[i].Length == 0) continue;
            bool debelo = upareno && i % 2 == 1;
            delovi.Add((!upareno && i > 0 ? "**" + komadi[i] : komadi[i], debelo));
        }
        return delovi;
    }

    private static void Popuni(TextBlock blok, string? tekst)
    {
        blok.Inlines.Clear();
        var jace = blok.TryFindResource("Tekst") as Brush;
        foreach (var (deo, debelo) in Delovi(tekst ?? ""))
        {
            if (!debelo) blok.Inlines.Add(new Run(deo));
            else
            {
                var b = new Bold(new Run(deo));
                if (jace is not null) b.Foreground = jace;
                blok.Inlines.Add(b);
            }
        }
    }
}
