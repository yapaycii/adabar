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
    public Cubuk Cubuk; public KucukPencere Kucuk; public Balon Balon; public EvrakPencere Evrak;
    Application app; DispatcherTimer kayit; readonly ResourceDictionary renkler = new ResourceDictionary(); DateTime gecici; bool bekciVar;

    public static T Xaml<T>(string ad) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad)) return (T)XamlReader.Load(s); }

    public int Calistir()
    {
        try { V = Veri.Oku(Program.VeriDosyasi); }
        catch (Exception e) { MessageBox.Show("Ayarlar okunamadı:\n" + e.Message, "Görev Adası"); return 1; }
        bool yeni = V == null; if (yeni) V = new Veri(); Dizi.CizgiKoy(V.Ogeler);
        app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(Xaml<ResourceDictionary>("gorunum.xaml")); app.Resources.MergedDictionaries.Add(renkler);
        kayit = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; kayit.Tick += delegate { Yaz(); };
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // saydam pencerede ekran kartı fayda etmiyor, belleği üçe katlıyor
        Boya(); Evrak liste;
        try { liste = new Evrak(Program.EvrakKlasoru); } catch (Exception x) { MessageBox.Show("Evrak listesi okunamadı:\n" + x.Message, "Görev Adası"); return 1; }
        Evrak = new EvrakPencere(this, liste); Kucuk = new KucukPencere(this); Balon = new Balon(this); Cubuk = new Cubuk(this);
        A.PropertyChanged += delegate { Boya(); CubukDenetle(); Cubuk.Yenile(); Kaydet(); };
        app.SessionEnding += delegate { Birak(); };
        app.DispatcherUnhandledException += delegate { Birak(); }; // görev çubuğu geri gelsin, sonra Windows hatayı göstersin
        Cubuk.Show(); CubukDenetle();
        var d = app.Dispatcher;
        Program.Dinle(() => d.BeginInvoke(new Action(() => Kucuk.Ayarlar())));
        Listele(() => { if (yeni && V.Ogeler.Count == 1) IlkOgeler(); });
        app.Run();
        return 0;
    }

    public void Listele(Action bitince)
    {
        var d = app.Dispatcher;
        var t = new Thread(() =>
        {
            List<Oge> l; try { l = Kabuk.Uygulamalar(); } catch (Exception) { l = Yuklu; } // eski liste kalır
            d.BeginInvoke(new Action(() =>
            {
                Yuklu = l; ListeHazir = true;
                foreach (var o in V.Ogeler.SelectMany(x => x.KlasorMu ? x.Ic : new List<Oge> { x })) { var y = l.FirstOrDefault(o.Ayni); if (y != null && y.Exe != o.Exe) { o.Exe = y.Exe; Kaydet(); } }
                bitince(); Cubuk.ListeDegisti();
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

    public void Degisti() { Cubuk.Yenile(); Kaydet(); }
    void Kaydet() { kayit.Stop(); kayit.Start(); }
    void Yaz()
    {
        kayit.Stop();
        try { V.Yaz(Program.VeriDosyasi); }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; MessageBox.Show("Kaydedilemedi:\n" + e.Message, "Görev Adası"); }
    }
    void Birak() { Kabuk.PanelGeri(); Cubuk.YerBirak(); if (V.OncekiCubuk >= 0) { Kabuk.CubukGeriAl(V.OncekiCubuk); V.OncekiCubuk = -1; } Yaz(); }
    public void Kapat() { Birak(); app.Shutdown(); }

    // ---- Windows görev çubuğu ----
    /// Sık çağrılır: Windows çubuğu kendiliğinden geri getirirse yeniden gizler
    public void CubukDenetle(bool derin = false)
    {
        if (!A.CubukGizle) { if (V.OncekiCubuk >= 0) { Kabuk.CubukGeriAl(V.OncekiCubuk); V.OncekiCubuk = -1; Kaydet(); } return; }
        if (V.OncekiCubuk < 0) { V.OncekiCubuk = Kabuk.CubukDurumu(); Yaz(); } // önce diske: elektrik gitse de eski hali bilinsin
        if (!bekciVar)
        {
            bekciVar = true;
            Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--bekci " + Process.GetCurrentProcess().Id + " " + V.OncekiCubuk) { UseShellExecute = false });
        }
        if (DateTime.UtcNow > gecici && (Kabuk.CubukGorunur || (derin && Kabuk.CubukYerTutar))) Kabuk.CubukGizle();
    }
    /// Gizli simgeler Windows'un kendi çubuğuna bağlı; o saydamken açtırılır, ekranda yalnız simgeler görünür
    public void GizliSimgeler()
    {
        if (Kabuk.TasmaAcik) { Kabuk.TasmaKapat(); return; }
        gecici = DateTime.UtcNow.AddSeconds(1.5); Kabuk.TasmaSakla(); Kabuk.CubukGoster(); Kabuk.WinTusu(0x42); // Win+B: gizli simgeler düğmesine odaklanır
        bool basildi = false; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(12) };
        t.Tick += delegate { if (!basildi) basildi = Kabuk.TasmaAc(); bool sure = DateTime.UtcNow > gecici; if (sure) Kabuk.TasmaGoster(); else if (!Kabuk.TasmaAcik) Kabuk.TasmaSakla(); if (Kabuk.TasmaAcik || sure) { t.Stop(); gecici = DateTime.MinValue; } }; t.Start();
    }

    public Color Zemin { get { return (Color)ColorConverter.ConvertFromString(A.Renk); } }
    void Boya()
    {
        Color z = Zemin, y = Ayar.YaziRengi(z); Simgeler.Tema = A.Tema; Simgeler.Yazi = y; Simgeler.Boy = A.Simge;
        renkler["Zemin"] = new SolidColorBrush(Color.FromRgb(z.R, z.G, z.B)); renkler["Yazi"] = new SolidColorBrush(y);
        renkler["Ust"] = new SolidColorBrush(Color.FromArgb(34, y.R, y.G, y.B)); renkler["Secili"] = new SolidColorBrush(Color.FromArgb(64, y.R, y.G, y.B));
    }
    public Brush SaydamZemin() { var z = Zemin; return new SolidColorBrush(Color.FromArgb((byte)(255 * (100 - A.Saydam) / 100), z.R, z.G, z.B)); }
    /// Zemin saydamken yazı her duvar kağıdında okunsun
    public Effect Golge() { return A.Saydam < 30 ? null : new DropShadowEffect { BlurRadius = 5, ShadowDepth = 0, Opacity = .9, Color = Color.FromRgb(Zemin.R, Zemin.G, Zemin.B) }; }

    // ---- ortak parçalar ----
    public static readonly Brush Turuncu = new SolidColorBrush(Color.FromRgb(255, 133, 46));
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
    public static Button Glif(string g, string ad, Action is_) { var b = Dugme(g, ad, is_); b.SetResourceReference(FrameworkElement.StyleProperty, "Glif"); return b; }

    static string AcilisLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Görev Adası.lnk"); } }
    public bool Acilis
    {
        get { return File.Exists(AcilisLnk); }
        set { if (value) Kabuk.Kisayol(AcilisLnk, Assembly.GetExecutingAssembly().Location, "", null, "Yapayci.GorevAdasi"); else File.Delete(AcilisLnk); }
    }
}

/// Saydam, çerçevesiz, Alt+Tab'da görünmeyen pencere
class SadePencere : Window
{
    protected readonly Uygulama U; public IntPtr H;
    public SadePencere(Uygulama u)
    {
        U = u; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; Topmost = true; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 13; Title = "Görev Adası"; UseLayoutRounding = true;
        SetResourceReference(ForegroundProperty, "Yazi"); Language = XmlLanguage.GetLanguage("tr-TR");
        SourceInitialized += delegate { H = new WindowInteropHelper(this).Handle; Kabuk.SetWindowLong(H, -20, Kabuk.GetWindowLong(H, -20) | 0x80 | EkStil); };
    }
    protected virtual int EkStil { get { return 0; } }
    public void OneGetir() { Activate(); Kabuk.SetForegroundWindow(H); }
    /// Çubuğun ekranın içine bakan yanına, verilen noktanın hizasına yerleşir
    protected void Yanas(double orta)
    {
        var c = U.Cubuk.Yeri; double en = SystemParameters.PrimaryScreenWidth, boy = SystemParameters.PrimaryScreenHeight;
        Left = Math.Max(8, Math.Min(en - ActualWidth - 8, orta - ActualWidth / 2));
        Top = Math.Max(8, Math.Min(boy - ActualHeight - 8, U.A.Yer == 0 ? c.Bottom + 8 : c.Top - 8 - ActualHeight));
    }
}

/// Çubuktan açılan küçük pencere: klasör, pencere listesi, sağ tık menüsü
class Balon : SadePencere
{
    public string Anahtar; string kapanan; DateTime kapandi; double orta; public bool Tut;
    readonly Border dis = new Border();
    public Balon(Uygulama u) : base(u)
    {
        SizeToContent = SizeToContent.WidthAndHeight; Content = dis; dis.SetResourceReference(Border.BorderBrushProperty, "Ust"); dis.BorderThickness = new Thickness(1);
        Deactivated += delegate { if (!Tut) Kapan(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Kapan(); };
        SizeChanged += delegate { if (IsVisible) Yanas(orta); }; Closing += (s, e) => { e.Cancel = true; Kapan(); };
    }
    public void Kapan() { if (!IsVisible) return; Hide(); kapanan = Anahtar; kapandi = DateTime.UtcNow; }
    /// Aynı simgeye ikinci tıklama kapatsın: pencereyi zaten o tıklama kapattı
    public bool Demin(string a) { return !IsVisible && kapanan == a && (DateTime.UtcNow - kapandi).TotalMilliseconds < 400; }
    public void Goster(string anahtar, double x, FrameworkElement ic)
    {
        Anahtar = anahtar; orta = x; Tut = false; ic.Effect = U.Golge(); dis.Child = ic is Menu ? new ScrollViewer { Content = ic, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.PrimaryScreenHeight * .8, Focusable = false } : ic; dis.Background = U.SaydamZemin(); dis.CornerRadius = new CornerRadius(Math.Min(U.A.Kose, 18));
        Show(); UpdateLayout(); Yanas(x); OneGetir();
    }

    public class Menu : StackPanel
    {
        readonly Balon b; public Menu(Balon b) { this.b = b; Margin = new Thickness(5); MinWidth = 170; }
        public void Ekle(string ad, Action is_) { var d = Satir(new TextBlock { Text = ad, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis }, ad, is_); Children.Add(d); }
        public Button Satir(object ic, string ad, Action is_)
        {
            var d = new Button { Content = ic, HorizontalContentAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(d, ad);
            d.Click += delegate { b.Kapan(); is_(); }; return d;
        }
        public void Baslik(string s) { Children.Add(new TextBlock { Text = s, FontSize = 12, Opacity = .75, Margin = new Thickness(10, 6, 10, 2) }); }
        public void Cizgi() { var c = new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4) }; c.SetResourceReference(Border.BackgroundProperty, "Ust"); Children.Add(c); }
    }
}

/// Ayarlar ve uygulama ekleme
class KucukPencere : SadePencere
{
    readonly StackPanel ic = new StackPanel { Margin = new Thickness(14, 10, 14, 14) }; readonly Border dis = new Border { CornerRadius = new CornerRadius(16) };
    ListBox liste; TextBox ara; bool secim, tut;
    public class Satir { public Oge U; public bool Var; public string Ad { get { return U.Ad; } } public ImageSource Simge { get { return Kabuk.Simge(U.Id); } } public string Isaret { get { return Var ? "\uE73E" : ""; } } }

    public KucukPencere(Uygulama u) : base(u)
    {
        Width = 300; SizeToContent = SizeToContent.Height; dis.Child = ic; dis.SetResourceReference(Border.BackgroundProperty, "Zemin"); dis.SetResourceReference(Border.BorderBrushProperty, "Secili"); dis.BorderThickness = new Thickness(1); Content = dis;
        SizeChanged += delegate { Yerles(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Hide(); };
        Closing += (s, e) => { e.Cancel = true; Hide(); }; Deactivated += delegate { if (!tut) Hide(); };
    }
    public void Yerles() { if (IsVisible) { var y = U.Cubuk.Yeri; Yanas(y.Left + y.Width / 2); } }
    void Baslik(string s)
    {
        ic.Children.Clear();
        var d = new DockPanel { Margin = new Thickness(0, 0, -6, 4) }; var x = Uygulama.Glif("\uE711", "Kapat", Hide); x.FontSize = 11; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
        d.Children.Add(new TextBlock { Text = s, FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }); ic.Children.Add(d);
    }
    void Goster() { Show(); Yerles(); OneGetir(); }

    public void Ayarlar()
    {
        secim = false; Baslik("Ayarlar"); var t = Uygulama.Xaml<TabControl>("ayarlar.xaml"); t.DataContext = U.A; ic.Children.Add(t);
        Func<string, FrameworkElement> bul = ad => (FrameworkElement)t.FindName(ad);
        Action<string, Func<Color>, Action<string>> renkSec = (dugme, simdi, koy) => ((Button)bul(dugme)).Click += delegate
        {
            var z = simdi(); tut = true; using (var r = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(z.R, z.G, z.B) })
                if (r.ShowDialog(new Sahip { Handle = H }) == System.Windows.Forms.DialogResult.OK) koy(string.Format("#{0:X2}{1:X2}{2:X2}", r.Color.R, r.Color.G, r.Color.B));
            tut = false; Activate();
        };
        renkSec("OzelRenk", () => U.Zemin, s => U.A.Renk = s);
        renkSec("CentikRenk", () => U.A.CentikRenk == "" ? Ayar.YaziRengi(U.Zemin) : (Color)ColorConverter.ConvertFromString(U.A.CentikRenk), s => U.A.CentikRenk = s);
        var ac = (CheckBox)bul("Acilis"); ac.IsChecked = U.Acilis;
        ac.Click += delegate { try { U.Acilis = ac.IsChecked == true; } catch (Exception e) { MessageBox.Show("Olmadı:\n" + e.Message, "Görev Adası"); } ac.IsChecked = U.Acilis; };
        ((Button)bul("Sifirla")).Click += delegate { U.A.Sifirla(); };
        ((Button)bul("Cikis")).Click += delegate { U.Kapat(); };
        Goster(); t.Focus();
    }
    class Sahip : System.Windows.Forms.IWin32Window { public IntPtr Handle { get; set; } }

    public void Sec()
    {
        secim = true; Baslik("Çubuğa ekle");
        ara = new TextBox { Margin = new Thickness(0, 0, 0, 8) }; AutomationProperties.SetName(ara, "Uygulama ara"); ara.TextChanged += delegate { Tazele(); }; ic.Children.Add(ara);
        liste = new ListBox { Height = 252 }; liste.SetResourceReference(StyleProperty, "Liste"); ic.Children.Add(liste);
        liste.PreviewMouseLeftButtonUp += (s, e) => { var c = ItemsControl.ContainerFromElement(liste, (DependencyObject)e.OriginalSource) as ListBoxItem; if (c != null) Isaretle((Satir)c.DataContext); };
        liste.KeyDown += (s, e) => { if ((e.Key == Key.Enter || e.Key == Key.Space) && liste.SelectedItem != null) { Isaretle((Satir)liste.SelectedItem); e.Handled = true; } };
        Tazele(); U.Listele(() => { if (IsVisible && secim) Tazele(); }); Goster(); ara.Focus();
    }
    void Tazele()
    {
        var tr = new System.Globalization.CultureInfo("tr-TR").CompareInfo; string q = ara.Text.Trim();
        // Aksan ve büyük küçük harf fark etmesin: "muzik" "Müzik"i bulur
        liste.ItemsSource = U.Yuklu.Where(u => tr.IndexOf(u.Ad, q, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0).Select(u => new Satir { U = u, Var = U.Cubuk.Bul(u) != null }).ToList();
    }
    void Isaretle(Satir s)
    {
        var o = U.Cubuk.Bul(s.U); if (o != null) Dizi.Cikar(U.V.Ogeler, o); else Dizi.Ekle(U.V.Ogeler, s.U);
        s.Var = o == null; liste.Items.Refresh(); U.Degisti();
    }
}
