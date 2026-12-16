using System.Text.Json;
using Takt.Sistem;

namespace Takt.Testovi;

public static class KompatibilnostTest
{
    public static Task Rezim()
    {
        Proveri.Da(!new Podesavanja().KoristiGpuCrtanje, "eksperimentalno GPU iscrtavanje je podrazumevano isključeno");
        var p = JsonSerializer.Deserialize<Podesavanja>("{\"CrtanjeGrafickom\":true}")!;
        Proveri.Da(p.KoristiGpuSenzore && p.KoristiFps && p.KoristiGpuCrtanje, "stara podešavanja ostaju ista");
        p.RezimKompatibilnosti = true;
        Proveri.Da(!p.KoristiGpuSenzore && !p.KoristiFps && !p.KoristiGpuCrtanje, "kompatibilnost gasi sva tri GPU puta");
        p = JsonSerializer.Deserialize<Podesavanja>(JsonSerializer.Serialize(p))!;
        Proveri.Da(p.RezimKompatibilnosti && p.MeriGrafiku && p.MeriFps && p.CrtanjeGrafickom, "originalna podešavanja ostaju sačuvana");
        p.RezimKompatibilnosti = false;
        Proveri.Da(p.KoristiGpuSenzore && p.KoristiFps && p.KoristiGpuCrtanje, "vraćaju se originalne funkcije");
        p.MeriGrafiku = false;
        Proveri.Da(!p.KoristiGpuSenzore && p.KoristiFps && p.KoristiGpuCrtanje, "GPU senzori su nezavisni");
        p.MeriGrafiku = true;
        p.MeriFps = false;
        Proveri.Da(p.KoristiGpuSenzore && !p.KoristiFps && p.KoristiGpuCrtanje, "FPS je nezavisan");
        return Task.CompletedTask;
    }
}
