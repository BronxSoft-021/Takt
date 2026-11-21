using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Takt.Vm;

/// <summary>The list of game sessions (newest first) and the report of the one chosen.</summary>
public sealed class SesijeVm : ObservableObject
{
    private IzvestajSesije? _izabrana;
    private readonly Func<string, bool, IReadOnlyList<IzvestajSesije>>? _nijeIgra;

    /// <param name="nijeIgra">Marks a program "not a game" (and optionally moves its sessions to the Recycle Bin);
    /// gives back the sessions that are left.</param>
    public SesijeVm(IEnumerable<IzvestajSesije> sesije, Func<string, bool, IReadOnlyList<IzvestajSesije>>? nijeIgra = null)
    {
        Sesije = new ObservableCollection<IzvestajSesije>(sesije);
        _izabrana = Sesije.FirstOrDefault();
        _nijeIgra = nijeIgra;
    }

    public ObservableCollection<IzvestajSesije> Sesije { get; }

    public IzvestajSesije? Izabrana
    {
        get => _izabrana;
        set => SetProperty(ref _izabrana, value);
    }

    public bool Prazno => Sesije.Count == 0;

    /// <summary>How many saved sessions the program has (the question before "Nije igra" says it).</summary>
    public int BrojZa(string igra) => Sesije.Count(s => s.Igra.Equals(igra, StringComparison.OrdinalIgnoreCase));

    /// <summary>The chosen session's program is not a game: Takt stops counting it, and the list is refreshed.</summary>
    public void NijeIgra(bool obrisiSesije)
    {
        if (_nijeIgra is null || Izabrana is not { } izabrana) return;

        var ostale = _nijeIgra(izabrana.Igra, obrisiSesije);
        Sesije.Clear();
        foreach (var s in ostale) Sesije.Add(s);
        Izabrana = Sesije.FirstOrDefault();
        OnPropertyChanged(nameof(Prazno));
    }
}
