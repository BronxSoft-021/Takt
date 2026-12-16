using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Takt.Sistem;

/// <summary>
/// Remembers where the window was and puts it back there - but only if a screen still exists at that place.
/// A monitor unplugged since the last run would otherwise leave the window off-screen, looking like the program
/// did not start.
/// </summary>
public static class ProzorPamet
{
    /// <summary>The whole desktop as WPF measures it (DIPs).</summary>
    public static Rect Ekrani => new(
        SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
        SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);

    /// <summary>
    /// The rectangle to restore, or null when it cannot be trusted (first run, too small, or off the screens).
    /// A window is kept only if a good part of it lands on the desktop.
    /// </summary>
    public static Rect? Sredi(Rect? sacuvan, Rect ekrani)
    {
        if (sacuvan is not { } okvir) return null;
        if (okvir.Width < 600 || okvir.Height < 400) return null;
        if (double.IsNaN(okvir.Left) || double.IsNaN(okvir.Top)) return null;

        // Off the screens entirely (a monitor unplugged since): not trusted, the window opens where Windows puts it.
        var vidljiv = Rect.Intersect(okvir, ekrani);
        if (vidljiv.IsEmpty || vidljiv.Width < 200 || vidljiv.Height < 100) return null;

        // Partly on screen, but bigger than the screen (saved on a big monitor, opened on a laptop): shrink it to
        // the screen and move it inside, or the right edge and the status bar would fall off. Ekrani is the whole
        // virtual desktop, so with two monitors nothing is shrunk or moved.
        double sirina = Math.Min(okvir.Width, ekrani.Width);
        double visina = Math.Min(okvir.Height, ekrani.Height);
        return new Rect(
            Math.Clamp(okvir.X, ekrani.Left, Math.Max(ekrani.Left, ekrani.Right - sirina)),
            Math.Clamp(okvir.Y, ekrani.Top, Math.Max(ekrani.Top, ekrani.Bottom - visina)),
            sirina, visina);
    }

    /// <summary>One monitor, in DIPs (the whole of it and the part without the taskbar), with its real resolution.</summary>
    public sealed record Ekran(string Ime, bool Glavni, Rect Okvir, Rect Radni, int SirinaPx, int VisinaPx)
    {
        /// <summary>The number Windows gives it in its name: 2 for "\\.\DISPLAY2".</summary>
        public int Broj => int.TryParse(new string(Ime.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()), out var b) ? b : 0;
    }

    public const string NaGlavnom = "glavni";
    public const string IstiKaoProzor = "isti";

    /// <summary>The monitors now plugged in, the main one first. Empty if Windows cannot be asked.</summary>
    public static IReadOnlyList<Ekran> SviEkrani()
    {
        try
        {
            var glavni = System.Windows.Forms.Screen.PrimaryScreen;
            // Screen counts real pixels, WPF counts DIPs: at 125 % the second monitor's 1920 is 1536 for the window.
            double k = glavni is { Bounds.Width: > 0 } ? SystemParameters.PrimaryScreenWidth / glavni.Bounds.Width : 1;
            return System.Windows.Forms.Screen.AllScreens
                .Select(e => new Ekran(e.DeviceName, e.Primary, UDip(e.Bounds, k), UDip(e.WorkingArea, k), e.Bounds.Width, e.Bounds.Height))
                .OrderByDescending(e => e.Glavni).ThenBy(e => e.Okvir.Left).ThenBy(e => e.Okvir.Top)
                .ToList();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Spisak ekrana", ex);
            return [];
        }
    }

    private static Rect UDip(System.Drawing.Rectangle r, double k) => new(r.X * k, r.Y * k, r.Width * k, r.Height * k);

