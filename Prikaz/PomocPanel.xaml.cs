using System.Windows.Controls;

namespace Takt.Prikaz;

public partial class PomocPanel : UserControl
{
    public static IReadOnlyList<Pomoc.Odeljak> Odeljci => Pomoc.Spisak;

    public PomocPanel() => InitializeComponent();
}
