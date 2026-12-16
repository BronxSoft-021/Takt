using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Prikaz;

/// <summary>
/// The window. Clicks are passed to <see cref="ProzorVm"/>. The only thing it does itself is the Scene's frame:
/// no title bar and maximized on the screen it is on, and back to the old frame when the Scene ends.
/// </summary>
public partial class GlavniProzor : Window
{
    private (WindowState Stanje, WindowStyle Stil, ResizeMode Velicina)? _preScene;

    public GlavniProzor()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ProzorVm stari)
            {
                stari.PropertyChanged -= NaPromenu;
                stari.ZahtevZaAutomatskuScenu -= OtvoriAutomatskuScenu;
            }
            if (e.NewValue is ProzorVm novi)
            {
                novi.PropertyChanged += NaPromenu;
                novi.ZahtevZaAutomatskuScenu += OtvoriAutomatskuScenu;
            }
        };
        Loaded += (_, _) => { if (Vm?.Scena == true) PrimeniScenu(true); };
        PreviewKeyDown += NaTaster;
        SizeChanged += (_, _) => PrilagodiPult();
    }

    /// <summary>
    /// The solo panel keeps at least this much; the console takes the rest. Until 14. 12. 2026 the console stopped
    /// at a fixed 560 px, so with the MASTER strip the last channel was cut off even on a wide window.
    /// </summary>
    public const double NajmanjeSola = 540;

    private void PrilagodiPult() =>
        KolonaPulta.MaxWidth = Math.Max(560, ActualWidth - 24 - NajmanjeSola);

    private ProzorVm? Vm => DataContext as ProzorVm;

    private void NaPromenu(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProzorVm.Scena) && Vm is { } vm) PrimeniScenu(vm.Scena);
        // "What is new" always opens at the newest version.
        if (e.PropertyName == nameof(ProzorVm.IzmeneOtvorene) && Vm is { IzmeneOtvorene: true }) SvitakIzmena.ScrollToTop();
        if (e.PropertyName == nameof(ProzorVm.PomocOtvorena) && Vm is { PomocOtvorena: true })
        {
            SvitakPomoci.ScrollToTop();
            // The search field takes the keyboard: the help opens ready to type into.
            Dispatcher.BeginInvoke(new Action(() => PretragaPomoci.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }
        if (e.PropertyName == nameof(ProzorVm.PomocUpit)) SvitakPomoci.ScrollToTop();
    }

    /// <summary>The Scene on F1 or F11 (the button says F1), Esc only leaves it.</summary>
    private void NaTaster(object sender, KeyEventArgs e)
    {
        if (Vm is not { } vm) return;
        // The button says "Scene F1" and the handler listened only for F11, so the key written on the button did
        // nothing (found 19. 11. 2026). Both open it now.
        if (e.Key == Key.Escape && vm.IzmeneOtvorene && !vm.Scena) { vm.IzmeneOtvorene = false; e.Handled = true; }
        else if (e.Key == Key.Escape && vm.PomocOtvorena && !vm.Scena) { vm.PomocOtvorena = false; e.Handled = true; }
        else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && vm.PomocOtvorena)
        {
            PretragaPomoci.Focus();
            PretragaPomoci.SelectAll();
            e.Handled = true;
        }
        else if (e.Key is Key.F1 or Key.F11) { vm.Scena = !vm.Scena; e.Handled = true; }
        else if (e.Key == Key.Escape && vm.Scena) { vm.UgasiScenuRukom(); e.Handled = true; }
        else if (e.Key == Key.Escape && vm.Reprodukuje) { vm.ZavrsiReprodukciju(); e.Handled = true; }
        else if (e.Key == Key.Space && vm.Reprodukcija is { } r && Keyboard.FocusedElement is not System.Windows.Controls.TextBox)
        {
            r.PustiIliStani();
            e.Handled = true;
        }
    }

    private void NaZavrsiReprodukciju(object sender, RoutedEventArgs e) => Vm?.ZavrsiReprodukciju();

    private void NaPustiStani(object sender, RoutedEventArgs e) => Vm?.Reprodukcija?.PustiIliStani();

    private Rect? _preMesto;
    private bool _pasivnaScena;

    private void OtvoriAutomatskuScenu(int pid)
    {
        if (Vm is not { } vm) return;
        var ekrani = ProzorPamet.SviEkrani();
        var cilj = ProzorPamet.EkranAutomatskeScene(vm.Podesavanja.ScenaNaEkranu,
            ProzorPamet.EkranProzora(this), BiracIgre.EkranPrednjeIgre(pid), ekrani);
        if (cilj is not null) vm.OtvoriAutomatskuScenu(cilj);
    }

    /// <summary>The window was hidden in the tray (or never shown, started with Windows) when the Scene came on.</summary>
    private bool _bioSkriven;

    /// <summary>"Otvori Takt" from the tray during a Scene that came from the tray: the person wants the window, so
    /// it stays when the Scene ends.</summary>
    public void OtvorenRukom() => _bioSkriven = false;

    /// <summary>
    /// Into the Scene and back. A window hidden in the tray or minimized comes up for it - the automatic Scene
    /// used to change the state of a hidden window and nothing appeared (21. 11. 2026) - and goes back where it
    /// was when the Scene ends: to the tray, or to the taskbar.
    /// </summary>
    private void PrimeniScenu(bool scena)
    {
        var automatskiEkran = Vm?.EkranAutomatskeScene;
        if (scena && automatskiEkran is not null)
        {
            if (_preScene is not null) return;
            var ekran = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(e => e.DeviceName == automatskiEkran.Ime);
            if (ekran is null) return;
            _pasivnaScena = true;
            BezAktivacije(hwnd => PromeniScenu(true, ekran.Bounds, hwnd));
        }
        else if (!scena && _pasivnaScena)
        {
            _pasivnaScena = false;
            BezAktivacije(hwnd => PromeniScenu(false));
        }
        else PromeniScenu(scena);
    }

    private void PromeniScenu(bool scena, System.Drawing.Rectangle? automatskiOkvir = null, IntPtr hwnd = default)
    {
        if (scena)
        {
            if (_preScene is not null) return;
            _preScene = (WindowState, WindowStyle, ResizeMode);
            _preMesto = new Rect(Left, Top, Width, Height);
            _bioSkriven = !IsVisible;

            if (automatskiOkvir is { } okvir)
            {
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                if (_bioSkriven)
                {
                    SetWindowPos(hwnd, IntPtr.Zero, okvir.X, okvir.Y, okvir.Width, okvir.Height, NoZOrder | NoActivate);
                    PrikaziBezFokusa(this);
                }
                if (!SetWindowPos(hwnd, IntPtr.Zero, okvir.X, okvir.Y, okvir.Width, okvir.Height, NoZOrder | NoActivate))
                    Dnevnik.Greska("Položaj automatske Scene", new Win32Exception(Marshal.GetLastWin32Error()));
                return;
            }

            NaDrugiEkran();

            // Manual Scene still uses the ordinary maximized window.
            if (_bioSkriven) PrikaziBezFokusa(this);

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            // Normal first: a window already maximized keeps its frame-size otherwise.
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
            return;
        }

        if (_preScene is not { } pre) return;
        _preScene = null;
        WindowStyle = pre.Stil;
        ResizeMode = pre.Velicina;
        WindowState = pre.Stanje;

        // Back where it was before the Scene: the Scene may have taken the other screen. The place is set after the
        // window has come out of the maximized state - WPF re-applies its own "restore bounds" on that change and
        // would overwrite a Left/Top written before it (measured 19. 11. 2026: the window came back at the wrong
        // place, 2335 instead of 100).
        if (_preMesto is { } mesto)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Left = mesto.Left;
                Top = mesto.Top;
                Width = mesto.Width;
                Height = mesto.Height;
            }), System.Windows.Threading.DispatcherPriority.Background);
        }
        _preMesto = null;

        // It came from the tray: back to the tray.
        if (_bioSkriven)
        {
            _bioSkriven = false;
            Hide();
        }
    }

    private void BezAktivacije(Action<IntPtr> promena)
    {
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        int stil = GetWindowLong(hwnd, GwlExStyle);
        int dodaj = ExNoActivate & ~stil;
        if (dodaj != 0) SetWindowLong(hwnd, GwlExStyle, stil | dodaj);
        try { promena(hwnd); }
        finally
        {
            if (dodaj != 0) SetWindowLong(hwnd, GwlExStyle, GetWindowLong(hwnd, GwlExStyle) & ~dodaj);
        }
    }

    private const int GwlExStyle = -20, ExNoActivate = 0x08000000;
    private const uint NoZOrder = 0x0004, NoActivate = 0x0010;
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int style);
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr posle, int x, int y, int sirina, int visina, uint opcije);

    /// <summary>
    /// Shows a hidden window without taking the focus. WPF refuses that for a maximized window ("Cannot show Window
    /// when ShowActivated is false and WindowState is set to Maximized"): a window hidden in the tray while
    /// maximized threw here when a game started (1. 12. 2026), and with ShowActivated left false every "Otvori
    /// Takt" from the tray threw too. So the window comes up normal (the Scene maximizes it right after), and
    /// ShowActivated is always put back. Public for a test.
    /// </summary>
    public static void PrikaziBezFokusa(Window prozor)
    {
        if (prozor.WindowState == WindowState.Maximized) prozor.WindowState = WindowState.Normal;
        prozor.ShowActivated = false;
        try
        {
            prozor.Show();
        }
        finally
        {
            prozor.ShowActivated = true;
        }
    }

    /// <summary>
    /// Two screens or more: the Scene goes where the settings say - by default to the one the window is not on, so
    /// the game keeps its own screen and the console is watched on the other one. One screen: nothing moves.
    /// </summary>
    private void NaDrugiEkran()
    {
        var ekrani = Takt.Sistem.ProzorPamet.SviEkrani();
        var drugi = Takt.Sistem.ProzorPamet.EkranScene(Vm?.Podesavanja.ScenaNaEkranu,
            Takt.Sistem.ProzorPamet.EkranProzora(this), ekrani);
        if (drugi is null) return;

        // In DIPs (the old code used the monitor's pixels, wrong at 125 %).
        var okvir = drugi.Okvir;
        Left = okvir.Left + 50;
        Top = okvir.Top + 50;
        Width = Math.Min(1200, okvir.Width - 100);
        Height = Math.Min(800, okvir.Height - 100);
    }

    private void NaVerziju(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm) vm.IzmeneOtvorene = true;
    }

    private void NaZatvoriIzmene(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm) vm.IzmeneOtvorene = false;
    }

    /// <summary>A click beside the panel closes it; a click on the panel itself does not reach here.</summary>
    private void NaPozadinuIzmena(object sender, MouseButtonEventArgs e)
    {
        if (Vm is { } vm) vm.IzmeneOtvorene = false;
    }

    private void NaKarticuIzmena(object sender, MouseButtonEventArgs e) => e.Handled = true;

    private void NaPomoc(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm) vm.PomocOtvorena = true;
    }

    private void NaZatvoriPomoc(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm) vm.PomocOtvorena = false;
    }

    private void NaPozadinuPomoci(object sender, MouseButtonEventArgs e)
    {
        if (Vm is { } vm) vm.PomocOtvorena = false;
    }

    private void NaScenu(object sender, RoutedEventArgs e)
    {
        if (Vm is { } vm) vm.Scena = true;
    }

    private void NaSesije(object sender, RoutedEventArgs e) => Vm?.PrikaziSesije();

    private void NaPrikazNaZahtev(object sender, RoutedEventArgs e)
    {
        if (Application.Current is App app) app.PrikaziNaZahtev();
    }

    private void NaPodesavanja(object sender, RoutedEventArgs e) => Vm?.PreklopiPodesavanja();

    private void NaPomocnika(object sender, RoutedEventArgs e) => _ = Vm?.UkljuciPomocnikaAsync();

    private void NaKanal(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KanalVm kanal } && Vm is { } vm) vm.Kanal = kanal;
    }

    /// <summary>Right click on the disk strip: what its meters show (see <see cref="MeniDiskova"/>).</summary>
    private void NaDesniKlik(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KanalVm { JeGrupa: true } kanal } mesto && Vm is { } vm)
        {
            MeniDiskova.Otvori(mesto, vm, kanal);
            e.Handled = true;
        }
    }

    private void NaSolo(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KanalVm kanal } && Vm is { } vm) vm.Kanal = kanal;
        e.Handled = true;
    }

    /// <summary>The console scrolls sideways; the mouse wheel moves it smoothly, as nobody looks for a thin bar below.</summary>
    private void NaTockicPulta(object sender, MouseWheelEventArgs e)
    {
        if (sender is not System.Windows.Controls.ScrollViewer pult || pult.ScrollableWidth <= 0) return;

        // One notch is 120; about 70 pixels of travel feels like one step of a page, and the rest is the glide.
        Glatko.Vodoravno(pult, -e.Delta * 0.6);
        e.Handled = true;
    }

    private void NaClip(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KanalVm kanal }) kanal.UgasiClip();
        e.Handled = true;
    }

    private void NaUtisaj(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: KanalVm kanal } && Vm is { } vm) vm.Utisaj(kanal);
        e.Handled = true;
    }
}
