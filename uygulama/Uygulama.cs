// Pencereler: ada, küçük panel (ayarlar ve uygulama seçme) ve görev çubuğu klasörü.
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

class Uygulama
{
    public Veri V; public Ayar A { get { return V.Ayar; } }
    public List<Uyg> Yuklu = new List<Uyg>();
    public AdaPencere Ada; public KucukPencere Kucuk; KlasorPencere klasor;
    Application app; DispatcherTimer kayit; readonly ResourceDictionary renkler = new ResourceDictionary();

    public static T Xaml<T>(string ad) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad)) return (T)XamlReader.Load(s); }

    public int Calistir(string istek)
    {
        try { V = Veri.Oku(Program.VeriDosyasi); }
        catch (Exception e) { MessageBox.Show("Ayarlar okunamadı:\n" + e.Message, "Görev Adası"); return 1; }
        bool yeni = V == null; if (yeni) V = new Veri();
        app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(Xaml<ResourceDictionary>("gorunum.xaml")); app.Resources.MergedDictionaries.Add(renkler);
        kayit = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; kayit.Tick += delegate { Yaz(); };
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // saydam pencerede ekran kartı fayda etmiyor, belleği üçe katlıyor
        Boya();
        Ada = new AdaPencere(this); Kucuk = new KucukPencere(this); klasor = new KlasorPencere(this);
        A.PropertyChanged += delegate { Boya(); Ada.Ciz(); Kaydet(); };
        app.SessionEnding += delegate { Yaz(); };
        Ada.Show();
        var d = app.Dispatcher;
        Program.Dinle(s => d.BeginInvoke(new Action(() => Istek(s))));
        Listele(() => { if (yeni && V.Klasorler.Count == 0) IlkKlasor(); });
        if (istek != "") d.BeginInvoke(new Action(() => Istek(istek)), DispatcherPriority.Background);
        app.Run();
        return 0;
    }

    void Istek(string id)
    {
        var k = V.Klasorler.FirstOrDefault(x => x.Id == id);
        if (k != null) klasor.Goster(k); else { Ada.Ac(); Kucuk.Ayarlar(); }
    }

    public void Listele(Action bitince)
    {
        var d = app.Dispatcher;
        var t = new Thread(() =>
        {
            List<Uyg> l; try { l = Kabuk.Uygulamalar(); } catch (Exception) { return; } // eski liste kalır
            d.BeginInvoke(new Action(() => { Yuklu = l; bitince(); }));
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
    }

    // İlk açılış boş gelmesin: çubukta zaten sabitli olanlardan bir klasör
    void IlkKlasor()
    {
        var k = new Klasor { Ad = "Sabitler" };
        string y = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        if (Directory.Exists(y))
            foreach (var f in Directory.GetFiles(y, "*.lnk"))
            {
                var u = Yuklu.FirstOrDefault(x => string.Equals(x.Ad, Path.GetFileNameWithoutExtension(f), StringComparison.CurrentCultureIgnoreCase));
                if (u != null) k.Uyg.Add(u);
            }
        V.Klasorler.Add(k); Degisti();
    }

    public void Degisti() { Ada.Ciz(); Kaydet(); }
    void Kaydet() { kayit.Stop(); kayit.Start(); }
    void Yaz()
    {
        kayit.Stop();
        try { V.Yaz(Program.VeriDosyasi); if (Directory.Exists(CubukKlasoru)) Kisayollar(); }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; MessageBox.Show("Kaydedilemedi:\n" + e.Message, "Görev Adası"); }
    }
    public void Kapat() { Yaz(); app.Shutdown(); }

    public Color Zemin { get { return (Color)ColorConverter.ConvertFromString(A.Renk); } }
    void Boya()
    {
        Color z = Zemin, y = Ayar.YaziRengi(z);
        renkler["Zemin"] = new SolidColorBrush(Color.FromRgb(z.R, z.G, z.B)); renkler["Yazi"] = new SolidColorBrush(y);
        renkler["Ust"] = new SolidColorBrush(Color.FromArgb(34, y.R, y.G, y.B)); renkler["Secili"] = new SolidColorBrush(Color.FromArgb(64, y.R, y.G, y.B));
    }
    public Brush SaydamZemin() { var z = Zemin; return new SolidColorBrush(Color.FromArgb((byte)(255 * (100 - A.Saydam) / 100), z.R, z.G, z.B)); }
    /// Zemin saydamken yazı her duvar kağıdında okunsun
    public Effect Golge() { return A.Saydam < 30 ? null : new DropShadowEffect { BlurRadius = 5, ShadowDepth = 0, Opacity = .9, Color = Color.FromRgb(Zemin.R, Zemin.G, Zemin.B) }; }

    // ---- ortak parçalar ----
    public static FrameworkElement Resim(Uyg u, double b)
    {
        var s = Kabuk.Simge(u.Id);
        if (s != null) { var i = new Image { Source = s, Width = b, Height = b }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
        var t = new TextBlock { Text = u.Ad.Substring(0, Math.Min(1, u.Ad.Length)).ToUpper(), FontSize = b * .5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var k = new Border { Width = b, Height = b, CornerRadius = new CornerRadius(b * .24), Child = t }; k.SetResourceReference(Border.BackgroundProperty, "Secili"); return k;
    }
    public static FrameworkElement KlasorSimgesi(Klasor k, double b, Brush zemin = null)
    {
        var g = new UniformGrid { Rows = 2, Columns = 2 };
        foreach (var u in k.Uyg.Take(4)) { var r = Resim(u, b * .36); r.Margin = new Thickness(b * .03); g.Children.Add(r); }
        var c = new Border { Width = b, Height = b, CornerRadius = new CornerRadius(b * .26), Padding = new Thickness(b * .08), Child = g };
        if (zemin != null) c.Background = zemin; else c.SetResourceReference(Border.BackgroundProperty, "Ust");
        return c;
    }
    public static Button Glif(string g, string ad, Action is_)
    {
        var b = new Button { Content = g, ToolTip = ad }; b.SetResourceReference(FrameworkElement.StyleProperty, "Glif");
        AutomationProperties.SetName(b, ad); b.Click += delegate { is_(); }; return b;
    }
    public double HucreEni { get { return Math.Max(A.Simge + 20, A.Adlar ? 78 : 0); } }
    public Button Hucre(FrameworkElement ust, string ad)
    {
        var s = new StackPanel(); s.Children.Add(ust);
        if (A.Adlar) s.Children.Add(new TextBlock { Text = ad, FontSize = 12, Margin = new Thickness(0, 5, 0, 0), TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        var b = new Button { Content = s, Width = HucreEni, Padding = new Thickness(4, 8, 4, 7), ToolTip = ad, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(b, ad); return b;
    }

    // ---- görev çubuğu ----
    public string CubukKlasoru { get { return Path.Combine(Program.Klasor, "Görev Çubuğu"); } }
    public void Kisayollar()
    {
        string simge = Path.Combine(Path.GetDirectoryName(Program.VeriDosyasi), "simgeler"), exe = Assembly.GetExecutingAssembly().Location;
        Directory.CreateDirectory(CubukKlasoru); Directory.CreateDirectory(simge);
        var kalan = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var k in V.Klasorler)
        {
            string ad = string.Concat(k.Ad.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.'); if (ad == "") ad = "Klasör";
            if (!kalan.Add(ad + ".lnk")) { ad += " " + k.Id; kalan.Add(ad + ".lnk"); }
            string ico = Path.Combine(simge, k.Id + ".ico"); int[] boy = { 256, 64, 48, 32, 24, 16 };
            File.WriteAllBytes(ico, Kabuk.Ico(boy.Select(b => Png(KlasorSimgesi(k, b, new SolidColorBrush(Color.FromRgb(207, 217, 211))), b)).ToArray(), boy));
            Kabuk.Kisayol(Path.Combine(CubukKlasoru, ad + ".lnk"), exe, "--klasor=" + k.Id + (Program.VeriDosyasi == Path.Combine(Program.Klasor, "veri", "ayarlar.json") ? "" : " \"--veri=" + Path.GetDirectoryName(Program.VeriDosyasi) + "\""), ico, "Yapayci.GorevAdasi." + k.Id);
        }
        // Yalnız bizim ürettiğimiz, artık karşılığı olmayan kısayollar
        foreach (var f in Directory.GetFiles(CubukKlasoru, "*.lnk")) if (!kalan.Contains(Path.GetFileName(f))) File.Delete(f);
        Kabuk.SimgeleriTazele();
    }
    static byte[] Png(FrameworkElement e, int b)
    {
        e.Measure(new Size(b, b)); e.Arrange(new Rect(0, 0, b, b)); e.UpdateLayout();
        var r = new RenderTargetBitmap(b, b, 96, 96, PixelFormats.Pbgra32); r.Render(e);
        var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); var m = new MemoryStream(); p.Save(m); return m.ToArray();
    }
    static string AcilisLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Görev Adası.lnk"); } }
    public bool Acilis
    {
        get { return File.Exists(AcilisLnk); }
        set { if (value) Kabuk.Kisayol(AcilisLnk, Assembly.GetExecutingAssembly().Location, "", null, "Yapayci.GorevAdasi"); else File.Delete(AcilisLnk); }
    }
}

/// Saydam, çerçevesiz, görev çubuğunda ve Alt+Tab'da görünmeyen pencere
class SadePencere : Window
{
    protected readonly Uygulama U;
    public SadePencere(Uygulama u)
    {
        U = u; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; Topmost = true; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 13; Title = "Görev Adası"; UseLayoutRounding = true;
        SetResourceReference(ForegroundProperty, "Yazi"); Language = XmlLanguage.GetLanguage("tr-TR");
        SourceInitialized += delegate { var h = new WindowInteropHelper(this).Handle; Kabuk.SetWindowLong(h, -20, Kabuk.GetWindowLong(h, -20) | 0x80 | EkStil); };
    }
    protected virtual int EkStil { get { return 0; } }
    public void OneGetir() { Activate(); Kabuk.SetForegroundWindow(new WindowInteropHelper(this).Handle); }
}

class AdaPencere : SadePencere
{
    readonly Border panel = new Border { Cursor = Cursors.Arrow }; readonly Grid kok = new Grid();
    readonly DispatcherTimer zaman = new DispatcherTimer(), bekci = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
    bool acik, duzen, silSor, adSec; int sekme, onde; Rect alan; Size hedef;
    Point basildi; Uyg tasinan;
    public AdaPencere(Uygulama u) : base(u)
    {
        ShowActivated = false; kok.Children.Add(panel); Content = kok; AllowDrop = true;
        zaman.Tick += delegate { zaman.Stop(); if (acik) { if (!Mesgul && !panel.IsMouseOver) Kapan(); } else if (panel.IsMouseOver) Ac(); };
        panel.MouseEnter += delegate { if (U.A.Acilma == 0 || acik) Bekle(150); };
        panel.MouseLeave += delegate { if (acik) Bekle(350); };
        panel.MouseLeftButtonUp += delegate { if (!acik) Ac(); };
        panel.DragEnter += delegate { Ac(); };
        panel.Drop += (s, e) => Birak(e, Secili, null);
        PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { if (duzen) Duzenle(false); else { U.Kucuk.Hide(); Kapan(); } } };
        SystemParameters.StaticPropertyChanged += delegate { Dispatcher.BeginInvoke(new Action(Ciz)); };
        bekci.Tick += delegate { int d = Kabuk.OndekiDurum(); if (d >= 0 && d != onde) { onde = d; Ciz(); } }; bekci.Start();
        Ciz();
    }
    protected override int EkStil { get { return 0x08000000; } } // tıklayınca öndeki pencerenin odağını çalmaz
    bool Mesgul { get { return duzen || U.Kucuk.IsVisible || tasinan != null; } }
    void Bekle(int ms) { zaman.Stop(); zaman.Interval = TimeSpan.FromMilliseconds(ms); zaman.Start(); }
    public Klasor Secili { get { return U.V.Klasorler.Count == 0 ? null : U.V.Klasorler[sekme = Math.Max(0, Math.Min(sekme, U.V.Klasorler.Count - 1))]; } }
    /// Açık adanın ekrandaki yeri; küçük panel buna göre durur
    public Rect Yeri { get { double x = Left + (U.A.Hiza == 0 ? 12 : U.A.Hiza == 1 ? (Width - hedef.Width) / 2 : Width - 12 - hedef.Width); return new Rect(x, U.A.Yer == 0 ? Top + U.A.Bosluk : Top + Height - U.A.Bosluk - hedef.Height, hedef.Width, hedef.Height); } }

    public void Ac() { if (acik) return; acik = true; Ciz(); }
    void Kapan() { if (!acik) return; acik = false; duzen = silSor = false; Ciz(); }
    public void Birakildi() { if (acik) Bekle(350); }
    void Duzenle(bool d) { duzen = d; silSor = false; if (d) OneGetir(); else { if (U.Kucuk.Secimde) U.Kucuk.Hide(); Bekle(1200); } Ciz(); }

    public void Ciz()
    {
        if (U.Ada == null && acik) return;
        var a = U.A;
        // shortcut: yalnız ana ekranda durur, ikinci ekran istenirse ekran seçimi eklenir
        alan = SystemParameters.WorkArea; Width = Math.Min(860, alan.Width); Height = Math.Min(620, alan.Height);
        Left = a.Hiza == 0 ? alan.Left : a.Hiza == 1 ? alan.Left + (alan.Width - Width) / 2 : alan.Right - Width; Top = a.Yer == 0 ? alan.Top : alan.Bottom - Height;

        bool gizli = !acik && (!a.Ada || onde == 2 || (onde == 1 && a.Buyuk == 2));
        kok.Visibility = gizli ? Visibility.Hidden : Visibility.Visible;
        bool ince = !acik && (a.Kapali == 1 || (onde == 1 && a.Buyuk == 0));
        panel.HorizontalAlignment = (HorizontalAlignment)a.Hiza; panel.VerticalAlignment = a.Yer == 0 ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        double bos = ince ? 0 : a.Bosluk; panel.Margin = new Thickness(a.Hiza == 1 ? 0 : 12, a.Yer == 0 ? bos : 0, a.Hiza == 1 ? 0 : 12, a.Yer == 1 ? bos : 0);
        panel.Background = U.SaydamZemin(); panel.ClipToBounds = true;

        FrameworkElement ic = acik ? Acik() : ince ? new Border { Width = 96, Height = 6 } : Kapali();
        ic.Effect = U.Golge(); ic = new Grid { Children = { ic } }; ic.HorizontalAlignment = HorizontalAlignment.Center; ic.VerticalAlignment = panel.VerticalAlignment;
        panel.Child = ic; ic.Measure(new Size(Width - 24, Height - a.Bosluk));
        hedef = ic.DesiredSize; ic.Width = hedef.Width; ic.Height = hedef.Height;
        panel.CornerRadius = new CornerRadius(Math.Min(a.Kose, hedef.Height / 2));
        Buyut(WidthProperty, hedef.Width); Buyut(HeightProperty, hedef.Height);
        if (U.Kucuk != null) U.Kucuk.Yerles();
    }
    void Buyut(DependencyProperty p, double son)
    {
        double su = (double)panel.GetValue(p);
        if (double.IsNaN(su) || !SystemParameters.ClientAreaAnimation || Math.Abs(su - son) < 1) { panel.BeginAnimation(p, null); panel.SetValue(p, son); return; }
        panel.BeginAnimation(p, new DoubleAnimation(su, son, TimeSpan.FromMilliseconds(acik ? 260 : 180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    FrameworkElement Kapali()
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 7, 14, 7) };
        foreach (var k in U.V.Klasorler.Take(6)) { var i = Uygulama.KlasorSimgesi(k, 26); i.Margin = new Thickness(4, 0, 4, 0); s.Children.Add(i); }
        if (s.Children.Count == 0) s.Children.Add(new TextBlock { Text = "Görev Adası", Margin = new Thickness(8, 4, 8, 4) });
        return new Grid { Background = Brushes.Transparent, Children = { s } };
    }

    FrameworkElement Acik()
    {
        var kls = U.V.Klasorler; var k = Secili; double en = Math.Max(U.A.Sutun * U.HucreEni, 300);
        var dis = new StackPanel { Margin = new Thickness(12, 10, 12, 10), Width = en };
        var bas = new DockPanel { Margin = new Thickness(0, 0, 0, 6) }; dis.Children.Add(bas);
        var sag = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top }; DockPanel.SetDock(sag, Dock.Right); bas.Children.Add(sag);
        if (duzen)
        {
            sag.Children.Add(Uygulama.Glif("\uE710", "Yeni klasör", () => { kls.Add(new Klasor { Ad = "Yeni klasör" }); sekme = kls.Count - 1; silSor = false; adSec = true; U.Degisti(); }));
            sag.Children.Add(Uygulama.Glif("\uE73E", "Bitti", () => Duzenle(false)));
        }
        else
        {
            sag.Children.Add(Uygulama.Glif("\uE70F", "Klasörleri düzenle", () => Duzenle(true)));
            sag.Children.Add(Uygulama.Glif("\uE713", "Ayarlar", () => U.Kucuk.Ayarlar()));
        }
        var sek = new WrapPanel(); bas.Children.Add(sek);
        for (int i = 0; i < kls.Count; i++)
        {
            int n = i; var x = kls[i];
            if (duzen && x == k)
            {
                var t = new TextBox { Text = x.Ad, MaxLength = 24, MinWidth = 90, MaxWidth = 160 }; AutomationProperties.SetName(t, "Klasör adı");
                t.LostKeyboardFocus += delegate { AdKoy(x, t.Text); }; t.KeyDown += (s, e) => { if (e.Key == Key.Enter) AdKoy(x, t.Text); };
                if (adSec) { adSec = false; Dispatcher.BeginInvoke(new Action(() => { t.Focus(); t.SelectAll(); }), DispatcherPriority.Input); }
                sek.Children.Add(t); continue;
            }
            var b = new Button { Content = x.Ad, AllowDrop = true, FontWeight = x == k ? FontWeights.SemiBold : FontWeights.Normal };
            if (x == k) b.SetResourceReference(BackgroundProperty, "Secili");
            b.Click += delegate { sekme = n; silSor = false; Ciz(); }; b.Drop += (s, e) => Birak(e, x, null);
            sek.Children.Add(b);
        }
        if (k == null) { dis.Children.Add(Not("Kalemle düzenlemeyi aç, artıyla ilk klasörünü ekle.")); return dis; }

        var g = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var u in k.Uyg) g.Children.Add(Uyg_(k, u));
        if (duzen)
        {
            var arti = new Border { Width = U.A.Simge, Height = U.A.Simge, CornerRadius = new CornerRadius(U.A.Simge * .24), Child = new TextBlock { Text = "\uE710", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            arti.SetResourceReference(Border.BackgroundProperty, "Ust");
            var b = U.Hucre(arti, "Ekle"); b.Click += delegate { U.Kucuk.Sec(k); }; g.Children.Add(b);
        }
        else if (k.Uyg.Count == 0) g.Children.Add(Not("Bu klasör boş. Kalemle düzenle ya da bir dosyayı buraya sürükle."));
        dis.Children.Add(new ScrollViewer { Content = g, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = Height - U.A.Bosluk - 120, Focusable = false });
        if (duzen)
        {
            var alt = new DockPanel { Margin = new Thickness(2, 6, 0, 0) };
            var sil = new Button { Content = silSor ? "Klasörü sil, emin misin?" : "Klasörü sil" }; DockPanel.SetDock(sil, Dock.Right); alt.Children.Add(sil);
            sil.Click += delegate { if (!silSor) { silSor = true; Ciz(); return; } silSor = false; U.Kucuk.Hide(); kls.Remove(k); U.Degisti(); };
            alt.Children.Add(Not("Sürükleyip sırala")); dis.Children.Add(alt);
        }
        return dis;
    }
    static TextBlock Not(string s) { return new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, MaxWidth = 280, Opacity = .8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) }; }
    void AdKoy(Klasor k, string ad) { ad = ad.Trim(); if (ad == "" || ad == k.Ad) return; k.Ad = ad; Dispatcher.BeginInvoke(new Action(U.Degisti)); }

    FrameworkElement Uyg_(Klasor k, Uyg u)
    {
        var b = U.Hucre(Uygulama.Resim(u, U.A.Simge), u.Ad);
        if (!duzen) { b.Click += delegate { Kabuk.Baslat(u); U.Kucuk.Hide(); Kapan(); }; return b; }
        b.AllowDrop = true; b.Cursor = Cursors.SizeAll; b.Drop += (s, e) => Birak(e, k, u);
        b.PreviewMouseLeftButtonDown += (s, e) => basildi = e.GetPosition(this);
        b.PreviewMouseMove += (s, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || tasinan != null || (e.GetPosition(this) - basildi).Length < 5) return;
            tasinan = u; try { DragDrop.DoDragDrop(b, "gorev-adasi", DragDropEffects.Move); } finally { tasinan = null; }
        };
        var c = new Button { Content = "\uE711", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 9, Width = 22, Height = 22, MinHeight = 0, Padding = new Thickness(0), ToolTip = "Klasörden çıkar", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        c.SetResourceReference(BackgroundProperty, "Yazi"); c.SetResourceReference(ForegroundProperty, "Zemin"); AutomationProperties.SetName(c, u.Ad + " klasörden çıkar");
        c.Click += delegate { k.Uyg.Remove(u); U.Degisti(); if (U.Kucuk.Secimde) U.Kucuk.Tazele(); };
        return new Grid { Children = { b, c } };
    }

    void Birak(DragEventArgs e, Klasor k, Uyg once)
    {
        e.Handled = true; if (k == null) return;
        var gelen = new List<Uyg>();
        if (tasinan != null) { if (tasinan == once) return; foreach (var x in U.V.Klasorler) x.Uyg.Remove(tasinan); gelen.Add(tasinan); }
        else if (e.Data.GetDataPresent(DataFormats.FileDrop)) gelen.AddRange(((string[])e.Data.GetData(DataFormats.FileDrop)).Select(f => new Uyg { Id = "dosya:" + f, Ad = Path.GetFileNameWithoutExtension(f) }).Where(y => k.Uyg.All(z => z.Id != y.Id)));
        int i = once == null ? k.Uyg.Count : k.Uyg.IndexOf(once); k.Uyg.InsertRange(i, gelen);
        Dispatcher.BeginInvoke(new Action(() => { U.Degisti(); Bekle(800); }));
    }
}

/// Adanın hemen yanında duran küçük panel
class KucukPencere : SadePencere
{
    readonly StackPanel ic = new StackPanel { Margin = new Thickness(14, 10, 14, 14) }; readonly Border dis = new Border { CornerRadius = new CornerRadius(16), Child = null };
    ListBox liste; TextBox ara; Klasor k; bool baslikVar;
    public bool Secimde { get { return IsVisible && k != null; } }
    public class Satir { public Uyg U; public bool Var; public string Ad { get { return U.Ad; } } public ImageSource Simge { get { return Kabuk.Simge(U.Id); } } public string Isaret { get { return Var ? "\uE73E" : ""; } } }

    public KucukPencere(Uygulama u) : base(u)
    {
        Width = 300; SizeToContent = SizeToContent.Height; dis.Child = ic; dis.SetResourceReference(Border.BackgroundProperty, "Zemin"); dis.SetResourceReference(Border.BorderBrushProperty, "Secili"); dis.BorderThickness = new Thickness(1); Content = dis;
        SizeChanged += delegate { Yerles(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Hide(); };
        IsVisibleChanged += delegate { if (!IsVisible) { k = null; U.Ada.Birakildi(); } };
        Closing += (s, e) => { e.Cancel = true; Hide(); };
    }
    public void Yerles()
    {
        if (!IsVisible) return; var a = U.Ada.Yeri; var w = SystemParameters.WorkArea;
        Left = Math.Max(w.Left + 8, Math.Min(w.Right - Width - 8, a.Left + (a.Width - Width) / 2));
        Top = Math.Max(w.Top + 8, Math.Min(w.Bottom - ActualHeight - 8, U.A.Yer == 0 ? a.Bottom + 8 : a.Top - 8 - ActualHeight));
    }
    void Baslik(string s)
    {
        ic.Children.Clear(); baslikVar = true;
        var d = new DockPanel { Margin = new Thickness(0, 0, -6, 4) }; var x = Uygulama.Glif("\uE711", "Kapat", Hide); x.FontSize = 11; DockPanel.SetDock(x, Dock.Right); d.Children.Add(x);
        d.Children.Add(new TextBlock { Text = s, FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }); ic.Children.Add(d);
    }
    void Goster() { Show(); Yerles(); OneGetir(); }

    public void Ayarlar()
    {
        if (IsVisible && k == null && baslikVar) { Hide(); return; }
        k = null; Baslik("Ayarlar"); var t = Uygulama.Xaml<TabControl>("ayarlar.xaml"); t.DataContext = U.A; ic.Children.Add(t);
        Func<string, FrameworkElement> bul = ad => (FrameworkElement)t.FindName(ad);
        ((Button)bul("OzelRenk")).Click += delegate
        {
            var z = U.Zemin; using (var r = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(z.R, z.G, z.B) })
                if (r.ShowDialog(new Sahip(new WindowInteropHelper(this).Handle)) == System.Windows.Forms.DialogResult.OK) U.A.Renk = string.Format("#{0:X2}{1:X2}{2:X2}", r.Color.R, r.Color.G, r.Color.B);
        };
        var ac = (CheckBox)bul("Acilis"); ac.IsChecked = U.Acilis; ac.Click += delegate { Dene(() => U.Acilis = ac.IsChecked == true); ac.IsChecked = U.Acilis; };
        ((Button)bul("Sifirla")).Click += delegate { U.A.Sifirla(); };
        ((Button)bul("Cikis")).Click += delegate { U.Kapat(); };
        ((Button)bul("Cubuk")).Click += delegate
        {
            Dene(() => { U.Kisayollar(); System.Diagnostics.Process.Start("explorer.exe", "\"" + U.CubukKlasoru + "\""); });
            MessageBox.Show(this, "Klasörlerinin kısayolları açılan pencerede.\n\nBirini görev çubuğuna sürükle ya da sağ tıklayıp 'Görev çubuğuna sabitle' de. Windows bunu uygulamanın kendisinin yapmasına izin vermiyor.", "Görev Adası");
        };
        Goster(); t.Focus();
    }
    static void Dene(Action a) { try { a(); } catch (Exception e) { MessageBox.Show("Olmadı:\n" + e.Message, "Görev Adası"); } }
    class Sahip : System.Windows.Forms.IWin32Window { readonly IntPtr h; public Sahip(IntPtr h) { this.h = h; } public IntPtr Handle { get { return h; } } }

    public void Sec(Klasor kl)
    {
        Baslik("Ekle: " + kl.Ad); k = kl;
        ara = new TextBox { Margin = new Thickness(0, 0, 0, 8) }; AutomationProperties.SetName(ara, "Uygulama ara"); ara.TextChanged += delegate { Tazele(); }; ic.Children.Add(ara);
        liste = new ListBox { Height = 252 }; liste.SetResourceReference(StyleProperty, "Liste"); ic.Children.Add(liste);
        liste.PreviewMouseLeftButtonUp += (s, e) => { var c = ItemsControl.ContainerFromElement(liste, (DependencyObject)e.OriginalSource) as ListBoxItem; if (c != null) Isaretle((Satir)c.DataContext); };
        liste.KeyDown += (s, e) => { if ((e.Key == Key.Enter || e.Key == Key.Space) && liste.SelectedItem != null) { Isaretle((Satir)liste.SelectedItem); e.Handled = true; } };
        Tazele(); U.Listele(() => { if (Secimde) Tazele(); }); Goster(); ara.Focus();
    }
    public void Tazele()
    {
        var tr = new System.Globalization.CultureInfo("tr-TR").CompareInfo; string q = ara.Text.Trim();
        // Aksan ve büyük küçük harf fark etmesin: "muzik" "Müzik"i bulur
        liste.ItemsSource = U.Yuklu.Where(u => tr.IndexOf(u.Ad, q, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0).Select(u => new Satir { U = u, Var = k.Uyg.Any(x => x.Id == u.Id) }).ToList();
    }
    void Isaretle(Satir s)
    {
        if (s.Var) k.Uyg.RemoveAll(x => x.Id == s.U.Id); else k.Uyg.Add(new Uyg { Id = s.U.Id, Ad = s.U.Ad });
        s.Var = !s.Var; liste.Items.Refresh(); U.Degisti();
    }
}

/// Görev çubuğundaki klasöre tıklayınca çubuğun üstünde açılan pencere
class KlasorPencere : SadePencere
{
    string sonId; DateTime kapandi;
    public KlasorPencere(Uygulama u) : base(u)
    {
        SizeToContent = SizeToContent.WidthAndHeight; Deactivated += delegate { Kapan(); }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Kapan(); };
        Closing += (s, e) => { e.Cancel = true; Kapan(); };
    }
    void Kapan() { if (!IsVisible) return; Hide(); kapandi = DateTime.UtcNow; }
    public void Goster(Klasor k)
    {
        // Aynı simgeye ikinci tıklama kapatır (tıklama pencereyi zaten kapattı, yeniden açma)
        if (k.Id == sonId && (IsVisible || (DateTime.UtcNow - kapandi).TotalMilliseconds < 600)) { Kapan(); return; }
        sonId = k.Id;
        var s = new StackPanel { Margin = new Thickness(12, 10, 12, 10), Effect = U.Golge() };
        s.Children.Add(new TextBlock { Text = k.Ad, FontWeight = FontWeights.SemiBold, FontSize = 14, Margin = new Thickness(8, 2, 8, 6) });
        var g = new WrapPanel { MaxWidth = Math.Min(4, U.A.Sutun) * U.HucreEni };
        foreach (var u in k.Uyg) { var x = u; var b = U.Hucre(Uygulama.Resim(u, U.A.Simge), u.Ad); b.Click += delegate { Kapan(); Kabuk.Baslat(x); }; g.Children.Add(b); }
        if (k.Uyg.Count == 0) g.Children.Add(new TextBlock { Text = "Bu klasör boş.", Margin = new Thickness(8) });
        s.Children.Add(new ScrollViewer { Content = g, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.WorkArea.Height * .7, Focusable = false });
        Content = new Border { Background = U.SaydamZemin(), CornerRadius = new CornerRadius(Math.Min(U.A.Kose, 20)), Child = s };
        Kabuk.Nokta n; Kabuk.GetCursorPos(out n);
        Show(); UpdateLayout();
        var w = SystemParameters.WorkArea; var p = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Point(n.X, n.Y));
        double orta = p.Y >= w.Bottom ? p.X : w.Left + w.Width / 2; // klavyeyle açıldıysa ortada
        Left = Math.Max(w.Left + 8, Math.Min(w.Right - ActualWidth - 8, orta - ActualWidth / 2)); Top = w.Bottom - ActualHeight - 10;
        OneGetir(); g.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
}
