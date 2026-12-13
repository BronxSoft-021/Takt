using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Takt.Vm;

namespace Takt.Sistem;

/// <summary>
/// Screenshot run: <c>Takt.exe --snimak &lt;folder&gt;</c>. Saves every screen as PNG and closes the program,
/// so the look can be checked without clicking through it (and without depending on this computer's hardware).
/// </summary>
public static class Slike
{
    public static async Task SacuvajSve(Window prozor, ProzorVm vm, string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            // Long enough for the real source to take a few readings, so the chart is not a single dot.
            await Task.Delay(2400);

            // One picture per channel in solo; "Disk 1" becomes "Disk-1.png".
            foreach (var kanal in vm.Kanali.ToList())
            {
                vm.Kanal = kanal;
                await Task.Delay(400);
                Sacuvaj(prozor, Path.Combine(folder, $"{kanal.Naslov.Replace(' ', '-').Replace(".", "")}.png"));
            }

            // The first channel over the last hour, from the history (or the sentence saying why there is none).
            vm.Kanal = vm.Kanali.FirstOrDefault();
            vm.Istorija.Raspon = IstorijaGrafika.Opcije[1];
            await Task.Delay(900);
            Sacuvaj(prozor, Path.Combine(folder, "Istorija.png"));
            vm.Istorija.Raspon = IstorijaGrafika.Opcije[0];

            vm.PrikaziSesije();
            await Task.Delay(400);
            Sacuvaj(prozor, Path.Combine(folder, "Sesije.png"));
            if (vm.Prikaz is SesijeVm sesije)
            {
                sesije.Pogled = SesijeVm.Pogledi[1];
                await Task.Delay(400);
                Sacuvaj(prozor, Path.Combine(folder, "Nedelje.png"));
            }

            // The report's lower half: why it stuttered, the label, playback and CSV (14. 12. 2026).
            if (vm.Prikaz is SesijeVm sesije2)
            {
                sesije2.Pogled = SesijeVm.Pogledi[0];
                await Task.Delay(300);
                if (Prvi<Takt.Prikaz.EkranSesija>(prozor) is { } ekranSesija)
                {
                    ekranSesija.OdeljakUzroka.BringIntoView();
                    await Task.Delay(400);
                    Sacuvaj(prozor, Path.Combine(folder, "Uzroci.png"));
                }

                // A probe session played on the console, ten times faster, a while in.
                sesije2.Pusti();
                if (vm.Reprodukcija is { } r)
                {
                    r.Pozicija = 47 * 60;
                    r.Brzina = ReprodukcijaVm.Brzine[1];
                    await Task.Delay(1500);
                    Sacuvaj(prozor, Path.Combine(folder, "Reprodukcija.png"));
                    vm.ZavrsiReprodukciju();
                }
            }

            vm.PrikaziPodesavanja();
            await Task.Delay(400);
            Sacuvaj(prozor, Path.Combine(folder, "Podesavanja.png"));

            // And further down, where the games and their lists are.
            if (Nadji<System.Windows.Controls.ScrollViewer>(prozor) is { } svitak)
            {
                svitak.ScrollToVerticalOffset(760);
                await Task.Delay(300);
                Sacuvaj(prozor, Path.Combine(folder, "Podesavanja-2.png"));
                svitak.ScrollToVerticalOffset(0);
            }

            // "What is new", opened from the version in the status bar.
            vm.IzmeneOtvorene = true;
            await Task.Delay(400);
            Sacuvaj(prozor, Path.Combine(folder, "Izmene.png"));
            vm.IzmeneOtvorene = false;

            // "Help", opened from the "?" in the header.
            vm.PomocOtvorena = true;
            await Task.Delay(400);
            Sacuvaj(prozor, Path.Combine(folder, "Pomoc.png"));
            vm.PomocUpit = "vram";
            await Task.Delay(400);
            Sacuvaj(prozor, Path.Combine(folder, "Pomoc-pretraga.png"));
            vm.PomocOtvorena = false;

            // The Scene, as on the second screen (the window is maximized on the screen it is on).
            vm.Scena = true;
            await Task.Delay(1200);
            Sacuvaj(prozor, Path.Combine(folder, "Scena.png"));
            vm.Scena = false;
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Snimak ekrana", ex);
        }
        finally
        {
            // What was asked for in English and is missing from the table (empty file = nothing missing).
            if (Takt.Tekst.JeEngleski && Directory.Exists(folder))
                File.WriteAllLines(Path.Combine(folder, "neprevedeno.txt"), Takt.Tekst.Promasaji.Keys.Order());
            Application.Current.Shutdown();
        }
    }

    /// <summary>The first <typeparamref name="T"/> under the settings screen.</summary>
    private static T? Nadji<T>(DependencyObject koren) where T : DependencyObject =>
        Nadji<T, Takt.Prikaz.EkranPodesavanja>(koren);

    /// <summary>The first <typeparamref name="T"/> under the first <typeparamref name="TEkran"/>.</summary>
    private static T? Nadji<T, TEkran>(DependencyObject koren) where T : DependencyObject where TEkran : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(koren); i++)
        {
            var dete = VisualTreeHelper.GetChild(koren, i);
            if (dete is TEkran ekran) return Prvi<T>(ekran);
            if (Nadji<T, TEkran>(dete) is { } nadjen) return nadjen;
        }
        return null;
    }

    private static T? Prvi<T>(DependencyObject koren) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(koren); i++)
        {
            var dete = VisualTreeHelper.GetChild(koren, i);
            if (dete is T trazen) return trazen;
            if (Prvi<T>(dete) is { } nadjen) return nadjen;
        }
        return null;
    }

    private static void Sacuvaj(Window prozor, string putanja)
    {
        prozor.UpdateLayout();

        // The window's content, not the window: the frame and title bar are drawn by Windows, and rendering
        // the Window itself leaves a white strip where they would be.
        if (prozor.Content is not FrameworkElement sadrzaj) return;

        int sirina = (int)Math.Ceiling(sadrzaj.ActualWidth);
        int visina = (int)Math.Ceiling(sadrzaj.ActualHeight);
        if (sirina < 10 || visina < 10) return;

        var slika = new RenderTargetBitmap(sirina, visina, 96, 96, PixelFormats.Pbgra32);
        var crtez = new DrawingVisual();
        using (var dc = crtez.RenderOpen())
        {
            dc.DrawRectangle(prozor.Background, null, new Rect(0, 0, sirina, visina));
            dc.DrawRectangle(new VisualBrush(sadrzaj), null, new Rect(0, 0, sirina, visina));
        }
        slika.Render(crtez);

        var koder = new PngBitmapEncoder();
        koder.Frames.Add(BitmapFrame.Create(slika));

        using var tok = File.Create(putanja);
        koder.Save(tok);
    }
}
