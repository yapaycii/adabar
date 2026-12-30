// Uygulamanın kendisi: veri, renkler, Windows görev çubuğunun gizlenmesi ve ortak parçalar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

class Uygulama
{
    public Veri V; public Ayar A { get { return V.Ayar; } }
    public List<Oge> Yuklu = new List<Oge>(); public bool ListeHazir;
    /// Son kullanılan çubuk; açılan pencereler onun yanına gelir
    public Cubuk Cubuk; public readonly List<Cubuk> Cubuklar = new List<Cubuk>(); public Dictionary<string, int> Rozet = new Dictionary<string, int>(); public Pano Pano; public KucukPencere Kucuk; public Balon Balon; public EvrakPencere Evrak;
    Application app; DispatcherTimer kayit; readonly ResourceDictionary renkler = new ResourceDictionary(); DateTime gecici; bool bekciVar;

    public static T Xaml<T>(string ad) { using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(ad))) return (T)XamlReader.Parse(Soz.Xaml(s.ReadToEnd())); }

    public int Calistir()
    {
        try { V = Veri.Oku(Program.VeriDosyasi); }
        catch (Exception e) { MessageBox.Show(Soz.C("Ayarlar okunamadı:") + "\n" + e.Message, "AdaBar"); return 1; }
        bool yeni = V == null; if (yeni) V = new Veri(); 
        if (V.Gec(yeni, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr")) try { File.Copy(Program.VeriDosyasi, Program.VeriDosyasi + ".eski-gorunum", true); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; } // eski renkler kaybolmasın
        Soz.Sec(A.Dil); Dizi.CizgiKoy(V.Ogeler);
        app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(Xaml<ResourceDictionary>("Tema.xaml")); app.Resources.MergedDictionaries.Add(Xaml<ResourceDictionary>("gorunum.xaml")); app.Resources.MergedDictionaries.Add(renkler);
        kayit = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; kayit.Tick += delegate { Yaz(); };
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // saydam pencerede ekran kartı fayda etmiyor, belleği üçe katlıyor
        Boya(); Evrak liste; Notlar notlar;
        try { liste = new Evrak(global::Evrak.Yeri(Program.BelgeKlasoru)); } catch (Exception x) { MessageBox.Show(Soz.C("Evrak listesi okunamadı:") + "\n" + x.Message, "AdaBar"); return 1; }
        try { notlar = new Notlar(Path.Combine(Path.GetDirectoryName(Program.VeriDosyasi), Program.Ad("notlar.json", "notes.json"))); } catch (Exception x) { MessageBox.Show(Soz.C("Notlar okunamadı:") + "\n" + x.Message, "AdaBar"); return 1; }
        Evrak = new EvrakPencere(this, liste, notlar); Kucuk = new KucukPencere(this); Balon = new Balon(this); Cubuk = new Cubuk(this, Kabuk.Ekranlar()[0], true); Cubuklar.Add(Cubuk);
        A.PropertyChanged += delegate { if (Soz.Sec(A.Dil)) app.Dispatcher.BeginInvoke(new Action(DilDegisti)); Boya(); CubukDenetle(); EkranBak(); Pano.Dinle(A.Pano); Kaydet(); };
        app.SessionEnding += delegate { Birak(); };
        app.DispatcherUnhandledException += delegate { Birak(); }; // görev çubuğu geri gelsin, sonra Windows hatayı göstersin
        Cubuk.Show(); CubukDenetle(); EkranBak(); if (!Program.AyriVeri) KisayolKur(V, Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); Kaydet();
        var d = app.Dispatcher; Pano = new Pano(Cubuk.H); Pano.Dinle(A.Pano);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate { d.BeginInvoke(new Action(EkranBak)); };
        Kabuk.TusDinle((t, ek) => d.BeginInvoke(new Action(() => { if (t == 'T') Cubuk.Klavye(); else Cubuk.Sirala(t - '0', ek); })));
        Program.Dinle(() => d.BeginInvoke(new Action(() => Kucuk.Ayarlar())));
        Kabuk.Taninmadi = YeniUygulama; Listele(() => { if (yeni && V.Ogeler.Count == 1) IlkOgeler(); });
        Action not = () => Bugun.NotGonder(this, notlar); notlar.Yazildi = not; var notSaat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) }; notSaat.Tick += delegate { not(); }; notSaat.Start(); // Hedef Adaları sonradan açılırsa bekleyen notlar gider
        Action guncel = () => { if (Yeni == null && (DateTime.UtcNow - guncelBakis).TotalHours >= 24) { guncelBakis = DateTime.UtcNow; GuncelBak(); } }; var gs = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; gs.Tick += delegate { guncel(); }; gs.Start();
        app.Run();
        return 0;
    }

    readonly HashSet<string> soruldu = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    /// Listeyi yeniler; kimlik başına bir kez, çünkü bazı kimlikler listede hiç olmaz. Tarayıcı pencereyi kayıttan önce açabildiği için biraz sonra bir daha bakar
    async void YeniUygulama(string kimlik)
    {
        if (!ListeHazir || !soruldu.Add(kimlik)) return; Listele(() => { });
        await System.Threading.Tasks.Task.Delay(10000); if (!Yuklu.Any(x => string.Equals(x.Id, kimlik, StringComparison.OrdinalIgnoreCase))) Listele(() => { });
    }
    public void Listele(Action bitince)
    {
        var d = app.Dispatcher;
        var t = new Thread(() =>
        {
            List<Oge> l; try { l = Kabuk.Uygulamalar(); } catch (Exception) { l = Yuklu; } // eski liste kalır
            d.BeginInvoke(new Action(() =>
            {
                Yuklu = l; ListeHazir = true; Kabuk.SimgeTazele();
                foreach (var o in V.Ogeler.SelectMany(x => x.KlasorMu ? x.Ic : new List<Oge> { x })) { var y = l.FirstOrDefault(o.Ayni); if (y != null && y.Exe != o.Exe) { o.Exe = y.Exe; Kaydet(); } }
                bitince(); foreach (var c in Cubuklar) c.ListeDegisti();
            }));
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }

    // İlk açılış boş gelmesin: görev çubuğunda zaten sabitli olanlar
    void IlkOgeler()
    {
        string y = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        if (Directory.Exists(y))
            foreach (var f in Directory.GetFiles(y, "*.lnk"))
            {
                string ad = Path.GetFileNameWithoutExtension(f);
                var u = Yuklu.FirstOrDefault(x => ad == "File Explorer" ? x.Id == "Microsoft.Windows.Explorer" : string.Equals(x.Ad, ad, StringComparison.CurrentCultureIgnoreCase));
                if (u != null) Dizi.Ekle(V.Ogeler, u);
            }
        Degisti();
    }

    public void Degisti() { Yenile(); Kaydet(); }
    public void Yenile() { foreach (var c in Cubuklar) c.Yenile(); Kucuk.Izle(); }
    /// Takılan ekrana çubuk koyar, çıkarılanınkini kaldırır
    public void EkranBak()
    {
        var l = Kabuk.Ekranlar(); if (!A.Ekranlar || A.WinCubuk) l.RemoveRange(1, l.Count - 1); Cubuklar[0].Ekran = l[0];
        if (!Cubuklar.Skip(1).Select(c => c.Ekran).SequenceEqual(l.Skip(1)))
        {
            Balon.Kapan(); Kucuk.Hide(); Cubuk = Cubuklar[0]; foreach (var c in Cubuklar.Skip(1)) c.Yok(); Cubuklar.RemoveRange(1, Cubuklar.Count - 1);
            foreach (var e in l.Skip(1)) { var c = new Cubuk(this, e, false); Cubuklar.Add(c); c.Show(); } if (!A.Ekranlar || A.WinCubuk) Kabuk.IkincilerGeri();
        }
        Yenile();
    }
    bool evrakEski;
    void DilDegisti() { evrakEski = true; HerSaniye(); foreach (var c in Cubuklar) c.Language = XmlLanguage.GetLanguage(Soz.Kultur.Name); Yenile(); if (Kucuk.IsVisible) Kucuk.Ayarlar(Kucuk.Sekme); }
    public void HerSaniye()
    {
        CubukDenetle(true); if (evrakEski && Evrak.Bosta) { evrakEski = false; Evrak.Bitti = true; Evrak.Close(); Evrak = new EvrakPencere(this, Evrak.E, Evrak.N); } // okuma sürüyorsa yeni dile sonra geçer
        if (A.Cekmece && ListeHazir) Evrak.HaberBak(); Rozet = Kabuk.Rozetler() ?? Rozet; if (GorulenBildirim < 0) GorulenBildirim = Kabuk.YeniBildirim;
    }

    /// Bildirimler en son açıldığında gelmiş olan son bildirim; sonradan gelen varsa saatin yanında nokta çıkar
    public long GorulenBildirim = -1;

    // ---- masaüstü ----
    IntPtr masadanOnce;
    /// Masaüstünü gösterir; yeniden çağrılınca pencereler geri gelir ve en son kullandığın öne geçer (Windows bunu her zaman tutturamıyor)
    public void Masaustu()
    {
        var f = Kabuk.Onde(); if (!Kabuk.Masaustu(f)) { masadanOnce = f; Kabuk.WinTusu(0x44); return; }
        var h = masadanOnce; Kabuk.WinTusu(0x44); if (h == IntPtr.Zero) return; int n = 0, tamam = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        t.Tick += delegate { var o = Kabuk.Onde(); if (++n > 20 || tamam > 4) t.Stop(); else if (o == h) tamam++; else if (n > 2 && !Kabuk.Masaustu(o)) { tamam = 0; Kabuk.Gec(h); } }; t.Start();
    }

    void Kaydet() { kayit.Stop(); kayit.Start(); }
    void Yaz()
    {
        kayit.Stop();
        try { V.Yaz(Program.VeriDosyasi); }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; MessageBox.Show(Soz.C("Kaydedilemedi:") + "\n" + e.Message, "AdaBar"); }
    }
    void Birak() { Kabuk.PanelGeri(); Kabuk.BantGeri(); Kabuk.TusAcik = false; foreach (var c in Cubuklar) c.YerBirak(); if (V.OncekiCubuk >= 0) { Kabuk.CubukGeriAl(V.OncekiCubuk); V.OncekiCubuk = -1; } Yaz(); }
    public void Kapat() { Birak(); app.Shutdown(); }

    // ---- Windows görev çubuğu ----
    /// Sık çağrılır: Windows çubuğu kendiliğinden geri getirirse yeniden gizler
    public void CubukDenetle(bool derin = false)
    {
        Kabuk.TusAcik = A.Gizler; if (!A.Gizler) { if (V.OncekiCubuk >= 0) { Kabuk.BantGeri(); Kabuk.CubukGeriAl(V.OncekiCubuk); V.OncekiCubuk = -1; Kaydet(); } return; }
        if (V.OncekiCubuk < 0) { V.OncekiCubuk = Kabuk.CubukDurumu(); Yaz(); } // önce diske: elektrik gitse de eski hali bilinsin
        if (!bekciVar)
        {
            bekciVar = true;
            Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--bekci " + Process.GetCurrentProcess().Id + " " + V.OncekiCubuk) { UseShellExecute = false });
        }
        if (derin) Kabuk.BantAl(Cubuklar[0].H); // bekçi çalıştıktan sonra: çökmede geri koyan o
        if (DateTime.UtcNow > gecici && (Kabuk.CubukGorunur(A.Ekranlar) || (derin && Kabuk.CubukYerTutar))) Kabuk.CubukGizle(A.Ekranlar);
    }
    /// Gizli simgeler Windows'un kendi çubuğuna bağlı; o saydamken açtırılır, ekranda yalnız simgeler görünür
    public void GizliSimgeler()
    {
        if (Kabuk.TasmaAcik) { Kabuk.TasmaKapat(); return; }
        gecici = DateTime.UtcNow.AddSeconds(1.5); Kabuk.TasmaSakla(); Kabuk.CubukGoster(); Kabuk.WinTusu(0x42); // Win+B: gizli simgeler düğmesine odaklanır
        bool basildi = false; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(12) };
        t.Tick += delegate { if (!basildi) basildi = Kabuk.TasmaAc(); bool sure = DateTime.UtcNow > gecici; if (sure) Kabuk.TasmaGoster(); else if (!Kabuk.TasmaAcik) Kabuk.TasmaSakla(); if (Kabuk.TasmaAcik || sure) { t.Stop(); gecici = DateTime.MinValue; } }; t.Start();
    }

    /// Geçiş varsa iki rengin ortası; yazı rengi buna göre seçilir
    public Color Zemin { get { return A.Gecis ? Ayar.Orta(Ayar.Renge(A.Renk), Ayar.Renge(A.Renk2)) : Ayar.Renge(A.Renk); } }
    Brush ZeminBoya(byte opak) { return Ayar.Boya(Ayar.Renge(A.Renk), Ayar.Renge(A.Gecis ? A.Renk2 : A.Renk), opak); }
    void Boya()
    {
        Color z = Zemin, y = Ayar.YaziRengi(z); Dizi.EnAz = A.WinCubuk ? 1 : 2; Simgeler.Tema = A.Tema; Simgeler.Yazi = y; Simgeler.Boy = A.Simge; Bildirim.Color = Ayar.Renge(A.BildirimRenk);
        renkler["Zemin"] = new SolidColorBrush(z); renkler["Panel"] = ZeminBoya(255); renkler["Yazi"] = new SolidColorBrush(y);
        bool acik = y != Colors.White; Action<string, int> ton = (ad, a) => renkler[ad] = new SolidColorBrush(Color.FromArgb((byte)a, y.R, y.G, y.B)); // yazı renginin tonları: ortak renkler açık zeminde, okunaklı karşılıkları koyu temada
        ton("Ust", acik ? 20 : 34); ton("Secili", acik ? 46 : 64); ton("Cizgi", acik ? 30 : 34); ton("Kenar", 64); ton("Kontrol", 128); renkler["Kart"] = acik ? app.Resources["YKart"] : new SolidColorBrush(Color.FromArgb(56, 255, 255, 255)); renkler["HataYazi"] = app.Resources[acik ? "YHata" : "YMercan"];
        var v = VurguRengi; renkler["Vurgu"] = new SolidColorBrush(Color.FromArgb((byte)(A.VurguGuc * 2.55), v.R, v.G, v.B)); renkler["VurguUst"] = new SolidColorBrush(Color.FromArgb((byte)(A.VurguGuc * 1.5), v.R, v.G, v.B)); // üstüne gelinen, öndekinden daha soluk
    }
    public Color VurguRengi { get { return A.Vurgu == "" ? Ayar.YaziRengi(Zemin) : Ayar.Renge(A.Vurgu); } }
    public Brush SaydamZemin() { return ZeminBoya((byte)(255 * (100 - A.Saydam) / 100)); }
    /// Zemin saydamken yazı her duvar kağıdında okunsun
    public Effect Golge() { return A.Saydam < 30 ? null : new DropShadowEffect { BlurRadius = 5, ShadowDepth = 0, Opacity = .9, Color = Zemin }; }

    // ---- ortak parçalar ----
    public static readonly SolidColorBrush Bildirim = new SolidColorBrush(); // rengi ayardan
    /// Durumun küçük noktası (ortak kılavuz, "Durum renkleri"). Renk yalnız kalmasın diye adı da var
    public static FrameworkElement Nokta(string renk, string ad)
    {
        var n = new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, StrokeThickness = 1, VerticalAlignment = VerticalAlignment.Center, ToolTip = ad == "" ? null : ad }; n.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, renk); n.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Kenar"); AutomationProperties.SetName(n, ad); return n;
    }
    /// Gabarito, programın içinde (yazi.resources)
    public static readonly FontFamily YaziTipi = new FontFamily(new Uri(System.IO.Packaging.PackUriHelper.UriSchemePack + "://application:,,,/"), "./font/#Gabarito, Segoe UI Variable Text, Segoe UI");
    public static readonly FontFamily GlifYazi = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    static Image Goruntu(ImageSource s, double b) { var i = new Image { Source = s, Width = b, Height = b }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
    public static FrameworkElement Resim(Oge u, double b)
    {
        var s = Simgeler.Al(u); if (s != null) return Goruntu(s, b);
        if (u.KlasorMu)
        {
            var g = new UniformGrid { Rows = 2, Columns = 2 };
            foreach (var x in u.Ic.Take(4)) { var r = Resim(x, b * .38); r.Margin = new Thickness(b * .02); g.Children.Add(r); }
            var c = new Border { Width = b, Height = b, CornerRadius = new CornerRadius(b * .26), Padding = new Thickness(b * .08), Child = g }; c.SetResourceReference(Border.BackgroundProperty, "Secili"); return c;
        }
        var t = new TextBlock { Text = u.Ad.Substring(0, Math.Min(1, u.Ad.Length)).ToUpper(), FontSize = b * .5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var k = new Border { Width = b, Height = b, CornerRadius = new CornerRadius(b * .24), Child = t }; k.SetResourceReference(Border.BackgroundProperty, "Secili"); return k;
    }
    public static Button Dugme(object ic, string ad, Action is_)
    {
        var b = new Button { Content = ic, ToolTip = ad }; AutomationProperties.SetName(b, ad); if (is_ != null) b.Click += delegate { is_(); }; return b;
    }
    /// Yalnız ikon: 32 piksellik düğme
    public static Button Glif(string cizim, string ad, Action is_, double boy = 16) { var b = Dugme(MenuSimge.Ciz(cizim, boy), ad, is_); b.SetResourceReference(FrameworkElement.StyleProperty, "Glif"); return b; }

    /// Başlat menüsü ve masaüstü kısayolu bir kez kurulur; kullanıcı silerse geri gelmez
    public static void KisayolKur(Veri v, params string[] yerler)
    {
        if (v.Kisayol) return; v.Kisayol = true;
        foreach (var y in yerler) { string l = Path.Combine(y, "AdaBar.lnk"); try { if (!File.Exists(l)) Kabuk.Kisayol(l, Assembly.GetExecutingAssembly().Location, "", null, "Yapayci.AdaBar"); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is System.Runtime.InteropServices.COMException)) throw; } } // kısayolsuz da çalışır
    }
    /// Bulunan yeni sürüm. Günde bir bakılır; olmazsa ses çıkarmaz, Ayarlar'daki düğme nedenini söyler
    public Guncelleme.Yeni Yeni; DateTime guncelBakis;
    async void GuncelBak() { try { Yeni = await System.Threading.Tasks.Task.Run(() => Guncelleme.Bak()); } catch (Exception) { return; } if (Yeni != null) Yenile(); }

    static string AcilisLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "AdaBar.lnk"); } }
    public bool Acilis
    {
        get { return File.Exists(AcilisLnk); }
        set { if (value) Kabuk.Kisayol(AcilisLnk, Assembly.GetExecutingAssembly().Location, "", null, "Yapayci.AdaBar"); else File.Delete(AcilisLnk); }
    }
}

