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

static class Kabuk
{
    [StructLayout(LayoutKind.Sequential)] public struct Nokta { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Dort { public int Sol, Ust, Sag, Alt; }
    [StructLayout(LayoutKind.Sequential)] struct Bmp { public int Tip, En, Boy, Satir; public short Duzlem, Bit; public IntPtr Veri; }
    [StructLayout(LayoutKind.Sequential)] struct BmpBaslik { public int Boyut, En, Boy; public short Duzlem, Bit; public int Sikistirma, Veri, X, Y, Renk, Onemli, Bos; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Anahtar { public Guid Id; public int No; }
    [StructLayout(LayoutKind.Sequential)] struct Deger { public short Tip, a, b, c; public IntPtr Metin, d; }

    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int d);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Nokta n);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Dort d);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out Bmp b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr b, int ilk, int satir, byte[] veri, ref BmpBaslik bas, int kullanim);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int olay, int bayrak, IntPtr a, IntPtr b);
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
    public static List<Uyg> Uygulamalar()
    {
        dynamic kabuk = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        var l = new List<Uyg>();
        foreach (dynamic i in kabuk.NameSpace("shell:AppsFolder").Items())
        {
            string id = i.Path, ad = i.Name;
            if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase) || ad.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
            l.Add(new Uyg { Id = id, Ad = ad });
        }
        return l.OrderBy(u => u.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// "dosya:" ile başlayanlar elle eklenen dosyadır, gerisi Başlat menüsündeki kimlik.
    static string Yol(string id) { return id.StartsWith("dosya:") ? id.Substring(6) : "shell:AppsFolder\\" + id; }

    public static void Baslat(Uyg u)
    {
        try { Process.Start(new ProcessStartInfo(Yol(u.Id)) { UseShellExecute = true }); }
        catch (Exception e) { MessageBox.Show(u.Ad + " açılamadı. Kaldırılmış ya da taşınmış olabilir.\n\n" + e.Message, "Görev Adası"); }
    }

    static readonly Dictionary<string, ImageSource> simgeler = new Dictionary<string, ImageSource>();
    public static ImageSource Simge(string id)
    {
        ImageSource s;
        if (!simgeler.TryGetValue(id, out s)) simgeler[id] = s = SimgeOku(Yol(id), 96);
        return s;
    }
    static ImageSource SimgeOku(string yol, int b)
    {
        IntPtr h = IntPtr.Zero;
        try
        {
            var iid = typeof(ISimge).GUID; ISimge f;
            SHCreateItemFromParsingName(yol, IntPtr.Zero, ref iid, out f);
            if (f.GetImage(new Nokta { X = b, Y = b }, 4 /* yalnız simge */, out h) != 0) return null;
            Bmp o; GetObject(h, Marshal.SizeOf(typeof(Bmp)), out o);
            // Eksi boy: satırlar üstten alta gelsin. WPF'in kendi çeviricisi saydamlığı kaybediyor.
            var bas = new BmpBaslik { Boyut = 40, En = o.En, Boy = -o.Boy, Duzlem = 1, Bit = 32 };
            var veri = new byte[o.En * o.Boy * 4];
            var dc = GetDC(IntPtr.Zero); GetDIBits(dc, h, 0, o.Boy, veri, ref bas, 0); ReleaseDC(IntPtr.Zero, dc);
            var r = BitmapSource.Create(o.En, o.Boy, 96, 96, PixelFormats.Pbgra32, null, veri, o.En * 4); r.Freeze();
            return r;
        }
        catch (Exception) { return null; } // simgesi okunamayan uygulama harfle gösterilir
        finally { if (h != IntPtr.Zero) DeleteObject(h); }
    }

    /// 0 normal, 1 ekranı kaplayan pencere, 2 tam ekran (oyun, video), -1 değişmedi say
    public static int OndekiDurum()
    {
        var h = GetForegroundWindow(); int pid; Dort d;
        GetWindowThreadProcessId(h, out pid);
        if (h == IntPtr.Zero || pid == Process.GetCurrentProcess().Id) return -1;
        var s = new StringBuilder(128); GetClassName(h, s, 128);
        switch (s.ToString())
        {
            case "Progman": case "WorkerW": return 0;
            case "Shell_TrayWnd": case "XamlExplorerHostIslandWindow": case "Windows.UI.Core.CoreWindow": return -1;
        }
        GetWindowRect(h, out d);
        var e = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        if (d.Sol >= e.Right || d.Sag <= e.Left || d.Ust >= e.Bottom || d.Alt <= e.Top) return 0; // başka ekranda
        bool baslikli = (GetWindowLong(h, -16) & 0xC00000) == 0xC00000;
        if (!baslikli && d.Sol <= e.Left && d.Ust <= e.Top && d.Sag >= e.Right && d.Alt >= e.Bottom) return 2;
        return IsZoomed(h) ? 1 : 0;
    }

    public static void Kisayol(string lnk, string hedef, string arg, string simge, string kimlik)
    {
        var k = (IKisayol)new KisayolNesnesi();
        k.SetPath(hedef); k.SetArguments(arg); k.SetWorkingDirectory(Path.GetDirectoryName(hedef));
        if (simge != null) k.SetIconLocation(simge, 0);
        // Ayrı kimlik olmazsa Windows bütün klasörleri tek düğmede birleştirir.
        var a = new Anahtar { Id = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), No = 5 };
        var d = new Deger { Tip = 31, Metin = Marshal.StringToCoTaskMemUni(kimlik) };
        try { var o = (IOzellik)k; o.SetValue(ref a, ref d); o.Commit(); } finally { Marshal.FreeCoTaskMem(d.Metin); }
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)k).Save(lnk, true);
    }
    public static void SimgeleriTazele() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }

    public static byte[] Ico(IList<byte[]> pngler, IList<int> boylar)
    {
        var m = new MemoryStream(); var y = new BinaryWriter(m);
        y.Write((short)0); y.Write((short)1); y.Write((short)pngler.Count);
        int yer = 6 + 16 * pngler.Count;
        for (int i = 0; i < pngler.Count; i++)
        {
            var b = (byte)(boylar[i] == 256 ? 0 : boylar[i]);
            y.Write(b); y.Write(b); y.Write((short)0); y.Write((short)1); y.Write((short)32); y.Write(pngler[i].Length); y.Write(yer);
            yer += pngler[i].Length;
        }
        foreach (var p in pngler) y.Write(p);
        return m.ToArray();
    }
}
