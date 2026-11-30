using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Takt.Vm;

namespace Takt.Prikaz;

/// <summary>
/// A session over time (30. 11. 2026): FPS and its 1 % low, the graphics card's temperature, the stutters as ticks
/// along the bottom and the minutes the VRAM was full as a red band under them - so "after an hour the VRAM filled
/// and the stutters began" can be seen, not only read as a number. Drawn by hand like <see cref="Grafikon"/>.
/// </summary>
public sealed class KrivaGrafikon : FrameworkElement
{
    private static readonly CultureInfo Kultura = Takt.Merenje.Format.Kultura;
    private static readonly Typeface Pismo = new("Segoe UI");

    private static readonly Color BojaFps = Color.FromRgb(0xF2, 0xA3, 0x3C);
    private static readonly Color BojaGpu = Color.FromRgb(0xF2, 0x63, 0x4F);
    private static readonly Color BojaLow = Color.FromRgb(0x94, 0xA0, 0xB0);
    // Stutters in the text colour: the yellow of a warning was too close to the orange FPS line.
    private static readonly Color BojaZastoj = Color.FromRgb(0xE8, 0xED, 0xF4);

    private static readonly Pen OlovkaFps = Zamrzni(new Pen(Zamrzni(new SolidColorBrush(BojaFps)), 1.8) { LineJoin = PenLineJoin.Round });
    private static readonly Pen OlovkaLow = Zamrzni(new Pen(Zamrzni(new SolidColorBrush(Color.FromArgb(150, BojaLow.R, BojaLow.G, BojaLow.B))), 1) { LineJoin = PenLineJoin.Round });
    private static readonly Pen OlovkaGpu = Zamrzni(new Pen(Zamrzni(new SolidColorBrush(BojaGpu)), 1.4) { LineJoin = PenLineJoin.Round });
    private static readonly Pen OlovkaMreze = Zamrzni(new Pen(Zamrzni(new SolidColorBrush(Color.FromRgb(0x22, 0x29, 0x34))), 1) { DashStyle = new DashStyle([3, 4], 0) });
    private static readonly Pen OlovkaMisa = Zamrzni(new Pen(Zamrzni(new SolidColorBrush(Color.FromArgb(110, 0xED, 0xE9, 0xE1))), 1));
    private static readonly Brush CetkaZastoj = Zamrzni(new SolidColorBrush(BojaZastoj));
    private static readonly Brush CetkaVram = Zamrzni(new SolidColorBrush(Color.FromRgb(0xF2, 0x63, 0x4F)));
    private static readonly Brush CetkaVramPrazno = Zamrzni(new SolidColorBrush(Color.FromRgb(0x1A, 0x20, 0x29)));
    private static readonly Brush Ispuna = Zamrzni(new LinearGradientBrush(
        Color.FromArgb(55, BojaFps.R, BojaFps.G, BojaFps.B), Color.FromArgb(0, BojaFps.R, BojaFps.G, BojaFps.B),
        new Point(0, 0), new Point(0, 1)));

    private static T Zamrzni<T>(T f) where T : Freezable
    {
        f.Freeze();
        return f;
    }

