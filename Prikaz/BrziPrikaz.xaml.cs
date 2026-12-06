using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Takt.Merenje;
using Takt.Vm;
using Screen = System.Windows.Forms.Screen;

namespace Takt.Prikaz;

public partial class BrziPrikaz : Window
{
    public const string Precica = "Ctrl+Shift+F10";

    private static readonly TimeSpan Trajanje = TimeSpan.FromSeconds(5);
    private readonly DispatcherTimer _tajmer = new() { Interval = TimeSpan.FromMilliseconds(80) };
    private long _pocetak;
    private ProzorVm? _vm;
    private KanalVm? _grafika;
    private Action? _naPrecicu;
    private IntPtr _hwnd;

    public BrziPrikaz()
    {
        InitializeComponent();
        _tajmer.Tick += (_, _) => Osvezi();
    }

    public bool RegistrujPrecicu(Action naPrecicu)
    {
        new WindowInteropHelper(this).EnsureHandle();
        if (!RegisterHotKey(_hwnd, IdPrecice, ModControl | ModShift | ModNoRepeat, VirtualKeyF10))
        {
            Dnevnik.Greska($"Prikaz na zahtev ({Precica})", new Win32Exception(Marshal.GetLastWin32Error()));
            return false;
        }
        _naPrecicu = naPrecicu;
        return true;
    }

    public void Prikazi(ProzorVm vm)
    {
        var ekran = Screen.FromHandle(GetForegroundWindow());
        new WindowInteropHelper(this).EnsureHandle();
        _vm = vm;
        _grafika = null;
        _pocetak = Stopwatch.GetTimestamp();
        Osvezi();

        if (!IsVisible)
        {
            NaEkran(ekran);
            Show();
        }
        // The first Show can apply WPF's initial placement. Reapply using the DPI of the target monitor.
        NaEkran(ekran);
        _tajmer.Start();
    }

    private void Osvezi()
    {
        double preostalo = 1 - Stopwatch.GetElapsedTime(_pocetak) / Trajanje;
        if (preostalo <= 0 || _vm is not { } vm)
        {
            _tajmer.Stop();
            Hide();
            _vm = null;
            _grafika = null;
            return;
        }

        Preostalo.ScaleX = preostalo;
        Fps.Text = vm.Igra.Aktivna ? vm.Igra.FpsTekst : Format.Nema;
        Low.Text = vm.Igra.Aktivna ? vm.Igra.Low1Tekst : Format.Nema;

        // Pick the busiest GPU at show time, so the two readings stay on the same card for the whole glance.
        _grafika ??= vm.Kanali.Where(k => k.Detalj.Grupa == Grupa.Grafika && !k.Prazan)
            .MaxBy(k => k.Levi?.Senzor.Broj ?? -1);
        Temperatura.Text = Format.Vrednost(_grafika?.Desni?.Senzor.Broj, Jedinica.Celzijus);
        var senzori = _grafika?.Detalj.Senzori;
        var zauzeto = senzori?.FirstOrDefault(s => s.Broj.HasValue && s.Senzor.Jedinica == Jedinica.Megabajt
            && Tekst.Isto(s.Ime, "VRAM zauzeto"));
        var procenat = senzori?.FirstOrDefault(s => s.Senzor.Jedinica == Jedinica.Procenat
            && Tekst.Isto(s.Ime, "Zauzeće VRAM"));
        Vram.Text = zauzeto?.Vrednost ?? procenat?.Vrednost ?? Format.Nema;
    }

    private void NaEkran(Screen ekran)
    {
        var prostor = ekran.WorkingArea;
        void Smesti(uint dpi)
        {
            double skala = dpi / 96.0;
            int x = prostor.Left + (int)Math.Max(0, (prostor.Width - Width * skala) / 2);
            int y = prostor.Top + (int)Math.Round(16 * skala);
            SetWindowPos(_hwnd, IntPtr.Zero, x, y, 0, 0, NoSize | NoZOrder | NoActivate);
        }

        uint dpi = GetDpiForWindow(_hwnd);
        Smesti(dpi);
        uint noviDpi = GetDpiForWindow(_hwnd);
        if (noviDpi != dpi) Smesti(noviDpi);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        int stil = GetWindowLong(_hwnd, GwlExStyle);
        // AllowsTransparency makes a layered window. WS_EX_TRANSPARENT passes pointer input to the game.
        SetWindowLong(_hwnd, GwlExStyle, stil | ExTransparent | ExNoActivate | ExToolWindow);
        HwndSource.FromHwnd(_hwnd).AddHook(NaPoruku);
    }

    private IntPtr NaPoruku(IntPtr hwnd, int poruka, IntPtr wParam, IntPtr lParam, ref bool obradjena)
    {
        if (poruka == WmHotkey && wParam.ToInt32() == IdPrecice && _naPrecicu is { } posao)
        {
            obradjena = true;
            Dispatcher.BeginInvoke(posao);
        }
        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        _tajmer.Stop();
        if (_naPrecicu is not null) UnregisterHotKey(_hwnd, IdPrecice);
        _naPrecicu = null;
        _vm = null;
        _grafika = null;
        base.OnClosed(e);
    }

    private const int IdPrecice = 1;
    private const int WmHotkey = 0x0312;
    private const uint ModControl = 0x0002, ModShift = 0x0004, ModNoRepeat = 0x4000, VirtualKeyF10 = 0x79;
    private const int GwlExStyle = -20, ExTransparent = 0x20, ExToolWindow = 0x80, ExNoActivate = 0x08000000;
    private const uint NoSize = 0x0001, NoZOrder = 0x0004, NoActivate = 0x0010;

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr hwnd, int index, int style);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr posle, int x, int y, int sirina, int visina, uint opcije);
    [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifikatori, uint taster);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
