// Uygulamaların görev çubuğuna bildirdikleri: ilerleme (indirme gibi), simge üstü işaret, önizlemedeki düğmeler (oynat, sonraki).
// Windows bunları Shell_TrayWnd'in "TaskbandHWND" özelliğindeki pencereye yollar. Çubuk oraya kendini yazar, geleni Windows'a da iletir; kapanırken eskisini geri koyar.
// İletilerin anlamı ManagedShell'den (Apache-2.0): github.com/cairoshell/ManagedShell
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

/// Bir pencerenin bildirdikleri
class Bildirilen
{
    public int Durum, Deger; // Durum: 0 yok, 1 süresi belirsiz, 2 sürüyor, 4 hata, 8 durdu. Deger: 0-65535
    public BitmapSource Isaret; public readonly List<Dugme> Dugmeler = new List<Dugme>();
    public List<BitmapSource> Resimler = new List<BitmapSource>(); // simgelerini tek şeritte yollayanlar (Spotify)
    public BitmapSource Simgesi(Dugme d) { return d.Simge ?? (d.Sira >= 0 && d.Sira < Resimler.Count ? Resimler[d.Sira] : null); }
    public class Dugme { public int No, Bayrak, Sira = -1; public string Ad = ""; public BitmapSource Simge; public bool Gorunur { get { return (Bayrak & 8) == 0 && (Simge != null || Sira >= 0 || Ad != ""); } } public bool Acik { get { return (Bayrak & 0x11) == 0; } } }

    public const int Boy = 540; // Başta kaç tane olduğu, ardından THUMBBUTTON'lar: maske, no, resim sırası, simge, 260 harf ad, bayrak
    /// Gelen düğme listesini işler; güncellemede yalnız maskede yazan alanlar değişir
    public void DugmeOku(byte[] b, Func<IntPtr, BitmapSource> simge)
    {
        for (int i = 0; i < Math.Min(7, BitConverter.ToInt32(b, 0)); i++)
        {
            int n = 4 + i * Boy, maske = BitConverter.ToInt32(b, n); if (maske <= 0 || maske > 31) return;
            int no = BitConverter.ToInt32(b, n + 4); var d = Dugmeler.FirstOrDefault(x => x.No == no); if (d == null) Dugmeler.Add(d = new Dugme { No = no });
            if ((maske & 1) != 0) { d.Sira = BitConverter.ToInt32(b, n + 8); d.Simge = null; }
            if ((maske & 2) != 0) { int h = BitConverter.ToInt32(b, n + 12); d.Simge = h == 0 ? null : simge((IntPtr)h); }
            if ((maske & 4) != 0) d.Ad = System.Text.Encoding.Unicode.GetString(b, n + 16, 520).Split('\0')[0];
            if ((maske & 8) != 0) d.Bayrak = BitConverter.ToInt32(b, n + 536);
        }
    }

    /// Resim şeridi: boyu, sonra Windows'un ImageList_Write çıktısı (28 bayt başlık, ardından alttan üste 32 bit BMP)
    public static List<BitmapSource> SeritOku(byte[] b)
    {
        var l = new List<BitmapSource>(); if (b.Length < 86 || BitConverter.ToInt16(b, 4) != 0x4C49 || BitConverter.ToInt16(b, 32) != 0x4D42) return l;
        int adet = BitConverter.ToUInt16(b, 8), w = BitConverter.ToUInt16(b, 14), h = BitConverter.ToUInt16(b, 16), veri = 32 + BitConverter.ToInt32(b, 42), en = BitConverter.ToInt32(b, 50), boy = BitConverter.ToInt32(b, 54);
        if (BitConverter.ToInt16(b, 60) != 32 || BitConverter.ToInt32(b, 62) != 0 || w < 1 || h < 1 || w > 256 || h > 256 || en < w || en > 4096 || boy < h || boy > 65536 || veri < 86 || veri + (long)en * boy * 4 > b.Length) return l;
        for (int i = 0; i < adet && (i / (en / w) + 1) * h <= boy; i++)
        {
            var p = new byte[w * h * 4]; for (int y = 0; y < h; y++) Buffer.BlockCopy(b, veri + ((boy - 1 - i / (en / w) * h - y) * en + i % (en / w) * w) * 4, p, y * w * 4, w * 4);
            var r = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, p, w * 4); r.Freeze(); l.Add(r);
        }
        return l;
    }
}