/// Saydam, çerçevesiz, Alt+Tab'da görünmeyen pencere
class SadePencere : Window
{
    protected readonly Uygulama U; public IntPtr H; public bool Bitti; // gerçekten kapanacak
    public SadePencere(Uygulama u)
    {
        U = u; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; Topmost = true; FontFamily = Uygulama.YaziTipi; FontSize = 14; Title = "AdaBar"; UseLayoutRounding = true;
        SetResourceReference(ForegroundProperty, "Yazi"); Language = XmlLanguage.GetLanguage(Soz.Kultur.Name); PreviewMouseDown += delegate { Kabuk.BizeTiklandi = true; };
        SourceInitialized += delegate { H = new WindowInteropHelper(this).Handle; Kabuk.SetWindowLong(H, -20, Kabuk.GetWindowLong(H, -20) | 0x80 | EkStil); Kabuk.DwmAyar(H, 12, 1); }; // 12: Windows masaüstüne göz attırırken çubuk kaybolmasın
    }
    protected virtual int EkStil { get { return 0; } }
    public void OneGetir() { Activate(); Kabuk.SetForegroundWindow(H); }
    /// Çubuğun ekranın içine bakan yanına, verilen noktanın hizasına yerleşir
    protected void Yanas(double orta, Cubuk cubuk = null)
    {
        cubuk = cubuk ?? U.Cubuk; var c = cubuk.Yeri; var e = cubuk.E;
        Left = Math.Max(e.Left + 8, Math.Min(e.Right - ActualWidth - 8, orta - ActualWidth / 2));
        Top = Math.Max(e.Top + 8, Math.Min(e.Bottom - ActualHeight - 8, U.A.Ustte ? c.Bottom + 8 : c.Top - 8 - ActualHeight));
    }
}

