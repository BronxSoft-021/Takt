using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Takt.Sistem;

/// <summary>
/// Read and write speed of each physical disk, from Windows' own counters (IOCTL_DISK_PERFORMANCE). The counters
/// live in the disk driver, so asking them sends nothing to the drive: a sleeping hard disk stays asleep, and the
/// question costs microseconds - unlike SMART, which is why the drives themselves are asked once in ten minutes
/// (see <see cref="LhmIzvor.RazmakDiskova"/>). The handle is opened with no access rights, so no administrator.
/// </summary>
public sealed class DiskBrzina : IDisposable
{
    private sealed class Disk
    {
        public SafeFileHandle? Rucka;
        public long Procitano = -1, Upisano = -1;
        public long Kada;
        public double? Citanje, Upis;
        public long Izmereno = -1;
    }

    private readonly Dictionary<int, Disk> _diskovi = [];

    /// <summary>
    /// MB/s since the last question for this disk. One reading a second is asked twice (read, then write): the
    /// second question within 200 ms gets the same answer instead of a fresh, near-zero delta.
    /// </summary>
    public (double? Citanje, double? Upis) Uzmi(int broj)
    {
        if (!_diskovi.TryGetValue(broj, out var disk))
        {
            disk = new Disk { Rucka = Otvori($@"\\.\PhysicalDrive{broj}") };
            _diskovi[broj] = disk;
        }

        if (disk.Rucka is not { IsInvalid: false } rucka) return (null, null);

        long sada = Stopwatch.GetTimestamp();
        if (disk.Izmereno >= 0 && Stopwatch.GetElapsedTime(disk.Izmereno, sada) < TimeSpan.FromMilliseconds(200))
            return (disk.Citanje, disk.Upis);

        if (Brojaci(rucka) is not { } b)
        {
            disk.Citanje = disk.Upis = null;
            return (null, null);
        }

        if (disk.Procitano >= 0)
        {
            double sekundi = Stopwatch.GetElapsedTime(disk.Kada, sada).TotalSeconds;
            if (sekundi > 0)
            {
                disk.Citanje = Math.Max(0, b.Procitano - disk.Procitano) / sekundi / 1_048_576;
                disk.Upis = Math.Max(0, b.Upisano - disk.Upisano) / sekundi / 1_048_576;
            }
        }

        disk.Procitano = b.Procitano;
        disk.Upisano = b.Upisano;
        disk.Kada = sada;
        disk.Izmereno = sada;
        return (disk.Citanje, disk.Upis);
    }

    /// <summary>
    /// The physical disk a file lives on: "D:\Games\x.exe" → 2. Asked of the volume (\\.\D:), with no access
    /// rights. Null for a network path, a volume over several disks, or anything Windows will not say.
    /// </summary>
    public static int? BrojDiska(string? putanja)
    {
        if (string.IsNullOrWhiteSpace(putanja) || putanja.Length < 2 || putanja[1] != ':') return null;

        using var rucka = Otvori($@"\\.\{char.ToUpperInvariant(putanja[0])}:");
        if (rucka is not { IsInvalid: false }) return null;

        var izlaz = new byte[12];
        bool ok = DeviceIoControl(rucka, IoctlStorageGetDeviceNumber, IntPtr.Zero, 0, izlaz, izlaz.Length, out int duzina, IntPtr.Zero);
        return ok && duzina >= 8 ? BitConverter.ToInt32(izlaz, 4) : null;
    }

    /// <summary>
    /// The disk number in the library's path: "/nvme/3/temperature/0" → 3, "/hdd/0/…" → 0. The library numbers
    /// drives as Windows does (Win32_DiskDrive.Index, checked 22. 11. 2026: /nvme/3 is the 970 EVO Plus on C:).
    /// </summary>
    public static int? IzIdenta(string? ident)
    {
        if (ident is null) return null;
        var delovi = ident.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return delovi.Length >= 2 && delovi[0] is "hdd" or "ssd" or "nvme" && int.TryParse(delovi[1], out int broj)
            ? broj
            : null;
    }

    private static (long Procitano, long Upisano)? Brojaci(SafeFileHandle rucka)
    {
        // DISK_PERFORMANCE: BytesRead at 0, BytesWritten at 8 (both LARGE_INTEGER); 88 bytes in all.
        var izlaz = new byte[88];
        if (!DeviceIoControl(rucka, IoctlDiskPerformance, IntPtr.Zero, 0, izlaz, izlaz.Length, out int duzina, IntPtr.Zero)
            || duzina < 16)
            return null;
        return (BitConverter.ToInt64(izlaz, 0), BitConverter.ToInt64(izlaz, 8));
    }

    private static SafeFileHandle? Otvori(string ime)
    {
        try
        {
            var rucka = CreateFile(ime, 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
            if (!rucka.IsInvalid) return rucka;
            rucka.Dispose();
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Brojači diska " + ime, ex);
        }
        return null;
    }

    public void Dispose()
    {
        foreach (var disk in _diskovi.Values) disk.Rucka?.Dispose();
        _diskovi.Clear();
    }

    private const uint IoctlDiskPerformance = 0x00070020;
    private const uint IoctlStorageGetDeviceNumber = 0x002D1080;
    private const uint FileShareReadWrite = 0x3;
    private const uint OpenExisting = 3;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string ime, uint pristup, uint deljenje, IntPtr zastita,
        uint nacin, uint osobine, IntPtr sablon);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle rucka, uint kod, IntPtr ulaz, int ulazDuzina,
        byte[] izlaz, int izlazDuzina, out int vraceno, IntPtr preklapanje);
}
