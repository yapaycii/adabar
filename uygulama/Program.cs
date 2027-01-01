// Giriş: tek kopya çalışır; ikinci açılış isteğini çalışana iletir.
using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

[assembly: AssemblyTitle("AdaBar")]
[assembly: AssemblyProduct("AdaBar")]
[assembly: AssemblyVersion("1.9.0.0")]

static class Program
{
    public static string Klasor = AppDomain.CurrentDomain.BaseDirectory;
    public static bool AyriVeri; public static string VeriDosyasi, BelgeKlasoru, InenKlasoru;
    /// İngilizce pakette veri klasörü ve dosyaları da İngilizce adlıdır. Türkçe paketle başlamış klasör eski adlarıyla sürer
    static bool enAd = Soz.Ilk == "en"; public static string Ad(string tr, string en) { return enAd ? en : tr; }
    public static string Onceki { get { return Ad(".onceki", ".previous"); } }
    static string boru;

    [STAThread]
    static int Main(string[] a)
    {
        Soz.Sec("");
        // geliştirme: belgeyi Claude'a okutur, sonucu yanına .txt olarak yazar
        int oku = Array.IndexOf(a, "--oku"); if (oku >= 0) return Dene(a[oku + 1]);
        if (a.Contains("--test")) return Test.Calistir();
        int i = Array.IndexOf(a, "--bekci"); if (i >= 0) return Bekci(int.Parse(a[i + 1]), int.Parse(a[i + 2]));
        int k = Array.IndexOf(a, "--bekle"); if (k >= 0) Guncelleme.Bekle(int.Parse(a[k + 1]));
        // Zip'ten çıkarılmadan açılırsa geçici klasörde çalışır, ayarlar kaybolurdu
        string gecici = Path.GetTempPath(); if (Klasor.StartsWith(gecici, StringComparison.OrdinalIgnoreCase) && System.Text.RegularExpressions.Regex.IsMatch(Klasor.Substring(gecici.Length), @"^(Rar\$|7z|Temp\d+_[^\\]*\.zip)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) { ZipUyar(); return 1; }
        string ayri = a.Where(x => x.StartsWith("--veri=")).Select(x => x.Substring(7)).FirstOrDefault(), eskiAd = Path.Combine(ayri ?? Path.Combine(Klasor, "veri"), "cubuk.json"); enAd &= !File.Exists(eskiAd); string veri = ayri ?? Path.Combine(Klasor, Ad("veri", "data")); AyriVeri = ayri != null;
        // Belgeler programın değil kullanıcınındır: program silinse de Belgeler'de kalır
        InenKlasoru = ayri != null ? Path.GetFullPath(Path.Combine(ayri, "Downloads")) : Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}", null) as string ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        BelgeKlasoru = ayri != null ? Path.GetFullPath(ayri) : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        VeriDosyasi = Path.GetFullPath(Path.Combine(veri, Ad("cubuk.json", "bar.json")));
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
        Kabuk.BantGeri(); Kabuk.CubukGeriAl(onceki); return 0;
    }

    [MethodImpl(MethodImplOptions.NoInlining)] static void ZipUyar() { System.Windows.MessageBox.Show(Soz.C("Önce klasörü zip'ten çıkar, sonra içindeki programa çift tıkla."), "AdaBar"); }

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
        string d = Path.Combine(Path.GetTempPath(), "adabar-test-" + Guid.NewGuid().ToString("N")), f = Path.Combine(d, "cubuk.json"); File.Delete(Path.Combine(Program.Klasor, "test-sonucu.txt")); // eski hata yeni sanılmasın
        try
        {
            Soz.Sec("tr"); Bak(Veri.Oku(f) == null, "olmayan dosya boş dönmeli");
            Directory.CreateDirectory(d);
            Func<string, Oge> oge = ad => new Oge { Id = ad.ToLowerInvariant(), Ad = ad };
            var v = new Veri(); v.Ayar.Renk = "#112233"; v.Ayar.Saydam = 400; v.Ayar.Tam = true; v.Ayar.Renk = "bozuk"; v.OncekiCubuk = 2; v.Ogeler = new System.Collections.Generic.List<Oge> { oge("A"), oge("B"), new Oge { Id = "klasor:1", Ad = "İş", Ic = new System.Collections.Generic.List<Oge> { oge("C"), oge("D") } } }; v.Ogeler[0].Id = "dosya:C:\\a b.exe";
            v.Yaz(f); v.Yaz(f); var o = Veri.Oku(f);
            Bak(o.Ayar.Renk == "#112233" && o.Ayar.Saydam == 85 && o.Ayar.Hiza == 1 && o.Ayar.Tam && o.OncekiCubuk == 2, "ayarlar geri okunmalı, sınır dışı değer kırpılmalı");
            Bak(Sira(o.Ogeler) == "A B İş(C D)" && o.Ogeler[0].Id == "dosya:C:\\a b.exe", "öğeler geri okunmalı");
            File.WriteAllText(f, "{bozuk"); Bak(Veri.Oku(f) != null && Directory.GetFiles(d, "*" + Program.Ad(".bozuk-", ".damaged-") + "*").Length == 1, "bozuk dosya saklanmalı, önceki kayıt açılmalı");
            // Her ayar kapatıp açınca aynı kalmalı
            var kv = new Veri(); var hs = typeof(Ayar).GetProperties().Where(q => !q.IsDefined(typeof(System.Web.Script.Serialization.ScriptIgnoreAttribute), false)).ToList(); foreach (var q in hs) { object x = q.GetValue(kv.Ayar, null); q.SetValue(kv.Ayar, x is bool ? !(bool)x : x is int ? ((int)x == 0 ? 1 : (int)x - 1) : q.Name == "Dil" ? "en" : (object)"#123456", null); }
            kv.Yaz(f); var ao = Veri.Oku(f); foreach (var q in hs) Bak(Equals(q.GetValue(kv.Ayar, null), q.GetValue(ao.Ayar, null)) && !Equals(q.GetValue(ao.Ayar, null), q.GetValue(new Ayar(), null)), "kalıcı olmayan ayar: " + q.Name);
            var sr = new byte[86 + 2 * 4 * 4]; Action<int, int> k2 = (y, v2) => BitConverter.GetBytes((short)v2).CopyTo(sr, y); k2(4, 0x4C49); k2(8, 2); k2(14, 2); k2(16, 2); k2(32, 0x4D42); k2(42, 54); k2(50, 2); k2(54, 4); k2(60, 32); sr[86] = 7; sr[86 + 16] = 9; // alttan üste: ilk satır ikinci resmin altı
            var sl = Bildirilen.SeritOku(sr); var sp = new byte[16]; Bak(sl.Count == 2, "simge şeridi adedi"); sl[1].CopyPixels(sp, 8, 0); Bak(sp[8] == 7, "şeritte ikinci simge"); sl[0].CopyPixels(sp, 8, 0); Bak(sp[8] == 9, "şeritte ilk simge"); Array.Resize(ref sr, 100); Bak(Bildirilen.SeritOku(sr).Count == 0, "eksik şerit okunmamalı");

            var l = o.Ogeler; Oge A = l[0], B = l[1], K = l[2], C = K.Ic[0], D = K.Ic[1];
            var yeni = Dizi.Birlestir(l, A, B); yeni.Ad = "Y"; Bak(Sira(l) == "Y(A B) İş(C D)", "iki uygulama klasör olmalı: " + Sira(l));
            Bak(Dizi.Birlestir(l, K, yeni) == null && Dizi.Birlestir(l, K, C) == null && Sira(l) == "Y(A B) İş(C D)", "klasör klasöre girmemeli, kendi klasörüne bırakmak bir şey yapmamalı");
            Dizi.Birlestir(l, K, B); Bak(Sira(l) == "A İş(C D B)", "tek kalan klasör dağılmalı: " + Sira(l));
            Dizi.Tasi(l, D, A); Bak(Sira(l) == "D A İş(C B)", "klasörden çıkıp öne geçmeli: " + Sira(l));
            Dizi.Tasi(l, D, null); Bak(Sira(l) == "A İş(C B) D", "sona taşınmalı: " + Sira(l));
            Dizi.Tasi(l, B, C); Bak(l.Contains(B) && Sira(l) == "A B C D", "klasör dağılsa da öğe kaybolmamalı: " + Sira(l)); { var tk = new Oge { Id = "klasor:2", Ad = "T", Ic = new System.Collections.Generic.List<Oge> { oge("X"), oge("Y") } }; var tl = new System.Collections.Generic.List<Oge> { tk }; Dizi.EnAz = 1; Dizi.Cikar(tl, tk.Ic[0]); Dizi.EnAz = 2; Bak(tl.Contains(tk) && tk.Ic.Count == 1, "Windows çubuğunda tek uygulamalı klasör kalmalı"); }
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
            Bak(Kabuk.RozetSayisi("<badge value=\"3\"/>") == 3 && Kabuk.RozetSayisi("<badge value=\"alert\"/>") == 0 && Kabuk.BasliktakiSayi("(12) Discord | #genel", "Discord") == 12 && Kabuk.BasliktakiSayi("(3) YouTube - Google Chrome", "Google Chrome") == 0, "okunmamış sayısı");
            foreach (var h in HazirTema.Hepsi) foreach (var u in new[] { h.Renk, h.Renk2 ?? h.Renk }) Bak(Karsit(Ayar.Renge(u), h.Yazi) >= 4.5, "temada yazı okunmalı: " + h.Ad);
            var ay = new Ayar(); Bak(ay.Hazir == 0, "ilk tema seçili gelmeli"); ay.Hazir = 4; Bak(ay.Gecis && ay.Hazir == 4, "tema uygulanmalı"); ay.VurguGuc = 50; Bak(ay.Hazir == -1, "elle değişince tema seçili kalmamalı");
            Program.VeriDosyasi = f; string zip = Path.Combine(d, "p.zip"), res = Path.Combine(d, "Dosya Gezgini.png"); Resim(res);
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create)) foreach (var e in new[] { "../../Hedef Adaları.png", "x/bozuk.png", "oku.txt" }) using (var y = z.CreateEntry(e).Open()) { var b = e.Contains("Hedef") ? File.ReadAllBytes(res) : new byte[] { 1, 2, 3 }; y.Write(b, 0, b.Length); }
            Bak(Simgeler.Yukle(new[] { res, zip }) == 2 && Directory.GetFiles(Simgeler.PaketKlasoru).Length == 2 && Simgeler.Benim(oge("Dosya Gezgini")) != null && Simgeler.Benim(oge("Hedef Adaları")) != null && Simgeler.Benim(oge("Spotify")) == null, "simge paketi yalnız kendi klasörüne açılmalı, adla eşleşmeli");
            var beyaz = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[] { 255, 255, 255, 255 }, 4);
            Bak(Simgeler.TekRenk(beyaz, System.Windows.Media.Colors.White) == beyaz && Simgeler.TekRenk(beyaz, System.Windows.Media.Colors.Black) != beyaz, "beyaz simge yalnız açık zeminde boyanmalı");
            var dz = new byte[4 + 7 * 540]; dz[0] = 2; Action<int, int, int, string, int> yaz = (i, maske, no, ad, bayrak) => { BitConverter.GetBytes(maske).CopyTo(dz, 4 + i * 540); BitConverter.GetBytes(no).CopyTo(dz, i * 540 + 8); Array.Clear(dz, i * 540 + 20, 520); System.Text.Encoding.Unicode.GetBytes(ad).CopyTo(dz, i * 540 + 20); BitConverter.GetBytes(bayrak).CopyTo(dz, i * 540 + 540); };
            var bl = new Bildirilen(); yaz(0, 12, 5, "Oynat", 0); yaz(1, 12, 6, "Sonraki", 1); bl.DugmeOku(dz, null); yaz(0, 8, 6, "yok", 0); yaz(1, 0, 0, "", 0); bl.DugmeOku(dz, null);
            Bak(bl.Dugmeler.Count == 2 && bl.Dugmeler[0].Ad == "Oynat" && bl.Dugmeler[1].Ad == "Sonraki" && bl.Dugmeler[1].Acik, "önizleme düğmeleri: yalnız maskedeki alan değişmeli");
            Bak(Pano.TurYazi(new Pano.Kayit { Metin = " https://a.b/c " }) == "Bağlantı" && Pano.TurYazi(new Pano.Kayit { Metin = "https://a.b ve yazı" }) == "Metin" && Pano.TurYazi(new Pano.Kayit { Dosyalar = new[] { d } }) == "Klasör" && Pano.TurYazi(new Pano.Kayit { Dosyalar = new[] { d + "\\a.pdf" } }) == "PDF", "panodaki tür");
            Bak(Pano.Uyar("Yeni Müzik Listesi", "muzik ") && Pano.Uyar("a", "") && !Pano.Uyar("a", "b"), "pano araması");
            Func<string, bool, int, bool> mz = (ad, calar, dk) => Muzik.Gorunur(new Muzik.Parca { Ad = ad, Caliyor = calar }, bug, bug.AddMinutes(dk)); Bak(mz("A", true, 60) && mz("A", false, 4) && !mz("A", false, 6) && !mz("", true, 0), "çalan parça görünmeli, çoktan duraklatılan görünmemeli");
            // Eski kayıtlar: dil ve görünüm
            Func<Action<Ayar>, bool, bool, Veri> gec = (ne, ilk, tr) => { var x = new Veri(); x.Ayar.Renk = "#0B0D0C"; x.Ayar.Saydam = 5; x.Ayar.Kose = 10; x.Ayar.BildirimRenk = "#FFFFFF"; ne(x.Ayar); x.Gec(ilk, tr); return x; };
            Bak(gec(x => { }, false, true).Ayar.Dil == "tr" && gec(x => { }, false, false).Ayar.Dil == "en" && gec(x => { }, true, true).Ayar.Dil == Soz.Ilk && gec(x => { }, true, false).Ayar.Dil == Soz.Ilk && gec(x => x.Dil = "tr", false, false).Ayar.Dil == "tr", "eski kullanıcı kendi dilinde kalmalı, yeni kullanıcı paketin dilinde açmalı");
            var g1 = gec(x => { }, false, true); Bak(g1.Ayar.Hazir == 0 && g1.Ayar.Kose == 10 && g1.Ayar.BildirimRenk == "#FF7B61" && !g1.Gec(false, true), "eski koyu görünüm bir kez açık tasarıma geçmeli"); g1.Ayar.Hazir = 1; g1.Gec(false, true); Bak(g1.Ayar.Hazir == 1, "sonradan seçilen koyu tema kalmalı");
            Bak(gec(x => x.Renk = "#2A2E35", false, true).Ayar.Renk == "#2A2E35" && gec(x => x.Saydam = 60, false, true).Ayar.Saydam == 60, "kendi seçtiği renk değişmemeli"); g1.Ayar.Dil = "tr"; g1.Ayar.Sifirla(); Bak(g1.Ayar.Dil == "tr", "varsayılana dönünce dil kalmalı");
            string ky = Path.Combine(d, "kisayol"), kl = Path.Combine(ky, "AdaBar.lnk"); Directory.CreateDirectory(ky); Uygulama.KisayolKur(g1, ky, Path.Combine(d, "yok")); Bak(File.Exists(kl) && g1.Kisayol, "ilk açılışta kısayol kurulmalı"); File.Delete(kl); Uygulama.KisayolKur(g1, ky); Bak(!File.Exists(kl), "silinen kısayol geri gelmemeli");
            foreach (var x in typeof(Ikonlar).GetFields()) System.Windows.Media.Geometry.Parse((string)x.GetValue(null));
            Uygulama.Xaml<System.Windows.ResourceDictionary>("Tema.xaml"); using (var yr = new System.Resources.ResourceReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("AdaBar.g.resources"))) Bak(yr.Cast<object>().Count() == 3, "yazı tipi programın içinde olmalı");
            foreach (var kalin in new[] { 400, 500, 600 }) { System.Windows.Media.GlyphTypeface gt; Bak(new System.Windows.Media.Typeface(Uygulama.YaziTipi, System.Windows.FontStyles.Normal, System.Windows.FontWeight.FromOpenTypeWeight(kalin), System.Windows.FontStretches.Normal).TryGetGlyphTypeface(out gt) && gt.FamilyNames.Values.Contains("Gabarito") && gt.Weight.ToOpenTypeWeight() == kalin && "çğışöüİ".All(x => gt.CharacterToGlyphMap.ContainsKey(x)), "yazı tipi yüklenmeli: " + kalin); }
            string sj = "{\"tag_name\":\"v9.1.0\",\"body\":\"Yeni **şey**.\\n\\n**English:** New thing.\",\"assets\":[{\"name\":\"" + Soz.Paket + "\",\"digest\":\"sha256:AB\",\"browser_download_url\":\"https://github.com/yapaycii/adabar/releases/download/v9.1.0/" + Soz.Paket + "\"}]}";
            var gy = Guncelleme.Oku(sj, new Version(1, 9, 9)); Bak(gy != null && gy.Notlar == (Soz.En ? "New thing." : "Yeni şey.") && gy.Ozet == "AB" && Guncelleme.Oku(sj, new Version(9, 1, 0)) == null && Guncelleme.Oku(sj, new Version(9, 10, 0)) == null, "sürüm karşılaştırma ve not");
            bool yabanci = false; try { Guncelleme.Oku(sj.Replace("github.com/yapaycii/adabar", "github.com/baska/adabar"), new Version(1, 0, 0)); } catch (InvalidDataException) { yabanci = true; } Bak(yabanci, "başka adresten indirmemeli");
            string sx = Path.Combine(d, "AdaBar.exe"); File.WriteAllText(sx, "eski"); Func<string, byte[]> paket = kaynak => { var ms = new MemoryStream(); using (var za = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create)) using (var zs = za.CreateEntry("AdaBar/AdaBar.exe").Open()) { var zb = kaynak == null ? new byte[9] : File.ReadAllBytes(kaynak); zs.Write(zb, 0, zb.Length); } return ms.ToArray(); };
            var ben = Assembly.GetExecutingAssembly().Location; int red = 0; try { Guncelleme.Degistir(paket(null), Guncelleme.Surum, sx, () => { }); } catch (InvalidDataException) { red++; } try { Guncelleme.Degistir(paket(ben), Guncelleme.Surum, sx, () => { throw new IOException(); }); } catch (IOException) { red++; }
            Bak(red == 2 && File.ReadAllText(sx) == "eski" && !File.Exists(sx + ".yeni") && !File.Exists(sx + ".eski"), "bozuk ya da açılmayan güncellemede eski program kalmalı");
            Guncelleme.Degistir(paket(ben), Guncelleme.Surum, sx, () => { }); Bak(new FileInfo(sx).Length == new FileInfo(ben).Length && File.ReadAllText(sx + ".eski") == "eski", "güncelleme dosyayı değiştirmeli");
            var p = new Pano.Kayit { Metin = "a" }; var pano = new Pano(new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("test")).Handle); pano.Ekle(p); pano.Ekle(new Pano.Kayit { Metin = "b" }); pano.Ekle(new Pano.Kayit { Metin = "a" }); Bak(pano.Liste.Count == 2 && pano.Liste[0].Metin == "a", "aynı metin başa geçmeli");
            var gz = new System.Windows.DataObject(); gz.SetData("CanIncludeInClipboardHistory", new MemoryStream(new byte[4])); Bak(Pano.Gizli(gz) && !Pano.Gizli(new System.Windows.DataObject("a")), "parola yöneticisinin kopyaladığı listeye girmemeli");
            string nd = Path.Combine(d, "notlar.json"); var nl = new Notlar(nd); nl.Yaz(new System.Collections.Generic.List<Not> { new Not { Metin = "bir\niki", Zaman = "2027-01-01T09:05" } }); nl.Yaz(new[] { new Not { Metin = "ş" } }.Concat(nl.Liste).ToList());
            nl = new Notlar(nd); Bak(nl.Liste.Count == 2 && nl.Liste[0].Metin == "ş" && nl.Liste[1].Metin == "bir\niki", "notlar geri okunmalı"); Bak(Notlar.ZamanYazi("2027-01-01T09:05", bug.AddHours(20)) == "bugün 09:05" && Notlar.ZamanYazi("2027-01-01T09:05", bug.AddDays(1)) == "dün" && Notlar.ZamanYazi(null, bug) == "", "not zamanı");
            File.WriteAllText(nd, "[bozuk"); Bak(new Notlar(nd).Liste.Count == 1 && Directory.GetFiles(d, "notlar.json" + Program.Ad(".bozuk-", ".damaged-") + "*").Length == 1, "bozuk not dosyası saklanmalı, önceki kayıt açılmalı");
            var ha = Bugun.Coz("{\"goals\":[{\"id\":\"g\",\"name\":\"Kod\"}],\"days\":{\"2027-01-01\":{\"tasks\":[{\"t\":\"A\",\"done\":true},{\"t\":\"B\",\"g\":null,\"min\":20},{\"t\":\"C\",\"g\":\"g\",\"min\":5,\"onc\":1,\"saat\":\"09:00\"}]}}}"); var bo = Bugun.Ada(ha, bug);
            Bak(bo.Satirlar.Count == 2 && bo.Satirlar[0].Ust == "C" && bo.Satirlar[0].Alt == "09:00 · Kod · 5 dk" && bo.Satirlar[1].Alt == "20 dk" && bo.Not == "Biten: 1/3", "bugünün görevleri"); Bak(Bugun.Ada(ha, bug.AddDays(1)).Not != "" && Bugun.Ada(null, bug).Satirlar.Count == 0, "hazırlanmamış gün");
            var nv = Bugun.Coz("{\"notlar\":[{\"id\":\"z\",\"d\":\"2027-01-01\",\"x\":\"onun\"}],\"goals\":[]}"); var n1 = new Not { Metin = "eski", Zaman = "2027-01-01T09:05", Ada = "a1" }; var n2 = new Not { Metin = "yeni", Zaman = "2027-01-02T09:05", Ada = "a2" }; var nb = new System.Collections.Generic.List<Not> { n2, n1 };
            Func<string> nx = () => string.Join(",", ((object[])nv["notlar"]).Cast<System.Collections.Generic.Dictionary<string, object>>().Select(z => z["d"] + " " + z["x"])); Bak(Bugun.NotEkle(nv, nb) && nx() == "2027-01-01 onun,2027-01-01 eski,2027-01-02 yeni", "notlar Hedef Adaları'na eklenmeli"); Bak(!Bugun.NotEkle(nv, nb), "not iki kez eklenmemeli");
            n1.Giden = "eski"; n1.Metin = "düzeltildi"; Bak(Bugun.NotEkle(nv, nb) && nx().Contains("2027-01-01 düzeltildi") && !nx().Contains("eski"), "değişen not orada da değişmeli"); nv["notlar"] = new object[0]; n1.Metin = "yine"; Bak(!Bugun.NotEkle(nv, new System.Collections.Generic.List<Not> { n1 }), "orada silinen not geri gelmemeli");
            nv = Bugun.Coz("{\"goals\":[{\"id\":\"g\"}]}"); var nt = new Not { Metin = "m", Ada = "a3" }; var nl3 = new System.Collections.Generic.List<Not> { nt }; Func<int> gs = () => { object q; return ((System.Collections.Generic.Dictionary<string, object>)((object[])nv["goals"])[0]).TryGetValue("notlar", out q) ? ((object[])q).Length : 0; };
            Bugun.NotEkle(nv, nl3); nt.Giden = "m"; nt.Hedef = "g"; Bak(Bugun.NotEkle(nv, nl3) && gs() == 1 && nx() == "" && !Bugun.NotEkle(nv, nl3), "seçilen adaya taşınmalı"); nt.GidenHedef = "g"; nt.Hedef = "yok"; Bak(Bugun.NotEkle(nv, nl3) && gs() == 0 && nx() != "", "silinmiş ada");
            nv.Remove("notlar"); Bak(Bugun.NotEkle(nv, new System.Collections.Generic.List<Not> { n2 }) && nx() == "2027-01-02 yeni", "hiç notu yokken");
            bo = Bugun.Para(Bugun.Coz("{\"ayar\":{\"para\":\"TRY\"},\"gruplar\":[{\"id\":\"m\",\"ad\":\"Market\",\"sinir\":1000},{\"id\":\"e\",\"ad\":\"Ev\",\"sinir\":0}],\"islemler\":[{\"g\":\"m\",\"tarih\":\"2027-01-01\",\"tutar\":2500.4},{\"g\":\"m\",\"tarih\":\"2026-12-31\",\"tutar\":900},{\"g\":\"e\",\"tarih\":\"2027-01-01\",\"tutar\":9}],\"abonelikler\":[{\"ad\":\"Uzak\",\"son\":\"2026-12-20\",\"donem\":\"ay\",\"tutar\":5},{\"ad\":\"Müzik\",\"son\":\"2026-10-02\",\"donem\":\"ay\",\"tutar\":99},{\"ad\":\"Yıllık\",\"son\":\"2026-01-01\",\"donem\":\"yil\",\"tutar\":10}]}"), bug);
            Bak(string.Join("|", bo.Satirlar.Select(x => x.Ust + ":" + x.Alt)) == "Market:bu ayki sınırını 1.500 TL aştı|Yıllık:bugün yenilenir · 10 TL|Müzik:yarın yenilenir · 99 TL" && bo.Satirlar[0].Uyar && bo.Not == "", "ödeme özeti");
            Soz.Sec("en"); foreach (var ad in new[] { "ayarlar.xaml", "evrak.xaml" }) { var kalan = Soz.Eksik(ad); Bak(kalan == "", "çevirisi eksik: " + kalan); Uygulama.Xaml<System.Windows.FrameworkElement>(ad); }
            Bak(Evrak.Goster("2027-03-05") == "5 Mar 2027" && Evrak.Anla("5 Mar 2027") == "2027-03-05" && Evrak.Anla("March 5, 2027") == "2027-03-05" && Evrak.KalanYazi(-1) == "ended yesterday", "İngilizce tarih"); Soz.Sec("tr");
            Bak(Ayar.YaziRengi(System.Windows.Media.Colors.Black).R == 255 && Ayar.YaziRengi(System.Windows.Media.Colors.White).R < 50, "yazı rengi zemine uymalı");
            return 0;
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Program.Klasor, "test-sonucu.txt"), e.ToString()); return 1; }
        finally { if (Directory.Exists(d)) Directory.Delete(d, true); }
    }
    static double Isik(System.Windows.Media.Color c) { return 0.2126 * c.ScR + 0.7152 * c.ScG + 0.0722 * c.ScB + .05; }
    static double Karsit(System.Windows.Media.Color a, System.Windows.Media.Color b) { double x = Isik(a), y = Isik(b); return Math.Max(x, y) / Math.Min(x, y); }
    static void Resim(string f) { var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(System.Windows.Media.Imaging.BitmapSource.Create(200, 200, 96, 96, System.Windows.Media.PixelFormats.Bgr32, null, new byte[160000], 800))); using (var s = File.Create(f)) e.Save(s); }
    static string Sira(System.Collections.Generic.List<Oge> l) { return string.Join(" ", l.Select(o => o.KlasorMu ? o.Ad + "(" + Sira(o.Ic) + ")" : o.Ad)); }
    static void Bak(bool dogru, string ne) { if (!dogru) throw new Exception(ne); }
}
