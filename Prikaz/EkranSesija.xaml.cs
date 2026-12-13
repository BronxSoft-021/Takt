using System.Windows;
using System.Windows.Controls;
using Takt.Vm;

namespace Takt.Prikaz;

/// <summary>The list of game sessions and the chosen report. The content comes from <see cref="Vm.SesijeVm"/>.</summary>
public partial class EkranSesija : UserControl
{
    public EkranSesija() => InitializeComponent();

    /// <summary>
    /// "Nije igra": asks once, says what happens, and offers to move the program's sessions to the Recycle Bin.
    /// Yes = mark and remove the sessions, No = only mark, Cancel = nothing.
    /// </summary>
    private void NaNijeIgra(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SesijeVm { IzabranaIgra: { } igra } vm) return;

        int broj = igra.Sesije.Count;
        var odgovor = MessageBox.Show(Window.GetWindow(this)!,
            Tekst.P("„{0}“ više neće biti igra: Takt ga neće snimati niti zbog njega paliti Scenu.\n\nDa li da njegove sačuvane sesije ({1}) prebacim u Korpu za otpatke?", igra.Ime, broj),
            Tekst.T("Nije igra"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes);

        if (odgovor == MessageBoxResult.Cancel) return;
        vm.NijeIgra(obrisiSesije: odgovor == MessageBoxResult.Yes);
    }

    /// <summary>
    /// A wide window puts the session's report beside the table, a narrow one under it - beside a 500-pixel table
    /// a narrow window left the report no room at all, and it disappeared.
    /// </summary>
    private void NaVelicinu(object sender, SizeChangedEventArgs e)
    {
        bool siroko = Sadrzaj.ActualWidth >= 500 + 24 + 300;
        Sadrzaj.ColumnDefinitions[0].Width = siroko ? new GridLength(500) : new GridLength(1, GridUnitType.Star);
        Sadrzaj.ColumnDefinitions[1].Width = siroko ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(Izvestaj, siroko ? 2 : 3);
        Grid.SetColumn(Izvestaj, siroko ? 1 : 0);
        Grid.SetColumnSpan(Izvestaj, siroko ? 1 : 2);
        Izvestaj.Margin = siroko ? new Thickness(24, 6, 0, 0) : new Thickness(0, 18, 0, 0);
        Izvestaj.MaxWidth = siroko ? double.PositiveInfinity : 640;
        Izvestaj.HorizontalAlignment = siroko ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
    }

    /// <summary>"Pusti na pultu": the console plays the session; a reason in a box when it cannot.</summary>
    private void NaPusti(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SesijeVm vm) return;
        if (vm.Pusti() is { } razlog)
            MessageBox.Show(Window.GetWindow(this)!, razlog, Tekst.T("Pusti na pultu"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>"Izvezi CSV": the recording as a table for Excel, where the person chooses.</summary>
    private void NaCsv(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SesijeVm { Zapis: { } fajl, Izabrana: { } sesija }) return;
        var dijalog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = sesija.Osnova + ".csv",
            Filter = Tekst.T("CSV tabela") + " (*.csv)|*.csv",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        if (dijalog.ShowDialog(Window.GetWindow(this)) != true) return;

        try
        {
            ZapisSesije.Ucitaj(fajl).IzveziCsv(dijalog.FileName);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Izvoz CSV", ex);
            MessageBox.Show(Window.GetWindow(this)!, Tekst.T("Izvoz nije uspeo: ") + ex.Message, Tekst.T("Izvezi CSV"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void NaOznakuGotovo(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) =>
        (DataContext as SesijeVm)?.SacuvajOznaku();

    private void NaOznakuTaster(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        (DataContext as SesijeVm)?.SacuvajOznaku();
        e.Handled = true;
    }

    /// <summary>A row of the game's table: its report beside or under it.</summary>
    private void NaRed(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RedPoredjenja red } && DataContext is SesijeVm vm) vm.Izabrana = red.Sesija;
    }
}
