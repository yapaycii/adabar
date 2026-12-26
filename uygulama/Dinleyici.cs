// Windows'tan dinlenenler: Win+1..9 ve Win+T tuşları, uygulamaların okunmamış sayısı.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static partial class Kabuk
{
    // ---- kısayollar ----
    // Windows, Win+1'i gizli duran kendi çubuğunun sırasına göre açar. Yalnız bu tuşlar yakalanır; başka hiçbir tuşa bakılmaz, hiçbir şey kaydedilmez.
    delegate IntPtr KancaIsi(int k, IntPtr m, IntPtr l); static KancaIsi kanca;
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int tur, KancaIsi f, IntPtr m, int is_);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int k, IntPtr m, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(IntPtr m, IntPtr h, int a, int b);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string s);
    public static volatile bool TusAcik; static readonly HashSet<int> tutulan = new HashSet<int>();
    static bool Basili(int t) { return (GetAsyncKeyState(t) & 0x8000) != 0; }
    /// gelen(tuş, ek): tuş 1-9 ya da 'T'; ek 0 yok, 1 Shift, 2 Alt
    public static void TusDinle(Action<int, int> gelen)
    {
        kanca = (k, m, l) =>
        {
            if (k == 0)
            {
                int t = Marshal.ReadInt32(l); bool bas = (int)m == 0x100 || (int)m == 0x104;
                if ((t >= '1' && t <= '9') || t == 'T')
                {
                    if (!bas) { if (tutulan.Remove(t)) return (IntPtr)1; }
                    else if (TusAcik && (Basili(0x5B) || Basili(0x5C)) && !Basili(0x11) && !(t == 'T' && (Basili(0x10) || Basili(0x12))))
                    {
                        if (tutulan.Add(t)) { Tus(0xE8); gelen(t, Basili(0x12) ? 2 : Basili(0x10) ? 1 : 0); } // boş tuş: yoksa Win bırakılınca Başlat açılır
                        return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(IntPtr.Zero, k, m, l);
        };
        // Ayrı iş parçacığı: çizim sürerken klavye beklemesin
        var i = new Thread(() => { SetWindowsHookEx(13, kanca, GetModuleHandle(null), 0); var m = Marshal.AllocHGlobal(64); while (GetMessage(m, IntPtr.Zero, 0, 0) > 0) { } });
        i.IsBackground = true; i.Start();
    }

    // ---- okunmamış sayısı ----
    // Windows rozetleri kendi bildirim dosyasında tutar. Dosya salt okunur açılır, yalnız rozet satırlarına bakılır; bildirim metinleri okunmaz.
    [DllImport("winsqlite3.dll")] static extern int sqlite3_open_v2(byte[] f, out IntPtr d, int bayrak, IntPtr v);
    [DllImport("winsqlite3.dll")] static extern int sqlite3_prepare_v2(IntPtr d, byte[] q, int n, out IntPtr s, IntPtr k);
    [DllImport("winsqlite3.dll")] static extern int sqlite3_step(IntPtr s);
    [DllImport("winsqlite3.dll")] static extern IntPtr sqlite3_column_text(IntPtr s, int i);
    [DllImport("winsqlite3.dll")] static extern int sqlite3_finalize(IntPtr s);
    [DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr d);
    static readonly string bildirimler = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications\wpndatabase.db"); static DateTime sonRozet;
    /// Uygulama kimliği → sayı. Değişmediyse ya da okunamadıysa null
    public static Dictionary<string, int> Rozetler()
    {
        IntPtr d = IntPtr.Zero, s = IntPtr.Zero;
        try
        {
            DateTime a = File.GetLastWriteTimeUtc(bildirimler), b = File.GetLastWriteTimeUtc(bildirimler + "-wal"), t = a > b ? a : b; if (t == sonRozet) return null;
            if (sqlite3_open_v2(Encoding.UTF8.GetBytes(bildirimler + "\0"), out d, 1, IntPtr.Zero) != 0) return null;
            if (sqlite3_prepare_v2(d, Encoding.UTF8.GetBytes("select h.PrimaryId, n.Payload from Notification n join NotificationHandler h on h.RecordId = n.HandlerId where n.Type = 'badge'\0"), -1, out s, IntPtr.Zero) != 0) return null;
            var l = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); int r;
            while ((r = sqlite3_step(s)) == 100) { int n = RozetSayisi(Marshal.PtrToStringAnsi(sqlite3_column_text(s, 1))); if (n > 0) l[Marshal.PtrToStringAnsi(sqlite3_column_text(s, 0))] = n; }
            if (r != 101) return null; YeniBildirim = SonBildirim(d); sonRozet = t; return l; // 101: sonuna kadar okundu
        }
        catch (Exception) { return null; } // Windows dosyanın düzenini değiştirirse sayı görünmez, gerisi çalışır
        finally { if (s != IntPtr.Zero) sqlite3_finalize(s); if (d != IntPtr.Zero) sqlite3_close(d); }
    }
    /// Son bildirimin geliş zamanı; bildirim yoksa 0. Yalnız zamana bakılır
    static long SonBildirim(IntPtr d)
    {
        IntPtr s; if (sqlite3_prepare_v2(d, Encoding.UTF8.GetBytes("select max(ArrivalTime) from Notification where Type = 'toast'\0"), -1, out s, IntPtr.Zero) != 0) return 0;
        try { long t; return sqlite3_step(s) == 100 && long.TryParse(Marshal.PtrToStringAnsi(sqlite3_column_text(s, 0)), out t) ? t : 0; } finally { sqlite3_finalize(s); }
    }
    public static long YeniBildirim;
    public static int RozetSayisi(string xml) { var m = Regex.Match(xml ?? "", "value=\"(\\d{1,6})\""); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }
    /// "(3) Discord" gibi başlıklar. Tarayıcı sekmesinin sayısı sayılmaz: sayının ardından uygulamanın kendi adı gelmeli
    public static int BasliktakiSayi(string baslik, string ad) { var m = Regex.Match(baslik, @"^\((\d{1,5})\+?\)\s*(.*)$"); return m.Success && m.Groups[2].Value.StartsWith(ad, StringComparison.CurrentCultureIgnoreCase) ? int.Parse(m.Groups[1].Value) : 0; }
}
