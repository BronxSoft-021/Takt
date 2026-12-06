using System.ServiceProcess;
using Takt;
using Takt.Sistem;

namespace TaktSluzba;

/// <summary>
/// The service itself is a shell: it starts the engine and stops it. Everything that reads sensors, keeps the
/// history and talks to the window lives in <see cref="UsluzniMotor"/>, so it can be tested without the SCM.
/// </summary>
public sealed class TaktServis : ServiceBase
{
    private readonly Func<Podesavanja> _ucitaj;
    private UsluzniMotor? _motor;

    public TaktServis(Func<Podesavanja> ucitaj)
    {
        _ucitaj = ucitaj;
        ServiceName = Instalacija.Ime;
        CanStop = true;
        CanShutdown = true;
        AutoLog = true;
    }

    /// <summary>
    /// Hardware can take time to respond during startup. Keep the SCM informed until the engine starts
    /// so the service enters Running only after successful initialization.
    /// </summary>
    protected override void OnStart(string[] args)
    {
        RequestAdditionalTime(15_000);
        var motor = new UsluzniMotor(_ucitaj);
        try
        {
            var pokretanje = Task.Run(motor.Pokreni);
            while (!pokretanje.Wait(TimeSpan.FromSeconds(5))) RequestAdditionalTime(15_000);
            _motor = motor;
            Dnevnik.Upisi("Usluga: pokrenuta.");
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Usluga: pokretanje motora", ex);
            motor.Dispose();
            throw;
        }
    }

    protected override void OnStop()
    {
        _motor?.Dispose();
        _motor = null;
        Dnevnik.Upisi("Usluga: zaustavljena.");
    }

    protected override void OnShutdown() => OnStop();
}
