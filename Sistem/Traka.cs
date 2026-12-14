using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Takt.Sistem;

/// <summary>
/// The icon by the clock: open the window, its settings, or quit. While the window is hidden this is the only
/// way back to the program, so it is made once at start and never recreated; if it cannot be made at all,
/// <see cref="App"/> keeps the old behaviour and X really closes the program.
/// </summary>
public sealed class Traka : IDisposable
{
    private readonly NotifyIcon _ikona;
    private readonly Icon _osnovna;
    private readonly string _naziv;

    /// <summary>The drawn icon now in the tray, and its handle (Windows wants it destroyed by hand).</summary>
    private Icon? _broj;
    private IntPtr _rucka;

    private int? _poslednji;
    private string _poslednjiNivo = "";
    private string? _poslednjiProcesor;

    public Traka(string verzija, string precicaPrikaza)
    {
        var meni = new ContextMenuStrip();

        var otvori = new ToolStripMenuItem(Tekst.T("Otvori Takt")) { Font = new Font(meni.Font, System.Drawing.FontStyle.Bold) };
        otvori.Click += (_, _) => Otvori?.Invoke();
        var prikaz = new ToolStripMenuItem(Tekst.T("Prikaz na zahtev")) { ShortcutKeyDisplayString = precicaPrikaza };
        prikaz.Click += (_, _) => PrikazNaZahtev?.Invoke();

        var podesavanja = new ToolStripMenuItem(Tekst.T("Podešavanja"));
        podesavanja.Click += (_, _) => Podesavanja?.Invoke();

        var izlaz = new ToolStripMenuItem(Tekst.T("Izlaz"));
        izlaz.Click += (_, _) => Izlaz?.Invoke();

        meni.Items.AddRange([otvori, prikaz, podesavanja, new ToolStripSeparator(), izlaz]);

        _osnovna = Ikona();
        _naziv = $"BronxSoft Takt {verzija}";
        _ikona = new NotifyIcon
        {
            Icon = _osnovna,
            Text = _naziv,
            Visible = true,
            ContextMenuStrip = meni,
        };
        _ikona.DoubleClick += (_, _) => Otvori?.Invoke();
    }

    public event Action? Otvori;
    public event Action? PrikazNaZahtev;
    public event Action? Podesavanja;
    public event Action? Izlaz;