    public static readonly DependencyProperty SesijaProperty = DependencyProperty.Register(
        nameof(Sesija), typeof(IzvestajSesije), typeof(KrivaGrafikon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IzvestajSesije? Sesija
    {
        get => (IzvestajSesije?)GetValue(SesijaProperty);
        set => SetValue(SesijaProperty, value);
    }

    private Point? _mis;

    public KrivaGrafikon()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        Cursor = System.Windows.Input.Cursors.Cross;
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mis = e.GetPosition(this);
        InvalidateVisual();
    }

    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _mis = null;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double sirina = ActualWidth, visina = ActualHeight;
        if (sirina < 120 || visina < 90) return;

        var pozadina = Cetka("GrafikonPozadina", Color.FromRgb(0x0C, 0x0F, 0x14));
        var linija = Cetka("Linija", Color.FromRgb(0x22, 0x29, 0x34));
        var mutan = Cetka("Mutan", Color.FromRgb(0x94, 0xA0, 0xB0));
        var tekstBoja = Cetka("Tekst", Color.FromRgb(0xE8, 0xED, 0xF4));
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        dc.DrawRoundedRectangle(pozadina, new Pen(linija, 1), new Rect(0.5, 0.5, sirina - 1, visina - 1), 10, 10);

        if (Sesija is not { Kriva: { Duzina: > 1 } kriva } sesija)
        {
            var nema = Tekst(Takt.Tekst.T("Kriva se snima od verzije 0.51; ova sesija je starija."), 12, mutan, dpi);
            dc.DrawText(nema, new Point((sirina - nema.Width) / 2, (visina - nema.Height) / 2));
            return;
        }

        double levo = 44, desno = 46, gore = 30, dole = 34;
        double sirinaCrteza = sirina - levo - desno;
        double visinaCrteza = visina - gore - dole;
        if (sirinaCrteza < 40 || visinaCrteza < 30) return;

        int n = kriva.Duzina;
        double X(int i) => levo + (i + 0.5) * sirinaCrteza / n;

        // Scales: FPS on the left from zero, the graphics card's °C on the right.
        double najFps = Math.Max(10, kriva.Fps.Where(v => v is not null).Select(v => (double)v!.Value).DefaultIfEmpty(10).Max());
        var (_, gornjiFps, _) = Grafikon.Skala(0, najFps, true);
        double YF(double v) => gore + (1 - v / gornjiFps) * visinaCrteza;

        var temperature = kriva.Gpu.Where(v => v is not null).Select(v => (double)v!.Value).ToList();
        bool imaGpu = temperature.Count > 0;
        var (donjaT, gornjaT, _) = imaGpu ? Grafikon.Skala(temperature.Min(), temperature.Max(), true) : (0, 100, 25);
        double YT(double v) => gore + (1 - (v - donjaT) / (gornjaT - donjaT)) * visinaCrteza;

        for (int i = 0; i <= 4; i++)
        {
            double deo = i / 4.0;
            double y = Math.Round(gore + deo * visinaCrteza) + 0.5;
            dc.DrawLine(OlovkaMreze, new Point(levo, y), new Point(levo + sirinaCrteza, y));

            var fps = Tekst((gornjiFps * (1 - deo)).ToString("0", Kultura), 10, mutan, dpi);
            dc.DrawText(fps, new Point(levo - 8 - fps.Width, y - fps.Height / 2));
            if (imaGpu)
            {
                var t = Tekst((gornjaT - deo * (gornjaT - donjaT)).ToString("0", Kultura) + "°", 10, Cetka("Vruce", BojaGpu), dpi);
                dc.DrawText(t, new Point(levo + sirinaCrteza + 8, y - t.Height / 2));
            }
        }

        // FPS with a soft fill, its 1 % low thin under it, the card's temperature over both.
        CrtajLiniju(dc, kriva.Fps, X, YF, OlovkaFps, Ispuna, gore + visinaCrteza);
        CrtajLiniju(dc, kriva.Low, X, YF, OlovkaLow, null, 0);
        if (imaGpu) CrtajLiniju(dc, kriva.Gpu, X, YT, OlovkaGpu, null, 0);

        // Stutters: a tick up from the bottom of the chart, taller for more (ten in a slice is the full tick).
        double sirinaIsecka = Math.Max(1.5, sirinaCrteza / n - 0.5);
        for (int i = 0; i < n; i++)
        {
            if (kriva.Zastoji[i] <= 0) continue;
            double h = 4 + Math.Min(1, kriva.Zastoji[i] / 10.0) * 22;
            dc.DrawRectangle(CetkaZastoj, null, new Rect(X(i) - sirinaIsecka / 2, gore + visinaCrteza - h, sirinaIsecka, h));
        }

        // VRAM: a band under the chart, red where the card's memory was full (95 % and more).
        double vy = gore + visinaCrteza + 4;
        dc.DrawRectangle(CetkaVramPrazno, null, new Rect(levo, vy, sirinaCrteza, 5));
        for (int i = 0; i < n; i++)
            if (kriva.Vram[i] >= 95)
                dc.DrawRectangle(CetkaVram, null, new Rect(levo + i * sirinaCrteza / n, vy, Math.Max(1, sirinaCrteza / n + 0.5), 5));
        var vramNatpis = Tekst("VRAM", 9, mutan, dpi);
        dc.DrawText(vramNatpis, new Point(levo - 8 - vramNatpis.Width, vy - 3));

        // Time along the bottom: the start, the end and round marks between them.
        var pocetak = sesija.Pocetak;
        double ukupno = n * kriva.Korak;
        int razmak = ukupno <= 20 * 60 ? 5 : ukupno <= 60 * 60 ? 10 : ukupno <= 3 * 3600 ? 30 : 60;
        var prvi = pocetak.AddMinutes(razmak - pocetak.Minute % razmak).AddSeconds(-pocetak.Second);
        double ty = vy + 9;
        var oznakaPocetka = Tekst($"{pocetak:HH:mm}", 10, mutan, dpi);
        dc.DrawText(oznakaPocetka, new Point(levo, ty));
        double poslednjaX = levo + oznakaPocetka.Width + 12;
        for (var t = prvi; (t - pocetak).TotalSeconds < ukupno; t = t.AddMinutes(razmak))
        {
            double x = levo + (t - pocetak).TotalSeconds / ukupno * sirinaCrteza;
            var oznaka = Tekst($"{t:HH:mm}", 10, mutan, dpi);
            if (x - oznaka.Width / 2 < poslednjaX || x + oznaka.Width / 2 > levo + sirinaCrteza - 40) continue;
            dc.DrawText(oznaka, new Point(x - oznaka.Width / 2, ty));
            poslednjaX = x + oznaka.Width / 2 + 12;
        }
        var oznakaKraja = Tekst($"{pocetak.AddSeconds(ukupno):HH:mm}", 10, mutan, dpi);
        dc.DrawText(oznakaKraja, new Point(levo + sirinaCrteza - oznakaKraja.Width, ty));

        // The legend in the top line.
        double lx = levo;
        foreach (var (boja, naziv) in new[]
                 {
                     (BojaFps, "FPS"), (BojaLow, "1% low"), (BojaGpu, Takt.Tekst.T("grafička °C")),
                     (BojaZastoj, Takt.Tekst.T("zastoji")), (Color.FromRgb(0xF2, 0x63, 0x4F), Takt.Tekst.T("VRAM pun")),
                 })
        {
            if (!imaGpu && boja == BojaGpu) continue;
            dc.DrawRectangle(new SolidColorBrush(boja), null, new Rect(lx, 13, 10, 3));
            var natpis = Tekst(naziv, 10.5, mutan, dpi);
            dc.DrawText(natpis, new Point(lx + 14, 7));
            lx += 14 + natpis.Width + 16;
        }

        // Under the mouse: that moment, every value.
        if (_mis is { } mis && mis.X >= levo && mis.X <= levo + sirinaCrteza)
        {
            int i = (int)Math.Clamp((mis.X - levo) / sirinaCrteza * n, 0, n - 1);
            double x = Math.Round(X(i)) + 0.5;
            dc.DrawLine(OlovkaMisa, new Point(x, gore), new Point(x, gore + visinaCrteza));

            var redovi = Balon(kriva, i);
            var naslov = Tekst($"{pocetak.AddSeconds(i * kriva.Korak):HH:mm:ss}", 11.5, tekstBoja, dpi);
            naslov.SetFontWeight(FontWeights.SemiBold);
            var tekstovi = redovi.Select(r => Tekst(r, 10.5, mutan, dpi)).ToList();
            double bs = Math.Max(naslov.Width, tekstovi.Count > 0 ? tekstovi.Max(t => t.Width) : 0) + 18;
            double bv = naslov.Height + tekstovi.Sum(t => t.Height) + 10;
            double bx = x + 10 + bs > levo + sirinaCrteza ? x - 10 - bs : x + 10;
            var balon = new Rect(bx, gore + 2, bs, bv);
            dc.DrawRoundedRectangle(Cetka("PovrsinaHover", Color.FromRgb(0x21, 0x28, 0x34)),
                new Pen(Cetka("LinijaJaka", Color.FromRgb(0x33, 0x3D, 0x4C)), 1), balon, 7, 7);
            double y = balon.Y + 5;
            dc.DrawText(naslov, new Point(bx + 9, y));
            y += naslov.Height;
            foreach (var t in tekstovi)
            {
                dc.DrawText(t, new Point(bx + 9, y));
                y += t.Height;
            }
        }
    }

