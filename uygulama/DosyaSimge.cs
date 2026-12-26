// Listelerdeki dosyaların solundaki resim: fotoğrafın ve PDF'in küçüğü, yoksa Windows'taki simgesi. Arka planda okunur, liste beklemez.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

static class DosyaSimge
{
    public const double Boy = 32;
    static readonly Dictionary<string, ImageSource> bellek = new Dictionary<string, ImageSource>(); static BlockingCollection<Action> isler;
    /// Yazı tipi simgesi; koyu ve açık temada yazıyla aynı renkte
    public static FrameworkElement Glif(string g)
    {
        var k = new Border { Width = Boy, Height = Boy, CornerRadius = new CornerRadius(7), Child = new TextBlock { Text = g, FontFamily = Uygulama.GlifYazi, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        k.SetResourceReference(Border.BackgroundProperty, "Ust"); return k;
    }
    public static FrameworkElement Dosya(string yol)
    {
        var i = new Image { Width = Boy, Height = Boy }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); ImageSource r;
        long t = 0; try { t = File.GetLastWriteTimeUtc(yol).Ticks; } catch (Exception) { } string k = yol + "|" + t;
        if (bellek.TryGetValue(k, out r)) { i.Source = r; return i; }
        if (isler == null) { isler = new BlockingCollection<Action>(); var w = new Thread(() => { foreach (var a in isler.GetConsumingEnumerable()) a(); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; w.SetApartmentState(ApartmentState.STA); w.Start(); }
        isler.Add(() => { var s = Kabuk.DosyaResmi(yol, 64); i.Dispatcher.BeginInvoke(new Action(() => { if (bellek.Count > 400) bellek.Clear(); i.Source = bellek[k] = s; })); }); return i;
    }
    /// Solda simge, sağda yazılar
    public static FrameworkElement Satir(FrameworkElement simge, UIElement ic) { var d = new DockPanel(); simge.Margin = new Thickness(0, 0, 10, 0); simge.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(simge, Dock.Left); d.Children.Add(simge); ((FrameworkElement)ic).VerticalAlignment = VerticalAlignment.Center; d.Children.Add(ic); return d; }
}
