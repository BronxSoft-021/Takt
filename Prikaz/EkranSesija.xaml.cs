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
        if (DataContext is not SesijeVm { Izabrana: { } izabrana } vm) return;

        int broj = vm.BrojZa(izabrana.Igra);
        var odgovor = MessageBox.Show(Window.GetWindow(this)!,
            Tekst.P("„{0}“ više neće biti igra: Takt ga neće snimati niti zbog njega paliti Scenu.\n\nDa li da njegove sačuvane sesije ({1}) prebacim u Korpu za otpatke?", izabrana.Igra, broj),
            Tekst.T("Nije igra"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes);

        if (odgovor == MessageBoxResult.Cancel) return;
        vm.NijeIgra(obrisiSesije: odgovor == MessageBoxResult.Yes);
    }
}
