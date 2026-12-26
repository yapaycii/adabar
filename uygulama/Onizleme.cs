// Simgenin üstüne gelince açık pencerelerin canlı küçük görüntüsü. Görüntüyü Windows çizer, program ekran kaydı almaz.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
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
    public static void KucukYerles(IntPtr k, Rect r) { var o = new KucukOzellik { Bayrak = 1 | 4 | 8, Hedef = new Dort { Sol = (int)r.Left, Ust = (int)r.Top, Sag = (int)r.Right, Alt = (int)r.Bottom }, Opak = 255, Gorunur = 1 }; DwmUpdateThumbnailProperties(k, ref o); }
}

class Onizleme : SadePencere
{
    const double En = 200, Boy = 118;
    public Oge O; public List<IntPtr> Acik = new List<IntPtr>(); public double Orta;
    readonly Cubuk cubuk; readonly List<IntPtr> kucukler = new List<IntPtr>(); readonly StackPanel ic = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6) };
    public Onizleme(Uygulama u, Cubuk c) : base(u)
    {
        cubuk = c;
        AllowsTransparency = false; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; Content = ic; SetResourceReference(BackgroundProperty, "Panel"); // saydam pencereye Windows görüntü çizmiyor
        SourceInitialized += delegate { Kabuk.DwmAyar(H, 33, 2); Kabuk.DwmAyar(H, 34, -2); }; Closing += (s, e) => { Kapan(); e.Cancel = !Bitti; }; // 33: yuvarlak köşe, 34: Windows kenar çizgisi çizmesin
    }
    protected override int EkStil { get { return 0x08000000; } }
    /// Yan yana sığmayacak kadar çok pencere varsa liste gösterilir
    public bool Sigar(int n) { return n * (En + 16) + 28 <= cubuk.E.Width; }
    /// Çubukla önizleme arasındaki boşluk da içeride sayılır
    public bool Icinde(Point f) { return IsVisible && new Rect(Left - 6, Top - 12, ActualWidth + 12, ActualHeight + 24).Contains(f); }

    public void Goster(Oge o, List<IntPtr> l, double x)
    {
        O = o; Acik = l; Orta = x; Birak(); ic.Children.Clear(); new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
        var yerler = new List<KeyValuePair<IntPtr, Border>>();
        foreach (var p in l)
        {
            var h = p; string ad = Kabuk.Baslik(h); Size b; var k = Kabuk.KucukAc(H, h, out b); var yer = new Border { Height = Boy, Width = En, Margin = new Thickness(0, 6, 0, 0) };
            if (k == IntPtr.Zero) { var r = Uygulama.Resim(o, 48); r.HorizontalAlignment = HorizontalAlignment.Center; r.VerticalAlignment = VerticalAlignment.Center; yer.Child = r; }
            else { kucukler.Add(k); double c = Math.Min(1, Math.Min(En / b.Width, Boy / b.Height)); yer.Width = Math.Max(120, b.Width * c); yer.Child = new Border { Width = b.Width * c, Height = b.Height * c, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; yerler.Add(new KeyValuePair<IntPtr, Border>(k, (Border)yer.Child)); }
            var s = new StackPanel(); var u = new DockPanel { Height = 24, Margin = new Thickness(0, 0, 28, 0) }; var i = Uygulama.Resim(o, 16); DockPanel.SetDock(i, Dock.Left); u.Children.Add(i);
            u.Children.Add(new TextBlock { Text = ad, FontSize = 12, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); u.Width = yer.Width - 28; u.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(u); s.Children.Add(yer);
            var d = Uygulama.Dugme(s, ad, () => { Kapan(); Kabuk.Gec(h); }); d.ToolTip = null; d.Padding = new Thickness(8, 4, 8, 8);
            var kapat = Uygulama.Glif("\uE711", Soz.C("Kapat: ") + ad, () => Kabuk.Kapat(h)); kapat.ToolTip = null; kapat.FontSize = 10; kapat.Width = 28; kapat.MinHeight = 28; kapat.Height = 28; kapat.HorizontalAlignment = HorizontalAlignment.Right; kapat.VerticalAlignment = VerticalAlignment.Top; kapat.Margin = new Thickness(0, 2, 4, 0);
            ic.Children.Add(new Grid { Children = { d, kapat } });
        }
        bool yeni = !IsVisible; if (yeni) { Kabuk.DwmAyar(H, 13, 1); Show(); } // 13: çizilene kadar gizli tut, beyaz parlamasın
        UpdateLayout(); Yanas(Orta, cubuk); var m = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
        foreach (var y in yerler) { var a = y.Value.TranslatePoint(new Point(), this); Kabuk.KucukYerles(y.Key, new Rect(m.Transform(a), m.Transform(new Point(a.X + y.Value.Width, a.Y + y.Value.Height)))); }
        if (yeni) Dispatcher.BeginInvoke(new Action(() => Kabuk.DwmAyar(H, 13, 0)), DispatcherPriority.ContextIdle);
    }
    void Birak() { foreach (var k in kucukler) Kabuk.DwmUnregisterThumbnail(k); kucukler.Clear(); }
    public void Kapan() { if (!IsVisible) return; Hide(); Birak(); ic.Children.Clear(); }
}
