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
[assembly: AssemblyVersion("0.7.0.0")]

static class Program
{
    public static string Klasor = AppDomain.CurrentDomain.BaseDirectory;
    public static string VeriDosyasi, EvrakKlasoru, InenKlasoru;
    static string boru;

    [STAThread]
    static int Main(string[] a)
    {
        // geliştirme: belgeyi Claude'a okutur, sonucu yanına .txt olarak yazar
        int oku = Array.IndexOf(a, "--oku"); if (oku >= 0) return Dene(a[oku + 1]);
        if (a.Contains("--test")) return Test.Calistir();
        int i = Array.IndexOf(a, "--bekci"); if (i >= 0) return Bekci(int.Parse(a[i + 1]), int.Parse(a[i + 2]));
        string ayri = a.Where(x => x.StartsWith("--veri=")).Select(x => x.Substring(7)).FirstOrDefault(), veri = ayri ?? Path.Combine(Klasor, "veri");
        // Belgeler programın değil kullanıcınındır: program silinse de Belgeler'de kalır
        InenKlasoru = ayri != null ? Path.GetFullPath(Path.Combine(ayri, "Downloads")) : Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}", null) as string ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        EvrakKlasoru = ayri != null ? Path.GetFullPath(Path.Combine(ayri, "Evrak Çekmecesi")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Evrak Çekmecesi");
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

    static int Dene(string f)
    {
        try { var s = Okuyucu.Oku(f, CancellationToken.None); File.WriteAllText(f + ".txt", string.Join(" | ", s.B.Ad, s.B.Tur, s.B.Kurum, s.B.Tarih, s.B.Bitis, s.Aciklama)); return 0; }
        catch (OkumaHatasi e) { File.WriteAllText(f + ".txt", "HATA " + e.Message); return 1; }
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

            foreach (var ad in new[] { "Google Chrome", "DeepSeek Harness", "ChatGPT", "Dosya Gezgini", "WhatsApp", "WinRAR", "Microsoft Edge", "Fotoğraflar", "Antigravity" }) Bak(Simgeler.Bul(ad) != null, "pakette bulunmalı: " + ad);
            Bak(Simgeler.Bul("Microsoft Olmayan Uygulama") == null && Simgeler.Bul("Hedef Adaları") == null, "olmayan uygulamaya başka simge verilmemeli");
            foreach (var c in Simgeler.Hepsi()) foreach (var y in c.Split('|')) System.Windows.Media.Geometry.Parse(y.Substring(1)); // bozuk çizim varsa burada patlar
            var ev = new Evrak(Path.Combine(d, "evrak")); var bug = new DateTime(2027, 1, 1); string pdf = Path.Combine(d, "x.pdf"); File.WriteAllText(pdf, "%PDF-");
            Belge b1 = new Belge { Ad = "..\\..\\kaçak: ad", Tur = "../Diğer", Bitis = "2027-01-20" }, b2 = new Belge { Ad = "Şarjlı matkap", Tur = "Garanti", Kurum = "Bosch", Bitis = "2027-01-20" }, b3 = new Belge { Ad = "Şarjlı matkap", Tur = "Garanti", Bitis = "" };
            foreach (var x in new[] { b1, b2, b3 }) { ev.Ekle(pdf, x); Bak(Path.GetFullPath(ev.Yol(x)).StartsWith(ev.Klasor + "\\") && File.Exists(ev.Yol(x)), "belge çekmece klasöründe kalmalı: " + x.Dosya); }
            Bak(b3.Dosya == "Garanti\\Şarjlı matkap (2).pdf" && File.Exists(pdf), "aynı ad üstüne yazmamalı, asıl dosya kalmalı: " + b3.Dosya);
            ev = new Evrak(ev.Klasor); Bak(ev.Liste.Count == 3 && ev.Ara("SARJLI bosch").Count == 1 && ev.Ara("20.01.2027").Count == 2, "arama Türkçe harfe takılmamalı");
            Bak(ev.Nokta(bug) && ev.HaberVerilecek(bug).Count == 2 && ev.HaberVerilecek(bug).Count == 0 && ev.HaberVerilecek(new DateTime(2027, 1, 14)).Count == 2, "her eşikte bir kez haber verilmeli"); ev.Gor(bug); Bak(!ev.Nokta(bug), "görülünce nokta sönmeli");
            var bd = ev.Liste[1]; ev.Degistir(bd, new Belge { Ad = "Matkap", Tur = "Fatura", Bitis = "2028-01-20" }); Bak(bd.Dosya == "Fatura\\Matkap.pdf" && File.Exists(ev.Yol(bd)) && bd.Haber == 999, "düzenlenince dosya da taşınmalı");
            string ind = Path.Combine(d, "ind"); Directory.CreateDirectory(ind); foreach (var x in new[] { "Eski.pdf", "Yarım.crdownload", "Kurulum.exe", "İşlem dökümü.pdf" }) File.WriteAllText(Path.Combine(ind, x), "%PDF-"); File.SetCreationTime(Path.Combine(ind, "Eski.pdf"), new DateTime(2020, 1, 1));
            var inen = Evrak.Inenler(ind, ""); Bak(inen.Count == 3 && inen[2].Name == "Eski.pdf" && Evrak.Inenler(ind, "islem").Count == 1 && Evrak.Inenler(ind + "yok", "").Count == 0, "inenler yeniden eskiye, yarım inenler olmadan");
            ev.Ekle(Path.Combine(ind, "Eski.pdf"), new Belge { Ad = "Taşınan", Tur = "Diğer" }, true); Bak(!File.Exists(Path.Combine(ind, "Eski.pdf")) && File.Exists(ev.Yol(ev.Liste.Last())), "İndirilenler'den alınan taşınmalı");
            Bak(Evrak.Anla("5.3.2027") == "2027-03-05" && Evrak.Anla("") == "" && Evrak.Anla("31.02.2027") == null && Evrak.DosyaAdi("CON") == "_CON" && Evrak.DosyaAdi("...") == "Belge", "tarih ve dosya adı");
            var cs = Okuyucu.Coz(new[] { "bozuk", "{\"type\":\"result\",\"is_error\":false,\"structured_output\":{\"ad\":\"A\",\"tur\":\"Uydurma\",\"tarih\":\"2027-02-31\",\"bitis\":\"2028-01-02\",\"aciklama\":\"n\"}}" });
            Bak(cs.B.Tur == "Diğer" && cs.B.Tarih == "" && cs.B.Bitis == "2028-01-02" && cs.B.Kurum == "", "Claude'un cevabı denetlenmeli");
            cs = Okuyucu.Coz(new[] { "{\"type\":\"result\",\"structured_output\":{\"ad\":\"A\",\"tur\":\"Garanti\",\"tarih\":\"2026-03-14\",\"bitis\":\"\",\"sureay\":24}}" });
            Bak(cs.B.Bitis == "2028-03-14" && cs.Aciklama.Contains("2 yıl"), "süre belge tarihine eklenmeli: " + cs.B.Bitis);
            Bak(Kabuk.AtlamaOzeti("Microsoft.Windows.Explorer") == "f01b4d95cf55d32a", "sağ tık listesinin adı");
            Bak(Ayar.YaziRengi(System.Windows.Media.Colors.Black).R == 255 && Ayar.YaziRengi(System.Windows.Media.Colors.White).R < 50, "yazı rengi zemine uymalı");
            return 0;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Program.Klasor, "test-sonucu.txt"), e.ToString()); return 1; }
        finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
    }
    static string Sira(System.Collections.Generic.List<Oge> l) { return string.Join(" ", l.Select(o => o.KlasorMu ? o.Ad + "(" + Sira(o.Ic) + ")" : o.Ad)); }
    static void Bak(bool dogru, string ne) { if (!dogru) throw new Exception(ne); }
}
