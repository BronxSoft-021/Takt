using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Takt.Merenje;
using Takt.Sistem;

namespace Takt.Vm;

/// <summary>One program that draws frames right now, as the "Igre" part of the settings lists it.</summary>
public sealed class RedIgre : ObservableObject
{
    private string _fps = "";
    private string _stanje = "";
    private bool _mozeIgra;
    private bool _mozeNije;

    public RedIgre(string ime) => Ime = ime;

    /// <summary>The name as the sessions show it ("Hellblade2", not "Hellblade2-Win64-Shipping").</summary>
    public string Ime { get; }

    public string Fps { get => _fps; set => SetProperty(ref _fps, value); }

    /// <summary>What Takt thinks of it now: "igra sada", "uvek igra", "svakodnevni program"…</summary>
    public string Stanje { get => _stanje; set => SetProperty(ref _stanje, value); }

    public bool MozeIgra { get => _mozeIgra; set => SetProperty(ref _mozeIgra, value); }
    public bool MozeNije { get => _mozeNije; set => SetProperty(ref _mozeNije, value); }
}

/// <summary>
/// The "Igre" part of the settings (30. 11. 2026): which programs draw frames now, and the user's two lists - "Ovo je
/// igra" (a game also in a window: WinUAE, StarCraft…) and "Nije igra" (until now only the session list could add
/// to it, and nothing could take a name off). The lists are kept by <see cref="ProzorVm"/>, which saves them.
/// </summary>
public sealed class IgreVm : ObservableObject
{
    private static readonly HashSet<string> NePrikazuj = new(StringComparer.OrdinalIgnoreCase) { "Takt", "TaktSluzba", "dwm" };

    /// <summary>
    /// How long a program stays on the list after its last frame (30. 11. 2026): WinUAE in a window pauses, or stops
    /// drawing, the moment Takt is clicked - and it fell off the list before it could be marked.
    /// </summary>
    public static readonly TimeSpan Pamti = TimeSpan.FromMinutes(30);

    private readonly Action<string, bool> _oznaci;
    private readonly Action<string> _skini;
    private bool _imaIzvor = true;

    /// <summary>Every program seen drawing, by its shown name: its own name, last frame and when it was first seen.</summary>
    private readonly Dictionary<string, (string Ime, DateTime Poslednji)> _vidjeni = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="oznaci">Puts a name on the "game" list (true) or the "not a game" list (false).</param>
    /// <param name="skini">Takes a name off both lists.</param>
    public IgreVm(Action<string, bool> oznaci, Action<string> skini)
    {
        _oznaci = oznaci;
        _skini = skini;
    }

    public ObservableCollection<RedIgre> Crtaju { get; } = [];
    public ObservableCollection<string> SuIgre { get; } = [];
    public ObservableCollection<string> NisuIgre { get; } = [];

    public bool NistaNeCrta => _imaIzvor && Crtaju.Count == 0;

    /// <summary>False when nothing counts frames (no service, no helper): the list cannot be shown, and it says why.</summary>
    public bool ImaIzvor
    {
        get => _imaIzvor;
        private set
        {
            if (!SetProperty(ref _imaIzvor, value)) return;
            OnPropertyChanged(nameof(NemaIzvora));
            OnPropertyChanged(nameof(NistaNeCrta));
        }
    }

    public bool NemaIzvora => !_imaIzvor;

    public bool ImaSuIgre => SuIgre.Count > 0;
    public bool ImaNisuIgre => NisuIgre.Count > 0;

    public void OvoJeIgra(string ime) => _oznaci(ime, true);
    public void NijeIgra(string ime) => _oznaci(ime, false);
    public void Skini(string ime) => _skini(ime);

    /// <summary>
    /// Every reading, also while the settings are closed: a game started before the settings were opened is on
    /// the list even if it no longer draws.
    /// </summary>
    public void Zapamti(Protokol.Igra[]? crtaju, DateTime sada)
    {
        foreach (var igra in crtaju ?? [])
            if (igra.Fps >= 1 && !NePrikazuj.Contains(igra.Ime))
                _vidjeni[IgraVm.LepoIme(igra.Ime)] = (igra.Ime, sada);

        foreach (var ime in _vidjeni.Where(v => sada - v.Value.Poslednji > Pamti).Select(v => v.Key).ToList())
            _vidjeni.Remove(ime);
    }