static partial class Kabuk
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string ad);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr h, string ad, IntPtr v);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int bayrak, int sure, out IntPtr sonuc);
    [DllImport("shlwapi.dll")] static extern IntPtr SHLockShared(IntPtr h, int pid);
    [DllImport("shlwapi.dll")] static extern bool SHUnlockShared(IntPtr p);
    delegate bool AltIsi(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, AltIsi f, IntPtr l);
    const string Bant = "TaskbandHWND";
    [DllImport("user32.dll", EntryPoint = "IsWindow")] public static extern bool Pencere(IntPtr h);
    static IntPtr WindowsBandi { get { IntPtr r = IntPtr.Zero; EnumChildWindows(Cubuk, (h, l) => { if (Sinif(h) != "MSTaskSwWClass") return true; r = h; return false; }, IntPtr.Zero); return r; } }
    static IntPtr bant; public static readonly Dictionary<IntPtr, Bildirilen> Gelen = new Dictionary<IntPtr, Bildirilen>();
    /// Sık çağrılır: Explorer yeniden başlarsa yeniden yazar
    public static void BantAl(IntPtr h)
    {
        var c = Cubuk; if (c == IntPtr.Zero || GetProp(c, Bant) == h) return; bant = WindowsBandi; if (bant == IntPtr.Zero || !SetProp(c, Bant, h)) return;
        int m = RegisterWindowMessage("TaskbarButtonCreated"); foreach (var p in Pencereler()) PostMessage(p, m, IntPtr.Zero, IntPtr.Zero); // uygulamalar bildirdiklerini yeniden yollasın
    }
    /// Kapanırken ve bekçiden
    public static void BantGeri() { var w = WindowsBandi; if (w != IntPtr.Zero && GetProp(Cubuk, Bant) != w) SetProp(Cubuk, Bant, w); Gelen.Clear(); }

    /// Çubuğa gelen ileti bu türdense işler. 1: ilerleme değeri, 2: görünüm değişti, 3: düğmeler, 0: bizi ilgilendirmiyor, -1: bu türden değil
    public static int Bildirim(int m, IntPtr w, IntPtr l, out IntPtr sonuc)
    {
        sonuc = IntPtr.Zero; m -= 0x400; if (m < 50 || m > 100 || bant == IntPtr.Zero) return -1; int is_ = 0;
        try { if (Pencere(w)) is_ = Isle(m, w, l); } catch (Exception) { } // yollanan simge ya da liste bozuksa yalnız o görünmez
        SendMessageTimeout(bant, m + 0x400, w, l, 2, 300, out sonuc); return is_;
    }
    static int Isle(int m, IntPtr w, IntPtr l)
    {
        Bildirilen b; if (!Gelen.TryGetValue(w, out b)) { if (m == 64 || m == 65 || m == 76 || m == 77 || m == 78 || m == 79) Gelen[w] = b = new Bildirilen(); else return 0; }
        switch (m)
        {
            case 64: { bool yok = b.Durum == 0; b.Deger = Math.Max(0, Math.Min(65535, (int)l)); if (yok || b.Durum == 1) b.Durum = 2; return yok ? 2 : 1; }
            case 65: { int e = b.Durum; b.Durum = (int)l & 15; return e == b.Durum ? 0 : 2; }
            case 79: { if (l == IntPtr.Zero && b.Isaret == null) return 0; b.Isaret = l == IntPtr.Zero ? null : SimgedenResim(l); return 2; }
            case 76: case 77: { var v = Paylasilan(w, l, 4 + 7 * Bildirilen.Boy); if (v == null) return 0; Array.Resize(ref v, 4 + 7 * Bildirilen.Boy); b.DugmeOku(v, SimgedenResim); return 3; }
            case 78: { var v = Paylasilan(w, l, 4 << 20); if (v == null) return 0; b.Resimler = Bildirilen.SeritOku(v); return 3; }
        }
        return 0;
    }
    [StructLayout(LayoutKind.Sequential)] struct Bolge { public IntPtr Bas, Ayirma; public int Koruma, Bos; public IntPtr Boy; public int Durum, Koruma2, Tur, Bos2; }
    [DllImport("kernel32.dll")] static extern IntPtr VirtualQuery(IntPtr p, out Bolge b, IntPtr n);
    /// Uygulamanın paylaştığı bellek; boyunu Windows'a sorar, taşan okuma programı kapatırdı
    static byte[] Paylasilan(IntPtr w, IntPtr l, int azami)
    {
        int pid; GetWindowThreadProcessId(w, out pid); var p = SHLockShared(l, pid); if (p == IntPtr.Zero) return null;
        try { Bolge g; if (VirtualQuery(p, out g, (IntPtr)Marshal.SizeOf(typeof(Bolge))) == IntPtr.Zero) return null; var v = new byte[Math.Min(azami, (long)g.Bas + (long)g.Boy - (long)p)]; Marshal.Copy(p, v, 0, v.Length); return v; } finally { SHUnlockShared(p); }
    }
    static BitmapSource SimgedenResim(IntPtr h) { var r = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); r.Freeze(); return r; }
    public static void DugmeBas(IntPtr h, int no) { PostMessage(h, 0x111, (IntPtr)((0x1800 << 16) | (no & 0xFFFF)), IntPtr.Zero); }

    // ---- pencereyi ekrana getirme ----
    // Windows'un kendi önizlemesi: seçilen pencere yerinde görünür, ötekiler saydamlaşır; hiçbir pencerenin yeri ya da sırası değişmez.
    [DllImport("dwmapi.dll", EntryPoint = "#113")] static extern int CanliBak(bool ac, IntPtr h, IntPtr cagiran, int tur, IntPtr r);
    static IntPtr bakilan, bakan;
    public static bool Bakiliyor { get { return bakilan != IntPtr.Zero; } }
    /// h sıfırsa eski haline döner
    public static void EkranaGetir(IntPtr h, IntPtr cagiran)
    {
        if (h == bakilan) return;
        try { if (h == IntPtr.Zero) CanliBak(false, bakilan, bakan, 1, IntPtr.Zero); else CanliBak(true, h, cagiran, 1, IntPtr.Zero); } catch (EntryPointNotFoundException) { return; } // Windows bir gün kaldırırsa küçük önizleme kalır
        bakilan = h; bakan = cagiran;
    }
    /// Pencerenin kendi menüsü (taşı, boyutlandır, kapat)
    public static void PencereMenusu(IntPtr h) { Nokta n; GetCursorPos(out n); SetForegroundWindow(h); PostMessage(h, 0x313, IntPtr.Zero, (IntPtr)((n.Y << 16) | (n.X & 0xFFFF))); }
}
