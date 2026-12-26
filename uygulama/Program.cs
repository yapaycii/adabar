// Giriş: tek kopya çalışır; ikinci açılış isteğini çalışana iletir.
using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

[assembly: AssemblyTitle("Görev Adası")]
[assembly: AssemblyProduct("Görev Adası")]
[assembly: AssemblyVersion("0.1.0.0")]

static class Program
{
    public static string Klasor = AppDomain.CurrentDomain.BaseDirectory;
    public static string VeriDosyasi;
    static string boru;

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Contains("--test")) return Test.Calistir();
        string veri = a.Where(x => x.StartsWith("--veri=")).Select(x => x.Substring(7)).FirstOrDefault() ?? Path.Combine(Klasor, "veri");
        VeriDosyasi = Path.GetFullPath(Path.Combine(veri, "ayarlar.json"));
        string istek = a.Where(x => x.StartsWith("--klasor=")).Select(x => x.Substring(9)).FirstOrDefault() ?? "";
        boru = "GorevAdasi-" + System.Diagnostics.Process.GetCurrentProcess().SessionId + "-" + VeriDosyasi.ToLowerInvariant().Aggregate(17u, (h, c) => h * 31 + c);
        bool ilk;
        using (var tek = new Mutex(true, boru, out ilk))
        {
            if (!ilk) { Ilet(istek); return 0; }
            return Ac(istek);
        }
    }

    static void Ilet(string istek)
    {
        Kabuk.AllowSetForegroundWindow(-1); // çalışan kopya pencereyi öne getirebilsin
        try
        {
            using (var p = new NamedPipeClientStream(".", boru, PipeDirection.Out))
            { p.Connect(3000); var b = Encoding.UTF8.GetBytes(istek); p.Write(b, 0, b.Length); }
        }
        catch (TimeoutException) { } catch (IOException) { }
    }

    // Ayrı yöntem: ikinci kopya WPF'i hiç yüklemesin, klasör anında açılsın.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Ac(string istek) { return new Uygulama().Calistir(istek); }

    public static void Dinle(Action<string> gelen)
    {
        var t = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using (var p = new NamedPipeServerStream(boru, PipeDirection.In))
                    { p.WaitForConnection(); gelen(new StreamReader(p, Encoding.UTF8).ReadToEnd()); }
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
        string d = Path.Combine(Path.GetTempPath(), "gorev-adasi-test-" + Guid.NewGuid().ToString("N")), f = Path.Combine(d, "ayarlar.json");
        try
        {
            Bak(Veri.Oku(f) == null, "olmayan dosya boş dönmeli");
            var v = new Veri(); v.Ayar.Renk = "#112233"; v.Ayar.Saydam = 400; v.Ayar.Renk = "bozuk"; v.Ayar.Yer = 1;
            v.Klasorler.Add(new Klasor { Ad = "Işık \"ğüş\"" }); v.Klasorler[0].Uyg.Add(new Uyg { Id = "dosya:C:\\a b.exe", Ad = "A" });
            v.Yaz(f); v.Yaz(f);
            var o = Veri.Oku(f);
            Bak(o.Ayar.Renk == "#112233" && o.Ayar.Saydam == 85 && o.Ayar.Yer == 1 && o.Ayar.Hiza == 1, "ayarlar geri okunmalı, sınır dışı değer kırpılmalı");
            Bak(o.Klasorler[0].Ad == "Işık \"ğüş\"" && o.Klasorler[0].Uyg[0].Id == "dosya:C:\\a b.exe" && o.Klasorler[0].Id == v.Klasorler[0].Id, "klasör geri okunmalı");
            File.WriteAllText(f, "{bozuk"); Bak(Veri.Oku(f) == null && Directory.GetFiles(d, "*.bozuk-*").Length == 1, "bozuk dosya saklanmalı");
            Bak(Ayar.YaziRengi(System.Windows.Media.Colors.Black).R == 255 && Ayar.YaziRengi(System.Windows.Media.Colors.White).R < 50, "yazı rengi zemine uymalı");
            var ico = Kabuk.Ico(new[] { new byte[5], new byte[7] }, new[] { 256, 16 });
            Bak(ico.Length == 6 + 32 + 12 && ico[6] == 0 && ico[22] == 16 && BitConverter.ToInt32(ico, 34) == 43, "ico başlığı doğru olmalı");
            return 0;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Program.Klasor, "test-sonucu.txt"), e.ToString()); return 1; }
        finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
    }
    static void Bak(bool dogru, string ne) { if (!dogru) throw new Exception(ne); }
}