/// Çubuktan açılan küçük pencere: klasör, pencere listesi, sağ tık menüsü
class Balon : SadePencere
{
    public string Anahtar; string kapanan; DateTime kapandi; double orta; public bool Tut;
    /// Çubuğa basınca kapanan menü; aynı tıklama onu yeniden açmasın
    string tikKapatti; public void TikKapat() { Kapan(); tikKapatti = Demin(kapanan, 300) ? kapanan : null; } public void TikBitti() { tikKapatti = null; } public bool TikKapatti(string a) { return tikKapatti == a; }
    readonly Border dis = new Border { BorderThickness = new Thickness(1) };
    public Balon(Uygulama u) : base(u)
    {
        SizeToContent = SizeToContent.WidthAndHeight; Content = dis; dis.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        Deactivated += delegate { if (!Tut) Kapan(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Kapan(); };
        SizeChanged += delegate { if (IsVisible) Yanas(orta); }; Closing += (s, e) => { e.Cancel = true; Kapan(); };
    }
    public void Kapan() { if (!IsVisible) return; Hide(); kapanan = Anahtar; kapandi = DateTime.UtcNow; }
    /// Aynı simgeye ikinci tıklama kapatsın: pencereyi zaten o tıklama kapattı
    public bool Demin(string a, int ms = 400) { return !IsVisible && kapanan == a && (DateTime.UtcNow - kapandi).TotalMilliseconds < ms; }
    public void Goster(string anahtar, double x, FrameworkElement ic)
    {
        if (ic is Menu && TikKapatti(anahtar)) return;
        Anahtar = anahtar; orta = x; Tut = false; ic.Effect = U.Golge(); dis.Child = ic is Menu ? new ScrollViewer { Content = ic, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.PrimaryScreenHeight * .8, Focusable = false } : ic; dis.Background = U.SaydamZemin(); dis.CornerRadius = new CornerRadius(Math.Min(U.A.Kose, 18));
        Show(); UpdateLayout(); Yanas(x); OneGetir();
    }

    public class Menu : StackPanel
    {
        readonly Balon b; public Menu(Balon b) { this.b = b; Margin = new Thickness(6); MinWidth = 208; }
        public void Ekle(string cizim, string ad, Action is_) { Ekle(MenuSimge.Ciz(cizim), ad, is_); }
        /// Solda simge, sağda ne yapacağı; simgeler alt alta aynı hizada
        public void Ekle(FrameworkElement simge, string ad, Action is_) { simge.Width = 18; Satir(DosyaSimge.Satir(simge, new TextBlock { Text = ad, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis }), ad, is_, true); }
        public Button Satir(object ic, string ad, Action is_, bool genis = false)
        {
            var d = new Button { Content = ic, MinHeight = 36, HorizontalContentAlignment = genis ? HorizontalAlignment.Stretch : HorizontalAlignment.Left }; AutomationProperties.SetName(d, ad); if (genis) Children.Add(d);
            d.Click += delegate { b.Kapan(); is_(); }; return d;
        }
        public void Baslik(string s) { Children.Add(new TextBlock { Text = s, FontSize = 13, Opacity = .75, Margin = new Thickness(10, 6, 10, 2) }); }
        public void Cizgi() { var c = new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4) }; c.SetResourceReference(Border.BackgroundProperty, "Cizgi"); Children.Add(c); }
    }
}

