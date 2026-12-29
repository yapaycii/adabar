// Windows'un görev çubuğunda sağ tıklayınca çıkan liste: son kullanılanlar ve uygulamanın kendi görevleri.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

static partial class Kabuk
{
    public class AtlamaSatir { public string Ad, Simge = MenuSimge.Gorev; public Action Ac; } // Ad null: ayraç
    public class AtlamaBolum { public string Ad; public List<AtlamaSatir> Satirlar = new List<AtlamaSatir>(); }

    [ComImport, Guid("3c594f9f-9f30-47a1-979a-c9e83d3d0a06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISonBelgeler { void SetAppID([MarshalAs(UnmanagedType.LPWStr)] string s); [PreserveSig] int GetList(int tur, uint n, ref Guid g, [MarshalAs(UnmanagedType.Interface)] out IDiziN a); }
    [ComImport, Guid("92CA9DCD-5622-4bba-A805-5E9F541BD8C9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDiziN { void GetCount(out uint n); void GetAt(uint i, ref Guid g, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IKabukOge { void a(); void b(); [PreserveSig] int GetDisplayName(uint tur, [MarshalAs(UnmanagedType.LPWStr)] out string s); }
    [ComImport, Guid("00000109-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAkistan { void GetClassID(out Guid g); [PreserveSig] int IsDirty(); void Load(IStream s); }
    [ComImport, Guid("86bec222-30f2-47e0-9f25-60d11cd75c28")] class SonBelgelerNesnesi { }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Calistirma { public int Boyut, Bayrak; public IntPtr H; public string Fiil, Dosya, Arg, Klasor; public int Goster; public IntPtr Uygulama, Liste; public string Sinif; public IntPtr SinifAnahtari; public int Tus; public IntPtr Simge, Surec; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool ShellExecuteEx(ref Calistirma c);
    [DllImport("shell32.dll")] static extern int SHGetIDListFromObject([MarshalAs(UnmanagedType.IUnknown)] object o, out IntPtr l);
    [DllImport("shlwapi.dll")] static extern IStream SHCreateMemStream(byte[] v, int n);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int SHLoadIndirectString(string k, StringBuilder s, int n, IntPtr b);

    /// Listenin dosya adı: uygulama kimliğinin CRC-64 özeti
    public static string AtlamaOzeti(string id)
    {
        ulong r = ulong.MaxValue;
        foreach (byte b in Encoding.Unicode.GetBytes(id.ToUpperInvariant())) { r ^= b; for (int i = 0; i < 8; i++) r = (r & 1) != 0 ? (r >> 1) ^ 0x92C64265D32139A4UL : r >> 1; }
        return r.ToString("x");
    }

    public static List<AtlamaBolum> Atlama(Oge o)
    {
        var l = new List<AtlamaBolum>(); if (o.Id.Contains(":") && !o.Id.Contains("!")) return l; // elle eklenen dosyanın Windows'ta listesi yok
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "CustomDestinations", AtlamaOzeti(o.Id) + ".customDestinations-ms");
        try { if (File.Exists(f)) OzelOku(File.ReadAllBytes(f), o, l); } catch (Exception) { } // biçim değiştiyse okunabilen kadarı
        if (l.Count == 0) SonOku(o, o.Id == "Microsoft.Windows.Explorer" ? 1 : 0, l);
        l.RemoveAll(b => b.Satirlar.All(s => s.Ad == null)); return l;
    }
    static void SonOku(Oge o, int tur, List<AtlamaBolum> l)
    {
        try
        {
            var d = (ISonBelgeler)new SonBelgelerNesnesi(); d.SetAppID(o.Id); var g = typeof(IDiziN).GUID; IDiziN a; if (d.GetList(tur, 10, ref g, out a) != 0) return;
            var b = new AtlamaBolum { Ad = tur == 1 ? Soz.C("Sık kullanılanlar") : Soz.C("Son kullanılanlar") }; uint n; a.GetCount(out n); var iu = new Guid("00000000-0000-0000-C000-000000000046");
            for (uint i = 0; i < n && i < 10; i++)
            {
                object x; a.GetAt(i, ref iu, out x); string ad = null, yol = null; var k = x as IKabukOge;
                if (k != null) { k.GetDisplayName(0, out ad); k.GetDisplayName(0x80028000, out yol); } else if (x is IKisayol) ad = Basligi((IKisayol)x);
                if (string.IsNullOrEmpty(ad)) continue; b.Satirlar.Add(new AtlamaSatir { Ad = ad, Simge = k == null ? MenuSimge.Gorev : tur == 1 && o.Id == "Microsoft.Windows.Explorer" ? MenuSimge.Klasor : MenuSimge.Belge, Ac = () => BelgeAc(o, x, yol, ad) });
            }
            l.Add(b);
        }
        catch (Exception) { } // liste kapalıysa menünün gerisi çalışsın
    }
    /// Uygulamanın kendi yazdığı liste
    static void OzelOku(byte[] v, Oge o, List<AtlamaBolum> l)
    {
        int y = 4, n = BitConverter.ToInt32(v, y); y = 12; var s = SHCreateMemStream(v, v.Length);
        for (int i = 0; i < n && i < 20; i++)
        {
            int tur = BitConverter.ToInt32(v, y); y += 4; var b = new AtlamaBolum();
            if (tur == 1) { int hangi = BitConverter.ToInt32(v, y); y += 8; SonOku(o, hangi == 1 ? 1 : 0, l); continue; } // 8: tür ve bölüm sonu
            if (tur == 0) { int u = BitConverter.ToUInt16(v, y); b.Ad = Coz(Encoding.Unicode.GetString(v, y + 2, u * 2)); y += 2 + u * 2; } else b.Ad = Soz.C("Görevler");
            int adet = BitConverter.ToInt32(v, y); y += 4; l.Add(b);
            for (int j = 0; j < adet && j < 100; j++)
            {
                var c = new byte[16]; Array.Copy(v, y, c, 0, 16); if (new Guid(c) != typeof(KisayolNesnesi).GUID) return;
                var k = (IKisayol)new KisayolNesnesi(); s.Seek(y + 16, 0, IntPtr.Zero); ((IAkistan)k).Load(s); var p = Marshal.AllocCoTaskMem(8); try { s.Seek(0, 1, p); y = (int)Marshal.ReadInt64(p); } finally { Marshal.FreeCoTaskMem(p); }
                if (AyracMi(k)) { b.Satirlar.Add(new AtlamaSatir()); continue; }
                string ad = Basligi(k); if (!string.IsNullOrEmpty(ad) && b.Satirlar.Count < 14) b.Satirlar.Add(new AtlamaSatir { Ad = ad, Ac = () => KisayolAc(k, ad) });
            }
            y += 4; // bölüm sonu işareti
        }
    }
    static string Coz(string s) { if (s == null || !s.StartsWith("@")) return s; var b = new StringBuilder(512); return SHLoadIndirectString(s, b, 512, IntPtr.Zero) == 0 ? b.ToString() : null; }
    static string Metin(Action<IntPtr, int> al) { var p = Marshal.AllocCoTaskMem(4096); try { Marshal.WriteInt16(p, 0); al(p, 2048); return Marshal.PtrToStringUni(p); } finally { Marshal.FreeCoTaskMem(p); } }
    static string Basligi(IKisayol k)
    {
        string s = null; var a = new Anahtar { Id = new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), No = 2 }; Deger d;
        try { ((IOzellik)k).GetValue(ref a, out d); if (d.Tip == 31 || d.Tip == 8) s = Marshal.PtrToStringUni(d.Metin); PropVariantClear(ref d); } catch (COMException) { }
        s = Coz(s); if (!string.IsNullOrEmpty(s)) return s;
        s = Path.GetFileNameWithoutExtension(Metin((p, n) => k.GetPath(p, n, IntPtr.Zero, 0))); return string.IsNullOrEmpty(s) ? Coz(Metin(k.GetDescription)) : s;
    }
    static bool AyracMi(IKisayol k) { var a = new Anahtar { Id = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), No = 6 }; Deger d; ((IOzellik)k).GetValue(ref a, out d); return d.Tip == 11 && ((long)d.Metin & 0xFFFF) != 0; }

    /// Kısayol olduğu gibi Windows'a verilir; Mağaza uygulamaları neyi açacağını kısayolun içindeki ek bilgiden okur
    static void KisayolAc(IKisayol k, string ad)
    {
        string f = Path.Combine(Path.GetTempPath(), "AdaBar.lnk");
        try { ((IPersistFile)k).Save(f, false); Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); }
        catch (Exception) { Acilamadi(ad); }
    }
    static void Acilamadi(string ad) { System.Windows.MessageBox.Show(ad + Soz.C(" açılamadı. Taşınmış ya da silinmiş olabilir."), "AdaBar"); }
    /// Belge, listesi açılan uygulamayla açılsın; varsayılan program başka olabilir
    static void BelgeAc(Oge o, object x, string yol, string ad)
    {
        if (x is IKisayol) { KisayolAc((IKisayol)x, ad); return; }
        if (o.Exe != null && File.Exists(o.Exe) && o.Id != "Microsoft.Windows.Explorer" && File.Exists(yol)) { try { Process.Start(new ProcessStartInfo(o.Exe, "\"" + yol + "\"") { UseShellExecute = true }); return; } catch (System.ComponentModel.Win32Exception) { } }
        IntPtr l; if (SHGetIDListFromObject(x, out l) == 0) ListeAc(l, ad);
    }
    static void ListeAc(IntPtr l, string ad)
    {
        try
        {
            var c = new Calistirma { Boyut = Marshal.SizeOf(typeof(Calistirma)), Bayrak = 0x4 | 0x400, Liste = l, Goster = 1 };
            if (!ShellExecuteEx(ref c) && Marshal.GetLastWin32Error() != 1223) Acilamadi(ad); // 1223: kullanıcı vazgeçti
        }
        finally { Marshal.FreeCoTaskMem(l); }
    }
}
