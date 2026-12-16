using System.ServiceProcess;
using Takt.Sistem;
using TaktSluzba;

namespace Takt.Testovi;

public static class NadzorUslugeTest
{
    public static Task RezimIStatus()
    {
        Proveri.Jednako("disabled", Instalacija.NacinPokretanja("4"), "nadogradnja ne uključuje onemogućen servis");
        Proveri.Jednako("demand", Instalacija.NacinPokretanja("3"), "nadogradnja čuva ručno pokretanje");
        Proveri.Jednako("auto", Instalacija.NacinPokretanja(null), "prva instalacija koristi auto");
        Proveri.Jednako("auto", Instalacija.NacinPokretanja("2"), "automatski ostaje automatski");
        var jezik = Tekst.Jezik;
        try
        {
            Tekst.Postavi(Tekst.Srpski);
            Proveri.Jednako("Servis radi - pokretanje onemogućeno",
                NadzorUsluge.Opis(ServiceControllerStatus.Running, ServiceStartMode.Disabled), "status rada i režim nisu isto");
            Tekst.Postavi(Tekst.Engleski);
            Proveri.Jednako("Service stopped - automatic startup",
                NadzorUsluge.Opis(ServiceControllerStatus.Stopped, ServiceStartMode.Automatic), "status na engleskom");
        }
        finally { Tekst.Postavi(jezik); }
        return Task.CompletedTask;
    }
}