    /// <summary>
    /// The monitor the window should open on. <paramref name="izbor"/> is the setting ("" = where it was, "glavni",
    /// or a monitor's name); <paramref name="poslednji"/> the monitor it was on when saved. A chosen monitor that is
    /// no longer plugged in falls back to the last place. Null = no monitor to aim at (first run).
    /// </summary>
    public static Ekran? Ciljni(string? izbor, string? poslednji, IReadOnlyList<Ekran> ekrani)
    {
        if (ekrani.Count == 0) return null;
        if (izbor == NaGlavnom) return ekrani.FirstOrDefault(e => e.Glavni) ?? ekrani[0];
        if (!string.IsNullOrEmpty(izbor) && ekrani.FirstOrDefault(e => e.Ime == izbor) is { } izabran) return izabran;
        return string.IsNullOrEmpty(poslednji) ? null : ekrani.FirstOrDefault(e => e.Ime == poslednji);
    }

    /// <summary>
    /// The Scene's monitor: the chosen one, the window's own ("isti"), or by default the other one - the game keeps
    /// its monitor and the console is watched on the other. A window already off the main monitor stays where the
    /// person put it. Null = do not move.
    /// </summary>
    public static Ekran? EkranScene(string? izbor, string? prozorJe, IReadOnlyList<Ekran> ekrani)
    {
        if (ekrani.Count < 2 || izbor == IstiKaoProzor) return null;
        if (!string.IsNullOrEmpty(izbor) && ekrani.FirstOrDefault(e => e.Ime == izbor) is { } izabran)
            return izabran.Ime == prozorJe ? null : izabran;

        var sada = ekrani.FirstOrDefault(e => e.Ime == prozorJe) ?? ekrani.FirstOrDefault(e => e.Glavni);
        if (sada is { Glavni: false }) return null;
        return ekrani.FirstOrDefault(e => e.Ime != sada?.Ime);
    }

    public static Ekran? EkranAutomatskeScene(string? izbor, string? prozorJe, string? igraJe, IReadOnlyList<Ekran> ekrani)
    {
        if (ekrani.Count < 2 || igraJe is null || !ekrani.Any(e => e.Ime == igraJe)) return null;
        if (string.IsNullOrEmpty(izbor))
            return ekrani.FirstOrDefault(e => e.Ime == prozorJe && e.Ime != igraJe)
                ?? ekrani.FirstOrDefault(e => e.Ime != igraJe);

        string? trazen = izbor == IstiKaoProzor ? prozorJe : izbor;
        return ekrani.FirstOrDefault(e => e.Ime == trazen && e.Ime != igraJe);
    }

    /// <summary>
    /// The window's rectangle on the given monitor. Mostly on it already: kept, only made to fit. On another one: moved
    /// over at the same distance from the corner as it had there. Nothing saved (null): centred, at the given size.
    /// Always inside the monitor's work area, so the title bar and the status bar can be reached.
    /// </summary>
    public static Rect Smesti(Rect? sacuvan, Ekran cilj, IReadOnlyList<Ekran> ekrani, Size podrazumevano)
    {
        var radni = cilj.Radni;
        var okvir = sacuvan ?? new Rect(double.NaN, double.NaN, podrazumevano.Width, podrazumevano.Height);
        double sirina = Math.Min(okvir.Width, radni.Width);
        double visina = Math.Min(okvir.Height, radni.Height);

        double x, y;
        var sredina = new Point(okvir.X + okvir.Width / 2, okvir.Y + okvir.Height / 2);
        if (sacuvan is null || double.IsNaN(okvir.X) || double.IsNaN(okvir.Y))
        {
            x = radni.X + (radni.Width - sirina) / 2;
            y = radni.Y + (radni.Height - visina) / 2;
        }
        else if (cilj.Okvir.Contains(sredina))
        {
            x = okvir.X;
            y = okvir.Y;
        }
        else if (ekrani.FirstOrDefault(e => e.Okvir.Contains(sredina)) is { } izvor)
        {
            x = radni.X + (okvir.X - izvor.Radni.X);
            y = radni.Y + (okvir.Y - izvor.Radni.Y);
        }
        else
        {
            x = radni.X + (radni.Width - sirina) / 2;
            y = radni.Y + (radni.Height - visina) / 2;
        }

        x = Math.Clamp(x, radni.Left, Math.Max(radni.Left, radni.Right - sirina));
        y = Math.Clamp(y, radni.Top, Math.Max(radni.Top, radni.Bottom - visina));
        return new Rect(x, y, sirina, visina);
    }

