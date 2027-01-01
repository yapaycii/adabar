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
    class Hucre { public Oge O; public bool Sabit; public Border Kutu, Dolgu; }

    readonly Border panel = new Border(); readonly Canvas ust = new Canvas { IsHitTestVisible = false }; readonly TranslateTransform kay = new TranslateTransform();
    readonly Border centik = new Border { Width = 60, Height = 6, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), Margin = new Thickness(28, 1, 28, 1), IsHitTestVisible = false, Visibility = Visibility.Hidden };
    readonly Rectangle araCizgi = new Rectangle { Width = 3, RadiusX = 1.5, RadiusY = 1.5, Visibility = Visibility.Hidden };
    readonly DispatcherTimer tarama = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }, fare = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }, hizli = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(12) };
    readonly List<Pencere> acik = new List<Pencere>(); readonly List<Hucre> hucreler = new List<Hucre>();
    IntPtr onde; bool tamEkran, gizli; string cizilen = ""; DateTime icerde = DateTime.UtcNow, kenarda = DateTime.MaxValue; int appbar, kabukMesaji; double kenar, simge, tiklanan; readonly Kose kose; readonly Onizleme oniz;
    TextBlock saat, gun, ses, pil, dil, ag; Button saatTus; FrameworkElement haber; bool bagli = true, kablosuz = true; int sesSayac;

    /// Hangi ekranda durduğu (piksel). Ana ekrandaki çubuk sistem köşesini ve ortak işleri de taşır
    public System.Drawing.Rectangle Ekran; readonly bool ana; IntPtr tam, panelH; Cubuk panelC;
    public Rect E { get { double o = Olcek; return new Rect(Ekran.X / o, Ekran.Y / o, Ekran.Width / o, Ekran.Height / o); } }

    public Cubuk(Uygulama u, System.Drawing.Rectangle ekran, bool ana) : base(u)
    {
        Ekran = ekran; this.ana = ana; Left = E.Left; Top = E.Top;
        ShowActivated = false; panel.RenderTransform = kay; ust.RenderTransform = kay; araCizgi.SetResourceReference(Shape.FillProperty, "Yazi"); ust.Children.Add(araCizgi);
        panel.BorderThickness = new Thickness(1); panel.SetResourceReference(Border.BorderBrushProperty, "Kenar"); Content = new Grid { Children = { panel, ust, centik } }; panel.AllowDrop = true; panel.Drop += (s, e) => DosyaBirak(e);
        PreviewMouseDown += delegate { U.Cubuk = this; U.Balon.TikKapat(); U.Kucuk.Hide(); }; PreviewMouseUp += delegate { Dispatcher.BeginInvoke(new Action(U.Balon.TikBitti), DispatcherPriority.Background); }; PreviewDragEnter += delegate { U.Cubuk = this; }; kose = new Kose(u); oniz = new Onizleme(u, this); Closing += (s, e) => e.Cancel = !Bitti;
        Deactivated += delegate { klavye = false; }; PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && klavye) { klavye = false; if (oncekiOnde != IntPtr.Zero) Kabuk.Gec(oncekiOnde); } };
        if (ana) { hizli.Tick += delegate { if (!Panel()) hizli.Stop(); }; Kabuk.OndeDegisince(() => { if (Panel()) hizli.Start(); }); }
        panel.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 2) U.Masaustu(); }; // boş yere çift tıklama: masaüstü
        panel.MouseRightButtonUp += (s, e) => { if (!e.Handled) GenelMenu(FareYeri().X); };
        MouseMove += delegate { if (suruk != null) Surukle(); }; MouseLeftButtonUp += delegate { if (suruk != null) Birak(true); }; LostMouseCapture += delegate { if (suruk != null) Birak(false); };
        SourceInitialized += delegate
        {
            appbar = Kabuk.RegisterWindowMessage("GorevAdasiYer"); kabukMesaji = Kabuk.RegisterWindowMessage("SHELLHOOK"); Kabuk.RegisterShellHookWindow(H);
            HwndSource.FromHwnd(H).AddHook(Mesaj);
        };
        Loaded += delegate { AgBak(); Tara(); tarama.Start(); fare.Start(); };
        if (ana) NetworkChange.NetworkAddressChanged += delegate { Dispatcher.BeginInvoke(new Action(AgBak)); };
        if (ana) SystemParameters.StaticPropertyChanged += (s, e) => { if (e.PropertyName == "PrimaryScreenWidth" || e.PropertyName == "PrimaryScreenHeight" || e.PropertyName == "WorkArea") Dispatcher.BeginInvoke(new Action(U.EkranBak)); };
        tarama.Tick += delegate { if (ana) U.HerSaniye(); Tara(); SistemBak(); }; fare.Tick += delegate { if (ana) U.CubukDenetle(); if (ana && Kabuk.DisariTiklandi()) { U.Balon.Kapan(); U.Kucuk.Hide(); foreach (var c in U.Cubuklar) c.oniz.Kapan(); if (!U.Evrak.Mesgul) U.Evrak.Hide(); } OnizBak(); FareBak(); PanelBak(); sonOnde = Kabuk.Onde(); };
    }
    /// Ekran çıkarılınca
    public void Yok() { tarama.Stop(); fare.Stop(); YerBirak(); foreach (var p in new SadePencere[] { oniz, kose, this }) { p.Bitti = true; p.Close(); } }
    protected override int EkStil { get { return 0x08000000; } } // tıklayınca öndeki pencerenin odağını çalmaz

    IntPtr Mesaj(IntPtr h, int m, IntPtr w, IntPtr l, ref bool isli)
    {
        if (ana && m > 0x400 && m < 0x500)
        {
            IntPtr s; int b = Kabuk.Bildirim(m, w, l, out s); if (b < 0) return IntPtr.Zero; isli = true;
            if (b > 0) Dispatcher.BeginInvoke(new Action(() => { foreach (var c in U.Cubuklar) if (b == 1) c.IlerlemeYaz(); else if (b == 2) c.Ciz(false); else c.oniz.DugmeCiz(w); }), DispatcherPriority.Background); return s;
        }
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
        var l = Kabuk.Pencereler(); acik.RemoveAll(p => !l.Contains(p.H)); if (ana) foreach (var h in Kabuk.Gelen.Keys.Except(l).ToList()) if (!Kabuk.Pencere(h)) Kabuk.Gelen.Remove(h);
        foreach (var h in l)
        {
            var p = acik.FirstOrDefault(x => x.H == h); if (p == null) acik.Add(p = new Pencere { H = h });
            // Bazı programlar kimliğini pencere açıldıktan sonra yazar; ilk birkaç turda yeniden bak
            if (p.Bakis < 4) { p.Bakis++; p.O = Kabuk.Kimlik(h, U.Yuklu); }
        }
        var f = Kabuk.Onde(); int d = Kabuk.OndekiDurum(Ekran); if (d != -1) onde = f;
        // Başka ekrana tıklamak buradaki tam ekran videoyu bitirmez
        if (d == 2) tam = f; else if (d == 0 || (tam != IntPtr.Zero && !Kabuk.TamKaplar(tam, Ekran))) tam = IntPtr.Zero; tamEkran = tam != IntPtr.Zero;
        foreach (var p in acik) if (p.H == f) p.Yanip = false;
        Ciz(false); CentikBoya();
    }
    public void ListeDegisti() { foreach (var p in acik) p.Bakis = 0; Tara(); Ciz(true); }
    /// Okunmamış sayısı: Windows'un rozeti, yoksa pencere başlığındaki "(3)"
    int Okunmamis(Oge o) { if (o.KlasorMu) return o.Ic.Sum(x => Okunmamis(x)); int n; return U.Rozet.TryGetValue(o.Id, out n) ? n : Penceresi(o).Select(p => Kabuk.BasliktakiSayi(Kabuk.Baslik(p.H), o.Ad)).DefaultIfEmpty(0).Max(); }
    /// Penceresinin bildirdiği (ilerleme, işaret); birden fazlaysa ilki
    static Bildirilen Bildirdigi(List<Pencere> w, Func<Bildirilen, bool> ne) { Bildirilen b; foreach (var p in w) if (Kabuk.Gelen.TryGetValue(p.H, out b) && ne(b)) return b; return null; }
    void IlerlemeYaz() { foreach (var h in hucreler) if (h.Dolgu != null) { var b = Bildirdigi(Penceresi(h.O), x => x.Durum > 1); if (b != null) h.Dolgu.Width = simge * b.Deger / 65535; } }
    static UIElement RozetYap(int n)
    {
        // Yazı kutusunun üst boşluğu alttakinden büyük; sayı şeklinin kendisi ortalanır
        var s = new FormattedText(n > 99 ? "99+" : n.ToString(), Soz.Kultur, FlowDirection.LeftToRight, new Typeface(Uygulama.YaziTipi, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 10.5, Brushes.Black, 1).BuildGeometry(new Point()); s = s.Clone(); s.Transform = new TranslateTransform(-s.Bounds.X, -s.Bounds.Y);
        return new Border { MinWidth = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Uygulama.Bildirim, Padding = new Thickness(4, 0, 4, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false,
            Child = new System.Windows.Shapes.Path { Data = s, Fill = new SolidColorBrush(Ayar.YaziRengi(Uygulama.Bildirim.Color)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    }
    public static bool Eslesir(Oge s, Oge p) { return s.Ayni(p) || (s.Exe != null && p.Exe != null && string.Equals(s.Exe, p.Exe, StringComparison.OrdinalIgnoreCase) && (s.Id.StartsWith("dosya:") || p.Id.StartsWith("dosya:"))); }
    /// Çubuktaki karşılığı (klasörlerin içi dahil)
    public Oge Bul(Oge u) { return U.V.Ogeler.SelectMany(x => x.KlasorMu ? x.Ic : new List<Oge> { x }).FirstOrDefault(x => Eslesir(x, u)); }
    List<Pencere> Penceresi(Oge o) { return o.KlasorMu ? o.Ic.SelectMany(Penceresi).ToList() : acik.Where(p => p.O != null && Eslesir(o, p.O)).ToList(); }

    // ---- çizim ----
    /// Ekrandaki yeri (gizli değilken)
    public Rect Yeri { get { if (U.A.WinCubuk) return new Rect(Left, Top, ActualWidth, Height); double w = panel.ActualWidth, x = U.A.Tam ? 0 : U.A.Hiza == 0 ? 8 : U.A.Hiza == 1 ? (Width - w) / 2 : Width - w - 8; return new Rect(E.Left + x, U.A.Ustte ? kenar + Bosluk : kenar - Bosluk - panel.ActualHeight, w, panel.ActualHeight); } }
    int Bosluk { get { return U.A.Tam ? 0 : U.A.Bosluk; } }
    public void Yenile() { Ciz(true); }

    static string Imza(List<Pencere> w) { var i = Bildirdigi(w, x => x.Durum > 0); var s = Bildirdigi(w, x => x.Isaret != null); return (i == null ? "" : "%" + i.Durum) + (s == null ? "" : "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s.Isaret)); }
    void Ciz(bool zorla)
    {
        if (suruk != null) return;
        bool win = U.A.WinCubuk, acikRenk = win && Kabuk.WinAcik, muz = U.A.Muzik && U.Muzik.Var; var fazla = new List<Oge>(); if (U.ListeHazir && !win) foreach (var p in acik) if (p.O != null && Bul(p.O) == null && !fazla.Any(x => Eslesir(x, p.O))) fazla.Add(p.O);
        var sabitler = win ? U.V.Ogeler.Where(o => o.KlasorMu).ToList() : U.V.Ogeler; var hepsi = sabitler.Concat(fazla).ToList();
        string im = string.Join("|", hepsi.Select(o => { var w = Penceresi(o); return o.Id + ":" + (o.KlasorMu || o.CizgiMi ? 0 : Kabuk.SimgeNo(o.Id)) + ":" + Math.Min(w.Count, 3) + (w.Any(p => p.H == onde) ? "*" : "") + (w.Any(p => p.Yanip) ? "!" : "") + Okunmamis(o) + Imza(w); })) + (win ? acikRenk ? "|a" : "|k" : "") + (muz ? "|" + U.Muzik.P.Imza : "");
        if (!zorla && im == cizilen) return; cizilen = im;

        var a = U.A; WinRenk(win, acikRenk); if (!win) Width = E.Width;
        // Sığmazsa simgeler küçülür, hiçbir uygulama kaybolmaz
        simge = Math.Min(a.Simge, Math.Max(14, (Width - 370) / Math.Max(1, hepsi.Count) - 18));
        if (win) simge = 24;
        hucreler.Clear(); var s = new StackPanel { Orientation = Orientation.Horizontal }; bool tam = a.Tam && !win, sistem = a.Sistem && ana && !win, saatVar = a.Saat && !win; var sag = tam ? new StackPanel { Orientation = Orientation.Horizontal } : s;
        if (a.Baslat && !win) { var b = Hucrele(Uygulama.Dugme(WinSimgesi(simge * .62), Soz.C("Başlat"), () => Kabuk.WinTusu(0))); b.Width = simge + 16; b.Height = simge + 16; b.PreviewMouseRightButtonDown += delegate { baslatKapandi = baslatMenu != IntPtr.Zero && sonOnde == baslatMenu; baslatMenu = IntPtr.Zero; }; b.MouseRightButtonUp += (o, e) => { e.Handled = true; if (baslatKapandi) baslatKapandi = false; else BaslatMenusu(); }; s.Children.Add(b); }
        foreach (var o in sabitler) s.Children.Add(o.CizgiMi ? CizgiYap(o) : HucreYap(o, true));
        foreach (var o in fazla) s.Children.Add(HucreYap(o, false));
        if (hepsi.Count == 1 && !win) s.Children.Add(new TextBlock { Text = Soz.C("Sağ tıkla, uygulama ekle"), Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
        saat = gun = ses = pil = dil = ag = null;
        bool cep = EvrakPencere.Acik(a).Contains(true), bugun = a.Bugun && Bugun.Var(U);
        if (!tam && !win && (sistem || saatVar || cep || bugun || muz) && !(hucreler.Count > 0 && s.Children[s.Children.Count - 1] == hucreler.Last().Kutu)) s.Children.Add(Ayrac());
        cepSimge = null; if (muz) sag.Children.Add(MuzikYap()); if (bugun) sag.Children.Add(BugunYap());
        if (cep) sag.Children.Add(CepYap());
        if (sistem) Sistem(sag);
        if (win && s.Children.Count == 0) s.Children.Add(Uygulama.Dugme(MenuSimge.Ciz(Ikonlar.Ayarlar), Soz.C("AdaBar ayarları"), () => U.Kucuk.Ayarlar())); // her şey kapalıyken de ayara ulaşılsın
        if (saatVar)
        {
            saat = new TextBlock { FontSize = 13, TextAlignment = TextAlignment.Right }; gun = new TextBlock { FontSize = 12, Opacity = .75, TextAlignment = TextAlignment.Right };
            var k = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Orientation = simge < 24 ? Orientation.Horizontal : Orientation.Vertical }; k.Children.Add(saat); k.Children.Add(gun); if (simge < 24) saat.Margin = new Thickness(0, 0, 6, 0);
            var ks = new StackPanel { Orientation = Orientation.Horizontal }; ks.Children.Add(k); haber = new Ellipse { Width = 7, Height = 7, Fill = Uygulama.Bildirim, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed }; ks.Children.Add(haber);
            var b = saatTus = Uygulama.Dugme(ks, Soz.C("Bildirimler ve takvim"), () => { U.GorulenBildirim = Kabuk.YeniBildirim; Kabuk.WinTusu(0x4E); SistemBak(); }); b.Padding = new Thickness(8, 0, 8, 0); sag.Children.Add(b);
            AyarMenusu(b, "saat", Ikonlar.Tarih, "Tarih ve saat ayarları", "dateandtime", Ikonlar.Bildirim, "Bildirim ayarları", "notifications");
        }
        FrameworkElement ic = tam ? (FrameworkElement)TamYap(s, sag, a.Hiza) : s; ic.Margin = win ? new Thickness(4, 0, 4, 0) : new Thickness(5, 4, 5, 4); ic.Effect = win ? null : U.Golge(); ic.VerticalAlignment = win ? VerticalAlignment.Center : VerticalAlignment.Stretch; KeyboardNavigation.SetDirectionalNavigation(ic, KeyboardNavigationMode.Cycle);
        panel.Child = ic; panel.Background = win ? Tiklanir : U.SaydamZemin(); panel.HorizontalAlignment = a.Tam || win ? HorizontalAlignment.Stretch : (HorizontalAlignment)a.Hiza;
        SistemBak(); Yerles();
    }
    static readonly Brush Tiklanir = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)); // görünmez ama boş yeri de sağ tıklanır
    /// Windows çubuğunun üstündeyken yazı ve simgeler onun rengine uyar, seçilen temaya değil
    void WinRenk(bool win, bool acik)
    {
        var y = acik ? Color.FromRgb(27, 27, 27) : Colors.White; Action<string, byte> koy = (ad, opak) => { if (win) Resources[ad] = new SolidColorBrush(Color.FromArgb(opak, y.R, y.G, y.B)); else Resources.Remove(ad); };
        koy("Yazi", 255); koy("Ust", 30); koy("Secili", 60); koy("VurguUst", 30); koy("Vurgu", 46);
    }
    /// Bütün genişlikte: uygulamalar hizaya göre, saat ve sistem simgeleri hep sağda. Ortadayken sığmazsa uygulamalar sola kayar, üst üste binmez
    static Grid TamYap(StackPanel uyg, StackPanel sag, int hiza)
    {
        var yildiz = new GridLength(1, GridUnitType.Star); var g = new Grid(); var son = new ColumnDefinition { Width = hiza == 2 ? GridLength.Auto : yildiz };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = hiza == 0 ? GridLength.Auto : yildiz }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(son);
        sag.HorizontalAlignment = HorizontalAlignment.Right; sag.SizeChanged += (o, e) => son.MinWidth = e.NewSize.Width; Grid.SetColumn(uyg, 1); Grid.SetColumn(sag, 2); g.Children.Add(uyg); g.Children.Add(sag); return g;
    }
    static Button Hucrele(Button b) { b.SetResourceReference(StyleProperty, "Hucre"); return b; }
    static UIElement Ayrac() { var c = new Border { Width = 1, Margin = new Thickness(5, 8, 5, 8) }; c.SetResourceReference(Border.BackgroundProperty, "Secili"); return c; }
    /// Sabit uygulamalarla açık programların arasındaki çizgi. Yerinde durur; uygulamalar iki yanına sürüklenir
    UIElement CizgiYap(Oge o)
    {
        var c = new Border { Width = 1, Height = simge * .9, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; c.SetResourceReference(Border.BackgroundProperty, "Secili");
        var h = new Hucre { O = o, Sabit = true, Kutu = new Border { Width = 15, Height = simge + 14, Child = c } }; hucreler.Add(h); return h.Kutu;
    }
    public const string AdaCizimi = "M2,16.5 q2,-2 4,0 t4,0 4,0 4,0 M4.5,13 q5.5,-6 11,0 M10,10 V4 M10,4 q-3.5,-1.500 -5,1.500 M10,4 q3.500,-1.500 5,1.500";
    public static Path Cizim(string d)
    {
        var y = new Path { Data = Geometry.Parse(d), StrokeThickness = 1.3, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Width = 20, Height = 20 };
        y.SetResourceReference(Shape.StrokeProperty, "Yazi"); return y;
    }
    /// Notlar, Pano ve Evrak Çekmecesi: tıkla aç, üstüne belge bırak
    UIElement CepYap()
    {
        cepSimge = new Viewbox { Child = Cizim("M3,4 L4.6,1.5 H15.4 L17,4 M3,4 H17 V16.5 A1.5,1.5 0 0 1 15.5,18 H4.5 A1.5,1.5 0 0 1 3,16.5 Z M3,11 H17 M8,7.5 H12 M8,14.5 H12"), Width = 18, Height = 18 };
        var g = new Grid { Width = 32, Height = simge + 14, Background = Brushes.Transparent }; g.Children.Add(cepSimge);
        if (U.A.Cekmece && U.Evrak.E.Nokta(DateTime.Now)) g.Children.Add(new Ellipse { Width = 7, Height = 7, Fill = Uygulama.Bildirim, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 3, 0) });
        var acik = EvrakPencere.Acik(U.A); var adlar = new[] { "Notlar", "Pano", "Çekmece" }.Select(x => Soz.C(x)).ToArray();
        Button b = null; b = Uygulama.Dugme(g, string.Join(", ", adlar.Where((x, i) => acik[i])), () => { U.Evrak.Orta = OrtaX(b); if (U.Evrak.IsVisible) U.Evrak.Hide(); else U.Evrak.Ac(); }); b.Padding = new Thickness(0);
        b.MouseRightButtonUp += (s, e) =>
        {
            e.Handled = true; var m = new Balon.Menu(U.Balon); for (int i = 0; i < 3; i++) { int n = i; if (acik[i]) m.Ekle(new[] { Ikonlar.Not, Ikonlar.Pano, Ikonlar.Cekmece }[i], adlar[i], () => { U.Evrak.Orta = OrtaX(b); U.Evrak.Ac(n); }); }
            m.Cizgi(); if (U.A.Cekmece) m.Ekle(Ikonlar.KlasorAc, Soz.C("Çekmece klasörünü aç"), () => { System.IO.Directory.CreateDirectory(U.Evrak.E.Klasor); System.Diagnostics.Process.Start("explorer.exe", "\"" + U.Evrak.E.Klasor + "\""); });
            m.Ekle(Ikonlar.Sekmeler, Soz.C("Sekmeleri seç"), () => U.Kucuk.Ayarlar(3)); U.Balon.Goster("menu:cep", OrtaX(b), m);
        };
        if (!U.A.Cekmece) return b; b.AllowDrop = true;
        DragEventHandler ust = (s, e) => { e.Handled = true; bool v = EvrakPencere.Uygun(e.Data); e.Effects = v ? DragDropEffects.Copy : DragDropEffects.None; if (v) b.SetResourceReference(BackgroundProperty, "Secili"); };
        b.DragEnter += ust; b.DragOver += ust; b.DragLeave += delegate { b.Background = Brushes.Transparent; };
        b.Drop += (s, e) => { b.Background = Brushes.Transparent; U.Evrak.Orta = OrtaX(b); U.Evrak.Birak(e); }; return b;
    }
    Viewbox cepSimge;
    /// Panodan seçilen yeniden kopyalandı: düğmede kısa süre tik görünür
    public void KopyaIsareti()
    {
        var v = cepSimge; if (v == null) return; var eski = v.Child; v.Child = Cizim("M4,10.5 L8.5,15 L16.5,6");
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) }; t.Tick += delegate { t.Stop(); v.Child = eski; }; t.Start();
    }
    /// Hedef Adaları ile Nereye Gitti'nin bugünkü özeti
    UIElement BugunYap()
    {
        var g = new Grid { Width = 32, Height = simge + 14, Background = Brushes.Transparent }; g.Children.Add(new Viewbox { Child = Cizim(AdaCizimi), Width = 18, Height = 18 });
        Button b = null; b = Uygulama.Dugme(g, Soz.C("Bugün"), () => { if (!U.Balon.Demin("bugun")) U.Balon.Goster("bugun", OrtaX(b), Bugun.Govde(U, o => { U.Balon.Kapan(); var w = Penceresi(o); if (w.Count > 0) Kabuk.Gec(w[0].H); else Kabuk.Baslat(o); })); }); b.Padding = new Thickness(0); return b;
    }
    /// Çalan parça: tıkla düğmeler açılsın, orta tuş duraklatır, tekerlek sesi değiştirir
    UIElement MuzikYap()
    {
        var p = U.Muzik.P; Button b = null; b = Uygulama.Dugme(U.Muzik.Yazi(), p.Ad + (p.Sanatci == "" ? "" : "\n" + p.Sanatci), () => { if (!U.Balon.Demin("muzik")) U.Balon.Goster("muzik", OrtaX(b), U.Muzik.Govde()); }); b.Padding = new Thickness(7, 0, 7, 0);
        b.MouseWheel += (o, e) => { e.Handled = true; Kabuk.SesTusu((byte)(e.Delta > 0 ? 0xAF : 0xAE)); SesBak(); }; b.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) U.Muzik.Bas(0); }; return b;
    }
    /// Dişli ve sağ üstünde yeşil nokta: yeni sürüm var
    static FrameworkElement AyarSimgesi()
    {
        var n = Uygulama.Nokta("YYesil", ""); n.HorizontalAlignment = HorizontalAlignment.Right; n.VerticalAlignment = VerticalAlignment.Top; n.Margin = new Thickness(0, -3, -3, 0);
        return new Grid { Height = 18, Background = Brushes.Transparent, Children = { new Grid { Width = 18, Height = 18, Children = { MenuSimge.Ciz(Ikonlar.Ayarlar), n } } } };
    }
    // Windows, Başlat'ın sağ tık menüsünü tıklama başlayınca kendisi kapatır; aynı tıklama onu yeniden açmasın
    IntPtr baslatMenu, sonOnde; bool baslatKapandi;
    void BaslatMenusu()
    {
        var once = Kabuk.Onde(); int n = 0; Kabuk.WinTusu(0x58); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        t.Tick += delegate { var f = Kabuk.Onde(); if (f != IntPtr.Zero && f != once) { baslatMenu = f; t.Stop(); } else if (++n > 10) t.Stop(); }; t.Start();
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
        bool onda = w.Any(p => p.H == onde), yanip = w.Any(p => p.Yanip); int okunmamis = Okunmamis(o); if (okunmamis > 0) g.Children.Add(RozetYap(okunmamis));
        var isaret = Bildirdigi(w, x => x.Isaret != null); if (isaret != null) g.Children.Add(new Image { Source = isaret.Isaret, Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 1, 4) });
        var iler = Bildirdigi(w, x => x.Durum > 0); string is_ = "";
        if (iler != null)
        {
            // İndirme, kopyalama gibi işler: simgenin altındaki işaret dolan çizgi olur
            var yol = new Border { Width = simge, Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center }; yol.SetResourceReference(Border.BackgroundProperty, "Secili"); bool hata = iler.Durum == 4, durdu = iler.Durum == 8; is_ = Soz.C(hata ? ", hata" : durdu ? ", durdu" : ", sürüyor");
            h.Dolgu = new Border { Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, Width = iler.Durum == 1 ? simge : simge * iler.Deger / 65535}; h.Dolgu.SetResourceReference(Border.BackgroundProperty, hata ? "YMercan" : durdu ? "YKontrol" : "YTurkuaz"); yol.Child = h.Dolgu; g.Children.Add(yol);
            if (iler.Durum == 1 && SystemParameters.ClientAreaAnimation) h.Dolgu.BeginAnimation(OpacityProperty, new DoubleAnimation(1, .25, TimeSpan.FromMilliseconds(800)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }
        else if (w.Count > 0)
        {
            var n = new Border { Height = 3, Width = onda ? 14 : 4, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 1), Opacity = onda || yanip ? 1 : .6 };
            if (yanip) { n.Width = 14; n.Background = Uygulama.Bildirim; } else n.SetResourceReference(Border.BackgroundProperty, "Yazi");
            g.Children.Add(n);
        }
        h.Kutu = new Border { Child = g, CornerRadius = new CornerRadius(8), RenderTransformOrigin = new Point(.5, .5) };
        string ad = o.Ad + (w.Count > 1 ? string.Format(Soz.C(" ({0} pencere)"), w.Count) : "") + (okunmamis > 0 ? string.Format(Soz.C(", {0} okunmamış"), okunmamis) : "") + is_;
        var b = Hucrele(Uygulama.Dugme(h.Kutu, ad, () => Tikla(o, w, OrtaX(h.Kutu)))); if (w.Count > 0 && !o.KlasorMu) b.ToolTip = null; // önizleme zaten adını yazıyor
        if (onda && !o.KlasorMu) b.SetResourceReference(BackgroundProperty, "Vurgu");
        b.KeyDown += (x, e) => { if (e.Key == Key.Apps || (e.SystemKey == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift)) { e.Handled = true; OgeMenusu(o, sabit, w, OrtaX(h.Kutu)); } };
        b.MouseRightButtonUp += (x, e) => { e.Handled = true; OgeMenusu(o, sabit, w, OrtaX(h.Kutu)); };
        b.PreviewMouseDown += (x, e) => { if (e.ChangedButton == MouseButton.Middle && !o.KlasorMu) Kabuk.Baslat(o); };
        // Taşınan dosya simgede beklerse uygulama öne gelir; birden fazla penceresi varsa önizleme açılır
        b.AllowDrop = true; var surme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; b.DragEnter += delegate { surme.Start(); }; b.DragLeave += delegate { surme.Stop(); }; b.Drop += delegate { surme.Stop(); };
        surme.Tick += delegate { surme.Stop(); var l = Penceresi(o); if (o.KlasorMu || l.Count == 0) return; if (l.Count == 1 || !oniz.Sigar(l.Count)) Kabuk.Gec(l[0].H); else { OnizAc(o, l, OrtaX(h.Kutu)); sonIc = DateTime.UtcNow.AddSeconds(3); } };
        Canlandir(b, r, o, w.Count == 0 && !o.KlasorMu); SurukleBagla(b, o); hucreler.Add(h); return b;
    }
    string buyuk; // üstünde durulan simge; çubuk o sırada yeniden çizilirse simge büyük başlar, zıplamaz
    /// Simge üstüne gelince biraz büyür, basınca çöker, uygulama açılırken bir kez hoplar. Windows'ta animasyonlar kapalıysa hiçbiri olmaz
    void Canlandir(Button b, FrameworkElement r, Oge o, bool acilacak)
    {
        if (!SystemParameters.ClientAreaAnimation) return; bool ust = o.Id == buyuk && panel.IsMouseOver;
        var s = new ScaleTransform(ust ? 1.12 : 1, ust ? 1.12 : 1); var y = new TranslateTransform(); r.RenderTransform = new TransformGroup { Children = { s, y } }; r.RenderTransformOrigin = new Point(.5, 1);
        Action<double, int> boy = (k, ms) => { var a = new DoubleAnimation(k, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase() }; s.BeginAnimation(ScaleTransform.ScaleXProperty, a); s.BeginAnimation(ScaleTransform.ScaleYProperty, a); };
        b.MouseEnter += delegate { buyuk = o.Id; boy(1.12, 120); }; b.MouseLeave += delegate { if (buyuk == o.Id) buyuk = null; boy(1, 160); };
        b.PreviewMouseLeftButtonDown += delegate { boy(.9, 70); }; b.PreviewMouseLeftButtonUp += delegate { boy(b.IsMouseOver ? 1.12 : 1, 160); };
        if (acilacak) b.Click += delegate { y.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, (U.A.Ustte ? 1 : -1) * Math.Min(7, simge * .25), TimeSpan.FromMilliseconds(150)) { AutoReverse = true, EasingFunction = new QuadraticEase() }); };
    }
    double OrtaX(FrameworkElement e) { return Left + e.TranslatePoint(new Point(e.ActualWidth / 2, 0), this).X; }

    // ---- yer ----
    void Yerles()
    {
        if (H == IntPtr.Zero) return; if (U.A.WinCubuk) { WinYerles(); return; } panel.Visibility = Visibility.Visible;
        var a = U.A; panel.VerticalAlignment = a.Ustte ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        panel.Margin = new Thickness(a.Tam || a.Hiza == 1 ? 0 : 8, a.Ustte ? Bosluk : 0, a.Tam || a.Hiza == 1 ? 0 : 8, a.Yer == 1 ? Bosluk : 0); panel.BorderThickness = a.Tam ? new Thickness(0, a.Yer, 0, 1 - a.Yer) : new Thickness(1);
        panel.Measure(new Size(Width, 200)); double boy = panel.DesiredSize.Height; Height = boy + 4; // DesiredSize kenar boşluğunu içerir
        panel.CornerRadius = new CornerRadius(a.Tam ? 0 : Math.Min(a.Kose, (boy - Bosluk) / 2));
        CentikBoya();
        centik.HorizontalAlignment = panel.HorizontalAlignment; centik.VerticalAlignment = panel.VerticalAlignment;
        if (a.Gorunme == 0) { var y = Kabuk.YerAyir(H, appbar, a.Ustte, (int)Math.Ceiling((boy + Math.Min(Bosluk, 6)) * Olcek), Ekran); kenar = (a.Ustte ? y.Ust : y.Alt) / Olcek; } // hep: pencereler çubuğun altında kalmaz
        else { Kabuk.YerBirak(H); var ca = Kabuk.CalismaAlani(Ekran); kenar = a.Ustte ? ca.Top / Olcek : a.CubukGizle ? E.Bottom : ca.Bottom / Olcek; }
        Left = E.Left; Top = a.Ustte ? kenar : kenar - Height; UpdateLayout(); if (gizli) kay.Y = Gizlilik;
    }
    // ---- Windows çubuğunun üstünde ----
    // shortcut: Windows'un uygulama simgeleri saate kadar uzanırsa son simgeler altımızda kalır; yakınan olursa simgelerin sağ kenarı ölçülmeli
    Kabuk.Dort winYer; int winSag;
    void WinYerles()
    {
        Kabuk.YerBirak(H); Goster(true); panel.Margin = new Thickness(0); panel.BorderThickness = new Thickness(0); panel.CornerRadius = new CornerRadius(0); panel.VerticalAlignment = VerticalAlignment.Stretch;
        if (!Kabuk.WinYeri(out winYer, out winSag)) return; double o = Olcek;
        panel.Measure(new Size(E.Width, 200)); Width = Math.Ceiling(panel.DesiredSize.Width); Height = (winYer.Alt - winYer.Ust) / o; Left = winSag / o - Width; Top = winYer.Ust / o; UpdateLayout();
    }
    /// Saat bölümü genişleyince, çubuk kayınca ya da tam ekranda yerini ve görünmesini günceller
    void WinBak()
    {
        Kabuk.Dort c; int sag; bool v = Kabuk.WinYeri(out c, out sag) && c.Ust < Ekran.Bottom - 8 && !tamEkran; panel.Visibility = v ? Visibility.Visible : Visibility.Hidden; if (!v) return;
        if (suruk == null && (!c.Equals(winYer) || sag != winSag)) WinYerles(); Kabuk.WinUstu(H);
    }
    /// Çubuk gizliyken bir uygulama dikkat isterse çentik bildirim rengini alır. İnce kenarı kendi rengine zıttır: siyah çentik koyu pencerede kaybolmaz
    void CentikBoya()
    {
        var c = acik.Any(p => p.Yanip) ? Uygulama.Bildirim.Color : U.A.CentikRenk == "" ? Ayar.YaziRengi(U.Zemin) : Ayar.Renge(U.A.CentikRenk); var b = centik.Background as SolidColorBrush; if (b != null && b.Color == c) return;
        centik.Background = new SolidColorBrush(c); var k = Ayar.YaziRengi(c); centik.BorderBrush = new SolidColorBrush(Color.FromArgb(120, k.R, k.G, k.B));
    }
    double Gizlilik { get { return (U.A.Ustte ? -1 : 1) * (Height + 4); } }
    public void YerBirak() { Kabuk.YerBirak(H); }
    static Point FareYeri() { Kabuk.Nokta n; Kabuk.GetCursorPos(out n); return new Point(n.X / Olcek, n.Y / Olcek); }
    public static double Olcek { get { return System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height / SystemParameters.PrimaryScreenHeight; } }
    /// Panel hangi ekranda açıldıysa o ekrandaki çubuğun yanına konur
    bool Panel()
    {
        if (U.A.WinCubuk) { Kabuk.PanelGeri(); Kabuk.PanelBirak(); return false; }
        var h = Kabuk.Onde(); if (h != panelH) { panelH = h; var p = Kabuk.PencereOrtasi(h); panelC = U.Cubuklar.FirstOrDefault(c => c.Ekran.Contains(p)) ?? (Kabuk.Ekranlar().Any(e => e.Contains(p)) ? null : this); }
        if (panelC == null) { Kabuk.PanelBirak(); return false; } return panelC.Panelle(tiklanan);
    }
    bool Panelle(double tiklanan) { var y = Yeri; double o = Olcek; return Kabuk.PanelYerles(Ekran, U.A.Ustte, (int)(y.Top * o), (int)(y.Bottom * o), (int)(tiklanan * o)); }
    void PanelBak()
    {
        if (ana && !hizli.IsEnabled) Panel();
        centik.Visibility = gizli && !tamEkran && U.A.Centik ? Visibility.Visible : Visibility.Hidden;
        kose.Ayarla(U.A.Masaustu && !U.A.WinCubuk && !tamEkran, U.A.Ustte, E);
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
            else if (sustur == null && (!oniz.IsVisible || oniz.O.Id != h.O.Id) && (t - bakis).TotalMilliseconds > (oniz.IsVisible ? 60 : 400) && oniz.Sigar(w.Count)) OnizAc(h.O, w, OrtaX(h.Kutu));
        }
        else { bakilan = null; if (oniz.Icinde(f)) sonIc = t; else if ((t - sonIc).TotalMilliseconds > 300) oniz.Kapan(); }
        if (!oniz.IsVisible) return;
        var s = Penceresi(oniz.O); if (s.Count == 0) oniz.Kapan(); else if (!s.Select(p => p.H).SequenceEqual(oniz.Acik)) { oniz.Goster(oniz.O, s.Select(p => p.H).ToList(), oniz.Orta); sonIc = t.AddSeconds(1.5); } // pencere kapandı ya da açıldı; daralınca fare dışarıda kalabilir
    }
    void OnizAc(Oge o, List<Pencere> w, double x) { sonIc = DateTime.UtcNow; oniz.Goster(o, w.Select(p => p.H).ToList(), x); }

    /// Başlat, takvim ya da hızlı ayarlar bu ekranda açıkken çubuk gizlenmez
    bool PanelBurada { get { return Kabuk.PanelAcik && Ekran.Contains(Kabuk.PencereOrtasi(Kabuk.Onde())); } }
    /// Gizlenme yalnız farenin ekrandaki yerine bakar. Kenarla çubuk arasındaki boşluk da "içeride" sayılır; yoksa açılıp kapanır durur.
    void FareBak()
    {
        if (U.A.WinCubuk) { WinBak(); return; }
        bool saklan = U.A.Gorunme == 1 || tamEkran, mesgul = suruk != null || klavye || oniz.IsVisible || (U.Cubuk == this && (U.Balon.IsVisible || U.Kucuk.IsVisible || U.Evrak.IsVisible)) || PanelBurada; var t = DateTime.UtcNow;
        if (!saklan || mesgul) { icerde = t; Goster(true); return; }
        var f = FareYeri(); var y = Yeri; var e = E; bool burada = f.Y >= e.Top - 1 && f.Y <= e.Bottom + 1;
        if (gizli)
        {
            // Çentiğin kendisi de yakalasın: onun hizasında birkaç piksel daha geniş
            double cx = Left + centik.TranslatePoint(new Point(30, 0), this).X, pay = centik.IsVisible && Math.Abs(f.X - cx) < 40 ? 7 : 1;
            bool dayali = burada && f.X >= y.Left - 40 && f.X <= y.Right + 40 && (U.A.Ustte ? f.Y <= kenar + pay : f.Y >= kenar - pay - 1);
            if (!dayali) kenarda = DateTime.MaxValue; else if (kenarda == DateTime.MaxValue) kenarda = t; else if ((t - kenarda).TotalMilliseconds > 120) { icerde = t; Goster(true); }
            return;
        }
        if (burada && f.X >= y.Left - 16 && f.X <= y.Right + 16 && (U.A.Ustte ? f.Y <= y.Bottom + 16 : f.Y >= y.Top - 16)) icerde = t;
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
        var ok = Uygulama.Glif(Ikonlar.Asagi, Soz.C("Gizli simgeler"), () => { tiklanan = FareYeri().X; U.GizliSimgeler(); }, 14); ok.Width = 24; if (U.A.Yer == 1) ok.LayoutTransform = new ScaleTransform(1, -1); s.Children.Add(ok);
        if (System.Windows.Forms.InputLanguage.InstalledInputLanguages.Count > 1) { dil = new TextBlock { FontSize = 13 }; var b = Uygulama.Dugme(dil, Soz.C("Klavye dili"), () => Kabuk.WinTusu(0x20)); b.Padding = new Thickness(6, 0, 6, 0); s.Children.Add(b); }
        var k = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var t in new[] { ag = new TextBlock(), ses = new TextBlock(), pil = new TextBlock() }) { t.FontFamily = Uygulama.GlifYazi; t.FontSize = 14; t.Margin = new Thickness(4, 0, 4, 0); k.Children.Add(t); }
        var d = Uygulama.Dugme(k, Soz.C("Hızlı ayarlar"), () => Kabuk.WinTusu(0x41)); d.Padding = new Thickness(4, 0, 4, 0); s.Children.Add(d); sesSayac = 0;
        d.MouseWheel += (o, e) => { e.Handled = true; Kabuk.SesTusu((byte)(e.Delta > 0 ? 0xAF : 0xAE)); SesBak(); }; d.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) { Kabuk.SesTusu(0xAD); SesBak(); } };
        AyarMenusu(d, "sistem", Ikonlar.Karistirici, "Ses karıştırıcısı", "apps-volume", Ikonlar.Ses, "Ses ayarları", "sound", Ikonlar.Ag, "Ağ ayarları", "network-status", Ikonlar.Pil, "Güç ve pil ayarları", "powersleep");
    }
    /// Sağ tıkta Windows ayarlarının ilgili sayfaları: simge, ad, sayfa, simge, ad, sayfa...
    void AyarMenusu(Button b, string anahtar, params string[] l)
    {
        b.MouseRightButtonUp += (o, e) => { e.Handled = true; var m = new Balon.Menu(U.Balon); for (int i = 0; i < l.Length; i += 3) { var sayfa = l[i + 2]; m.Ekle(l[i], Soz.C(l[i + 1]), () => Kabuk.WindowsAyari(sayfa)); } U.Balon.Goster("menu:" + anahtar, OrtaX(b), m); };
    }
    /// Ses tuşu etkisini göstersin diye biraz sonra
    void SesBak() { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) }; t.Tick += delegate { t.Stop(); sesSayac = 0; SistemBak(); }; t.Start(); }
    void AgBak()
    {
        var l = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0).ToList();
        bagli = l.Count > 0; kablosuz = l.Count == 0 || l.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211); SistemBak();
    }
    static void Yaz(TextBlock t, string s) { if (t != null && t.Text != s) t.Text = s; }
    void SistemBak()
    {
        var n = DateTime.Now; Yaz(saat, n.ToString("t")); Yaz(gun, n.ToString("d MMM", Soz.Kultur));
        if (saat != null) { haber.Visibility = U.GorulenBildirim >= 0 && Kabuk.YeniBildirim > U.GorulenBildirim ? Visibility.Visible : Visibility.Collapsed; string ad = n.ToString("D", Soz.Kultur) + (haber.Visibility == Visibility.Visible ? "\n" + Soz.C("Yeni bildirim var") : ""); if (!ad.Equals(saatTus.ToolTip)) saatTus.ToolTip = ad; }
        if (dil != null) { var d = Kabuk.Dil(); if (d != "") Yaz(dil, d); }
        if (ag == null) return;
        Yaz(ag, kablosuz ? "\uE701" : "\uE839"); ag.Opacity = bagli ? 1 : .35;
        if (sesSayac++ % 4 == 0) { int v = Kabuk.Ses(); Yaz(ses, v < 0 ? "" : v == 0 ? "\uE74F" : v < 34 ? "\uE993" : v < 67 ? "\uE994" : "\uE995"); ses.Visibility = v < 0 ? Visibility.Collapsed : Visibility.Visible; }
        var p = System.Windows.Forms.SystemInformation.PowerStatus; bool var_ = p.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery && p.BatteryLifePercent <= 1;
        pil.Visibility = var_ ? Visibility.Visible : Visibility.Collapsed; if (!var_) return;
        int y = (int)Math.Round(p.BatteryLifePercent * 10); bool fis = p.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
        Yaz(pil, y == 10 ? (fis ? "\uEA93" : "\uE83F") : fis ? (y == 9 ? "\uE83E" : ((char)(0xE85A + y)).ToString()) : ((char)(0xE850 + y)).ToString());
        var tus = (Button)((FrameworkElement)pil.Parent).Parent; tus.ToolTip = string.Format(Soz.C("Hızlı ayarlar, pil %{0}"), Math.Round(p.BatteryLifePercent * 100));
    }

    // ---- tıklama ve menüler ----
    void Tikla(Oge o, List<Pencere> w, double x)
    {
        if (U.Balon.Demin(o.Id)) return;
        if (o.KlasorMu) { KlasorAc(o, x, false); return; }
        var tus = Keyboard.Modifiers; if ((tus & ModifierKeys.Shift) != 0) { oniz.Kapan(); sustur = o.Id; Kabuk.Baslat(o, (tus & ModifierKeys.Control) != 0); return; } // Windows'taki gibi: Shift yeni pencere, Ctrl+Shift yönetici olarak
        if (w.Count > 1 && (tus & ModifierKeys.Control) != 0) { oniz.Kapan(); sustur = o.Id; Sonraki(w); return; }
        if (w.Count == 0) { Kabuk.Baslat(o); return; }
        if (w.Count > 1) { if (!oniz.Sigar(w.Count)) PencereListesi(o, w, x); else if (!oniz.IsVisible || oniz.O.Id != o.Id) { OnizAc(o, w, x); sonIc = DateTime.UtcNow.AddSeconds(1); } return; }
        oniz.Kapan(); sustur = o.Id;
        if (w[0].H == onde && !Kabuk.Kucuk(onde)) Kabuk.Kucult(w[0].H); else Kabuk.Gec(w[0].H);
    }
    void PencereListesi(Oge o, List<Pencere> w, double x) { var m = new Balon.Menu(U.Balon); PencereSatirlari(m, w); U.Balon.Goster(o.Id, x, m); }
    void PencereSatirlari(Balon.Menu m, List<Pencere> w)
    {
        foreach (var p in w)
        {
            var h = p.H; string ad = Kabuk.Baslik(h); var d = new DockPanel();
            var k = Uygulama.Glif(Ikonlar.Kapat, Soz.C("Kapat: ") + ad, () => { U.Balon.Kapan(); Kabuk.Kapat(h); }, 14); DockPanel.SetDock(k, Dock.Right); d.Children.Add(k);
            var b = m.Satir(new TextBlock { Text = ad, MaxWidth = 240, TextTrimming = TextTrimming.CharacterEllipsis }, ad, () => Kabuk.Gec(h)); d.Children.Add(b); m.Children.Add(d);
        }
    }
    void OgeMenusu(Oge o, bool sabit, List<Pencere> w, double x)
    {
        if (U.Balon.TikKapatti("menu:" + o.Id)) return; // liste hazırlanırken bilgi silinebilir, önce bak
        var m = new Balon.Menu(U.Balon); var l = U.V.Ogeler;
        if (o.KlasorMu) { m.Ekle(Ikonlar.KlasorAc, Soz.C("Klasörü aç"), () => KlasorAc(o, x, false)); m.Ekle(Ikonlar.Ekle, Soz.C("Uygulama ekle ya da çıkar"), () => U.Kucuk.Sec(o)); m.Ekle(Ikonlar.AdDegistir, Soz.C("Adını değiştir"), () => KlasorAc(o, x, true)); m.Ekle(Ikonlar.Dagit, Soz.C("Klasörü dağıt"), () => { int i = l.IndexOf(o); l.RemoveAt(i); l.InsertRange(i, o.Ic); U.Degisti(); }); }
        else
        {
            foreach (var b in Kabuk.Atlama(o)) { m.Baslik(b.Ad); foreach (var s in b.Satirlar) if (s.Ad == null) m.Cizgi(); else m.Ekle(s.Simge, s.Ad, s.Ac); m.Cizgi(); }
            m.Ekle(Uygulama.Resim(o, 16), Soz.C("Aç: ") + o.Ad, () => Kabuk.Baslat(o)); // Windows'taki gibi: kendi logosu ve adı, yeni pencere açar
            if (sabit) m.Ekle(Ikonlar.Kaldir, Soz.C("Çubuktan kaldır"), () => { Dizi.Cikar(l, o); U.Degisti(); }); else if (!o.Id.StartsWith("pencere:")) m.Ekle(Ikonlar.Sabitle, Soz.C("Çubuğa sabitle"), () => { l.Add(o); U.Degisti(); });
            if (w.Count > 0) m.Ekle(Ikonlar.Kapat, w.Count > 1 ? Soz.C("Tüm pencereleri kapat") : Soz.C("Pencereyi kapat"), () => { foreach (var p in w) Kabuk.Kapat(p.H); });
        }
        U.Balon.Goster("menu:" + o.Id, x, m);
    }
    void GenelMenu(double x)
    {
        var m = new Balon.Menu(U.Balon);
        if (U.A.WinCubuk) m.Ekle(Ikonlar.Ekle, Soz.C("Yeni klasör"), () => U.Kucuk.Sec(new Oge { Id = "klasor:" + Guid.NewGuid().ToString("N").Substring(0, 8), Ad = Soz.C("Klasör"), Ic = new List<Oge>() })); else m.Ekle(Ikonlar.Ekle, Soz.C("Çubuğa uygulama ekle"), () => U.Kucuk.Sec()); if (U.Yeni == null) m.Ekle(Ikonlar.Ayarlar, Soz.C("AdaBar ayarları"), () => U.Kucuk.Ayarlar()); else m.Ekle(AyarSimgesi(), Soz.C("AdaBar ayarları, yeni sürüm var"), () => U.Kucuk.Ayarlar()); m.Cizgi();
        if (!U.A.WinCubuk) {
        m.Ekle(Ikonlar.GorevGorunumu, Soz.C("Görev görünümünü aç"), () => Kabuk.WinTusu(0x09)); m.Ekle(Ikonlar.Masaustu, Soz.C("Masaüstünü göster"), () => U.Masaustu());
        m.Ekle(Ikonlar.GorevYoneticisi, Soz.C("Görev Yöneticisi'ni aç"), () => Kabuk.Baslat(new Oge { Id = "dosya:taskmgr.exe", Ad = Soz.C("Görev Yöneticisi") })); m.Cizgi(); } // Windows çubuğunun kendi sağ tıkında zaten var
        m.Ekle(Ikonlar.Cik, Soz.C("AdaBar'ı kapat"), () => U.Kapat()); U.Balon.Goster("genel", x, m);
    }

    void KlasorAc(Oge k, double x, bool adSec)
    {
        var s = new StackPanel { Margin = new Thickness(8) };
        var t = new TextBox { Text = k.Ad, MaxLength = 24, Background = Brushes.Transparent, Height = 28, FontWeight = FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 80, Padding = new Thickness(6, 0, 6, 0), ToolTip = Soz.C("Adını değiştir") };
        System.Windows.Automation.AutomationProperties.SetName(t, Soz.C("Klasör adı"));
        Action koy = () => { var y = t.Text.Trim(); if (y != "" && y != k.Ad) { k.Ad = y; U.Degisti(); } };
        t.LostKeyboardFocus += delegate { koy(); }; t.KeyDown += (o, e) => { if (e.Key == Key.Enter) { koy(); U.Balon.Kapan(); } }; s.Children.Add(t);
        var g = new WrapPanel { MaxWidth = 4 * 78 };
        foreach (var u in k.Ic)
        {
            var o = u; var w = Penceresi(o); var i = new StackPanel(); var rg = new Grid { Width = 48, HorizontalAlignment = HorizontalAlignment.Center }; rg.Children.Add(Uygulama.Resim(o, 36)); int okunmamis = Okunmamis(o); if (okunmamis > 0) rg.Children.Add(RozetYap(okunmamis)); i.Children.Add(rg);
            i.Children.Add(new TextBlock { Text = o.Ad, FontSize = 13, Margin = new Thickness(0, 5, 0, 0), TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var n = new Border { Height = 3, Width = 4, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(0, 3, 0, 0), Opacity = w.Count > 0 ? .8 : 0 }; n.SetResourceReference(Border.BackgroundProperty, "Yazi"); i.Children.Add(n);
            var b = Uygulama.Dugme(i, o.Ad, () => { U.Balon.Kapan(); Tikla(o, w, x); }); b.Width = 78; b.Padding = new Thickness(4, 8, 4, 4); b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.MouseRightButtonUp += (q, e) => { e.Handled = true; OgeMenusu(o, true, w, x); }; SurukleBagla(b, o); g.Children.Add(b);
        }
        s.Children.Add(new ScrollViewer { Content = g, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.PrimaryScreenHeight * .6, Focusable = false });
        U.Balon.Goster(k.Id, x, s); if (adSec) { t.Focus(); t.SelectAll(); }
    }

    // ---- klavye ----
    bool klavye; IntPtr oncekiOnde;
    /// Win+T: çubuk klavyeyle gezilir; oklar, Enter, sağ tık tuşu, Esc
    public void Klavye()
    {
        if (klavye) return; oncekiOnde = Kabuk.Onde(); klavye = true; icerde = DateTime.UtcNow; Goster(true); Activate(); Kabuk.OneAl(H);
        var b = (panel.Child is Grid ? ((Grid)panel.Child).Children.OfType<StackPanel>() : new[] { (StackPanel)panel.Child }).SelectMany(x => x.Children.OfType<Button>()).FirstOrDefault(); if (b != null) Keyboard.Focus(b);
    }
    /// Win+1..9: çubuktaki sıraya göre. Birden fazla penceresi olanda her basış sonrakine geçer
    void Sonraki(List<Pencere> w) { Kabuk.Gec(w[(w.FindIndex(p => p.H == onde) + 1) % w.Count].H); }
    public void Sirala(int n, int ek)
    {
        var h = hucreler.Where(x => !x.O.CizgiMi).Skip(n - 1).FirstOrDefault(); if (h == null) return; var w = Penceresi(h.O); U.Cubuk = this;
        if (h.O.KlasorMu) { Goster(true); KlasorAc(h.O, OrtaX(h.Kutu), false); } else if (ek == 2) { Goster(true); OgeMenusu(h.O, h.Sabit, w, OrtaX(h.Kutu)); } else if (ek == 1) Kabuk.Baslat(h.O);
        else if (w.Count > 1) Sonraki(w); else Tikla(h.O, w, OrtaX(h.Kutu));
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
        if (U.A.WinCubuk || !e.Data.GetDataPresent(DataFormats.FileDrop)) return; e.Handled = true;
        foreach (var f in (string[])e.Data.GetData(DataFormats.FileDrop)) { var o = new Oge { Id = "dosya:" + f, Ad = System.IO.Path.GetFileNameWithoutExtension(f), Exe = f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? f : null }; if (Bul(o) == null) Dizi.Ekle(U.V.Ogeler, o); }
        Dispatcher.BeginInvoke(new Action(U.Degisti));
    }
}

/// Ekranın sağ köşesinde görünmeyen birkaç piksel: fare gelince ince çizgi, tıklayınca masaüstü, yeniden tıklayınca pencereler
class Kose : SadePencere
{
    readonly Border cizgi = new Border { Width = 3, Height = 36, CornerRadius = new CornerRadius(1.5), Opacity = 0, HorizontalAlignment = HorizontalAlignment.Right, IsHitTestVisible = false };
    // Üstteyken yalnız 6x6: orada büyütülmüş pencerenin kapatma düğmesi var
    readonly Border alan = new Border { Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), Width = 6, HorizontalAlignment = HorizontalAlignment.Right, ToolTip = Soz.C("Masaüstünü göster") };
    protected override int EkStil { get { return 0x08000000; } }
    public Kose(Uygulama u) : base(u)
    {
        ShowActivated = false; Width = 6; Height = 40; cizgi.SetResourceReference(Border.BackgroundProperty, "Yazi"); Content = new Grid { Children = { cizgi, alan } };
        alan.MouseEnter += delegate { cizgi.Opacity = .9; }; alan.MouseLeave += delegate { cizgi.Opacity = 0; }; alan.MouseLeftButtonUp += delegate { U.Masaustu(); };
        // Taşınan dosya köşede beklerse masaüstü açılır, dosya oraya bırakılır
        var surme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; surme.Tick += delegate { surme.Stop(); if (!Kabuk.Masaustu(Kabuk.Onde())) U.Masaustu(); };
        alan.AllowDrop = true; alan.DragEnter += delegate { cizgi.Opacity = .9; surme.Start(); }; alan.DragLeave += delegate { cizgi.Opacity = 0; surme.Stop(); };
        alan.DragOver += (s, e) => { e.Effects = DragDropEffects.None; e.Handled = true; }; alan.Drop += delegate { cizgi.Opacity = 0; surme.Stop(); };
    }
    public void Ayarla(bool var_, bool ustte, Rect e)
    {
        if (!var_) { if (IsVisible) Hide(); return; }
        alan.Height = ustte ? 6 : 40; alan.VerticalAlignment = cizgi.VerticalAlignment = ustte ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        double x = e.Right - Width, y = ustte ? e.Top : e.Bottom - Height; if (Left != x) Left = x; if (Top != y) Top = y;
        if (!IsVisible) Show();
    }
}