    /// <summary>
    /// One reading, while the settings are open. Rows are updated in place - a list rebuilt every second would move
    /// the button from under the mouse.
    /// </summary>
    /// <param name="crtaju">Every program that drew this second, or null when nothing counts frames.</param>
    /// <param name="igraPid">The game Takt follows now, if any.</param>
    public void Osvezi(Protokol.Igra[]? crtaju, int? igraPid, IReadOnlyCollection<string> suIgre, IReadOnlyCollection<string> nisuIgre,
        DateTime? vreme = null)
    {
        var trenutak = vreme ?? DateTime.Now;
        Zapamti(crtaju, trenutak);
        Uskladi(SuIgre, suIgre);
        Uskladi(NisuIgre, nisuIgre);
        OnPropertyChanged(nameof(ImaSuIgre));
        OnPropertyChanged(nameof(ImaNisuIgre));

        ImaIzvor = crtaju is not null;
        var sada = (crtaju ?? [])
            .Where(i => i.Fps >= 1 && !NePrikazuj.Contains(i.Ime))
            .GroupBy(i => IgraVm.LepoIme(i.Ime), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(i => i.Fps).First())
            .OrderByDescending(i => i.Fps)
            .ToList();

        for (int i = Crtaju.Count - 1; i >= 0; i--)
            if (!_vidjeni.ContainsKey(Crtaju[i].Ime))
                Crtaju.RemoveAt(i);

        foreach (var igra in sada)
        {
            string ime = IgraVm.LepoIme(igra.Ime);
            var red = Crtaju.FirstOrDefault(r => r.Ime.Equals(ime, StringComparison.OrdinalIgnoreCase));
            if (red is null) Crtaju.Add(red = new RedIgre(ime));

            bool jeste = BiracIgre.NaSpisku(suIgre, igra.Ime);
            bool nije = !jeste && BiracIgre.NaSpisku(nisuIgre, igra.Ime);
            bool svakodnevan = BiracIgre.Svakodnevan(igra.Ime);

            red.Fps = Format.Broj(igra.Fps, Jedinica.Kadrovi) + " FPS";
            red.Stanje = Tekst.T(igra.Pid == igraPid ? "igra sada"
                : jeste ? "uvek igra"
                : nije ? "nije igra"
                : svakodnevan ? "svakodnevni program"
                : "igra samo preko celog ekrana");
            red.MozeIgra = !jeste;
            red.MozeNije = !nije && (jeste || !svakodnevan);
        }

        // Seen in the last half hour, not drawing now (paused, in the background, closed): still markable.
        foreach (var (ime, (vlastito, poslednji)) in _vidjeni.OrderByDescending(v => v.Value.Poslednji))
        {
            if (sada.Any(s => IgraVm.LepoIme(s.Ime).Equals(ime, StringComparison.OrdinalIgnoreCase))) continue;
            var red = Crtaju.FirstOrDefault(r => r.Ime.Equals(ime, StringComparison.OrdinalIgnoreCase));
            if (red is null) Crtaju.Add(red = new RedIgre(ime));

            bool jeste = BiracIgre.NaSpisku(suIgre, vlastito);
            bool nije = !jeste && BiracIgre.NaSpisku(nisuIgre, vlastito);
            red.Fps = Format.Nema;
            red.Stanje = jeste ? Tekst.T("uvek igra")
                : nije ? Tekst.T("nije igra")
                : Tekst.P("crtao do {0}", $"{poslednji:HH:mm}");
            red.MozeIgra = !jeste;
            red.MozeNije = !nije && (jeste || !BiracIgre.Svakodnevan(vlastito));
        }

        OnPropertyChanged(nameof(NistaNeCrta));
    }

    private static void Uskladi(ObservableCollection<string> prikaz, IReadOnlyCollection<string> spisak)
    {
        if (prikaz.SequenceEqual(spisak)) return;
        prikaz.Clear();
        foreach (var ime in spisak) prikaz.Add(ime);
    }
}
