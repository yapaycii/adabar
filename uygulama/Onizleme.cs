// Simgenin üstüne gelince açık pencerelerin canlı küçük görüntüsü; onun da üstüne gelince pencerenin kendisi ekrana gelir. Görüntüyü Windows çizer, program ekran kaydı almaz.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

static partial class Kabuk
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct KucukOzellik { public int Bayrak; public Dort Hedef, Kaynak; public byte Opak; public int Gorunur, YalnizIc; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr hedef, IntPtr kaynak, out IntPtr k);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(IntPtr k);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr k, out Nokta b);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr k, ref KucukOzellik o);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    public static void DwmAyar(IntPtr h, int a, int v) { DwmSetWindowAttribute(h, a, ref v, 4); }
    /// Olmazsa sıfır döner; o pencere simgeyle gösterilir
    public static IntPtr KucukAc(IntPtr hedef, IntPtr kaynak, out Size boy)
    {
        IntPtr k; Nokta b; boy = new Size(); if (DwmRegisterThumbnail(hedef, kaynak, out k) != 0) return IntPtr.Zero;
        if (DwmQueryThumbnailSourceSize(k, out b) != 0 || b.X < 50 || b.Y < 50) { DwmUnregisterThumbnail(k); return IntPtr.Zero; }
        boy = new Size(b.X, b.Y); return k;
    }
    [StructLayout(LayoutKind.Sequential)] struct Yerlesim { public int Boy, Bayrak, Hal; public Nokta Kucuk, Buyuk; public Dort Olagan; }
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref Yerlesim y);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int CerceveAl(IntPtr h, int a, out Dort d, int n);
    /// Pencerenin ekranda kapladığı (küçültülmüşse açılınca kaplayacağı) yer, piksel
    public static System.Drawing.Rectangle PencereYeri(IntPtr h)
    {
        Dort d; var y = new Yerlesim { Boy = Marshal.SizeOf(typeof(Yerlesim)) }; GetWindowPlacement(h, ref y); bool kucuk = y.Hal == 2;
        if (kucuk && (y.Bayrak & 2) != 0) return System.Windows.Forms.Screen.FromHandle(h).WorkingArea; // tam boydan küçültülmüş
        if (kucuk) { d = y.Olagan; int p = (int)(7 * global::Cubuk.Olcek); return System.Drawing.Rectangle.FromLTRB(d.Sol + p, d.Ust, d.Sag - p, d.Alt - p); } // Windows'un görünmez kenar payı
        if (CerceveAl(h, 9, out d, 16) != 0) return new System.Drawing.Rectangle(); return System.Drawing.Rectangle.FromLTRB(d.Sol, d.Ust, d.Sag, d.Alt);
    }
    public static void AltinaKoy(IntPtr h, IntPtr ustteki, System.Drawing.Rectangle r) { SetWindowPos(h, ustteki, r.X, r.Y, r.Width, r.Height, 0x10); }
    public static void KucukYerles(IntPtr k, Rect r) { var o = new KucukOzellik { Bayrak = 1 | 4 | 8, Hedef = new Dort { Sol = (int)r.Left, Ust = (int)r.Top, Sag = (int)r.Right, Alt = (int)r.Bottom }, Opak = 255, Gorunur = 1 }; DwmUpdateThumbnailProperties(k, ref o); }
}

/// Üstünde durulan pencerenin tam boy canlı görüntüsü, kendi yerinde. Pencerenin kendisi ve ötekiler yerinden oynamaz; görüntü çubuğun hemen altında durur
class Bakis : SadePencere
{
    readonly Cubuk cubuk; IntPtr goruntu;
    public Bakis(Uygulama u, Cubuk c) : base(u) { cubuk = c; AllowsTransparency = false; ShowActivated = false; Background = Brushes.Black; SourceInitialized += delegate { Kabuk.DwmAyar(H, 34, -2); }; Closing += (s, e) => { Gizle(); e.Cancel = !Bitti; }; }
    protected override int EkStil { get { return 0x08000000; } }
    public void Goster(IntPtr h)
    {
        new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle(); Size b; var eski = goruntu; var r = Kabuk.PencereYeri(h);
        if (r.Width < 50 || r.Height < 50 || (goruntu = Kabuk.KucukAc(H, h, out b)) == IntPtr.Zero) { goruntu = eski; Gizle(); return; }
        if (!IsVisible) { Kabuk.DwmAyar(H, 13, 1); Show(); } Kabuk.DwmAyar(H, 33, System.Windows.Forms.Screen.FromRectangle(r).WorkingArea.Size == r.Size ? 1 : 2);
        Kabuk.AltinaKoy(H, cubuk.H, r); Kabuk.KucukYerles(goruntu, new Rect(0, 0, r.Width, r.Height)); if (eski != IntPtr.Zero) Kabuk.DwmUnregisterThumbnail(eski); Kabuk.DwmAyar(H, 13, 0);
    }
    public void Gizle() { if (IsVisible) Hide(); if (goruntu != IntPtr.Zero) Kabuk.DwmUnregisterThumbnail(goruntu); goruntu = IntPtr.Zero; }
}