/// Ayarlar ve uygulama ekleme
class KucukPencere : SadePencere
{
    readonly StackPanel ic = new StackPanel { Margin = new Thickness(14, 10, 14, 14) }; readonly Border dis = new Border { CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1) };
    ListBox liste; TextBox ara; bool secim, tut, izle; double orta; Oge klasor;
    public class Satir { public Oge U; public bool Var; public string Ad { get { return U.Ad; } } public ImageSource Simge { get { return Kabuk.Simge(U.Id); } } public Geometry Isaret { get { return Var ? Geometry.Parse(Ikonlar.Tamam) : null; } } }

    public KucukPencere(Uygulama u) : base(u)
    {
        Width = 340; SizeToContent = SizeToContent.Height; dis.Child = ic; dis.SetResourceReference(Border.BackgroundProperty, "Panel"); dis.SetResourceReference(Border.BorderBrushProperty, "Kenar"); Content = dis;
        SizeChanged += delegate { Yerles(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Hide(); };
        Closing += (s, e) => { e.Cancel = true; Hide(); }; Deactivated += delegate { if (!tut) Hide(); };
        PreviewMouseLeftButtonUp += delegate { if (izle) { izle = false; Dispatcher.BeginInvoke(new Action(Yerles), DispatcherPriority.Background); } };
    }
    void Yerles() { if (IsVisible) Yanas(orta); }
    /// Çubuk taşınınca yanına gider ama yana kaymaz ve düğme basılıyken bekler: pencere farenin altından kaçarsa basılan seçenek değil, yanındaki seçiliyordu
    public void Izle() { if (Mouse.LeftButton == MouseButtonState.Pressed) izle = true; else Yerles(); }
    void Baslik(string s)
    {
        ic.Children.Clear();
        var d = new DockPanel { Margin = new Thickness(0, 0, -6, 4) }; var x = Uygulama.Glif(Ikonlar.Kapat, Soz.C("Kapat"), Hide); DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
        d.Children.Add(new TextBlock { Text = s, FontWeight = FontWeights.Medium, FontSize = 17, VerticalAlignment = VerticalAlignment.Center }); ic.Children.Add(d);
    }
    void Goster() { var y = U.Cubuk.Yeri; orta = y.Left + y.Width / 2; Show(); Yerles(); OneGetir(); }

    TabControl sekmeler; public int Sekme { get { return sekmeler == null ? 0 : sekmeler.SelectedIndex; } }
    public void Ayarlar(int sekme = 0)
    {
        secim = false; Baslik(Soz.C("Ayarlar")); var t = sekmeler = Uygulama.Xaml<TabControl>("ayarlar.xaml");
        Func<string, FrameworkElement> bul = ad => (FrameworkElement)t.FindName(ad); ((ListBox)bul("Temalar")).ItemsSource = HazirTema.Hepsi; t.DataContext = U.A; t.SelectedIndex = sekme;
        var gs = new DockPanel(); var gd = new Button { Content = Soz.C("Güncelleme denetle") }; DockPanel.SetDock(gd, Dock.Right); gs.Children.Add(gd); gs.Children.Add(new TextBlock { Text = "AdaBar " + Guncelleme.Surum, VerticalAlignment = VerticalAlignment.Center });
        var gy = new TextBlock { Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 6, 0, 0) }; AutomationProperties.SetLiveSetting(gy, AutomationLiveSetting.Polite); GuncelBagla(gy, gd);
        ic.Children.Add(gs); ic.Children.Add(gy); t.Margin = new Thickness(0, 10, 0, 0); ic.Children.Add(t);
        if (Kabuk.Ekranlar().Count < 2) bul("Ekranlar").Visibility = Visibility.Collapsed;
        Action<string, Func<Color>, Action<string>> renkSec = (dugme, simdi, koy) => ((Button)bul(dugme)).Click += delegate
        {
            var z = simdi(); tut = true; using (var r = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(z.R, z.G, z.B) })
                if (r.ShowDialog(new Sahip { Handle = H }) == System.Windows.Forms.DialogResult.OK) koy(string.Format("#{0:X2}{1:X2}{2:X2}", r.Color.R, r.Color.G, r.Color.B));
            tut = false; Activate();
        };
        renkSec("ZeminRenk", () => Ayar.Renge(U.A.Renk), s => U.A.Renk = s); renkSec("GecisRenk", () => Ayar.Renge(U.A.Renk2), s => U.A.Renk2 = s);
        renkSec("VurguRenk", () => U.VurguRengi, s => U.A.Vurgu = s); renkSec("BildirimRenk", () => Ayar.Renge(U.A.BildirimRenk), s => U.A.BildirimRenk = s); renkSec("CentikRenk", () => U.A.CentikRenk == "" ? Ayar.YaziRengi(U.Zemin) : Ayar.Renge(U.A.CentikRenk), s => U.A.CentikRenk = s);
        Action vurgu = () => ((Button)bul("VurguRenk")).Background = new SolidColorBrush(U.VurguRengi); System.ComponentModel.PropertyChangedEventHandler degisti = delegate { vurgu(); }; vurgu(); U.A.PropertyChanged += degisti; t.Unloaded += delegate { U.A.PropertyChanged -= degisti; };
        PaketBagla((TextBlock)bul("PaketDurum"), (Button)bul("PaketYukle"), (Button)bul("PaketSil"));
        var ac = (CheckBox)bul("Acilis"); ac.IsChecked = U.Acilis;
        ac.Click += delegate { try { U.Acilis = ac.IsChecked == true; } catch (Exception e) { MessageBox.Show(Soz.C("Olmadı:") + "\n" + e.Message, "AdaBar"); } ac.IsChecked = U.Acilis; };
        var sifirla = (Button)bul("Sifirla"); object eskiAd = sifirla.Content; bool emin = false; sifirla.LostFocus += delegate { emin = false; sifirla.Content = eskiAd; };
        sifirla.Click += delegate { if (emin) U.A.Sifirla(); emin = !emin; sifirla.Content = emin ? Soz.C("Evet, hepsini sıfırla") : eskiAd; }; // ilk basış yalnız sorar
        var cikis = (Button)bul("Cikis"); var cs = new StackPanel { Orientation = Orientation.Horizontal }; var ci = MenuSimge.Ciz(Ikonlar.Cik, 15); ci.Margin = new Thickness(0, 0, 7, 0); cs.Children.Add(ci); cs.Children.Add(new TextBlock { Text = (string)cikis.Content }); AutomationProperties.SetName(cikis, (string)cikis.Content); cikis.Content = cs;
        cikis.Click += delegate { U.Kapat(); };
        Goster(); t.Focus();
    }
    void GuncelBagla(TextBlock durum, Button dugme)
    {
        Guncelleme.Yeni yeni = null; Action<string> yaz = s => { durum.Text = s; durum.Visibility = Visibility.Visible; };
        Action<Guncelleme.Yeni> bulundu = y => { yeni = y; if (y == null) return; dugme.Content = Soz.C("Güncellemeyi kur"); dugme.SetResourceReference(StyleProperty, "Yesil"); yaz(string.Format(Soz.C("{0} sürümü çıktı."), y.Surum) + "\n" + y.Notlar); };
        dugme.SetResourceReference(StyleProperty, "Dug"); bulundu(U.Yeni);
        dugme.Click += async delegate
        {
            dugme.IsEnabled = false;
            try
            {
                if (yeni != null) { yaz(Soz.C("İndiriliyor… Bitince çubuk birkaç saniye kapanıp yeni sürümle açılır, ayarların kalır.")); await System.Threading.Tasks.Task.Run(() => Guncelleme.Kur(yeni)); U.Kapat(); return; }
                yaz(Soz.C("Bakılıyor…")); bulundu(await System.Threading.Tasks.Task.Run(() => Guncelleme.Bak()));
                if (yeni == null) yaz(Soz.C("Güncel, yeni sürüm yok.")); else { U.Yeni = yeni; U.Yenile(); }
            }
            catch (Exception e) { yaz(yeni == null ? Guncelleme.Yogun(e) ? Soz.C("GitHub şu an yeni sürüm bilgisi vermiyor. Bir saat sonra yeniden dene.") : Soz.C("Güncelleme bilgisi alınamadı. İnternet bağlantını kontrol et.") : Soz.C("Güncelleme kurulamadı, eski sürüm yerinde duruyor. ") + e.Message); } // ağ, disk ya da bozuk yanıt; program çalışmaya devam eder
            dugme.IsEnabled = true;
        };
    }
    void PaketBagla(TextBlock durum, Button yukle, Button sil)
    {
        Action<string> yaz = s =>
        {
            int n = Simgeler.PaketSayisi, u = U.V.Ogeler.SelectMany(o => o.KlasorMu ? o.Ic : new List<Oge> { o }).Count(o => !o.CizgiMi && Simgeler.Benim(o) != null); sil.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
            durum.Text = s ?? (n == 0 ? Soz.C("Resimleri tek tek ya da zip olarak seç. Dosya adı uygulamanın adı olsun: Spotify.png") : string.Format(Soz.C("{0} simge yüklü, çubuğundaki {1} uygulamayla eşleşti. Eşleşmeyenler kendi simgesiyle görünür."), n, u));
        };
        yaz(null);
        yukle.Click += async delegate
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = Soz.C("Simge seç"), Multiselect = true, Filter = "PNG, ICO, JPG, ZIP|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.zip" }; tut = true; bool? t = d.ShowDialog(this); tut = false; Activate(); if (t != true) return;
            yukle.IsEnabled = false; yaz(Soz.C("Yükleniyor…")); string hata = null; int n = 0;
            try { n = await System.Threading.Tasks.Task.Run(() => Simgeler.Yukle(d.FileNames)); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)) throw; hata = Soz.C("Yüklenemedi: ") + e.Message; }
            yukle.IsEnabled = true; Simgeler.PaketTazele(); if (n > 0) U.A.Tema = 4; else U.Yenile(); yaz(hata ?? (n == 0 ? Soz.C("Seçtiklerinde resim bulamadım.") : null));
        };
        sil.Click += delegate { if (!Kabuk.CopeAt(Simgeler.PaketKlasoru, H)) { yaz(Soz.C("Kaldırılamadı. Klasör başka bir programda açık olabilir.")); return; } Simgeler.PaketTazele(); if (U.A.Tema == 4) U.A.Tema = 0; yaz(null); };
    }
    class Sahip : System.Windows.Forms.IWin32Window { public IntPtr Handle { get; set; } }

    /// k: uygulamalar çubuğa değil bu klasöre eklenir; yeni klasör ilk uygulamayla çubuğa girer
    public void Sec(Oge k = null)
    {
        klasor = k; secim = true; Baslik(k == null ? Soz.C("Çubuğa ekle") : Soz.C("Klasöre ekle"));
        ara = new TextBox { Margin = new Thickness(0, 0, 0, 8) }; AutomationProperties.SetName(ara, Soz.C("Uygulama ara")); ara.TextChanged += delegate { Tazele(); }; ic.Children.Add(ara);
        liste = new ListBox { Height = 252 }; liste.SetResourceReference(StyleProperty, "Liste"); ic.Children.Add(liste);
        liste.PreviewMouseLeftButtonUp += (s, e) => { var c = ItemsControl.ContainerFromElement(liste, (DependencyObject)e.OriginalSource) as ListBoxItem; if (c != null) Isaretle((Satir)c.DataContext); };
        liste.KeyDown += (s, e) => { if ((e.Key == Key.Enter || e.Key == Key.Space) && liste.SelectedItem != null) { Isaretle((Satir)liste.SelectedItem); e.Handled = true; } };
        Tazele(); U.Listele(() => { if (IsVisible && secim) Tazele(); }); Goster(); ara.Focus();
    }
    void Tazele()
    {
        var tr = Soz.Kultur.CompareInfo; string q = ara.Text.Trim();
        // Aksan ve büyük küçük harf fark etmesin: "muzik" "Müzik"i bulur
        liste.ItemsSource = U.Yuklu.Where(u => tr.IndexOf(u.Ad, q, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0).Select(u => new Satir { U = u, Var = Icinde(u) != null }).ToList();
    }
    Oge Icinde(Oge u) { return klasor == null ? U.Cubuk.Bul(u) : klasor.Ic.FirstOrDefault(x => Cubuk.Eslesir(x, u)); }
    void Isaretle(Satir s)
    {
        var l = U.V.Ogeler; var o = Icinde(s.U);
        if (klasor == null) { if (o != null) Dizi.Cikar(l, o); else Dizi.Ekle(l, s.U); }
        else if (o != null) { klasor.Ic.Remove(o); if (klasor.Ic.Count == 0) l.Remove(klasor); }
        else { var v = U.Cubuk.Bul(s.U); if (v != null) Dizi.Cikar(l, v); klasor.Ic.Add(v ?? s.U); if (!l.Contains(klasor)) Dizi.Ekle(l, klasor); }
        s.Var = o == null; liste.Items.Refresh(); U.Degisti();
    }
}
