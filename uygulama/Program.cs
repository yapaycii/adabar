// Giriş: tek kopya çalışır; ikinci açılış isteğini çalışana iletir.
using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

[assembly: AssemblyTitle("Görev Adası")]
[assembly: AssemblyProduct("Görev Adası")]
[assembly: AssemblyVersion("0.3.0.0")]

static class Program
{
    public static string Klasor = AppDomain.CurrentDomain.BaseDirectory;
    public static string VeriDosyasi;
    static string boru;

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Contains("--test")) return Test.Calistir();
        int i = Array.IndexOf(a, "--bekci"); if (i >= 0) return Bekci(int.Parse(a[i + 1]), int.Parse(a[i + 2]));
        string veri = a.Where(x => x.StartsWith("--veri=")).Select(x => x.Substring(7)).FirstOrDefault() ?? Path.Combine(Klasor, "veri");
        VeriDosyasi = Path.GetFullPath(Path.Combine(veri, "cubuk.json"));
        boru = "GorevAdasi-" + System.Diagnostics.Process.GetCurrentProcess().SessionId + "-" + VeriDosyasi.ToLowerInvariant().Aggregate(17u, (h, c) => h * 31 + c);
        bool ilk;
        using (var tek = new Mutex(true, boru, out ilk))
        {
            if (!ilk) { Ilet(); return 0; }
            return Ac();
        }
    }

    /// Program çökse ya da zorla kapatılsa bile Windows görev çubuğu geri gelsin
    static int Bekci(int pid, int onceki)
    {
        try { System.Diagnostics.Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { }
        Kabuk.CubukGeriAl(onceki); return 0;
    }

    static void Ilet()
    {
        Kabuk.AllowSetForegroundWindow(-1); // çalışan kopya pencereyi öne getirebilsin
        try
        {
            using (var p = new NamedPipeClientStream(".", boru, PipeDirection.Out))
            { p.Connect(3000); }
        }
        catch (TimeoutException) { } catch (IOException) { }
    }

    // Ayrı yöntem: ikinci kopya ve bekçi WPF'i hiç yüklemesin.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Ac() { return new Uygulama().Calistir(); }

    public static void Dinle(Action gelen)
    {
        var t = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using (var p = new NamedPipeServerStream(boru, PipeDirection.In))
                    { p.WaitForConnection(); gelen(); }
                }
                catch (IOException) { Thread.Sleep(200); }
            }
        });
        t.IsBackground = true; t.Start();
    }
}

