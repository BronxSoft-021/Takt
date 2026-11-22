using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Takt.Vm;

namespace Takt.Prikaz;

/// <summary>
/// The disk strip's right click: what its meters show - temperature, read or write speed, lifetime (SMART) or
/// used space. The same choice as in the settings, and it changes at once (the user's wish, 22. 11. 2026).
/// </summary>
public static class MeniDiskova
{
    public static void Otvori(FrameworkElement gde, ProzorVm vm, KanalVm kanal)
    {
        if (!kanal.JeGrupa) return;

        var meni = new ContextMenu { PlacementTarget = gde, Placement = PlacementMode.MousePoint };
        meni.Items.Add(new MenuItem { Header = Tekst.T("Traka diskova pokazuje"), IsEnabled = false });

        foreach (var vrsta in KanalVm.VrsteDiskova)
        {
            var stavka = new MenuItem { Header = PodesavanjaVm.NazivMetra(vrsta), IsChecked = vm.Podesavanja.DiskMetar == vrsta };
            stavka.Click += (_, _) => vm.PromeniDiskMetar(vrsta);
            meni.Items.Add(stavka);
        }

        // During a game the strip shows the game's drive whatever is chosen; the choice comes back after it.
        if (kanal.DiskIgre is not null)
            meni.Items.Add(new MenuItem { Header = Tekst.T("Za vreme igre: samo disk igre"), IsEnabled = false });

        meni.IsOpen = true;
    }
}