    /// <summary>The lines of the balloon for one point of the curve. Public for a test.</summary>
    public static IReadOnlyList<string> Balon(KrivaSesije kriva, int i)
    {
        var redovi = new List<string>();
        if (kriva.Fps[i] is not { } fps) return [Takt.Tekst.T("igra nije bila na ekranu")];

        redovi.Add(kriva.Low[i] is { } low ? $"{fps:0} FPS · 1% low {low:0}" : $"{fps:0} FPS");
        var temp = new List<string>();
        if (kriva.Gpu[i] is { } g) temp.Add(Takt.Tekst.P("grafička {0} °C", $"{g:0}"));
        if (kriva.Cpu[i] is { } c) temp.Add(Takt.Tekst.P("procesor {0} °C", $"{c:0}"));
        if (temp.Count > 0) redovi.Add(string.Join(" · ", temp));
        var ostalo = new List<string>();
        if (kriva.Vram[i] is { } v) ostalo.Add($"VRAM {v:0} %");
        ostalo.Add(kriva.Zastoji[i] == 0 ? Takt.Tekst.T("bez zastoja") : Takt.Tekst.P("zastoji: {0}", kriva.Zastoji[i]));
        redovi.Add(string.Join(" · ", ostalo));
        return redovi;
    }

    private static void CrtajLiniju(DrawingContext dc, float?[] vrednosti, Func<int, double> x, Func<double, double> y,
        Pen olovka, Brush? ispuna, double dno)
    {
        var geometrija = new StreamGeometry();
        var podloga = ispuna is null ? null : new StreamGeometry();
        using (var ctx = geometrija.Open())
        using (var pod = podloga?.Open())
        {
            int i = 0;
            while (i < vrednosti.Length)
            {
                while (i < vrednosti.Length && vrednosti[i] is null) i++;
                int od = i;
                while (i < vrednosti.Length && vrednosti[i] is not null) i++;
                if (i <= od) break;

                ctx.BeginFigure(new Point(x(od), y(vrednosti[od]!.Value)), false, false);
                pod?.BeginFigure(new Point(x(od), dno), true, true);
                for (int k = od; k < i; k++)
                {
                    var tacka = new Point(x(k), y(vrednosti[k]!.Value));
                    if (k > od) ctx.LineTo(tacka, true, true);
                    pod?.LineTo(tacka, true, true);
                }
                pod?.LineTo(new Point(x(i - 1), dno), true, true);
            }
        }
        geometrija.Freeze();
        if (podloga is not null)
        {
            podloga.Freeze();
            dc.DrawGeometry(ispuna, null, podloga);
        }
        dc.DrawGeometry(null, olovka, geometrija);
    }

    private readonly Dictionary<(string, double, double, Brush), FormattedText> _kes = [];

    private FormattedText Tekst(string tekst, double velicina, Brush boja, double dpi)
    {
        var kljuc = (tekst, velicina, dpi, boja);
        if (_kes.TryGetValue(kljuc, out var gotov)) return gotov;
        if (_kes.Count > 128) _kes.Clear();
        return _kes[kljuc] = new FormattedText(tekst, Kultura, FlowDirection.LeftToRight, Pismo, velicina, boja, dpi);
    }

    private SolidColorBrush Cetka(string kljuc, Color rezerva) =>
        TryFindResource(kljuc) as SolidColorBrush ?? new SolidColorBrush(rezerva);
}