    public static void Primeni(Window prozor, Podesavanja podesavanja) => Primeni(prozor, podesavanja, SviEkrani());

    public static void Primeni(Window prozor, Podesavanja podesavanja, IReadOnlyList<Ekran> ekrani)
    {
        var sacuvan = new Rect(podesavanja.ProzorLevo, podesavanja.ProzorGore,
            podesavanja.ProzorSirina, podesavanja.ProzorVisina);
        Rect? okvir = sacuvan.Width > 0 && sacuvan.Height > 0 ? Sredi(sacuvan, Ekrani) : null;

        // The monitor: the chosen one, or the one it was on (the rectangle alone is wrong for a window maximized on
        // the second monitor). The rectangle is moved onto it.
        if (Ciljni(podesavanja.ProzorNaEkranu, podesavanja.ProzorEkran, ekrani) is { } cilj)
        {
            var velicina = new Size(double.IsNaN(prozor.Width) ? 1240 : prozor.Width,
                double.IsNaN(prozor.Height) ? 760 : prozor.Height);
            okvir = Smesti(okvir, cilj, ekrani, velicina);
        }

        if (okvir is not { } konacan) return;

        prozor.WindowStartupLocation = WindowStartupLocation.Manual;
        prozor.Left = konacan.Left;
        prozor.Top = konacan.Top;
        prozor.Width = konacan.Width;
        prozor.Height = konacan.Height;

        if (podesavanja.ProzorStanje == "Maximized") prozor.WindowState = WindowState.Maximized;
    }

    /// <summary>Writes the current place into the settings (maximized remembers its restored size, not the screen).</summary>
    public static void Sacuvaj(Window prozor, Podesavanja podesavanja)
    {
        bool maksimizovan = Maksimizovan(prozor);

        var okvir = maksimizovan ? prozor.RestoreBounds : new Rect(prozor.Left, prozor.Top, prozor.Width, prozor.Height);

        // A window zoomed from outside has no restore bounds in WPF; its Left/Top/Width/Height are then still
        // the size before zooming, which is exactly what should be remembered.
        if (okvir.IsEmpty || okvir.Width < 200 || okvir.Height < 200)
            okvir = new Rect(prozor.Left, prozor.Top, prozor.Width, prozor.Height);
        if (double.IsNaN(okvir.Left) || double.IsNaN(okvir.Top)) return;

        podesavanja.ProzorLevo = Math.Round(okvir.Left);
        podesavanja.ProzorGore = Math.Round(okvir.Top);
        podesavanja.ProzorSirina = Math.Round(okvir.Width);
        podesavanja.ProzorVisina = Math.Round(okvir.Height);
        podesavanja.ProzorStanje = maksimizovan ? "Maximized" : "Normal";

        // And the monitor it is on now - for a maximized window that is not where its restored rectangle is.
        if (EkranProzora(prozor) is { } ekran) podesavanja.ProzorEkran = ekran;
    }

    /// <summary>The name of the monitor the window is on ("\\.\DISPLAY2"), or null before it has a handle.</summary>
    public static string? EkranProzora(Window prozor)
    {
        try
        {
            var handle = new WindowInteropHelper(prozor).Handle;
            return handle == IntPtr.Zero ? null : System.Windows.Forms.Screen.FromHandle(handle).DeviceName;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Ekran prozora", ex);
            return null;
        }
    }

    /// <summary>
    /// WPF's WindowState is not always told: Aero Snap and another program's ShowWindow can zoom the window
    /// without the property changing, so the window itself is asked as well.
    /// </summary>
    private static bool Maksimizovan(Window prozor)
    {
        if (prozor.WindowState == WindowState.Maximized) return true;
        if (prozor.WindowState != WindowState.Normal) return false;

        try
        {
            var handle = new WindowInteropHelper(prozor).Handle;
            return handle != IntPtr.Zero && IsZoomed(handle);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Provera maksimizovanog prozora", ex);
            return false;
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr prozor);
}
