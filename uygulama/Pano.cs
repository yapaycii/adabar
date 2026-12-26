// Kopyalanan metin, resim ve dosyaların geçici listesi. Yalnız bellekte durur; diske yazılmaz, program kapanınca silinir.
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

class Pano
{
    public class Kayit { public string Metin; public string[] Dosyalar; public byte[] Resim; public ImageSource Kucuk; }
    public readonly List<Kayit> Liste = new List<Kayit>(); const int EnCok = 30, EnBuyuk = 100 << 20; // resimlerin toplamı
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] static extern bool RemoveClipboardFormatListener(IntPtr h);
    readonly DispatcherTimer bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) }; int deneme; bool dinliyor;

    public Pano(IntPtr h)
    {
        pencere = h; HwndSource.FromHwnd(h).AddHook(delegate(IntPtr p, int m, IntPtr w, IntPtr l, ref bool isli) { if (m == 0x31D) { deneme = 0; bekle.Stop(); bekle.Start(); } return IntPtr.Zero; });
        bekle.Tick += delegate { bekle.Stop(); try { Oku(); } catch (Exception) { if (++deneme < 5) bekle.Start(); } }; // başka program panoyu tutuyorsa birazdan yine dener
    }
    readonly IntPtr pencere;
    public void Dinle(bool v) { if (v == dinliyor) return; dinliyor = v; if (v) AddClipboardFormatListener(pencere); else { RemoveClipboardFormatListener(pencere); Liste.Clear(); } }

    async void Oku()
    {
        var d = Clipboard.GetDataObject(); if (d == null || !dinliyor || Gizli(d)) return;
        if (d.GetDataPresent(DataFormats.FileDrop)) { var f = d.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) Ekle(new Kayit { Dosyalar = f }); return; }
        var t = d.GetDataPresent(DataFormats.UnicodeText) ? d.GetData(DataFormats.UnicodeText) as string : null;
        if (!string.IsNullOrWhiteSpace(t)) { if (t.Length < 2000000) Ekle(new Kayit { Metin = t }); return; }
        var png = d.GetData("PNG", false) as MemoryStream; BitmapSource r = null;
        if (png == null) { r = Clipboard.GetImage(); if (r == null) return; r = new WriteableBitmap(new FormatConvertedBitmap(r, PixelFormats.Bgr32, null, 0)); r.Freeze(); } // Bgr32: ekran görüntüsünde saydamlık boş gelir
        try { var k = await Task.Run(() => Resimden(png == null ? null : png.ToArray(), r)); if (dinliyor && k.Resim.Length <= EnBuyuk / 2) Ekle(k); } catch (Exception) { } // bozuk resim listeye girmez
    }
    /// Parola yöneticileri kopyaladıklarını böyle işaretler; Windows'un kendi geçmişi de uyar
    public static bool Gizli(IDataObject d)
    {
        if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", false) || d.GetDataPresent("Clipboard Viewer Ignore", false)) return true;
        var g = d.GetData("CanIncludeInClipboardHistory", false) as MemoryStream; return g != null && g.ReadByte() == 0;
    }
    static Kayit Resimden(byte[] png, BitmapSource r)
    {
        if (png == null) using (var m = new MemoryStream()) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); e.Save(m); png = m.ToArray(); }
        var k = new BitmapImage(); k.BeginInit(); k.CacheOption = BitmapCacheOption.OnLoad; k.StreamSource = new MemoryStream(png); k.DecodePixelHeight = 144; k.EndInit(); k.Freeze(); return new Kayit { Resim = png, Kucuk = k };
    }
    /// Aynısı varsa başa geçer
    public void Ekle(Kayit k)
    {
        Liste.RemoveAll(x => k.Metin != null ? x.Metin == k.Metin : k.Dosyalar != null ? x.Dosyalar != null && x.Dosyalar.SequenceEqual(k.Dosyalar) : x.Resim != null && x.Resim.SequenceEqual(k.Resim));
        Liste.Insert(0, k); while (Liste.Count > EnCok || Liste.Sum(x => x.Resim == null ? 0L : x.Resim.Length) > EnBuyuk) Liste.RemoveAt(Liste.Count - 1);
    }
    /// Yeniden panoya koyar; kullanıcı istediği yere yapıştırır
    public static bool Koy(Kayit k)
    {
        var d = new DataObject();
        if (k.Metin != null) d.SetText(k.Metin);
        else if (k.Dosyalar != null) { var s = new StringCollection(); s.AddRange(k.Dosyalar); d.SetFileDropList(s); }
        else { d.SetImage(BitmapDecoder.Create(new MemoryStream(k.Resim), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]); d.SetData("PNG", new MemoryStream(k.Resim), false); }
        try { Clipboard.SetDataObject(d, true); return true; } catch (COMException) { return false; }
    }
    public void Temizle() { Liste.Clear(); try { Clipboard.Clear(); } catch (COMException) { } }

    /// Çubuktan açılan liste
    public FrameworkElement Govde(Action<Kayit> sec, Action yenile)
    {
        var s = new StackPanel { Margin = new Thickness(8), Width = 300 }; var ust = new DockPanel { Margin = new Thickness(8, 0, 0, 4), MinHeight = 32 };
        if (Liste.Count > 0) { var t = Uygulama.Dugme(Soz.C("Temizle"), Soz.C("Listeyi ve panoyu temizle"), () => { Temizle(); yenile(); }); DockPanel.SetDock(t, Dock.Right); ust.Children.Add(t); }
        ust.Children.Add(new TextBlock { Text = Soz.C("Pano"), FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }); s.Children.Add(ust);
        if (Liste.Count == 0) { s.Children.Add(new TextBlock { Text = Soz.C("Kopyaladığın metin, resim ve dosyalar burada görünür. Bilgisayara kaydedilmez, program kapanınca silinir."), TextWrapping = TextWrapping.Wrap, Opacity = .8, Margin = new Thickness(8, 4, 8, 10) }); return s; }
        var l = new StackPanel();
        foreach (var x in Liste)
        {
            var k = x; string ad = k.Metin != null ? Kisa(k.Metin) : k.Dosyalar != null ? Adlar(k.Dosyalar) : Soz.C("Resim"); FrameworkElement ic;
            if (k.Kucuk != null) ic = new Border { CornerRadius = new CornerRadius(6), Height = 72, HorizontalAlignment = HorizontalAlignment.Left, Child = new Image { Source = k.Kucuk, Stretch = Stretch.Uniform, MaxWidth = 236 } };
            else ic = new TextBlock { Text = ad, TextWrapping = TextWrapping.Wrap };
            var r = new DockPanel(); var c = Uygulama.Glif("\uE711", Soz.C("Listeden çıkar"), () => { Liste.Remove(k); yenile(); }); c.FontSize = 10; DockPanel.SetDock(c, Dock.Right); r.Children.Add(c);
            var b = Uygulama.Dugme(ic, Soz.C("Kopyala: ") + ad, () => sec(k)); b.ToolTip = null; b.Padding = new Thickness(8, 7, 8, 7); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; r.Children.Add(b); l.Children.Add(r);
        }
        s.Children.Add(new ScrollViewer { Content = l, MaxHeight = Math.Min(400, SystemParameters.PrimaryScreenHeight * .5), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); return s;
    }
    static string Kisa(string s) { s = System.Text.RegularExpressions.Regex.Replace(s.Length > 400 ? s.Substring(0, 400) : s, @"\s+", " ").Trim(); return s.Length > 76 ? s.Substring(0, 75) + "…" : s; } // iki satıra sığar
    static string Adlar(string[] f) { string a = string.Join(", ", f.Take(3).Select(x => Path.GetFileName(x.TrimEnd('\\')))); return f.Length == 1 ? a : string.Format(Soz.C("{0} dosya: "), f.Length) + a + (f.Length > 3 ? "…" : ""); }
}
