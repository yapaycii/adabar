// Evrak Çekmecesi'nin penceresi: liste ve arama, bir de belgeyi onaylama kartı.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

class EvrakPencere : SadePencere
{
    public readonly Evrak E; public double Orta; readonly Queue<string> sira = new Queue<string>(); string yeni; Belge eski; CancellationTokenSource okuma; bool tut; DateTime sonBakis;
    readonly Border dis = new Border { CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 14) }; readonly TextBlock baslik = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
    readonly StackPanel cekmece, kart, satirlar, claude; readonly TextBox ara, ad, kurum, tarih, bitis; readonly ListBox tur; readonly TextBlock bos, dosyaAdi, mesaj, bitisNot, okutNot, araYazi; readonly Grid araKutu; readonly Button okut, kaydet, cop; readonly CheckBox hemen;

    public EvrakPencere(Uygulama u, Evrak e) : base(u)
    {
        E = e; Width = 340; SizeToContent = SizeToContent.Height; Title = "Evrak Çekmecesi"; dis.SetResourceReference(Border.BackgroundProperty, "Zemin"); dis.SetResourceReference(Border.BorderBrushProperty, "Secili");
        var g = Uygulama.Xaml<Grid>("evrak.xaml"); Func<string, object> b = g.FindName;
        cekmece = (StackPanel)b("Cekmece"); kart = (StackPanel)b("Kart"); satirlar = (StackPanel)b("Satirlar"); claude = (StackPanel)b("ClaudeBolumu"); ara = (TextBox)b("Ara"); araKutu = (Grid)b("AraKutu"); araYazi = (TextBlock)b("AraYazi"); ad = (TextBox)b("Ad"); kurum = (TextBox)b("Kurum"); tarih = (TextBox)b("Tarih"); bitis = (TextBox)b("Bitis");
        tur = (ListBox)b("Tur"); bos = (TextBlock)b("Bos"); dosyaAdi = (TextBlock)b("DosyaAdi"); mesaj = (TextBlock)b("Mesaj"); bitisNot = (TextBlock)b("BitisNot"); okutNot = (TextBlock)b("OkutNot"); okut = (Button)b("Okut"); kaydet = (Button)b("Kaydet"); cop = (Button)b("Cop"); hemen = (CheckBox)b("Hemen");
        foreach (var t in Evrak.Turler) tur.Items.Add(new ListBoxItem { Content = t });
        var ust = new DockPanel { Margin = new Thickness(0, 0, -6, 6) }; var x = Uygulama.Glif("\uE711", "Kapat", Hide); x.FontSize = 11; DockPanel.SetDock(x, Dock.Right); ust.Children.Add(x); ust.Children.Add(baslik);
        var s = new StackPanel(); s.Children.Add(ust); s.Children.Add(g); dis.Child = s; Content = dis;

        SizeChanged += delegate { if (IsVisible) Yanas(Orta); }; PreviewKeyDown += (o, k) => { if (k.Key == Key.Escape) Hide(); }; Closing += (o, c) => { c.Cancel = true; Hide(); }; Deactivated += delegate { if (!tut) Hide(); };
        AllowDrop = true; Drop += (o, d) => Birak(d); ara.TextChanged += delegate { Doldur(); };
        ((Button)b("Ekle")).Click += delegate { Sec(); }; ((Button)b("Klasor")).Click += delegate { Directory.CreateDirectory(E.Klasor); Baslat(E.Klasor); };
        ((Button)b("Bak")).Click += delegate { Baslat(yeni ?? E.Yol(eski)); }; ((Button)b("Vazgec")).Click += delegate { Siradaki(); };
        okut.Click += delegate { if (okuma != null) okuma.Cancel(); else Okut(); }; kaydet.Click += delegate { Kaydet(); }; cop.Click += delegate { CopeAt(); };
        hemen.Click += delegate { U.A.HemenOku = hemen.IsChecked == true; };
    }

    /// Dosya seçme ya da soru penceresi açık
    public bool Mesgul { get { return tut; } }
    public void Ac() { E.Gor(DateTime.Now); if (yeni == null && eski == null) Liste(); Show(); UpdateLayout(); Yanas(Orta); OneGetir(); if (cekmece.IsVisible) ara.Focus(); U.Cubuk.Yenile(); }
    void Liste() { yeni = null; eski = null; baslik.Text = "Evrak Çekmecesi"; kart.Visibility = Visibility.Collapsed; cekmece.Visibility = Visibility.Visible; ara.Text = ""; Doldur(); }
    void Baslat(string yol) { try { Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true }); } catch (Exception e) { Uyar("Açılamadı: " + e.Message); } }
    void Uyar(string s) { tut = true; MessageBox.Show(this, s, "Evrak Çekmecesi"); tut = false; }

    // ---- liste ----
    void Doldur()
    {
        satirlar.Children.Clear(); var bugun = DateTime.Now; string q = ara.Text.Trim(); var yakin = q == "" ? E.Yaklasan(bugun) : new List<Belge>(); var l = E.Ara(q).Except(yakin).ToList();
        if (yakin.Count > 0) { Ayrac("Yaklaşanlar"); foreach (var b in yakin) Satir(b, true); if (l.Count > 0) Ayrac("Diğerleri"); }
        foreach (var b in l) Satir(b, false);
        bos.Visibility = satirlar.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed; bos.Text = q != "" ? "Bununla eşleşen belge yok." : "PDF ya da fotoğrafı çubuktaki çekmeceye bırak.";
        araKutu.Visibility = E.Liste.Count == 0 ? Visibility.Collapsed : Visibility.Visible; araYazi.Visibility = ara.Text == "" ? Visibility.Visible : Visibility.Collapsed;
    }
    void Ayrac(string s) { satirlar.Children.Add(new TextBlock { Text = s, FontSize = 12, Opacity = .8, Margin = new Thickness(10, 6, 0, 2) }); }
    void Satir(Belge b, bool yakin)
    {
        var k = Evrak.Kalan(b, DateTime.Now); string alt = string.Join(" · ", new[] { b.Tur, k == null ? "" : yakin ? Evrak.KalanYazi(k.Value) : "bitiş " + Evrak.Goster(b.Bitis), b.Kurum }.Where(s => !string.IsNullOrEmpty(s)));
        var i = new StackPanel(); i.Children.Add(new TextBlock { Text = b.Ad, TextTrimming = TextTrimming.CharacterEllipsis });
        var a = new TextBlock { Text = alt, FontSize = 12, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis }; i.Children.Add(a);
        var d = Uygulama.Dugme(i, "Aç: " + b.Ad, () => { if (File.Exists(E.Yol(b))) { Baslat(E.Yol(b)); Hide(); } else Uyar("Dosya çekmece klasöründe yok. Taşınmış ya da silinmiş olabilir:\n" + E.Yol(b)); }); d.ToolTip = null; d.Padding = new Thickness(10, 6, 6, 6); d.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        var r = new DockPanel(); var e = Uygulama.Glif("\uE70F", "Düzenle: " + b.Ad, () => Duzenle(b)); e.FontSize = 12; DockPanel.SetDock(e, Dock.Right); r.Children.Add(e);
        if (yakin) { var n = new Border { Width = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(2, 10, 0, 10), Background = Uygulama.Turuncu }; DockPanel.SetDock(n, Dock.Left); r.Children.Add(n); }
        r.Children.Add(d); satirlar.Children.Add(r);
    }

    // ---- ekleme ----
    public static bool Uygun(IDataObject d) { return d.GetDataPresent(DataFormats.FileDrop) && ((string[])d.GetData(DataFormats.FileDrop) ?? new string[0]).Any(Tanidik); }
    static bool Tanidik(string f) { return Evrak.Uzantilar.Contains(Path.GetExtension(f).ToLowerInvariant()); }
    public void Birak(DragEventArgs e)
    {
        e.Handled = true; if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return; var l = (string[])e.Data.GetData(DataFormats.FileDrop);
        Dispatcher.BeginInvoke(new Action(() => Al(l))); // dosyayı bırakan program beklemesin
    }
    void Sec()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Belge seç", Multiselect = true, Filter = "Belge|" + string.Join(";", Evrak.Uzantilar.Select(u => "*" + u)) };
        tut = true; bool? t = d.ShowDialog(this); tut = false; if (t == true) Al(d.FileNames);
    }
    public void Al(string[] l)
    {
        foreach (var f in l.Where(Tanidik)) sira.Enqueue(f);
        if (yeni == null && eski == null) Siradaki(); // açık kart varsa sırada bekler
        Ac(); if (!l.Any(Tanidik)) Uyar("Çekmeceye yalnız PDF ve fotoğraf konabiliyor.");
    }
    void Siradaki()
    {
        if (okuma != null) okuma.Cancel(); eski = null; yeni = null;
        if (sira.Count == 0) { Liste(); return; }
        yeni = sira.Dequeue(); Kart(new Belge { Ad = Path.GetFileNameWithoutExtension(yeni), Tur = "Diğer" }, Path.GetFileName(yeni)); if (U.A.HemenOku) Okut();
    }
    void Duzenle(Belge b) { yeni = null; eski = b; Kart(b, b.Dosya); }
    void Kart(Belge b, string dosya)
    {
        baslik.Text = eski != null ? "Belgeyi düzenle" : sira.Count > 0 ? "Yeni belge, sırada " + sira.Count + " tane daha" : "Yeni belge";
        cekmece.Visibility = Visibility.Collapsed; kart.Visibility = Visibility.Visible; claude.Visibility = eski == null ? Visibility.Visible : Visibility.Collapsed; cop.Visibility = eski != null ? Visibility.Visible : Visibility.Collapsed;
        dosyaAdi.Text = dosya; kaydet.Content = eski != null ? "Kaydet" : "Çekmeceye koy"; hemen.IsChecked = U.A.HemenOku; OkumaDurumu(false); Mesaj("", false); Yerlestir(b, "");
    }
    void Yerlestir(Belge b, string not_)
    {
        ad.Text = b.Ad; tur.SelectedIndex = Math.Max(0, Array.IndexOf(Evrak.Turler, b.Tur)); kurum.Text = b.Kurum ?? ""; tarih.Text = Evrak.Goster(b.Tarih); bitis.Text = Evrak.Goster(b.Bitis);
        bitisNot.Text = not_; bitisNot.Visibility = not_ == "" ? Visibility.Collapsed : Visibility.Visible;
    }
    void Mesaj(string s, bool hata) { mesaj.Text = s; mesaj.Visibility = s == "" ? Visibility.Collapsed : Visibility.Visible; if (hata) mesaj.Foreground = Uygulama.Turuncu; else mesaj.SetResourceReference(TextBlock.ForegroundProperty, "Yazi"); }
    void OkumaDurumu(bool v) { okut.Content = v ? "Okumayı durdur" : "Claude okusun"; okutNot.Text = v ? "Claude okuyor, birkaç saniye sürer…" : "Bu belge okunmak için Claude'a gönderilir. İstemezsen alanları kendin doldur."; hemen.Visibility = v ? Visibility.Collapsed : Visibility.Visible; }

    async void Okut()
    {
        string f = yeni; var o = okuma = new CancellationTokenSource(); OkumaDurumu(true); Mesaj("", false);
        try
        {
            var s = await Task.Run(() => Okuyucu.Oku(f, o.Token)); if (okuma != o || o.IsCancellationRequested) return;
            if (s.B.Ad == "") s.B.Ad = ad.Text; Yerlestir(s.B, s.Aciklama); claude.Visibility = Visibility.Collapsed; Mesaj(s.B.Bitis == "" ? "Claude okudu. Bitiş tarihi bulamadı, varsa sen yaz." : "Claude okudu. Tarihleri kontrol edip onayla.", false);
        }
        catch (OperationCanceledException) { }
        catch (OkumaHatasi e) { if (okuma == o && !o.IsCancellationRequested) Mesaj(e.Message, true); }
        finally { if (okuma == o) { okuma = null; OkumaDurumu(false); } }
    }
    void Kaydet()
    {
        string t = Evrak.Anla(tarih.Text), s = Evrak.Anla(bitis.Text);
        if (ad.Text.Trim() == "") { Mesaj("Belgeye bir ad ver.", true); ad.Focus(); return; }
        if (t == null || s == null) { Mesaj("Bu tarihi anlayamadım. Gün.ay.yıl olarak yaz, örneğin 05.03.2027.", true); (t == null ? tarih : bitis).Focus(); return; }
        var b = new Belge { Ad = ad.Text.Trim(), Tur = Evrak.Turler[Math.Max(0, tur.SelectedIndex)], Kurum = kurum.Text.Trim(), Tarih = t, Bitis = s };
        try { if (eski != null) E.Degistir(eski, b); else E.Ekle(yeni, b); }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Mesaj("Kaydedilemedi: " + e.Message, true); return; }
        Siradaki(); U.Cubuk.Yenile();
    }
    void CopeAt()
    {
        var b = eski; tut = true; var c = MessageBox.Show(this, "\"" + b.Ad + "\" Geri Dönüşüm Kutusu'na atılsın mı?", "Evrak Çekmecesi", MessageBoxButton.OKCancel); tut = false; if (c != MessageBoxResult.OK) return;
        try { if (File.Exists(E.Yol(b))) Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(E.Yol(b), Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); E.Liste.Remove(b); E.Yaz(); }
        catch (Exception e) { Mesaj("Atılamadı: " + e.Message, true); return; }
        Siradaki(); U.Cubuk.Yenile();
    }

    // ---- haber ----
    /// Saatte bir bakar; tarihi yaklaşan belge için Windows bildirimi gösterir
    public void HaberBak()
    {
        if ((DateTime.Now - sonBakis).TotalMinutes < 60) return; sonBakis = DateTime.Now; List<Belge> l;
        try { l = E.HaberVerilecek(DateTime.Now); } catch (IOException) { return; } // disk yoksa bir saat sonra yine dener
        if (l.Count > 0) Bildir(l.Count == 1 ? l[0].Ad : l.Count + " belgenin tarihi yaklaşıyor", string.Join("\n", l.Take(3).Select(b => (l.Count == 1 ? "" : b.Ad + ": ") + Evrak.KalanYazi(Evrak.Kalan(b, DateTime.Now).Value))));
    }
    static void Bildir(string baslik, string metin)
    {
        Func<string, string> k = System.Security.SecurityElement.Escape; string x = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("<toast><visual><binding template=\"ToastGeneric\"><text>" + k(baslik) + "</text><text>" + k(metin) + "</text></binding></visual></toast>"));
        string b = "[Windows.UI.Notifications.ToastNotificationManager,Windows.UI.Notifications,ContentType=WindowsRuntime]>$null;[Windows.Data.Xml.Dom.XmlDocument,Windows.Data.Xml.Dom.XmlDocument,ContentType=WindowsRuntime]>$null;$x=New-Object Windows.Data.Xml.Dom.XmlDocument;$x.LoadXml([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + x + "')));[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe').Show([Windows.UI.Notifications.ToastNotification]::new($x))";
        try { Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(b))) { UseShellExecute = false, CreateNoWindow = true }); } catch (System.ComponentModel.Win32Exception) { } // turuncu nokta yine durur
    }
}
