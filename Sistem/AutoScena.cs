namespace Takt.Sistem;

/// <summary>
/// When the Scene comes on by itself. A game starts: it comes on, once. The game is over only after it has not
/// drawn for <see cref="Strpljenje"/> - an Alt+Tab, a loading screen or a cut scene that pauses the frames does not
/// end it (the same patience as the session recorder). Until then nothing happens: a person who closed the Scene
/// with Esc is not overruled by the same game, and a game that comes back from an Alt+Tab does not open it again.
/// Before 21. 11. 2026 every one-second gap closed the Scene and the next frame reopened it. Public for a test.
/// </summary>
public sealed class AutoScena
{
    public static readonly TimeSpan Strpljenje = TimeSpan.FromSeconds(15);

    public enum Odluka
    {
        Nista,
        Uci,
        Izadji,
    }

    private bool _igra;
    private DateTime? _nemaOd;

    /// <summary>One reading: is there a game now, and is the Scene on.</summary>
    public Odluka Odluci(bool ukljuceno, bool igraAktivna, bool uSceni, DateTime sada)
    {
        if (igraAktivna)
        {
            _nemaOd = null;
            if (_igra) return Odluka.Nista;

            _igra = true;
            return ukljuceno && !uSceni ? Odluka.Uci : Odluka.Nista;
        }

        if (!_igra) return Odluka.Nista;

        _nemaOd ??= sada;
        if (sada - _nemaOd < Strpljenje) return Odluka.Nista;

        // The game is really over.
        _igra = false;
        _nemaOd = null;
        return ukljuceno && uSceni ? Odluka.Izadji : Odluka.Nista;
    }
}
