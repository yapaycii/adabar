// Windows kabuğuyla konuşan kısım: uygulama listesi, simge, kısayol, pencere durumu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static partial class Kabuk
{
    [StructLayout(LayoutKind.Sequential)] public struct Nokta { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Dort { public int Sol, Ust, Sag, Alt; }
    [StructLayout(LayoutKind.Sequential)] struct Bmp { public int Tip, En, Boy, Satir; public short Duzlem, Bit; public IntPtr Veri; }
    [StructLayout(LayoutKind.Sequential)] struct BmpBaslik { public int Boyut, En, Boy; public short Duzlem, Bit; public int Sikistirma, Veri, X, Y, Renk, Onemli, Bos; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Anahtar { public Guid Id; public int No; }
    [StructLayout(LayoutKind.Sequential)] struct Deger { public short Tip, a, b, c; public IntPtr Metin, d; }
    [StructLayout(LayoutKind.Sequential)] struct CubukVeri { public int Boyut; public IntPtr H; public int Mesaj, Kenar; public Dort D; public IntPtr L; }

    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int d);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Nokta n);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Dort d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out Bmp b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr b, int ilk, int satir, byte[] veri, ref BmpBaslik bas, int kullanim);
    [DllImport("user32.dll")] static extern bool EnumWindows(PencereGez f, IntPtr l);
    delegate bool PencereGez(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string sinif, string ad);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern void keybd_event(byte tus, byte tara, int bayrak, IntPtr ek);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(int is_);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int renk, byte saydam, int bayrak);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr sira, int x, int y, int en, int boy, int bayrak);
    [DllImport("user32.dll")] static extern int GetWindowRgnBox(IntPtr h, out Dort d);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int hak, bool m, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int b, StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref int n, StringBuilder s);
    [DllImport("shell32.dll", PreserveSig = false)] static extern void SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IOzellik o);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Deger d);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int m, ref CubukVeri v);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string yol, IntPtr bag, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out ISimge o);

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimge { [PreserveSig] int GetImage(Nokta boyut, int bayrak, out IntPtr bmp); }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IKisayol
    {
        void GetPath(IntPtr a, int b, IntPtr c, int d); void GetIDList(out IntPtr a); void SetIDList(IntPtr a);
        void GetDescription(IntPtr a, int b); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory(IntPtr a, int b); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments(IntPtr a, int b); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short a); void SetHotkey(short a); void GetShowCmd(out int a); void SetShowCmd(int a);
        void GetIconLocation(IntPtr a, int b, out int c); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int a); void Resolve(IntPtr a, int b);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOzellik { void GetCount(out int n); void GetAt(int i, out Anahtar a); void GetValue(ref Anahtar a, out Deger d); void SetValue(ref Anahtar a, ref Deger d); void Commit(); }
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class KisayolNesnesi { }

    /// Başlat menüsündeki bütün uygulamalar (Mağaza dahil). STA iş parçacığında çağrılır.
    public static List<Oge> Uygulamalar()
    {
        dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        var l = new List<Oge>();
        foreach (dynamic i in kabuk.NameSpace("shell:AppsFolder").Items())
        {
            string id = i.Path, ad = i.Name, exe = i.ExtendedProperty("System.Link.TargetParsingPath") as string;
            if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase) || ad.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
            l.Add(new Oge { Id = id, Ad = ad, Exe = exe });
        }
        return l.OrderBy(u => u.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static readonly int ben = Process.GetCurrentProcess().Id;

    // ---- açık pencereler ----
    /// Görev çubuğunun göstereceği pencereler, Windows'un kendi kurallarıyla
    public static List<IntPtr> Pencereler()
    {
        var l = new List<IntPtr>();
        EnumWindows((h, x) =>
        {
            int ek = GetWindowLong(h, -20), gizli, pid;
            if (!IsWindowVisible(h) || (ek & 0x80) != 0) return true;                       // araç penceresi
            if ((ek & 0x40000) == 0 && (GetWindow(h, 4) != IntPtr.Zero || (ek & 0x08000000) != 0)) return true; // başka pencerenin alt penceresi
            if (DwmGetWindowAttribute(h, 14, out gizli, 4) == 0 && gizli != 0) return true; // askıdaki Mağaza uygulaması, başka sanal masaüstü
            GetWindowThreadProcessId(h, out pid); if (pid == ben || Baslik(h) == "" || Sinif(h) == "Progman") return true;
            l.Add(h); return true;
        }, IntPtr.Zero);
        return l;
    }
    public static string Baslik(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
    static string Sinif(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }

    /// Kimliği uygulama listesinde olmayan pencere: program açıkken kurulmuş olabilir
    public static Action<string> Taninmadi;
    /// Pencerenin hangi uygulamaya ait olduğu
    public static Oge Kimlik(IntPtr h, List<Oge> yuklu)
    {
        string kimlik = null, exe = null; int pid; GetWindowThreadProcessId(h, out pid);
        try
        {
            var iid = typeof(IOzellik).GUID; IOzellik o; SHGetPropertyStoreForWindow(h, ref iid, out o);
            var a = new Anahtar { Id = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), No = 5 }; Deger d; o.GetValue(ref a, out d);
            if (d.Tip == 31) kimlik = Marshal.PtrToStringUni(d.Metin); PropVariantClear(ref d); Marshal.ReleaseComObject(o);
        }
        catch (Exception) { } // kimliği yoksa dosya yolundan bulunur
        var p = OpenProcess(0x1000, false, pid);
        if (p != IntPtr.Zero)
        {
            int n = 1024; var s = new StringBuilder(n); if (QueryFullProcessImageName(p, 0, s, ref n)) exe = s.ToString();
            n = 256; s = new StringBuilder(n); if (string.IsNullOrEmpty(kimlik) && GetApplicationUserModelId(p, ref n, s) == 0) kimlik = s.ToString();
            CloseHandle(p);
        }
        var esit = StringComparison.OrdinalIgnoreCase;
        var u = string.IsNullOrEmpty(kimlik) ? null : yuklu.FirstOrDefault(x => string.Equals(x.Id, kimlik, esit));
        if (u != null) return u;
        if (!string.IsNullOrEmpty(kimlik) && Taninmadi != null) Taninmadi(kimlik);
        if (exe == null) { PencereSimgesi("pencere:" + pid, h); return new Oge { Id = "pencere:" + pid, Ad = Baslik(h) }; }
        if (exe.EndsWith("\\explorer.exe", esit)) u = yuklu.FirstOrDefault(x => x.Id == "Microsoft.Windows.Explorer");
        if (u != null) return u;
        string ad = null, baslik = Baslik(h); try { ad = FileVersionInfo.GetVersionInfo(exe).FileDescription; } catch (Exception) { }
        // Tarayıcıyla açılan uygulamalar aynı dosyayı paylaşır: önce pencere başlığına, sonra programın kendi adına bak
        u = yuklu.Where(x => string.Equals(x.Exe, exe, esit)).OrderBy(x => x.Ad == baslik ? 0 : x.Ad == ad ? 1 : 2).ThenBy(x => x.Ad.Length).FirstOrDefault();
        if (u != null) return u;
        if (!exe.EndsWith(".exe", esit) || ExtractIconEx(exe, -1, IntPtr.Zero, IntPtr.Zero, 0) == 0) PencereSimgesi("dosya:" + exe, h);
        return new Oge { Id = "dosya:" + exe, Ad = string.IsNullOrWhiteSpace(ad) ? Path.GetFileNameWithoutExtension(exe) : ad.Trim(), Exe = exe };
    }

    public static IntPtr Onde() { return GetForegroundWindow(); }
    public static void Gec(IntPtr h) { if (IsIconic(h)) ShowWindowAsync(h, 9); OneAl(h); }
    /// Windows tuş kısayolundan sonra odağı bize bırakmayabiliyor; o zaman öndeki programın girişine kısa süre bağlanılır
    public static void OneAl(IntPtr h)
    {
        if (SetForegroundWindow(h) && GetForegroundWindow() == h) return; int pid, o = GetWindowThreadProcessId(GetForegroundWindow(), out pid), b = GetCurrentThreadId(); if (o == 0 || o == b) return;
        if (AttachThreadInput(b, o, true)) { SetForegroundWindow(h); AttachThreadInput(b, o, false); }
    }
    [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool AttachThreadInput(int a, int b, bool bagla);
    /// Önde masaüstü mü var
    public static bool Masaustu(IntPtr h) { var s = Sinif(h); return s == "Progman" || s == "WorkerW"; }
    public static void Kucult(IntPtr h) { PostMessage(h, 0x112, (IntPtr)0xF020, IntPtr.Zero); }
    public static bool Kucuk(IntPtr h) { return IsIconic(h); }
    public static void Kapat(IntPtr h) { PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int tus);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Nokta n);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Islem { public IntPtr H; public uint Is; public string Kaynak, Hedef; public ushort Bayrak; public bool Iptal; public IntPtr Esleme; public string Baslik; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref Islem i);
    /// Geri Dönüşüm Kutusu'na atar. Kutuya sığmayıp kalıcı silinecekse Windows sorar. Dosya gittiyse true
    public static bool CopeAt(string yol, IntPtr sahip)
    {
        var i = new Islem { H = sahip, Is = 3, Kaynak = yol + "\0", Bayrak = 0x40 | 0x10 | 0x4 | 0x4000 }; // geri alınabilir, onaysız, sessiz, kalıcı silmede uyar
        return SHFileOperation(ref i) == 0 && !i.Iptal;
    }

    /// Bu tıklama bizim pencerede başladı. Tıklayınca pencere kısalırsa fare dışarıda kalır, o yüzden yere değil başlangıca bakılır
    public static bool BizeTiklandi;
    /// Son bakıştan beri başka bir programın üstüne tıklandı mı. Odak bildirimi her zaman gelmediği için fareye bakılır.
    public static bool DisariTiklandi()
    {
        bool sol = GetAsyncKeyState(1) != 0, sag = GetAsyncKeyState(2) != 0; if (!sol && !sag) { BizeTiklandi = false; return false; }
        if (BizeTiklandi) return false;
        Nokta n; int pid; GetCursorPos(out n); GetWindowThreadProcessId(WindowFromPoint(n), out pid); return pid != ben;
    }

    /// Windows tuşu ve yanındaki tuş (0: yalnız Windows tuşu)
    public static void WinTusu(byte tus)
    {
        keybd_event(0x5B, 0, 1, IntPtr.Zero); if (tus != 0) Tus(tus);
        keybd_event(0x5B, 0, 3, IntPtr.Zero);
    }
    /// 0xAF ses aç, 0xAE kıs, 0xAD sustur; klavyedeki ses tuşlarının aynısı, Windows kendi göstergesini de açar
    public static void SesTusu(byte t) { Tus(t); }
    static void Tus(byte t) { keybd_event(t, 0, 0, IntPtr.Zero); keybd_event(t, 0, 2, IntPtr.Zero); }
    public static string Dil()
    {
        int pid, is_ = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        try { return new System.Globalization.CultureInfo((int)((long)GetKeyboardLayout(is_) & 0xFFFF)).TwoLetterISOLanguageName.ToUpperInvariant(); } catch (ArgumentException) { return ""; }
    }

    // ---- Windows görev çubuğu ----
    static IntPtr Cubuk { get { return FindWindow("Shell_TrayWnd", null); } }
    static CubukVeri CV(IntPtr h) { return new CubukVeri { Boyut = Marshal.SizeOf(typeof(CubukVeri)), H = h }; }
    /// Otomatik gizleme kapanırsa çubuk görünmese de yeri boş kalır
    public static bool CubukYerTutar { get { return (CubukDurumu() & 1) == 0; } }
    public static bool CubukGorunur(bool hepsi) { return Cubuklar(hepsi).Any(IsWindowVisible); }
    public static int CubukDurumu() { var v = CV(Cubuk); return (int)SHAppBarMessage(4, ref v); }
    static void CubukDurumu(int d) { var v = CV(Cubuk); v.L = (IntPtr)d; SHAppBarMessage(10, ref v); }
    /// Otomatik gizleme açılmazsa çubuğun yeri boş kalır, pencereler oraya büyümez.
    /// Bir de tamamen saydam yapılır: Windows onu kendiliğinden göstermeye kalkınca ekranda belirmesin.
    /// hepsi: öteki ekranlardaki Windows çubukları da
    public static void CubukGizle(bool hepsi) { if ((CubukDurumu() & 1) == 0) CubukDurumu(1); foreach (var h in Cubuklar(hepsi)) { Opak(h, 0); ShowWindow(h, 0); } }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr ust, IntPtr once, string sinif, string ad);
    static List<IntPtr> Cubuklar(bool hepsi) { var l = new List<IntPtr> { Cubuk }; var h = IntPtr.Zero; while (hepsi && (h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) l.Add(h); return l; }
    public static void IkincilerGeri() { foreach (var h in Cubuklar(true).Skip(1)) { Opak(h, 255); ShowWindow(h, 5); } }
    /// Windows çubuğunun yeri ve saat bölümünün sol kenarı (piksel). Çubuk yoksa ya da gizliyse false
    public static bool WinYeri(out Dort c, out int sag)
    {
        var h = Cubuk; sag = 0; if (!GetWindowRect(h, out c) || !IsWindowVisible(h)) return false;
        Dort n; var t = FindWindowEx(h, IntPtr.Zero, "TrayNotifyWnd", null); sag = GetWindowRect(t, out n) && n.Sag > n.Sol ? n.Sol : c.Sag; return true;
    }
    /// Windows çubuğuna tıklanınca o üste çıkar; bizimki yeniden onun üstüne konur
    public static void WinUstu(IntPtr h)
    {
        for (var x = GetWindow(Cubuk, 3); x != IntPtr.Zero; x = GetWindow(x, 3)) if (x == h) return;
        SetWindowPos(h, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
    }
    public static bool WinAcik { get { return Equals(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0), 1); } }
    public static void CubukGoster() { ShowWindow(Cubuk, 5); }
    public static void CubukGeriAl(int onceki) { CubukDurumu(onceki); Opak(Cubuk, 255); ShowWindow(Cubuk, 5); IkincilerGeri(); }

    // ---- Windows'un kendi panelleri ----
    const string TasmaSinifi = "TopLevelWindowForOverflowXamlIsland";
    public static bool TasmaAcik { get { return IsWindowVisible(FindWindow(TasmaSinifi, null)); } }
    /// Tuş yalnız beklenen pencere öndeyse basılır; yoksa kullanıcının yazdığı yere giderdi
    static bool OndeyseBas(string sinif, byte tus) { if (Sinif(GetForegroundWindow()) != sinif) return false; Tus(tus); return true; }
    public static bool TasmaAc() { return OndeyseBas("Shell_TrayWnd", 13); }
    public static void TasmaKapat() { OndeyseBas(TasmaSinifi, 27); }

    enum Panel { Degil, Buyuk, Hizli, Tasma }
    static IntPtr panel; static Panel tur; static int sonUst, sabit; static bool sakli; static Stopwatch panelSure, kayis; static readonly Dictionary<IntPtr, Dort> eskiYer = new Dictionary<IntPtr, Dort>();
    static Panel Tur(IntPtr h)
    {
        switch (Sinif(h))
        {
            case "ControlCenterWindow": return Panel.Hizli;
            case TasmaSinifi: return Panel.Tasma;
            case "Windows.UI.Core.CoreWindow": break;
            default: return Panel.Degil;
        }
        int pid; GetWindowThreadProcessId(h, out pid);
        try { var ad = Process.GetProcessById(pid).ProcessName; return ad == "SearchHost" || ad == "StartMenuExperienceHost" || ad == "ShellExperienceHost" ? Panel.Buyuk : Panel.Degil; } catch (ArgumentException) { return Panel.Degil; }
    }
    /// Öndeki pencere açık bir Windows paneliyse. Kapanan panel bir süre önde kalabilir, o zaman örtülüdür (14)
    public static bool PanelAcik { get { int o; var h = GetForegroundWindow(); return h == panel && tur != Panel.Degil && IsWindowVisible(h) && (DwmGetWindowAttribute(h, 14, out o, 4) != 0 || o == 0); } }
    static void Opak(IntPtr h, byte a) { int e = GetWindowLong(h, -20); if ((e & 0x80000) == 0) SetWindowLong(h, -20, e | 0x80000); SetLayeredWindowAttributes(h, 0, a, 2); }
    static void PanelGoster() { if (sakli) { sakli = false; Opak(panel, 255); } }
    /// Gizli simgeler önce kendi eski yerinde belirmesin: açılmadan saydam yapılır, yerine konunca gösterilir
    public static void TasmaSakla() { var h = FindWindow(TasmaSinifi, null); if (h != IntPtr.Zero && h != panel) Opak(h, 0); }
    public static void TasmaGoster() { var h = FindWindow(TasmaSinifi, null); if (h != IntPtr.Zero) Opak(h, 255); }

    delegate void OlayIsi(IntPtr k, uint olay, IntPtr h, int nesne, int alt, uint is_, uint t); static OlayIsi olay;
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint ilk, uint son, IntPtr m, OlayIsi f, uint surec, uint is_, uint bayrak);
    /// Öndeki pencere değişir değişmez haber verir
    public static void OndeDegisince(Action f) { olay = delegate { f(); }; SetWinEventHook(3, 3, IntPtr.Zero, olay, 0, 0, 0); }

    /// Başlat, takvim, hızlı ayarlar ve gizli simgeler ekranın altından değil çubuğun yanından açılsın.
    /// true: panel daha yerine oturmadı, birkaç milisaniye sonra yine çağır. e: panelin açıldığı ekran
    public static bool PanelYerles(System.Drawing.Rectangle e, bool ustte, int cubukUst, int cubukAlt, int orta)
    {
        var h = GetForegroundWindow();
        if (h != panel)
        {
            PanelGoster(); panel = h; tur = Tur(h); sonUst = int.MinValue; sabit = 0; kayis = null; panelSure = Stopwatch.StartNew();
            if (tur == Panel.Hizli || tur == Panel.Tasma) { sakli = true; Opak(h, 0); }
        }
        if (tur == Panel.Degil) return false; bool acele = panelSure.ElapsedMilliseconds < 700; if (!acele) PanelGoster(); // ne olursa olsun saydam kalmasın
        Dort d, b; GetWindowRect(h, out d); int en = d.Sag - d.Sol, boy = d.Alt - d.Ust;
        // Tam genişlikteki Başlat penceresinin içi kaydırılamaz; küçük olanlar da bildirimdir
        if (tur == Panel.Buyuk && (en >= e.Width || boy < e.Height / 2)) return false;
        // Pencere panelden uzundur; görünen kısım pencerenin bölgesidir. Açılırken büyüdüğü için durmasını bekle.
        bool bolge = GetWindowRgnBox(h, out b) > 1; int ust = bolge ? b.Ust : 0, alt = bolge ? b.Alt : boy;
        if (ust != sonUst) { sonUst = ust; sabit = 0; return acele; } if (acele && ++sabit < 3) return true;
        int y = ustte ? Math.Min(cubukAlt + 8 - ust, Math.Max(e.Bottom - alt, e.Top - ust)) : Math.Max(cubukUst - alt, e.Top - ust);
        int x = tur == Panel.Tasma ? Math.Max(e.Left + 8, Math.Min(e.Right - en - 8, orta - en / 2)) : tur == Panel.Hizli ? e.Right - en : d.Sol; bool suruyor = false;
        if (tur == Panel.Hizli && acele && System.Windows.SystemParameters.ClientAreaAnimation && System.Windows.Forms.Screen.AllScreens.Length == 1)
        {
            // Takvim gibi sağdan kayarak gelir. İkinci ekran varsa kaymaz, orada görünürdü
            if (kayis == null) kayis = Stopwatch.StartNew(); double p = Math.Min(1, kayis.ElapsedMilliseconds / 200.0); x += (int)(en * Math.Pow(1 - p, 3)); suruyor = p < 1;
        }
        if (x != d.Sol || y != d.Ust) { if (!eskiYer.ContainsKey(h)) eskiYer[h] = d; SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x15); }
        PanelGoster(); return suruyor || acele;
    }
    /// Panelin açıldığı ekranda bizim çubuk yoksa Windows'un koyduğu yerde kalsın
    public static void PanelBirak() { PanelGoster(); panel = GetForegroundWindow(); tur = Panel.Degil; }
    public static System.Drawing.Point PencereOrtasi(IntPtr h) { Dort d; GetWindowRect(h, out d); return new System.Drawing.Point((d.Sol + d.Sag) / 2, (d.Ust + d.Alt) / 2); }
    // shortcut: çökmede paneller taşındığı yerde kalır (bekçi eski yeri bilmez), oturum açılınca düzelir
    public static void PanelGeri() { PanelGoster(); foreach (var k in eskiYer) SetWindowPos(k.Key, IntPtr.Zero, k.Value.Sol, k.Value.Ust, 0, 0, 0x15); eskiYer.Clear(); }

    // ---- ekranda yer ayırma (AppBar) ----
    static readonly HashSet<IntPtr> kayitli = new HashSet<IntPtr>();
    public static Dort YerAyir(IntPtr h, int mesaj, bool ustte, int boy, System.Drawing.Rectangle e)
    {
        var v = CV(h); if (kayitli.Add(h)) { v.Mesaj = mesaj; SHAppBarMessage(0, ref v); }
        v.Kenar = ustte ? 1 : 3; v.D = new Dort { Sol = e.Left, Sag = e.Right, Ust = ustte ? e.Top : e.Bottom - boy, Alt = ustte ? e.Top + boy : e.Bottom };
        SHAppBarMessage(2, ref v); if (ustte) v.D.Alt = v.D.Ust + boy; else v.D.Ust = v.D.Alt - boy;
        SHAppBarMessage(3, ref v); return v.D;
    }
    public static void YerBirak(IntPtr h) { if (!kayitli.Remove(h)) return; var v = CV(h); SHAppBarMessage(1, ref v); }

    // ---- ekranlar ----
    /// Ana ekran başta
    public static List<System.Drawing.Rectangle> Ekranlar() { return System.Windows.Forms.Screen.AllScreens.OrderBy(s => s.Primary ? 0 : 1).Select(s => s.Bounds).ToList(); }
    public static System.Drawing.Rectangle CalismaAlani(System.Drawing.Rectangle e) { return System.Drawing.Rectangle.Intersect(e, System.Windows.Forms.Screen.FromRectangle(e).WorkingArea); }

    // ---- ses ----
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class SesNesnesi { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISesler { void a(); [PreserveSig] int Varsayilan(int akis, int rol, out ISesAygiti a); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISesAygiti { [PreserveSig] int Ac(ref Guid iid, int b, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISes { void a(); void b(); void c(); void d(); void e(); void f(); [PreserveSig] int Duzey(out float d); void g(); void h(); void i(); void j(); void k(); [PreserveSig] int Sessiz([MarshalAs(UnmanagedType.Bool)] out bool s); }
    /// 0-100; sessizse 0, ses aygıtı yoksa -1
    public static int Ses()
    {
        object n = null, s = null; ISesAygiti a = null;
        try
        {
            n = new SesNesnesi(); if (((ISesler)n).Varsayilan(0, 1, out a) != 0) return -1;
            var iid = typeof(ISes).GUID; if (a.Ac(ref iid, 23, IntPtr.Zero, out s) != 0) return -1;
            float d; bool k; ((ISes)s).Duzey(out d); ((ISes)s).Sessiz(out k); return k ? 0 : (int)Math.Round(d * 100);
        }
        catch (Exception) { return -1; }
        finally { foreach (var o in new[] { s, a, n }) if (o != null) Marshal.ReleaseComObject(o); }
    }

    /// "dosya:" ile başlayanlar elle eklenen dosyadır, gerisi Başlat menüsündeki kimlik.
    static string Yol(string id) { return id.StartsWith("dosya:") ? id.Substring(6) : "shell:AppsFolder\\" + id; }

    public static void Baslat(Oge u, bool yonetici = false)
    {
        try { Process.Start(new ProcessStartInfo(Yol(u.Id)) { UseShellExecute = true, Verb = yonetici ? "runas" : "" }); }
        catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Acilmadi(u, e); } // 1223: kullanıcı izin penceresinde vazgeçti
        catch (Exception e) { Acilmadi(u, e); }
    }
    static void Acilmadi(Oge u, Exception e) { MessageBox.Show(u.Ad + Soz.C(" açılamadı. Kaldırılmış ya da taşınmış olabilir.") + "\n\n" + e.Message, "AdaBar"); }
    public static void WindowsAyari(string ad) { try { Process.Start(new ProcessStartInfo("ms-settings:" + ad) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { } }

    static readonly Dictionary<string, ImageSource> simgeler = new Dictionary<string, ImageSource>();
    public static ImageSource Simge(string id)
    {
        ImageSource s;
        if (!simgeler.TryGetValue(id, out s)) simgeler[id] = s = SimgeOku(Yol(id), 96);
        return s;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int ExtractIconEx(string yol, int sira, IntPtr buyuk, IntPtr kucuk, int n);
    [DllImport("user32.dll")] static extern IntPtr GetClassLongPtr(IntPtr h, int i);
    static readonly HashSet<string> pencereden = new HashSet<string>();
    /// Dosyasında simge olmayan ya da dosyası okunamayan program (kurulumların .tmp dosyası gibi): simgeyi penceresi verir
    static void PencereSimgesi(string id, IntPtr h)
    {
        if (pencereden.Contains(id)) return; IntPtr s = IntPtr.Zero;
        foreach (int tur in new[] { 1, 2, 0 }) if (s == IntPtr.Zero) SendMessageTimeout(h, 0x7F, (IntPtr)tur, IntPtr.Zero, 2, 100, out s); // WM_GETICON: büyük, Windows'un seçtiği küçük, küçük
        if (s == IntPtr.Zero) s = GetClassLongPtr(h, -14); if (s == IntPtr.Zero) return;
        try { simgeler[id] = SimgedenResim(s); pencereden.Add(id); } catch (Exception) { } // simge o arada silinmiş olabilir, sonraki turda yeniden bakılır
    }
    /// Simge sonradan gelir ya da değişirse çizim yenilensin diye
    public static int SimgeNo(string id) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Simge(id)); }
    /// Kurulum sürerken okunamamış simgelere yeniden bakılsın
    public static void SimgeTazele() { foreach (var k in simgeler.Where(x => x.Value == null).Select(x => x.Key).ToList()) simgeler.Remove(k); }
    /// Resmi olan dosyada küçük resmi, yoksa simgesi
    public static ImageSource DosyaResmi(string yol, int b) { return SimgeOku(yol, b, 0) ?? SimgeOku(yol, b); }
    static ImageSource SimgeOku(string yol, int b, int bayrak = 4 /* yalnız simge */)
    {
        IntPtr h = IntPtr.Zero;
        try
        {
            var iid = typeof(ISimge).GUID; ISimge f;
            SHCreateItemFromParsingName(yol, IntPtr.Zero, ref iid, out f);
            if (f.GetImage(new Nokta { X = b, Y = b }, bayrak, out h) != 0) return null;
            Bmp o; GetObject(h, Marshal.SizeOf(typeof(Bmp)), out o);
            // Eksi boy: satırlar üstten alta gelsin. WPF'in kendi çeviricisi saydamlığı kaybediyor.
            var bas = new BmpBaslik { Boyut = 40, En = o.En, Boy = -o.Boy, Duzlem = 1, Bit = 32 };
            var veri = new byte[o.En * o.Boy * 4];
            var dc = GetDC(IntPtr.Zero); GetDIBits(dc, h, 0, o.Boy, veri, ref bas, 0); ReleaseDC(IntPtr.Zero, dc);
            bool bos = true; for (int i = 3; i < veri.Length && bos; i += 4) bos = veri[i] == 0; if (bos) for (int i = 3; i < veri.Length; i += 4) veri[i] = 255; // fotoğrafın küçüğünde saydamlık boş gelir
            var r = BitmapSource.Create(o.En, o.Boy, 96, 96, PixelFormats.Pbgra32, null, veri, o.En * 4); r.Freeze();
            return r;
        }
        catch (Exception) { return null; } // simgesi okunamayan uygulama harfle gösterilir
        finally { if (h != IntPtr.Zero) DeleteObject(h); }
    }

    /// 0 normal, 2 tam ekran (oyun, video), -1 değişmedi say, -2 öndeki pencere bu ekranda değil
    public static int OndekiDurum(System.Drawing.Rectangle e)
    {
        var h = GetForegroundWindow(); int pid; Dort d; GetWindowThreadProcessId(h, out pid); if (h == IntPtr.Zero || pid == ben) return -1;
        switch (Sinif(h))
        {
            case "Progman": case "WorkerW": return -2;
            case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": case "TopLevelWindowForOverflowXamlIsland": case "XamlExplorerHostIslandWindow": case "Windows.UI.Core.CoreWindow": return -1;
        }
        GetWindowRect(h, out d); if (d.Sol >= e.Right || d.Sag <= e.Left || d.Ust >= e.Bottom || d.Alt <= e.Top) return -2;
        return TamKaplar(h, e) ? 2 : 0;
    }
    /// Başlıksız ve ekranı bütünüyle kaplıyor
    public static bool TamKaplar(IntPtr h, System.Drawing.Rectangle e)
    {
        Dort d; if (!IsWindowVisible(h) || IsIconic(h) || (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false;
        GetWindowRect(h, out d); return d.Sol <= e.Left && d.Ust <= e.Top && d.Sag >= e.Right && d.Alt >= e.Bottom;
    }

    public static void Kisayol(string lnk, string hedef, string arg, string simge, string kimlik)
    {
        var k = (IKisayol)new KisayolNesnesi();
        k.SetPath(hedef); k.SetArguments(arg); k.SetWorkingDirectory(Path.GetDirectoryName(hedef));
        if (simge != null) k.SetIconLocation(simge, 0);
        var a = new Anahtar { Id = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), No = 5 };
        var d = new Deger { Tip = 31, Metin = Marshal.StringToCoTaskMemUni(kimlik) };
        try { var o = (IOzellik)k; o.SetValue(ref a, ref d); o.Commit(); } finally { Marshal.FreeCoTaskMem(d.Metin); }
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)k).Save(lnk, true);
    }
}