static class Test
{
    // Hata varsa çıkış kodu 1 olur ve nedeni test-sonucu.txt dosyasına yazılır.
    public static int Calistir()
    {
        string d = Path.Combine(Path.GetTempPath(), "gorev-adasi-test-" + Guid.NewGuid().ToString("N")), f = Path.Combine(d, "cubuk.json");
        try
        {
            Bak(Veri.Oku(f) == null, "olmayan dosya boş dönmeli");
            Directory.CreateDirectory(d);
            File.WriteAllText(Path.Combine(d, "ayarlar.json"), "{\"Ayar\":{\"Yer\":0,\"Kapali\":1},\"Klasorler\":[{\"Ad\":\"Sabitler\",\"Uyg\":[{\"Id\":\"a\",\"Ad\":\"A\"},{\"Id\":\"b\",\"Ad\":\"B\"}]},{\"Ad\":\"x\",\"Uyg\":[{\"Id\":\"a\",\"Ad\":\"A\"}]},{\"Ad\":\"İş\",\"Uyg\":[{\"Id\":\"c\",\"Ad\":\"C\"},{\"Id\":\"d\",\"Ad\":\"D\"}]}]}");
            var g = Veri.Oku(f); Bak(g.Ayar.Yer == 0 && Sira(g.Ogeler) == "A B İş(C D)", "eski dosya taşınmalı: " + Sira(g.Ogeler));

            var v = new Veri(); v.Ayar.Renk = "#112233"; v.Ayar.Saydam = 400; v.Ayar.Renk = "bozuk"; v.OncekiCubuk = 2; v.Ogeler = g.Ogeler; v.Ogeler[0].Id = "dosya:C:\\a b.exe";
            v.Yaz(f); v.Yaz(f); var o = Veri.Oku(f);
            Bak(o.Ayar.Renk == "#112233" && o.Ayar.Saydam == 85 && o.Ayar.Hiza == 1 && o.OncekiCubuk == 2, "ayarlar geri okunmalı, sınır dışı değer kırpılmalı");
            Bak(Sira(o.Ogeler) == "A B İş(C D)" && o.Ogeler[0].Id == "dosya:C:\\a b.exe", "öğeler geri okunmalı");
            File.WriteAllText(f, "{bozuk"); Bak(Veri.Oku(f) == null && Directory.GetFiles(d, "*.bozuk-*").Length == 1, "bozuk dosya saklanmalı");

            var l = o.Ogeler; Oge A = l[0], B = l[1], K = l[2], C = K.Ic[0], D = K.Ic[1];
            var yeni = Dizi.Birlestir(l, A, B); yeni.Ad = "Y"; Bak(Sira(l) == "Y(A B) İş(C D)", "iki uygulama klasör olmalı: " + Sira(l));
            Bak(Dizi.Birlestir(l, K, yeni) == null && Dizi.Birlestir(l, K, C) == null && Sira(l) == "Y(A B) İş(C D)", "klasör klasöre girmemeli, kendi klasörüne bırakmak bir şey yapmamalı");
            Dizi.Birlestir(l, K, B); Bak(Sira(l) == "A İş(C D B)", "tek kalan klasör dağılmalı: " + Sira(l));
            Dizi.Tasi(l, D, A); Bak(Sira(l) == "D A İş(C B)", "klasörden çıkıp öne geçmeli: " + Sira(l));
            Dizi.Tasi(l, D, null); Bak(Sira(l) == "A İş(C B) D", "sona taşınmalı: " + Sira(l));
            Dizi.Tasi(l, B, C); Bak(l.Contains(B) && Sira(l) == "A B C D", "klasör dağılsa da öğe kaybolmamalı: " + Sira(l));
            Dizi.CizgiKoy(l); Dizi.CizgiKoy(l); Dizi.Ekle(l, new Oge { Id = "e", Ad = "E" }); var cz = l.Last(); Bak(Sira(l) == "A B C D E Çizgi", "tek çizgi sonda olmalı, yeni öğe önüne gelmeli: " + Sira(l));
            Bak(Dizi.Birlestir(l, cz, A) == null && Dizi.Birlestir(l, A, cz) == null, "çizgi klasöre girmemeli"); Dizi.Tasi(l, cz, C); Bak(Sira(l) == "A B Çizgi C D E", "çizgi taşınmalı: " + Sira(l));

            // turuncu karo, ortasında beyaz kare
            var px = new byte[64 * 64 * 4]; for (int i = 0; i < 64 * 64; i++) { bool ic = i % 64 > 20 && i % 64 < 44 && i / 64 > 20 && i / 64 < 44; px[i * 4] = (byte)(ic ? 255 : 46); px[i * 4 + 1] = (byte)(ic ? 255 : 133); px[i * 4 + 2] = 255; px[i * 4 + 3] = 255; }
            var kr = System.Windows.Media.Imaging.BitmapSource.Create(64, 64, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, px, 256);
            var ks = Simgeler.Boya(kr, 1, System.Windows.Media.Colors.White); var q = new byte[96 * 96 * 4]; ks.CopyPixels(q, 96 * 4, 0); int orta = (48 * 96 + 48) * 4, yan = (48 * 96 + 10) * 4;
            Bak(q[orta + 2] > 240 && q[orta] < 70 && q[yan + 2] < 60 && q[3] == 0, "koyu temada zemin koyu, şekil turuncu olmalı");
            Bak(Ayar.YaziRengi(System.Windows.Media.Colors.Black).R == 255 && Ayar.YaziRengi(System.Windows.Media.Colors.White).R < 50, "yazı rengi zemine uymalı");
            return 0;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Program.Klasor, "test-sonucu.txt"), e.ToString()); return 1; }
        finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
    }
    static string Sira(System.Collections.Generic.List<Oge> l) { return string.Join(" ", l.Select(o => o.KlasorMu ? o.Ad + "(" + Sira(o.Ic) + ")" : o.Ad)); }
    static void Bak(bool dogru, string ne) { if (!dogru) throw new Exception(ne); }
}
