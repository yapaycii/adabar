// Çubuk: sabit uygulamalar, klasörler, açık pencereler ve sistem köşesi tek sırada.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

class Cubuk : SadePencere
{
    class Pencere { public IntPtr H; public Oge O; public int Bakis; public bool Yanip; }
    class Hucre { public Oge O; public bool Sabit; public Border Kutu; }

    readonly Border panel = new Border(); readonly Canvas ust = new Canvas { IsHitTestVisible = false }; readonly TranslateTransform kay = new TranslateTransform();
    readonly Border centik = new Border { Width = 60, Height = 6, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), Margin = new Thickness(28, 1, 28, 1), IsHitTestVisible = false, Visibility = Visibility.Hidden };
    readonly Rectangle araCizgi = new Rectangle { Width = 3, RadiusX = 1.5, RadiusY = 1.5, Visibility = Visibility.Hidden };
    readonly DispatcherTimer tarama = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }, fare = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }, hizli = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(12) };
    readonly List<Pencere> acik = new List<Pencere>(); readonly List<Hucre> hucreler = new List<Hucre>();
    IntPtr onde; bool tamEkran, gizli; string cizilen = ""; DateTime icerde = DateTime.UtcNow, kenarda = DateTime.MaxValue; int appbar, kabukMesaji; double kenar, simge, tiklanan; readonly Kose kose; readonly Onizleme oniz;
    TextBlock saat, gun, ses, pil, dil, ag; bool bagli = true, kablosuz = true; int sesSayac;

    public Cubuk(Uygulama u) : base(u)
    {
        ShowActivated = false; panel.RenderTransform = kay; ust.RenderTransform = kay; araCizgi.SetResourceReference(Shape.FillProperty, "Yazi"); ust.Children.Add(araCizgi);
        Content = new Grid { Children = { panel, ust, centik } }; centik.SetResourceReference(Border.BorderBrushProperty, "Zemin"); panel.AllowDrop = true; panel.Drop += (s, e) => DosyaBirak(e);
        PreviewMouseDown += delegate { U.Balon.Kapan(); U.Kucuk.Hide(); }; kose = new Kose(u); oniz = new Onizleme(u);
        hizli.Tick += delegate { if (!Panel()) hizli.Stop(); }; Kabuk.OndeDegisince(() => { if (Panel()) hizli.Start(); });
        panel.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 2) Kabuk.WinTusu(0x44); }; // boş yere çift tıklama: masaüstü
        panel.MouseRightButtonUp += (s, e) => { if (!e.Handled) GenelMenu(FareYeri().X); };
        MouseMove += delegate { if (suruk != null) Surukle(); }; MouseLeftButtonUp += delegate { if (suruk != null) Birak(true); }; LostMouseCapture += delegate { if (suruk != null) Birak(false); };
        SourceInitialized += delegate
        {
            appbar = Kabuk.RegisterWindowMessage("GorevAdasiYer"); kabukMesaji = Kabuk.RegisterWindowMessage("SHELLHOOK"); Kabuk.RegisterShellHookWindow(H);
            HwndSource.FromHwnd(H).AddHook(Mesaj);
        };
        Loaded += delegate { AgBak(); Tara(); tarama.Start(); fare.Start(); };
        NetworkChange.NetworkAddressChanged += delegate { Dispatcher.BeginInvoke(new Action(AgBak)); };
        SystemParameters.StaticPropertyChanged += (s, e) => { if (e.PropertyName == "PrimaryScreenWidth" || e.PropertyName == "PrimaryScreenHeight" || e.PropertyName == "WorkArea") Dispatcher.BeginInvoke(new Action(Yenile)); };
        tarama.Tick += delegate { U.CubukDenetle(true); Tara(); SistemBak(); if (U.A.Cekmece && U.ListeHazir) U.Evrak.HaberBak(); }; fare.Tick += delegate { U.CubukDenetle(); if (Kabuk.DisariTiklandi()) { U.Balon.Kapan(); U.Kucuk.Hide(); oniz.Kapan(); if (!U.Evrak.Mesgul) U.Evrak.Hide(); } OnizBak(); FareBak(); PanelBak(); };
    }
    protected override int EkStil { get { return 0x08000000; } } // tıklayınca öndeki pencerenin odağını çalmaz

    IntPtr Mesaj(IntPtr h, int m, IntPtr w, IntPtr l, ref bool isli)
    {
        if (m == appbar && (int)w == 1) Dispatcher.BeginInvoke(new Action(Yerles));
        if (m == kabukMesaji)
        {
            int k = (int)w; if (k == 0x8006) { var p = acik.FirstOrDefault(x => x.H == l); if (p != null) p.Yanip = true; }
            if (k == 1 || k == 2 || k == 4 || k == 0x8004 || k == 0x8006) Dispatcher.BeginInvoke(new Action(Tara), DispatcherPriority.Background);
        }
        return IntPtr.Zero;
    }

    // ---- açık pencereler ----
    void Tara()
    {
        if (suruk != null) return;
        var l = Kabuk.Pencereler(); acik.RemoveAll(p => !l.Contains(p.H));
        foreach (var h in l)
        {
            var p = acik.FirstOrDefault(x => x.H == h); if (p == null) acik.Add(p = new Pencere { H = h });
            // Bazı programlar kimliğini pencere açıldıktan sonra yazar; ilk birkaç turda yeniden bak
            if (p.Bakis < 4) { p.Bakis++; p.O = Kabuk.Kimlik(h, U.Yuklu); }
        }
        var f = Kabuk.Onde(); int d = Kabuk.OndekiDurum(); if (d >= 0) { onde = f; tamEkran = d == 2; }
        foreach (var p in acik) if (p.H == f) p.Yanip = false;
        Ciz(false);
    }
    public void ListeDegisti() { foreach (var p in acik) p.Bakis = 0; Tara(); Ciz(true); }
    static bool Eslesir(Oge s, Oge p) { return s.Ayni(p) || (s.Exe != null && p.Exe != null && string.Equals(s.Exe, p.Exe, StringComparison.OrdinalIgnoreCase) && (s.Id.StartsWith("dosya:") || p.Id.StartsWith("dosya:"))); }
    /// Çubuktaki karşılığı (klasörlerin içi dahil)
    public Oge Bul(Oge u) { return U.V.Ogeler.SelectMany(x => x.KlasorMu ? x.Ic : new List<Oge> { x }).FirstOrDefault(x => Eslesir(x, u)); }
    List<Pencere> Penceresi(Oge o) { return o.KlasorMu ? o.Ic.SelectMany(Penceresi).ToList() : acik.Where(p => p.O != null && Eslesir(o, p.O)).ToList(); }

    // ---- çizim ----
    /// Ekrandaki yeri (gizli değilken)
    public Rect Yeri { get { double w = panel.ActualWidth, x = U.A.Hiza == 0 ? 8 : U.A.Hiza == 1 ? (Width - w) / 2 : Width - w - 8; return new Rect(x, U.A.Yer == 0 ? kenar + U.A.Bosluk : kenar - U.A.Bosluk - panel.ActualHeight, w, panel.ActualHeight); } }
    public void Yenile() { Ciz(true); if (U.Kucuk != null) U.Kucuk.Yerles(); }

    void Ciz(bool zorla)
    {
        if (suruk != null) return;
        var fazla = new List<Oge>(); if (U.ListeHazir) foreach (var p in acik) if (p.O != null && Bul(p.O) == null && !fazla.Any(x => Eslesir(x, p.O))) fazla.Add(p.O);
        var hepsi = U.V.Ogeler.Concat(fazla).ToList();
        string im = string.Join("|", hepsi.Select(o => { var w = Penceresi(o); return o.Id + ":" + Math.Min(w.Count, 3) + (w.Any(p => p.H == onde) ? "*" : "") + (w.Any(p => p.Yanip) ? "!" : ""); }));
        if (!zorla && im == cizilen) return; cizilen = im;

        var a = U.A; Width = SystemParameters.PrimaryScreenWidth;
        // Sığmazsa simgeler küçülür, hiçbir uygulama kaybolmaz
        simge = Math.Min(a.Simge, Math.Max(14, (Width - 330) / Math.Max(1, hepsi.Count) - 14));
        hucreler.Clear(); var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5, 4, 5, 4), Effect = U.Golge() };
        if (a.Baslat) { var b = Uygulama.Dugme(WinSimgesi(simge * .62), "Başlat", () => Kabuk.WinTusu(0)); b.Width = simge + 12; b.Padding = new Thickness(0); b.MouseRightButtonUp += (o, e) => { e.Handled = true; Kabuk.WinTusu(0x58); }; s.Children.Add(b); }
        foreach (var o in U.V.Ogeler) s.Children.Add(o.CizgiMi ? CizgiYap(o) : HucreYap(o, true));
        foreach (var o in fazla) s.Children.Add(HucreYap(o, false));
        if (hepsi.Count == 1) s.Children.Add(new TextBlock { Text = "Sağ tıkla, uygulama ekle", Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
        saat = gun = ses = pil = dil = ag = null;
        if ((a.Sistem || a.Saat || a.Cekmece) && !(hucreler.Count > 0 && s.Children[s.Children.Count - 1] == hucreler.Last().Kutu)) s.Children.Add(Ayrac());
        if (a.Cekmece) s.Children.Add(CekmeceYap());
        if (a.Sistem) Sistem(s);
        if (a.Saat)
        {
            saat = new TextBlock { FontSize = 12, TextAlignment = TextAlignment.Right }; gun = new TextBlock { FontSize = 11, Opacity = .75, TextAlignment = TextAlignment.Right };
            var k = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Orientation = simge < 24 ? Orientation.Horizontal : Orientation.Vertical }; k.Children.Add(saat); k.Children.Add(gun); if (simge < 24) saat.Margin = new Thickness(0, 0, 6, 0);
            var b = Uygulama.Dugme(k, "Bildirimler ve takvim", () => Kabuk.WinTusu(0x4E)); b.Padding = new Thickness(8, 0, 8, 0); s.Children.Add(b);
        }
        panel.Child = s; panel.Background = U.SaydamZemin(); panel.HorizontalAlignment = (HorizontalAlignment)a.Hiza;
        SistemBak(); Yerles();
    }
    static UIElement Ayrac() { var c = new Border { Width = 1, Margin = new Thickness(5, 8, 5, 8) }; c.SetResourceReference(Border.BackgroundProperty, "Secili"); return c; }
    /// Sabit uygulamalarla açık programların arasındaki çizgi. Yerinde durur; uygulamalar iki yanına sürüklenir
    UIElement CizgiYap(Oge o)
    {
        var c = new Border { Width = 1, Height = simge * .9, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; c.SetResourceReference(Border.BackgroundProperty, "Secili");
        var h = new Hucre { O = o, Sabit = true, Kutu = new Border { Width = 15, Height = simge + 14, Child = c } }; hucreler.Add(h); return h.Kutu;
    }
    /// Evrak Çekmecesi: tıkla aç, üstüne belge bırak
    UIElement CekmeceYap()
    {
        var y = new Path { Data = Geometry.Parse("M3,4 L4.6,1.5 H15.4 L17,4 M3,4 H17 V16.5 A1.5,1.5 0 0 1 15.5,18 H4.5 A1.5,1.5 0 0 1 3,16.5 Z M3,11 H17 M8,7.5 H12 M8,14.5 H12"), StrokeThickness = 1.3, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Width = 20, Height = 20 };
        y.SetResourceReference(Shape.StrokeProperty, "Yazi"); var g = new Grid { Width = 32, Height = simge + 14, Background = Brushes.Transparent }; g.Children.Add(new Viewbox { Child = y, Width = 18, Height = 18 });
        if (U.Evrak.E.Nokta(DateTime.Now)) g.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Uygulama.Turuncu, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 3, 0) });
        Button b = null; b = Uygulama.Dugme(g, "Evrak Çekmecesi", () => { U.Evrak.Orta = OrtaX(b); if (U.Evrak.IsVisible) U.Evrak.Hide(); else U.Evrak.Ac(); }); b.Padding = new Thickness(0); b.AllowDrop = true;
        DragEventHandler ust = (s, e) => { e.Handled = true; bool v = EvrakPencere.Uygun(e.Data); e.Effects = v ? DragDropEffects.Copy : DragDropEffects.None; if (v) b.SetResourceReference(BackgroundProperty, "Secili"); };
        b.DragEnter += ust; b.DragOver += ust; b.DragLeave += delegate { b.Background = Brushes.Transparent; };
        b.MouseRightButtonUp += (s, e) =>
        {
            e.Handled = true; var m = new Balon.Menu(U.Balon); m.Ekle("Aç", () => { U.Evrak.Orta = OrtaX(b); U.Evrak.Ac(); }); m.Ekle("Klasörünü aç", () => { System.IO.Directory.CreateDirectory(U.Evrak.E.Klasor); System.Diagnostics.Process.Start("explorer.exe", "\"" + U.Evrak.E.Klasor + "\""); });
            m.Cizgi(); m.Ekle("Çekmeceyi çubuktan kaldır", () => { U.A.Cekmece = false; }); U.Balon.Goster("menu:cekmece", OrtaX(b), m);
        };
        b.Drop += (s, e) => { b.Background = Brushes.Transparent; U.Evrak.Orta = OrtaX(b); U.Evrak.Birak(e); }; return b;
    }
    static UIElement WinSimgesi(double b)
    {
        double k = Math.Floor(b / 2 - .5); var p = new Path { Data = Geometry.Parse(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M0,0h{0}v{0}h-{0}z M{1},0h{0}v{0}h-{0}z M0,{1}h{0}v{0}h-{0}z M{1},{1}h{0}v{0}h-{0}z", k, k + 1.5)) };
        p.SetResourceReference(Shape.FillProperty, "Yazi"); return p;
    }

    UIElement HucreYap(Oge o, bool sabit)
    {
        var w = Penceresi(o); var h = new Hucre { O = o, Sabit = sabit };
        var g = new Grid { Width = simge + 12, Height = simge + 14 };
        var r = Uygulama.Resim(o, simge); r.VerticalAlignment = VerticalAlignment.Center; r.HorizontalAlignment = HorizontalAlignment.Center; r.Margin = new Thickness(0, 0, 0, 3); g.Children.Add(r);
        bool onda = w.Any(p => p.H == onde), yanip = w.Any(p => p.Yanip);
        if (w.Count > 0)
        {
            var n = new Border { Height = 3, Width = onda ? 14 : 4, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1), Opacity = onda || yanip ? 1 : .6 };
            if (yanip) { n.Width = 14; n.Background = Uygulama.Turuncu; } else n.SetResourceReference(Border.BackgroundProperty, "Yazi");
            g.Children.Add(n);
        }
        h.Kutu = new Border { Child = g, CornerRadius = new CornerRadius(9), RenderTransformOrigin = new Point(.5, .5) };
        string ad = o.Ad + (w.Count > 1 ? " (" + w.Count + " pencere)" : "");
        var b = Uygulama.Dugme(h.Kutu, ad, () => Tikla(o, w, OrtaX(h.Kutu))); b.Padding = new Thickness(0); if (w.Count > 0 && !o.KlasorMu) b.ToolTip = null; // önizleme zaten adını yazıyor
        if (onda && !o.KlasorMu) b.SetResourceReference(BackgroundProperty, "Ust");
        b.MouseRightButtonUp += (x, e) => { e.Handled = true; OgeMenusu(o, sabit, w, OrtaX(h.Kutu)); };
        b.PreviewMouseDown += (x, e) => { if (e.ChangedButton == MouseButton.Middle && !o.KlasorMu) Kabuk.Baslat(o); };
        SurukleBagla(b, o); hucreler.Add(h); return b;
    }
    double OrtaX(FrameworkElement e) { return Left + e.TranslatePoint(new Point(e.ActualWidth / 2, 0), this).X; }

    // ---- yer ----
    void Yerles()
    {
        if (H == IntPtr.Zero) return;
        var a = U.A; panel.VerticalAlignment = a.Yer == 0 ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        panel.Margin = new Thickness(a.Hiza == 1 ? 0 : 8, a.Yer == 0 ? a.Bosluk : 0, a.Hiza == 1 ? 0 : 8, a.Yer == 1 ? a.Bosluk : 0);
        panel.Measure(new Size(Width, 200)); double boy = panel.DesiredSize.Height; Height = boy + 4; // DesiredSize kenar boşluğunu içerir
        panel.CornerRadius = new CornerRadius(Math.Min(a.Kose, (boy - a.Bosluk) / 2));
        if (a.CentikRenk == "") centik.SetResourceReference(Border.BackgroundProperty, "Yazi"); else centik.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(a.CentikRenk));
        centik.HorizontalAlignment = panel.HorizontalAlignment; centik.VerticalAlignment = panel.VerticalAlignment;
        if (a.Gorunme == 0) { var y = Kabuk.YerAyir(H, appbar, a.Yer == 0, (int)Math.Ceiling((boy + Math.Min(a.Bosluk, 6)) * Olcek)); kenar = (a.Yer == 0 ? y.Ust : y.Alt) / Olcek; } // hep: pencereler çubuğun altında kalmaz
        else { Kabuk.YerBirak(H); kenar = a.Yer == 0 ? SystemParameters.WorkArea.Top : a.CubukGizle ? SystemParameters.PrimaryScreenHeight : SystemParameters.WorkArea.Bottom; }
        Left = 0; Top = a.Yer == 0 ? kenar : kenar - Height; UpdateLayout(); if (gizli) kay.Y = Gizlilik;
    }
    double Gizlilik { get { return (U.A.Yer == 0 ? -1 : 1) * (Height + 4); } }
    public void YerBirak() { Kabuk.YerBirak(H); }
    static Point FareYeri() { Kabuk.Nokta n; Kabuk.GetCursorPos(out n); return new Point(n.X / Olcek, n.Y / Olcek); }
    static double Olcek { get { return System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height / SystemParameters.PrimaryScreenHeight; } }
    bool Panel() { var y = Yeri; double o = Olcek; return Kabuk.PanelYerles(U.A.Yer == 0, (int)(y.Top * o), (int)(y.Bottom * o), (int)(tiklanan * o)); }
    void PanelBak()
    {
        if (!hizli.IsEnabled) Panel();
        centik.Visibility = gizli && !tamEkran && U.A.Centik ? Visibility.Visible : Visibility.Hidden;
        kose.Ayarla(U.A.Masaustu && !tamEkran, U.A.Yer == 0);
    }

    // ---- önizleme: üstünde biraz durunca açılır, yan simgeye geçince hemen değişir ----
    string bakilan, sustur; DateTime bakis, sonIc;
    void OnizBak()
    {
        if (suruk != null || gizli || U.Balon.IsVisible || U.Kucuk.IsVisible || U.Evrak.IsVisible) { oniz.Kapan(); bakilan = null; return; }
        var f = FareYeri(); var t = DateTime.UtcNow;
        var h = panel.IsMouseOver && Yeri.Contains(f) ? hucreler.FirstOrDefault(x => !x.O.KlasorMu && !x.O.CizgiMi && f.X >= Sol(x) && f.X < Sag(x)) : null;
        if (h == null || h.O.Id != sustur) sustur = null;
        if (h != null)
        {
            if (h.O.Id != bakilan) { bakilan = h.O.Id; bakis = t; } sonIc = t; var w = Penceresi(h.O);
            if (w.Count == 0) { if ((t - bakis).TotalMilliseconds > 100) oniz.Kapan(); }
            else if (sustur == null && (!oniz.IsVisible || oniz.O.Id != h.O.Id) && (t - bakis).TotalMilliseconds > (oniz.IsVisible ? 60 : 400) && Onizleme.Sigar(w.Count)) OnizAc(h.O, w, OrtaX(h.Kutu));
        }
        else { bakilan = null; if (oniz.Icinde(f)) sonIc = t; else if ((t - sonIc).TotalMilliseconds > 300) oniz.Kapan(); }
        if (!oniz.IsVisible) return;
        var s = Penceresi(oniz.O); if (s.Count == 0) oniz.Kapan(); else if (!s.Select(p => p.H).SequenceEqual(oniz.Acik)) { oniz.Goster(oniz.O, s.Select(p => p.H).ToList(), oniz.Orta); sonIc = t.AddSeconds(1.5); } // pencere kapandı ya da açıldı; daralınca fare dışarıda kalabilir
    }
    void OnizAc(Oge o, List<Pencere> w, double x) { sonIc = DateTime.UtcNow; oniz.Goster(o, w.Select(p => p.H).ToList(), x); }

    /// Gizlenme yalnız farenin ekrandaki yerine bakar. Kenarla çubuk arasındaki boşluk da "içeride" sayılır; yoksa açılıp kapanır durur.
    void FareBak()
    {
        bool saklan = U.A.Gorunme == 1 || tamEkran, mesgul = suruk != null || U.Balon.IsVisible || U.Kucuk.IsVisible || U.Evrak.IsVisible || oniz.IsVisible; var t = DateTime.UtcNow;
        if (!saklan || mesgul) { icerde = t; Goster(true); return; }
        var f = FareYeri(); var y = Yeri; double en = SystemParameters.PrimaryScreenHeight;
        if (gizli)
        {
            // Çentiğin kendisi de yakalasın: onun hizasında birkaç piksel daha geniş
            double cx = Left + centik.TranslatePoint(new Point(30, 0), this).X, pay = centik.IsVisible && Math.Abs(f.X - cx) < 40 ? 7 : 1;
            bool dayali = f.X >= y.Left - 40 && f.X <= y.Right + 40 && (U.A.Yer == 0 ? f.Y <= kenar + pay : f.Y >= kenar - pay - 1 && f.Y <= en);
            if (!dayali) kenarda = DateTime.MaxValue; else if (kenarda == DateTime.MaxValue) kenarda = t; else if ((t - kenarda).TotalMilliseconds > 120) { icerde = t; Goster(true); }
            return;
        }
        if (f.X >= y.Left - 16 && f.X <= y.Right + 16 && (U.A.Yer == 0 ? f.Y <= y.Bottom + 16 : f.Y >= y.Top - 16)) icerde = t;
        else if ((t - icerde).TotalMilliseconds > 500) Goster(false);
    }
    void Goster(bool g)
    {
        if (gizli == !g) return; gizli = !g; kenarda = DateTime.MaxValue;
        if (g) { Topmost = false; Topmost = true; } // tam ekran pencerenin üstüne çık
        double son = g ? 0 : Gizlilik;
        if (!SystemParameters.ClientAreaAnimation) { kay.BeginAnimation(TranslateTransform.YProperty, null); kay.Y = son; return; }
        kay.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(son, TimeSpan.FromMilliseconds(g ? 180 : 140)) { EasingFunction = new CubicEase { EasingMode = g ? EasingMode.EaseOut : EasingMode.EaseIn } });
    }

    // ---- sistem köşesi ----
    void Sistem(StackPanel s)
    {
        var ok = Uygulama.Glif(U.A.Yer == 0 ? "\uE70D" : "\uE70E", "Gizli simgeler", () => { tiklanan = FareYeri().X; U.GizliSimgeler(); }); ok.FontSize = 10; ok.Width = 24; s.Children.Add(ok);
        if (System.Windows.Forms.InputLanguage.InstalledInputLanguages.Count > 1) { dil = new TextBlock { FontSize = 12 }; var b = Uygulama.Dugme(dil, "Klavye dili", () => Kabuk.WinTusu(0x20)); b.Padding = new Thickness(6, 0, 6, 0); s.Children.Add(b); }
        var k = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var t in new[] { ag = new TextBlock(), ses = new TextBlock(), pil = new TextBlock() }) { t.FontFamily = Uygulama.GlifYazi; t.FontSize = 14; t.Margin = new Thickness(4, 0, 4, 0); k.Children.Add(t); }
        var d = Uygulama.Dugme(k, "Hızlı ayarlar", () => Kabuk.WinTusu(0x41)); d.Padding = new Thickness(4, 0, 4, 0); s.Children.Add(d); sesSayac = 0;
    }
    void AgBak()
    {
        var l = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
        bagli = l.Count > 0; kablosuz = l.Count == 0 || l.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211); SistemBak();
    }
    static void Yaz(TextBlock t, string s) { if (t != null && t.Text != s) t.Text = s; }
    void SistemBak()
    {
        var n = DateTime.Now; Yaz(saat, n.ToString("HH:mm")); Yaz(gun, n.ToString("d MMM", new System.Globalization.CultureInfo("tr-TR")));
        if (dil != null) { var d = Kabuk.Dil(); if (d != "") Yaz(dil, d); }
        if (ag == null) return;
        Yaz(ag, kablosuz ? "\uE701" : "\uE839"); ag.Opacity = bagli ? 1 : .35;
        if (sesSayac++ % 4 == 0) { int v = Kabuk.Ses(); Yaz(ses, v < 0 ? "" : v == 0 ? "\uE74F" : v < 34 ? "\uE993" : v < 67 ? "\uE994" : "\uE995"); ses.Visibility = v < 0 ? Visibility.Collapsed : Visibility.Visible; }
        var p = System.Windows.Forms.SystemInformation.PowerStatus; bool var_ = p.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery && p.BatteryLifePercent <= 1;
        pil.Visibility = var_ ? Visibility.Visible : Visibility.Collapsed; if (!var_) return;
        int y = (int)Math.Round(p.BatteryLifePercent * 10); bool fis = p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
        Yaz(pil, y == 10 ? (fis ? "\uEA93" : "\uE83F") : fis ? (y == 9 ? "\uE83E" : ((char)(0xE85A + y)).ToString()) : ((char)(0xE850 + y)).ToString());
        var tus = (Button)((FrameworkElement)pil.Parent).Parent; tus.ToolTip = "Hızlı ayarlar, pil %" + Math.Round(p.BatteryLifePercent * 100);
    }

    // ---- tıklama ve menüler ----
    void Tikla(Oge o, List<Pencere> w, double x)
    {
        if (U.Balon.Demin(o.Id)) return;
        if (o.KlasorMu) { KlasorAc(o, x, false); return; }
        if (w.Count == 0) { Kabuk.Baslat(o); return; }
        if (w.Count > 1) { if (!Onizleme.Sigar(w.Count)) PencereListesi(o, w, x); else if (!oniz.IsVisible || oniz.O.Id != o.Id) { OnizAc(o, w, x); sonIc = DateTime.UtcNow.AddSeconds(1); } return; }
        oniz.Kapan(); sustur = o.Id;
        if (w[0].H == onde && !Kabuk.Kucuk(onde)) Kabuk.Kucult(w[0].H); else Kabuk.Gec(w[0].H);
    }
    void PencereListesi(Oge o, List<Pencere> w, double x) { var m = new Balon.Menu(U.Balon); PencereSatirlari(m, w); U.Balon.Goster(o.Id, x, m); }
    void PencereSatirlari(Balon.Menu m, List<Pencere> w)
    {
        foreach (var p in w)
        {
            var h = p.H; string ad = Kabuk.Baslik(h); var d = new DockPanel();
            var k = Uygulama.Glif("\uE711", "Kapat: " + ad, () => { U.Balon.Kapan(); Kabuk.Kapat(h); }); k.FontSize = 10; DockPanel.SetDock(k, Dock.Right); d.Children.Add(k);
            var b = m.Satir(new TextBlock { Text = ad, MaxWidth = 240, TextTrimming = TextTrimming.CharacterEllipsis }, ad, () => Kabuk.Gec(h)); d.Children.Add(b); m.Children.Add(d);
        }
    }
    void OgeMenusu(Oge o, bool sabit, List<Pencere> w, double x)
    {
        var m = new Balon.Menu(U.Balon); var l = U.V.Ogeler;
        if (o.KlasorMu) { m.Ekle("Aç", () => KlasorAc(o, x, false)); m.Ekle("Adını değiştir", () => KlasorAc(o, x, true)); m.Ekle("Klasörü dağıt", () => { int i = l.IndexOf(o); l.RemoveAt(i); l.InsertRange(i, o.Ic); U.Degisti(); }); }
        else
        {
            foreach (var b in Kabuk.Atlama(o)) { m.Baslik(b.Ad); foreach (var s in b.Satirlar) if (s.Ad == null) m.Cizgi(); else m.Ekle(s.Ad, s.Ac); m.Cizgi(); }
            m.Ekle(o.Ad, () => Kabuk.Baslat(o)); // Windows'taki gibi: adı, yeni pencere açar
            if (sabit) m.Ekle("Çubuktan kaldır", () => { Dizi.Cikar(l, o); U.Degisti(); }); else if (!o.Id.StartsWith("pencere:")) m.Ekle("Çubukta tut", () => { l.Add(o); U.Degisti(); });
            if (w.Count > 0) m.Ekle(w.Count > 1 ? "Tüm pencereleri kapat" : "Pencereyi kapat", () => { foreach (var p in w) Kabuk.Kapat(p.H); });
        }
        U.Balon.Goster("menu:" + o.Id, x, m);
    }
    void GenelMenu(double x)
    {
        var m = new Balon.Menu(U.Balon);
        m.Ekle("Uygulama ekle", () => U.Kucuk.Sec()); m.Ekle("Ayarlar", () => U.Kucuk.Ayarlar()); m.Cizgi();
        m.Ekle("Görev görünümü", () => Kabuk.WinTusu(0x09)); m.Ekle("Masaüstünü göster", () => Kabuk.WinTusu(0x44));
        m.Ekle("Görev Yöneticisi", () => Kabuk.Baslat(new Oge { Id = "dosya:taskmgr.exe", Ad = "Görev Yöneticisi" })); m.Cizgi();
        m.Ekle("Görev Adası'nı kapat", () => U.Kapat()); U.Balon.Goster("genel", x, m);
    }

    void KlasorAc(Oge k, double x, bool adSec)
    {
        var s = new StackPanel { Margin = new Thickness(8) };
        var t = new TextBox { Text = k.Ad, MaxLength = 24, Background = Brushes.Transparent, Height = 28, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 80, Padding = new Thickness(6, 0, 6, 0), ToolTip = "Adını değiştir" };
        System.Windows.Automation.AutomationProperties.SetName(t, "Klasör adı");
        Action koy = () => { var y = t.Text.Trim(); if (y != "" && y != k.Ad) { k.Ad = y; U.Degisti(); } };
        t.LostKeyboardFocus += delegate { koy(); }; t.KeyDown += (o, e) => { if (e.Key == Key.Enter) { koy(); U.Balon.Kapan(); } }; s.Children.Add(t);
        var g = new WrapPanel { MaxWidth = 4 * 78 };
        foreach (var u in k.Ic)
        {
            var o = u; var w = Penceresi(o); var i = new StackPanel(); i.Children.Add(Uygulama.Resim(o, 36));
            i.Children.Add(new TextBlock { Text = o.Ad, FontSize = 12, Margin = new Thickness(0, 5, 0, 0), TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var n = new Border { Height = 3, Width = 4, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(0, 3, 0, 0), Opacity = w.Count > 0 ? .8 : 0 }; n.SetResourceReference(Border.BackgroundProperty, "Yazi"); i.Children.Add(n);
            var b = Uygulama.Dugme(i, o.Ad, () => { U.Balon.Kapan(); Tikla(o, w, x); }); b.Width = 78; b.Padding = new Thickness(4, 8, 4, 4); b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.MouseRightButtonUp += (q, e) => { e.Handled = true; OgeMenusu(o, true, w, x); }; SurukleBagla(b, o); g.Children.Add(b);
        }
        s.Children.Add(new ScrollViewer { Content = g, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.PrimaryScreenHeight * .6, Focusable = false });
        U.Balon.Goster(k.Id, x, s); if (adSec) { t.Focus(); t.SelectAll(); }
    }

    // ---- sürükleme: simgenin ortasına bırakınca klasör, arasına bırakınca sıralama ----
    Oge aday, suruk; Point basildi; SadePencere hayalet; Hucre birles; bool ekleVar; Oge ekleOnce;
    void SurukleBagla(Button b, Oge o)
    {
        b.PreviewMouseLeftButtonDown += delegate { aday = o; basildi = FareYeri(); };
        b.PreviewMouseMove += (s, e) => { if (e.LeftButton == MouseButtonState.Pressed && aday == o && suruk == null && !o.Id.StartsWith("pencere:") && (FareYeri() - basildi).Length > 6) SurukleBasla(o); };
    }
    void SurukleBasla(Oge o)
    {
        U.Balon.Tut = true;
        if (hayalet == null) { hayalet = new SadePencere(U) { SizeToContent = SizeToContent.WidthAndHeight, ShowActivated = false, IsHitTestVisible = false, Opacity = .85 }; hayalet.SourceInitialized += delegate { Kabuk.SetWindowLong(hayalet.H, -20, Kabuk.GetWindowLong(hayalet.H, -20) | 0x20 | 0x08000000); }; }
        hayalet.Content = Uygulama.Resim(o, simge + 6); hayalet.Show();
        Mouse.Capture(this, CaptureMode.Element); suruk = o; Surukle();
    }
    void Surukle()
    {
        var f = FareYeri(); hayalet.Left = f.X - hayalet.ActualWidth / 2; hayalet.Top = f.Y - hayalet.ActualHeight / 2;
        Isaretle(birles, false); birles = null; ekleVar = false; ekleOnce = null; araCizgi.Visibility = Visibility.Hidden;
        var y = Yeri; if (f.Y < y.Top - 30 || f.Y > y.Bottom + 30 || f.X < y.Left - 40 || f.X > y.Right + 40) return; // uzağa bırakmak vazgeçmektir
        var sabit = hucreler.Where(h => h.Sabit).ToList(); double cizgi = sabit.Count == 0 ? y.Left + 6 : Sag(sabit.Last());
        ekleVar = true;
        for (int i = 0; i < sabit.Count; i++)
        {
            double sol = Sol(sabit[i]), en = Sag(sabit[i]) - sol; if (f.X >= sol + en) continue;
            double oran = (f.X - sol) / en;
            if (oran > .22 && oran < .78 && sabit[i].O != suruk && !suruk.KlasorMu && !sabit[i].O.CizgiMi && !(sabit[i].O.KlasorMu && sabit[i].O.Ic.Contains(suruk))) { birles = sabit[i]; ekleVar = false; Isaretle(birles, true); return; }
            if (oran < .5) { ekleOnce = sabit[i].O; cizgi = sol; } else { ekleOnce = i + 1 < sabit.Count ? sabit[i + 1].O : null; cizgi = sol + en; }
            break;
        }
        araCizgi.Height = simge; Canvas.SetLeft(araCizgi, cizgi - Left - 1.5); Canvas.SetTop(araCizgi, y.Top - Top + (y.Height - simge) / 2); araCizgi.Visibility = Visibility.Visible;
    }
    double Sol(Hucre h) { return Left + h.Kutu.TranslatePoint(new Point(0, 0), this).X; }
    double Sag(Hucre h) { return Sol(h) + h.Kutu.ActualWidth; }
    static void Isaretle(Hucre h, bool v)
    {
        if (h == null) return; h.Kutu.RenderTransform = v ? new ScaleTransform(1.12, 1.12) : null;
        if (v) h.Kutu.SetResourceReference(Border.BackgroundProperty, "Secili"); else h.Kutu.Background = null;
    }
    void Birak(bool koy)
    {
        var o = suruk; suruk = null; aday = null; Mouse.Capture(null); hayalet.Hide(); araCizgi.Visibility = Visibility.Hidden; Isaretle(birles, false); U.Balon.Tut = false; U.Balon.Kapan();
        Oge yeni = null; if (koy && birles != null) yeni = Birlesti(birles.O, o); else if (koy && ekleVar && ekleOnce != o) Dizi.Tasi(U.V.Ogeler, o, ekleOnce);
        birles = null; if (koy) U.Degisti(); else Ciz(true);
        if (yeni != null) { var h = hucreler.First(x => x.O == yeni); KlasorAc(yeni, OrtaX(h.Kutu), true); }
    }
    /// Yeni klasör olduysa onu döndürür; var olan klasöre eklendiyse null
    Oge Birlesti(Oge hedef, Oge o) { bool vardi = hedef.KlasorMu; var k = Dizi.Birlestir(U.V.Ogeler, hedef, o); return vardi ? null : k; }

    void DosyaBirak(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return; e.Handled = true;
        foreach (var f in (string[])e.Data.GetData(DataFormats.FileDrop)) { var o = new Oge { Id = "dosya:" + f, Ad = System.IO.Path.GetFileNameWithoutExtension(f), Exe = f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? f : null }; if (Bul(o) == null) Dizi.Ekle(U.V.Ogeler, o); }
        Dispatcher.BeginInvoke(new Action(U.Degisti));
    }
}

/// Ekranın sağ köşesinde görünmeyen birkaç piksel: fare gelince ince çizgi, tıklayınca masaüstü, yeniden tıklayınca pencereler
class Kose : SadePencere
{
    readonly Border cizgi = new Border { Width = 3, Height = 36, CornerRadius = new CornerRadius(1.5), Opacity = 0, HorizontalAlignment = HorizontalAlignment.Right, IsHitTestVisible = false };
    // Üstteyken yalnız 6x6: orada büyütülmüş pencerenin kapatma düğmesi var
    readonly Border alan = new Border { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Width = 6, HorizontalAlignment = HorizontalAlignment.Right, ToolTip = "Masaüstünü göster" };
    protected override int EkStil { get { return 0x08000000; } }
    public Kose(Uygulama u) : base(u)
    {
        ShowActivated = false; Width = 6; Height = 40; cizgi.SetResourceReference(Border.BackgroundProperty, "Yazi"); Content = new Grid { Children = { cizgi, alan } };
        alan.MouseEnter += delegate { cizgi.Opacity = .9; }; alan.MouseLeave += delegate { cizgi.Opacity = 0; }; alan.MouseLeftButtonUp += delegate { Kabuk.WinTusu(0x44); };
    }
    public void Ayarla(bool var_, bool ustte)
    {
        if (!var_) { if (IsVisible) Hide(); return; }
        alan.Height = ustte ? 6 : 40; alan.VerticalAlignment = cizgi.VerticalAlignment = ustte ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        double x = SystemParameters.PrimaryScreenWidth - Width, y = ustte ? 0 : SystemParameters.PrimaryScreenHeight - Height; if (Left != x) Left = x; if (Top != y) Top = y;
        if (!IsVisible) Show();
    }
}