    /// <summary>A short message from the tray ("program is still running"), once.</summary>
    public void Reci(string naslov, string tekst)
    {
        try
        {
            _ikona.ShowBalloonTip(4000, naslov, tekst, ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Balon u traci", ex);
        }
    }

    /// <summary>
    /// The processor's temperature as a number in the icon, like Core Temp (user, 14. 12. 2026), but one number for
    /// the whole processor. Redrawn only when the whole degree, the colour or the processor changes; null puts the
    /// plain icon back (no driver, or turned off in Settings).
    /// </summary>
    public void Temperatura(double? stepeni, string nivo, string? procesor)
    {
        int? ceo = stepeni is { } s ? (int)Math.Round(s) : null;
        if (ceo == _poslednji && nivo == _poslednjiNivo && procesor == _poslednjiProcesor) return;
        _poslednji = ceo;
        _poslednjiNivo = nivo;
        _poslednjiProcesor = procesor;

        try
        {
            var stara = _broj;
            var staraRucka = _rucka;
            if (ceo is { } broj)
            {
                using var slika = Nacrtaj(broj, nivo, SystemInformation.SmallIconSize.Width);
                _rucka = slika.GetHicon();
                _broj = Icon.FromHandle(_rucka);
                _ikona.Icon = _broj;
                _ikona.Text = Skrati($"CPU {broj} °C" + (string.IsNullOrWhiteSpace(procesor) ? "" : $" · {procesor}") + $"\n{_naziv}");
            }
            else
            {
                _broj = null;
                _rucka = IntPtr.Zero;
                _ikona.Icon = _osnovna;
                _ikona.Text = _naziv;
            }

            stara?.Dispose();
            if (staraRucka != IntPtr.Zero) DestroyIcon(staraRucka);
        }
        catch (Exception ex)
        {
            // Once in the log, then quiet: the next reading tries again only when the number changes.
            Dnevnik.Greska("Temperatura u ikonici", ex);
        }
    }

    /// <summary>Windows takes at most 127 characters under the mouse (more throws).</summary>
    private static string Skrati(string tekst) => tekst.Length <= 127 ? tekst : tekst[..126] + "…";

    /// <summary>
    /// A dark tile with the number, as large as the size allows. Warm = yellow number, hot = red tile; the colours
    /// are the program's own (Stilovi.xaml). Public for a test and the pictures.
    /// </summary>
    public static Bitmap Nacrtaj(int stepeni, string nivo, int velicina)
    {
        velicina = Math.Max(16, velicina);
        var slika = new Bitmap(velicina, velicina, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(slika);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        bool vruce = nivo == "vruce";
        var pozadina = vruce ? Color.FromArgb(0xF2, 0x63, 0x4F) : Color.FromArgb(0x10, 0x12, 0x14);
        var cifre = vruce ? Color.FromArgb(0x14, 0x10, 0x0A)
            : nivo == "toplo" ? Color.FromArgb(0xE7, 0xB8, 0x4A)
            : Color.FromArgb(0xF4, 0xF1, 0xEA);

        float r = velicina / 5f;
        using (var plocica = Zaobljeno(new RectangleF(0, 0, velicina, velicina), r))
        using (var cetka = new SolidBrush(pozadina))
            g.FillPath(cetka, plocica);

        // The number as a path, so it can be measured exactly and centred; it fills the tile up to a pixel's margin.
        string tekst = Math.Clamp(stepeni, -99, 999).ToString(System.Globalization.CultureInfo.InvariantCulture);
        using var put = new GraphicsPath();
        using (var porodica = new FontFamily("Segoe UI"))
            put.AddString(tekst, porodica, (int)System.Drawing.FontStyle.Bold, 100f, PointF.Empty, StringFormat.GenericTypographic);
        var okvir = put.GetBounds();
        float mesto = velicina - Math.Max(2f, velicina / 10f);
        float razmera = Math.Min(mesto / okvir.Width, mesto * 0.82f / okvir.Height);
        using var pomeri = new Matrix();
        pomeri.Translate(velicina / 2f, velicina / 2f);
        pomeri.Scale(razmera, razmera);
        pomeri.Translate(-(okvir.X + okvir.Width / 2f), -(okvir.Y + okvir.Height / 2f));
        put.Transform(pomeri);
        using (var cetka = new SolidBrush(cifre))
            g.FillPath(cetka, put);

        return slika;
    }

    private static GraphicsPath Zaobljeno(RectangleF o, float r)
    {
        var put = new GraphicsPath();
        float d = r * 2;
        put.AddArc(o.X, o.Y, d, d, 180, 90);
        put.AddArc(o.Right - d, o.Y, d, d, 270, 90);
        put.AddArc(o.Right - d, o.Bottom - d, d, d, 0, 90);
        put.AddArc(o.X, o.Bottom - d, d, d, 90, 90);
        put.CloseFigure();
        return put;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr ruka);

    private static Icon Ikona()
    {
        try
        {
            // The icon already built into the .exe (assets/app.ico), so there is one icon, not two.
            if (Environment.ProcessPath is { } putanja && Icon.ExtractAssociatedIcon(putanja) is { } ikona) return ikona;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Ikonica u traci", ex);
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        try
        {
            _ikona.Visible = false;
            _ikona.Dispose();
            _broj?.Dispose();
            if (_rucka != IntPtr.Zero) DestroyIcon(_rucka);
            _rucka = IntPtr.Zero;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Zatvaranje ikonice u traci", ex);
        }
    }
}