class Onizleme : SadePencere
{
    const double En = 200, Boy = 118;
    public Oge O; public List<IntPtr> Acik = new List<IntPtr>(); public double Orta;
    readonly Cubuk cubuk; public readonly Bakis Bakis; readonly List<IntPtr> kucukler = new List<IntPtr>(); readonly Dictionary<IntPtr, StackPanel> dugmeler = new Dictionary<IntPtr, StackPanel>(); readonly DispatcherTimer bak = new DispatcherTimer(); IntPtr aday; readonly StackPanel ic = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6) };
    public Onizleme(Uygulama u, Cubuk c) : base(u)
    {
        cubuk = c; bak.Tick += delegate { bak.Stop(); if (aday == IntPtr.Zero) Bakis.Gizle(); else if (IsVisible) Bakis.Goster(aday); }; Bakis = new Bakis(u, c);
        AllowsTransparency = false; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; Content = ic; SetResourceReference(BackgroundProperty, "Panel"); // saydam pencereye Windows görüntü çizmiyor
        SourceInitialized += delegate { Kabuk.DwmAyar(H, 33, 2); Kabuk.DwmAyar(H, 34, -2); }; Closing += (s, e) => { Kapan(); e.Cancel = !Bitti; if (Bitti) { Bakis.Bitti = true; Bakis.Close(); } }; // 33: yuvarlak köşe, 34: Windows kenar çizgisi çizmesin
    }
    /// Biraz durunca pencere ekrana gelir; biri zaten ekrandaysa yanındakine hemen geçer. Sıfır: geri çekilir
    void Bak(IntPtr h, int ms) { aday = h; bak.Stop(); bak.Interval = TimeSpan.FromMilliseconds(ms); bak.Start(); }
    /// Uygulamanın kendi düğmeleri (oynat, sonraki)
    public void DugmeCiz(IntPtr h, bool ilk = false)
    {
        StackPanel s; if (!dugmeler.TryGetValue(h, out s)) return; bool vardi = s.Children.Count > 0; s.Children.Clear(); Bildirilen b;
        if (Kabuk.Gelen.TryGetValue(h, out b)) foreach (var x in b.Dugmeler.Where(x => x.Gorunur))
        {
            var d = x; object g = d.Ad; var sm = b.Simgesi(d); if (sm != null) g = new Image { Source = Simgeler.TekRenk(sm, Simgeler.Yazi), Width = 16, Height = 16 };
            var t = Uygulama.Dugme(g, d.Ad, () => Kabuk.DugmeBas(h, d.No)); t.IsEnabled = d.Acik; t.Opacity = d.Acik ? 1 : .4; t.MinWidth = 36; s.Children.Add(t);
        }
        if (!ilk && IsVisible && vardi != s.Children.Count > 0) Dispatcher.BeginInvoke(new Action(() => { if (IsVisible) Goster(O, Acik, Orta); }));
    }
    protected override int EkStil { get { return 0x08000000; } }
    /// Yan yana sığmayacak kadar çok pencere varsa liste gösterilir
    public bool Sigar(int n) { return n * (En + 16) + 28 <= cubuk.E.Width; }
    /// Çubukla önizleme arasındaki boşluk da içeride sayılır
    public bool Icinde(Point f) { return IsVisible && new Rect(Left - 6, Top - 12, ActualWidth + 12, ActualHeight + 24).Contains(f); }

    public void Goster(Oge o, List<IntPtr> l, double x)
    {
        O = o; Acik = l; Orta = x; Birak(); ic.Children.Clear(); dugmeler.Clear(); new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        var yerler = new List<KeyValuePair<IntPtr, Border>>();
        foreach (var p in l)
        {
            var h = p; string ad = Kabuk.Baslik(h); Size b; var k = Kabuk.KucukAc(H, h, out b); var yer = new Border { Height = Boy, Width = En, Margin = new Thickness(0, 6, 0, 0) };
            if (k == IntPtr.Zero) { var r = Uygulama.Resim(o, 48); r.HorizontalAlignment = HorizontalAlignment.Center; r.VerticalAlignment = VerticalAlignment.Center; yer.Child = r; }
            else { kucukler.Add(k); double c = Math.Min(1, Math.Min(En / b.Width, Boy / b.Height)); yer.Width = Math.Max(120, b.Width * c); yer.Child = new Border { Width = b.Width * c, Height = b.Height * c, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; yerler.Add(new KeyValuePair<IntPtr, Border>(k, (Border)yer.Child)); }
            var s = new StackPanel(); var u = new DockPanel { Height = 24, Margin = new Thickness(0, 0, 28, 0) }; var i = Uygulama.Resim(o, 16); DockPanel.SetDock(i, Dock.Left); u.Children.Add(i);
            u.Children.Add(new TextBlock { Text = ad, FontSize = 12, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); u.Width = yer.Width - 28; u.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(u); s.Children.Add(yer);
            var d = Uygulama.Dugme(s, ad, () => { Kabuk.Gec(h); Kapan(true); }); d.ToolTip = null; d.Padding = new Thickness(8, 4, 8, 8);
            d.MouseEnter += delegate { Bak(h, Bakis.IsVisible ? 40 : 350); }; d.MouseLeave += delegate { Bak(IntPtr.Zero, 120); };
            d.PreviewMouseDown += (q, e) => { if (e.ChangedButton == MouseButton.Middle) Kabuk.Kapat(h); }; d.MouseRightButtonUp += delegate { Kapan(); Kabuk.PencereMenusu(h); };
            // Taşınan dosya üstünde beklerse o pencere öne gelir, dosya oraya bırakılır
            d.AllowDrop = true; var surme = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; surme.Tick += delegate { surme.Stop(); Kabuk.Gec(h); }; d.DragEnter += delegate { surme.Start(); }; d.DragLeave += delegate { surme.Stop(); }; d.DragOver += (q, e) => { e.Effects = DragDropEffects.None; e.Handled = true; };
            var kapat = Uygulama.Glif("\uE711", Soz.C("Kapat: ") + ad, () => Kabuk.Kapat(h)); kapat.ToolTip = null; kapat.FontSize = 10; kapat.Width = 28; kapat.MinHeight = 28; kapat.Height = 28; kapat.HorizontalAlignment = HorizontalAlignment.Right; kapat.VerticalAlignment = VerticalAlignment.Top; kapat.Margin = new Thickness(0, 2, 4, 0);
            var satir = dugmeler[h] = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; DugmeCiz(h, true); ic.Children.Add(new StackPanel { Children = { new Grid { Children = { d, kapat } }, satir } });
        }
        bool yeni = !IsVisible; if (yeni) { if (Owner == null) Owner = cubuk; Kabuk.DwmAyar(H, 13, 1); Show(); } // 13: çizilene kadar gizli tut, beyaz parlamasın
        UpdateLayout(); Yanas(Orta, cubuk); var m = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
        foreach (var y in yerler) { var a = y.Value.TranslatePoint(new Point(), this); Kabuk.KucukYerles(y.Key, new Rect(m.Transform(a), m.Transform(new Point(a.X + y.Value.Width, a.Y + y.Value.Height)))); }
        if (yeni) Dispatcher.BeginInvoke(new Action(() => Kabuk.DwmAyar(H, 13, 0)), DispatcherPriority.ContextIdle);
    }
    void Birak() { foreach (var k in kucukler) Kabuk.DwmUnregisterThumbnail(k); kucukler.Clear(); }
    /// gecildi: pencerenin kendisi öne gelene kadar görüntüsü kalsın, araya eski pencere girmesin
    public void Kapan(bool gecildi = false) { if (!IsVisible) return; if (gecildi) Bak(IntPtr.Zero, 200); else { bak.Stop(); Bakis.Gizle(); } Hide(); Birak(); ic.Children.Clear(); }
}
