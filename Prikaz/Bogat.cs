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

    /// <summary>Words to mark in the text (the help's search, 14. 12. 2026); accents do not count.</summary>
    public static readonly DependencyProperty IstakniProperty = DependencyProperty.RegisterAttached(
        "Istakni", typeof(string), typeof(Bogat), new PropertyMetadata(null, (d, _) =>
        {
            if (d is TextBlock blok) Popuni(blok, GetTekst(blok));
        }));

    public static string? GetIstakni(DependencyObject o) => (string?)o.GetValue(IstakniProperty);
    public static void SetIstakni(DependencyObject o, string? vrednost) => o.SetValue(IstakniProperty, vrednost);

    /// <summary>
    /// The pieces of <paramref name="tekst"/> and whether each is one of the <paramref name="reci"/> (already
    /// without accents and in lower case). Public for a test.
    /// </summary>
    public static IReadOnlyList<(string Deo, bool Nadjeno)> Istaknuto(string tekst, IReadOnlyList<string> reci)
    {
        if (reci.Count == 0 || tekst.Length == 0) return [(tekst, false)];
        var normalno = Pomoc.Normalno(tekst);
        var oznaceno = new bool[tekst.Length];
        foreach (var rec in reci)
            for (int i = normalno.IndexOf(rec, StringComparison.Ordinal); i >= 0; i = normalno.IndexOf(rec, i + 1, StringComparison.Ordinal))
                for (int j = i; j < i + rec.Length && j < oznaceno.Length; j++) oznaceno[j] = true;

        var delovi = new List<(string, bool)>();
        int pocetak = 0;
        for (int i = 1; i <= tekst.Length; i++)
            if (i == tekst.Length || oznaceno[i] != oznaceno[pocetak])
            {
                delovi.Add((tekst[pocetak..i], oznaceno[pocetak]));
                pocetak = i;
            }
        return delovi;
    }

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
        var akcenat = blok.TryFindResource("Akcenat") as Brush;
        var reci = Pomoc.Normalno(GetIstakni(blok) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var (deo, debelo) in Delovi(tekst ?? ""))
        {
            foreach (var (komad, nadjeno) in Istaknuto(deo, reci))
            {
                Inline run = new Run(komad);
                if (debelo) run = new Bold(run) { Foreground = jace };
                if (nadjeno)
                {
                    run.Foreground = blok.TryFindResource("NaAkcentu") as Brush ?? Brushes.Black;
                    run.Background = akcenat;
                }
                blok.Inlines.Add(run);
            }
        }
    }
}
