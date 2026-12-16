using System.Text.Json;
using Takt.Sistem;
using Takt.Vm;

namespace Takt.Testovi;

public static class ValutaTest
{
    public static Task Cena()
    {
        var p = JsonSerializer.Deserialize<Podesavanja>("{\"CenaKwh\":12.5}")!.Ispravno();
        Proveri.Jednako("RSD", p.ValutaKwh, "stari izbori koriste RSD");
        Proveri.Jednako<double?>(12.5, p.CenaKwh, "stara cena ostaje");
        Proveri.Da(p.PromeniValutu("eur"), "kod se normalizuje");
        Proveri.Jednako("EUR", p.ValutaKwh, "EUR je izabran");
        Proveri.Da(p.CenaKwh is null, "promena valute ne preimenuje staru cenu");
        p.CenaKwh = 0.1234;
        Proveri.Da(p.PromeniValutu("EUR") && p.CenaKwh == 0.1234, "isti kod ne briše cenu");
        Proveri.Da(!p.PromeniValutu("E1R"), "neispravan kod se odbija");
        p = JsonSerializer.Deserialize<Podesavanja>(JsonSerializer.Serialize(p))!.Ispravno();
        Proveri.Jednako("EUR", p.ValutaKwh, "valuta učitana");
        Proveri.Jednako<double?>(0.1234, p.CenaKwh, "preciznost učitana");
        var prethodnaCena = IzvestajSesije.CenaKwh;
        var prethodnaValuta = IzvestajSesije.ValutaKwh;
        var jezik = Tekst.Jezik;
        try
        {
            Tekst.Postavi(Tekst.Srpski);
            IzvestajSesije.CenaKwh = 0.25;
            IzvestajSesije.ValutaKwh = "EUR";
            Proveri.Jednako("200 Wh · ≈ 0,05 EUR", IzvestajSesije.EnergijaSaCenom(200), "procena u EUR");
            Tekst.Postavi(Tekst.Engleski);
            IzvestajSesije.ValutaKwh = "USD";
            Proveri.Jednako("200 Wh · ≈ 0.05 USD", IzvestajSesije.EnergijaSaCenom(200), "engleski format i USD");
            IzvestajSesije.CenaKwh = null;
            Proveri.Jednako("200 Wh", IzvestajSesije.EnergijaSaCenom(200), "bez cene samo energija");
        }
        finally
        {
            IzvestajSesije.CenaKwh = prethodnaCena;
            IzvestajSesije.ValutaKwh = prethodnaValuta;
            Tekst.Postavi(jezik);
        }
        return Task.CompletedTask;
    }
}
