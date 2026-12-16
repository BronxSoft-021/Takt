using System.Windows;
using System.Windows.Controls;
using Takt.Vm;

namespace Takt.Prikaz;

/// <summary>Settings screen. The buttons only pass the click to the view model.</summary>
public partial class EkranPodesavanja : UserControl
{
    public EkranPodesavanja()
    {
        InitializeComponent();
        IsVisibleChanged += async (_, e) =>
        {
            if (e.NewValue is true && Vm is { } vm) await vm.OsveziUsluguAsync();
        };
        DataContextChanged += async (_, _) =>
        {
            if (IsVisible && Vm is { } vm) await vm.OsveziUsluguAsync();
        };
    }

    private PodesavanjaVm? Vm => DataContext as PodesavanjaVm;

    private void NaSacuvaj(object sender, RoutedEventArgs e) => Vm?.Sacuvaj();

    private void NaFolder(object sender, RoutedEventArgs e) => Vm?.OtvoriFolder();

    private void NaObrisi(object sender, RoutedEventArgs e) => Vm?.ObrisiIstoriju();

    private void NaDrajver(object sender, RoutedEventArgs e) => Vm?.OtvoriDrajver();
    private async void NaUkljuciUslugu(object sender, RoutedEventArgs e) { if (Vm is { } vm) await vm.OsveziUsluguAsync(true); }
    private async void NaIskljuciUslugu(object sender, RoutedEventArgs e) { if (Vm is { } vm) await vm.OsveziUsluguAsync(false); }
    private async void NaOsveziUslugu(object sender, RoutedEventArgs e) { if (Vm is { } vm) await vm.OsveziUsluguAsync(); }

    private void NaOvoJeIgra(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string ime }) Vm?.Igre?.OvoJeIgra(ime);
    }

    private void NaNijeIgra(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string ime }) Vm?.Igre?.NijeIgra(ime);
    }

    private void NaSkini(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string ime }) Vm?.Igre?.Skini(ime);
    }

    /// <summary>The page is longer than the window; the wheel moves it smoothly, like the console.</summary>
    private void NaTockic(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer strana || strana.ScrollableHeight <= 0) return;
        Glatko.Uspravno(strana, -e.Delta * 0.6);
        e.Handled = true;
    }

    /// <summary>"Šta je novo →": the same panel the version in the status bar opens.</summary>
    private void NaIzmene(object sender, System.Windows.RoutedEventArgs e)
    {
        if (System.Windows.Window.GetWindow(this)?.DataContext is Takt.Vm.ProzorVm vm) vm.IzmeneOtvorene = true;
    }

    /// <summary>"Izveštaj o računaru →": saved where the person chooses (the desktop by default), then shown in Explorer.</summary>
    private void NaIzvestaj(object sender, System.Windows.RoutedEventArgs e)
    {
        if (System.Windows.Window.GetWindow(this)?.DataContext is not Takt.Vm.ProzorVm vm) return;
        var dijalog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = $"Takt-{Tekst.T("izvestaj")}-{DateTime.Now:yyyy-MM-dd}.txt",
            Filter = Tekst.T("Tekst") + " (*.txt)|*.txt",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };
        if (dijalog.ShowDialog(System.Windows.Window.GetWindow(this)) != true) return;

        try
        {
            System.IO.File.WriteAllText(dijalog.FileName, vm.IzvestajORacunaru(), new System.Text.UTF8Encoding(true));
            System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{dijalog.FileName}\"");
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Izveštaj o računaru", ex);
            System.Windows.MessageBox.Show(System.Windows.Window.GetWindow(this)!, ex.Message, Tekst.T("Izveštaj o računaru"));
        }
    }

    private void NaPomoc(object sender, System.Windows.RoutedEventArgs e)
    {
        if (System.Windows.Window.GetWindow(this)?.DataContext is Takt.Vm.ProzorVm vm) vm.PomocOtvorena = true;
    }
}
