// Çalan parça: adı çubukta, oynat ve geç düğmeleri açılan kutuda. Bilgiyi Windows verir (Spotify, tarayıcı...); hiçbir yere yazılmaz, gönderilmez.
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Windows.Foundation;
using Windows.Media.Control;

class Muzik
{
    public class Parca { public string Ad = "", Sanatci = ""; public bool Caliyor, Onceki, Sonraki; public string Imza { get { return Ad + "\n" + Sanatci + "\n" + Caliyor + Onceki + Sonraki; } } }
    public Parca P = new Parca(); DateTime sonCalan; bool bakiyor; Action kutu = delegate { };
    GlobalSystemMediaTransportControlsSessionManager yonetici; GlobalSystemMediaTransportControlsSession oturum;

    /// Duraklatılan parça beş dakika daha durur; sabahtan açık kalmış sekme çubukta yer tutmaz
    public static bool Gorunur(Parca p, DateTime sonCalan, DateTime simdi) { return p.Ad != "" && (p.Caliyor || (simdi - sonCalan).TotalMinutes < 5); }
    public bool Var { get { return Gorunur(P, sonCalan, DateTime.UtcNow); } }

    // csc'nin .NET 4 başvurularında AsTask derlenmiyor; kısa beklemek yeter, hep arka planda çağrılır
    static T Bekle<T>(IAsyncOperation<T> o) { for (int i = 0; i < 400 && o.Status == AsyncStatus.Started; i++) Thread.Sleep(5); if (o.Status == AsyncStatus.Started) { o.Cancel(); throw new TimeoutException(); } return o.GetResults(); }
    static bool Caliyor(GlobalSystemMediaTransportControlsSession s) { return s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; }
    /// Windows'un "şimdiki" dediği, duraklatılmış bir sekme olabiliyor; çalan varsa o gelir
    Parca Oku()
    {
        if (yonetici == null) yonetici = Bekle(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        var s = oturum = yonetici.GetSessions().FirstOrDefault(Caliyor) ?? yonetici.GetCurrentSession(); if (s == null) return new Parca();
        var b = s.GetPlaybackInfo(); var m = Bekle(s.TryGetMediaPropertiesAsync());
        return new Parca { Ad = (m.Title ?? "").Trim(), Sanatci = (m.Artist ?? "").Trim(), Caliyor = Caliyor(s), Onceki = b.Controls.IsPreviousEnabled, Sonraki = b.Controls.IsNextEnabled };
    }
    /// Saniyede bir, ekran iş parçacığından
    public async void Bak(bool acik)
    {
        if (bakiyor) return; bakiyor = true; Parca y = new Parca();
        if (acik) try { y = await Task.Run(() => Oku()); } catch (Exception) { yonetici = null; oturum = null; } // çalan uygulama o sırada kapandı; birazdan yeniden sorulur
        bakiyor = false; if (y.Caliyor) sonCalan = DateTime.UtcNow; if (y.Imza == P.Imza) return; P = y; kutu();
    }
    /// -1 önceki, 0 oynat/duraklat, 1 sonraki
    public async void Bas(int ne)
    {
        var s = oturum; if (s == null) return;
        try { await Task.Run(() => { Bekle(ne == 0 ? s.TryTogglePlayPauseAsync() : ne < 0 ? s.TrySkipPreviousAsync() : s.TrySkipNextAsync()); Thread.Sleep(150); }); } catch (Exception) { return; } // uygulama kapanmış
        Bak(true);
    }

    static TextBlock Glif(double boy) { return new TextBlock { FontFamily = Uygulama.GlifYazi, FontSize = boy, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; }
    public FrameworkElement Yazi()
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal, Opacity = P.Caliyor ? 1 : .6 }; var g = Glif(14); g.Text = P.Caliyor ? "\uE8D6" : "\uE769"; s.Children.Add(g);
        s.Children.Add(new TextBlock { Text = P.Ad, FontSize = 13, MaxWidth = 120, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }); return s;
    }
    /// Açılan kutu; parça değişince kendini yeniler
    public FrameworkElement Govde()
    {
        var s = new StackPanel { Width = 240, Margin = new Thickness(14, 12, 14, 10) };
        var ad = new TextBlock { FontWeight = FontWeights.Medium, FontSize = 15, TextWrapping = TextWrapping.Wrap, MaxHeight = 40, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center }; var kim = new TextBlock { FontSize = 13, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center }; s.Children.Add(ad); s.Children.Add(kim);
        var d = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) }; s.Children.Add(d); var dugmeler = new Button[3]; var oynat = Glif(18);
        for (int i = 0; i < 3; i++) { int ne = i - 1; var g = ne == 0 ? oynat : Glif(15); if (ne != 0) g.Text = ne < 0 ? "\uE892" : "\uE893"; var b = dugmeler[i] = Uygulama.Dugme(g, Soz.C(ne < 0 ? "Önceki" : "Sonraki"), () => Bas(ne)); b.Width = 44; b.Height = 36; b.Padding = new Thickness(0); d.Children.Add(b); }
        kutu = () =>
        {
            ad.Text = P.Ad == "" ? Soz.C("Çalan bir şey yok") : P.Ad; kim.Text = P.Sanatci; kim.Visibility = P.Sanatci == "" ? Visibility.Collapsed : Visibility.Visible;
            string o = Soz.C(P.Caliyor ? "Duraklat" : "Oynat"); oynat.Text = P.Caliyor ? "\uE769" : "\uE768"; dugmeler[1].ToolTip = o; AutomationProperties.SetName(dugmeler[1], o);
            bool[] acik = { P.Onceki, P.Ad != "", P.Sonraki }; for (int i = 0; i < 3; i++) { dugmeler[i].IsEnabled = acik[i]; dugmeler[i].Opacity = acik[i] ? 1 : .35; }
        };
        kutu(); return s;
    }
}
