// Çubuktan açılan panel: Notlar, Pano ve Evrak Çekmecesi sekmeleri. Çekmecede liste ve arama, bir de belgeyi onaylama kartı var.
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
    public readonly Evrak E; public readonly Notlar N; public double Orta; readonly NotSayfa notlar; readonly StackPanel pano = new StackPanel(); readonly ListBox bolumler = new ListBox { BorderThickness = new Thickness(0), Margin = new Thickness(0, 0, 0, 10) }; readonly DockPanel ust; readonly Grid evrak;
    readonly Queue<Is> sira = new Queue<Is>(); readonly List<Is> isler = new List<Is>(); readonly Dictionary<Belge, string> yeniler = new Dictionary<Belge, string>(); Is yeni; Belge eski; bool calisiyor; CancellationTokenSource okuma; bool tut; DateTime sonBakis;
    /// Çekmeceye girecek dosya. Hata doluysa Claude okuyamadı, kullanıcıyı bekliyor
    class Is { public string Dosya, Hata; public bool Tasi; public readonly CancellationTokenSource Iptal = new CancellationTokenSource(); }
    readonly Border dis = new Border { CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 14) }; readonly TextBlock baslik = new TextBlock { FontWeight = FontWeights.Medium, FontSize = 17, VerticalAlignment = VerticalAlignment.Center };
    readonly DockPanel cekmece; readonly StackPanel kart, satirlar, claude; readonly TextBox ara, ad, kurum, tarih, bitis; readonly ListBox tur; readonly TextBlock bos, dosyaAdi, mesaj, bitisNot, okutNot, araYazi; readonly Grid araKutu; readonly Button okut, kaydet, cop; readonly ListBox sekme; readonly ListBoxItem evrakSekme;

    public EvrakPencere(Uygulama u, Evrak e, Notlar n) : base(u)
    {
        E = e; N = n; Width = 350; SizeToContent = SizeToContent.Height; Title = Soz.C("Notlar, Pano, Çekmece"); notlar = new NotSayfa(u, n, Uyar); dis.SetResourceReference(Border.BackgroundProperty, "Panel"); dis.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        var g = evrak = Uygulama.Xaml<Grid>("evrak.xaml"); Func<string, object> b = g.FindName;
        cekmece = (DockPanel)b("Cekmece"); kart = (StackPanel)b("Kart"); satirlar = (StackPanel)b("Satirlar"); claude = (StackPanel)b("ClaudeBolumu"); ara = (TextBox)b("Ara"); araKutu = (Grid)b("AraKutu"); araYazi = (TextBlock)b("AraYazi"); ad = (TextBox)b("Ad"); kurum = (TextBox)b("Kurum"); tarih = (TextBox)b("Tarih"); bitis = (TextBox)b("Bitis");
        tur = (ListBox)b("Tur"); bos = (TextBlock)b("Bos"); dosyaAdi = (TextBlock)b("DosyaAdi"); mesaj = (TextBlock)b("Mesaj"); bitisNot = (TextBlock)b("BitisNot"); okutNot = (TextBlock)b("OkutNot"); okut = (Button)b("Okut"); kaydet = (Button)b("Kaydet"); cop = (Button)b("Cop"); sekme = (ListBox)b("Sekme"); evrakSekme = (ListBoxItem)b("EvrakSekme");
        foreach (var t in Evrak.Turler) tur.Items.Add(new ListBoxItem { Content = Soz.C(t) });
        ust = new DockPanel { Margin = new Thickness(0, 0, -6, 6) }; var x = Uygulama.Glif(Ikonlar.Kapat, Soz.C("Kapat"), Hide); DockPanel.SetDock(x, Dock.Right); ust.Children.Add(x); ust.Children.Add(baslik);
        bolumler.SetResourceReference(StyleProperty, "Secenek"); AutomationProperties.SetName(bolumler, Soz.C("Bölüm")); foreach (var ad_ in new[] { "Notlar", "Pano", "Çekmece" }) bolumler.Items.Add(new ListBoxItem { Content = Soz.C(ad_) });
        // Yükseklik sabit: sekme değişince panel büyüyüp küçülmez, sekmeler farenin altından kaçmaz
        var sayfa = new Grid { MinHeight = 420 }; sayfa.Children.Add(notlar); sayfa.Children.Add(pano); sayfa.Children.Add(g);
        var s = new StackPanel(); s.Children.Add(bolumler); s.Children.Add(ust); s.Children.Add(sayfa); dis.Child = s; Content = dis;
        bolumler.SelectionChanged += delegate { if (!IsVisible) return; BolumGoster(); if (!(InputManager.Current.MostRecentInputDevice is KeyboardDevice)) Odaklan(); };

        SizeChanged += delegate { if (IsVisible) Yanas(Orta); }; PreviewKeyDown += (o, k) => { if (k.Key == Key.Escape && !notlar.Vazgec()) Hide(); }; Closing += (o, c) => { Hide(); c.Cancel = !Bitti; }; Deactivated += delegate { if (!tut) Hide(); };
        dis.MouseLeftButtonDown += delegate { notlar.Bosluga(); }; AllowDrop = true; Drop += (o, d) => { if (U.A.Cekmece) Birak(d); }; ara.TextChanged += delegate { Doldur(); };
        ((Button)b("Ekle")).Click += delegate { Sec(); }; ((Button)b("Klasor")).Click += delegate { string k = Inen ? Program.InenKlasoru : E.Klasor; if (!Inen) Directory.CreateDirectory(k); Baslat(k); };
        ((Button)b("Bak")).Click += delegate { Baslat(yeni != null ? yeni.Dosya : E.Yol(eski)); }; ((Button)b("Vazgec")).Click += delegate { Siradaki(); };
        okut.Click += delegate { if (okuma != null) okuma.Cancel(); else if (eski != null) Okut(); else KendiOkusun(); }; kaydet.Click += delegate { Kaydet(); }; cop.Click += delegate { CopeAt(); };
        sekme.SelectionChanged += delegate { if (ara.Text != "") ara.Text = ""; else Doldur(); ara.Focus(); };
        IsVisibleChanged += delegate { if (IsVisible) return; notlar.Kapandi(); if (Bolum == 2 && isler.Count == 0) yeniler.Clear(); };
    }

    /// Dosya seçme ya da soru penceresi açık
    public bool Mesgul { get { return tut; } }
    public bool Bosta { get { return !IsVisible && !calisiyor && isler.Count == 0 && sira.Count == 0 && yeni == null && eski == null && yeniler.Count == 0 && !notlar.TaslakVar; } }
    /// Açık sekme: 0 notlar, 1 pano, 2 çekmece
    int Bolum { get { return bolumler.SelectedIndex; } }
    /// Ayarlarda açık olan sekmeler
    public static bool[] Acik(Ayar a) { return new[] { a.Not, a.Pano, a.Cekmece }; }
    /// b verilmezse en son kullanılan sekme açılır
    public void Ac(int b = -1)
    {
        var l = Acik(U.A); if (b < 0) b = U.A.SonSekme; if (!l[b]) b = Array.IndexOf(l, true); if (b < 0) return;
        for (int i = 0; i < 3; i++) ((ListBoxItem)bolumler.Items[i]).Visibility = l[i] ? Visibility.Visible : Visibility.Collapsed; bolumler.Visibility = l.Count(x => x) > 1 ? Visibility.Visible : Visibility.Collapsed;
        bolumler.SelectedIndex = b; BolumGoster(); Show(); UpdateLayout(); Yanas(Orta); OneGetir(); Odaklan();
    }
    void BolumGoster()
    {
        notlar.Bitir(); int b = Bolum; notlar.Visibility = b == 0 ? Visibility.Visible : Visibility.Collapsed; pano.Visibility = b == 1 ? Visibility.Visible : Visibility.Collapsed; evrak.Visibility = b == 2 ? Visibility.Visible : Visibility.Collapsed;
        if (b == 0) notlar.Doldur(); else if (b == 1) PanoDoldur(); else { E.Gor(DateTime.Now); if (yeni == null && eski == null) Liste(); }
        ((ListBoxItem)bolumler.Items[2]).Content = Soz.C("Çekmece") + (E.Nokta(DateTime.Now) ? " •" : ""); UstBak(); if (U.A.SonSekme != b) U.A.SonSekme = b; U.Yenile();
    }
    void Odaklan() { if (Bolum == 0) notlar.Odaklan(); else if (Bolum == 2 && cekmece.IsVisible) ara.Focus(); else if (Bolum == 1) pano.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); }
    /// Başlık yalnız belge kartında ya da tek sekme kaldığında görünür
    void UstBak() { if (Bolum != 2) baslik.Text = Soz.C(Bolum == 1 ? "Pano" : "Notlar"); ust.Visibility = bolumler.Visibility != Visibility.Visible || (Bolum == 2 && kart.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed; }
    void PanoDoldur()
    {
        pano.Children.Clear(); pano.Children.Add(U.Pano.Govde(k => { Hide(); if (Pano.Koy(k)) U.Cubuk.KopyaIsareti(); else MessageBox.Show(Soz.C("Pano şu an başka bir programda. Birazdan yeniden dene."), "AdaBar"); }, PanoDoldur));
    }
    void Liste() { yeni = null; eski = null; baslik.Text = Soz.C("Evrak Çekmecesi"); kart.Visibility = Visibility.Collapsed; cekmece.Visibility = Visibility.Visible; ara.Text = ""; Doldur(); UstBak(); }
    void Baslat(string yol) { try { Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true }); } catch (Exception e) { Uyar(Soz.C("Açılamadı: ") + e.Message); } }
    void Uyar(string s) { tut = true; MessageBox.Show(this, s, Soz.C("Evrak Çekmecesi")); tut = false; }

    // ---- liste ----
    bool Inen { get { return sekme.SelectedIndex == 1; } }
    void Doldur()
    {
        satirlar.Children.Clear(); string q = ara.Text.Trim(); evrakSekme.Content = yeniler.Count > 0 ? string.Format(Soz.C("Evraklar, {0} yeni"), yeniler.Count) : Soz.C("Evraklar");
        if (Inen) InenDoldur(q); else EvrakDoldur(q);
        bos.Visibility = satirlar.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed; bos.Text = q != "" ? Soz.C("Bununla eşleşen dosya yok.") : Inen ? Soz.C("İndirilenler boş.") : Soz.C("PDF ya da fotoğrafı çubuktaki çekmeceye bırak.");
        araKutu.Visibility = !Inen && E.Liste.Count == 0 ? Visibility.Collapsed : Visibility.Visible; araYazi.Visibility = ara.Text == "" ? Visibility.Visible : Visibility.Collapsed; araYazi.Text = Inen ? Soz.C("Dosya adı ara") : Soz.C("Ad, tür, kurum ya da tarih ara");
    }
    void EvrakDoldur(string q)
    {
        bool hepsi = q == ""; var yeniL = hepsi ? yeniler.Keys.ToList() : new List<Belge>(); var yakin = hepsi ? E.Yaklasan(DateTime.Now).Except(yeniL).ToList() : new List<Belge>(); var l = E.Ara(q).Except(yakin).Except(yeniL).ToList();
        if (hepsi) foreach (var i in isler) IsSatir(i);
        if (yeniL.Count > 0) { Ayrac(Soz.C("Yeni eklendi, tarihlere bir bak")); foreach (var b in yeniL) Satir(b, false); }
        if (yakin.Count > 0) { Ayrac(Soz.C("Yaklaşanlar")); foreach (var b in yakin) Satir(b, true); }
        if (l.Count > 0 && satirlar.Children.Count > 0) Ayrac(Soz.C("Diğerleri")); foreach (var b in l) Satir(b, false);
    }
    /// Son 50 dosya; gerisi aramayla bulunur
    void InenDoldur(string q)
    {
        List<FileInfo> l; try { l = Evrak.Inenler(Program.InenKlasoru, q); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; l = new List<FileInfo>(); }
        foreach (var f in l.Take(50)) InenSatir(f); if (l.Count > 50) Ayrac(string.Format(Soz.C("{0} dosyadan son 50'si. Diğerleri için ara."), l.Count));
    }
    void InenSatir(FileInfo f)
    {
        var i = isler.FirstOrDefault(x => x.Dosya == f.FullName); string yol = f.FullName;
        var r = new DockPanel(); var c = Kucuk(Ikonlar.Sil, Soz.C("Çöpe at: ") + f.Name, () => { tut = true; bool t = Kabuk.CopeAt(yol, H); tut = false; if (!t) Uyar(Soz.C("Çöpe atılamadı. Dosya başka bir programda açık olabilir.")); Doldur(); }); r.Children.Add(c);
        if (Tanidik(yol)) r.Children.Add(Kucuk(Ikonlar.Cekmece, Soz.C("Çekmeceye taşı: ") + f.Name, () => Al(new[] { yol }, true)));
        r.Children.Add(Yazi(f.Name, i == null ? Evrak.DosyaBilgi(f, DateTime.Now) : i.Hata ?? Soz.C("Claude okuyor…"), Soz.C("Aç: ") + f.Name, () => { if (kurulum.Contains(f.Extension.ToLowerInvariant())) Goster(yol); else Baslat(yol); Hide(); }, DosyaSimge.Dosya(yol))); satirlar.Children.Add(r);
    }
    /// Bunlar tek tıkla çalışmasın, klasörde gösterilsin
    static readonly string[] kurulum = { ".exe", ".msi", ".msix", ".appx", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".jar", ".scr", ".reg", ".lnk", ".hta", ".com" };
    static void Goster(string yol) { Process.Start("explorer.exe", "/select,\"" + yol + "\""); }
    /// Okunan ya da okunamayan dosyanın satırı
    void IsSatir(Is i)
    {
        var r = new DockPanel(); r.Children.Add(Kucuk(Ikonlar.Kapat, Soz.C("Vazgeç: ") + Path.GetFileName(i.Dosya), () => { i.Iptal.Cancel(); isler.Remove(i); Doldur(); }));
        r.Children.Add(Yazi(Path.GetFileName(i.Dosya), i.Hata == null ? Soz.C("Claude okuyor…") : i.Hata + Soz.C(" Doldurmak için tıkla."), Path.GetFileName(i.Dosya), i.Hata == null ? (Action)null : () => { isler.Remove(i); eski = null; yeni = i; YeniKart(); }, DosyaSimge.Dosya(i.Dosya), i.Hata != null)); satirlar.Children.Add(r);
    }
    static string TurGlif(string t)
    {
        switch (t) { case "Garanti": return Ikonlar.Garanti; case "Fatura": return Ikonlar.Fatura; case "Sözleşme": return Ikonlar.Liste; case "Kimlik": return Ikonlar.Kimlik; case "Araç": return Ikonlar.Arac; case "Sağlık": return Ikonlar.Saglik; default: return Ikonlar.Belge; }
    }
    static Button Kucuk(string g, string ad, Action a) { var b = Uygulama.Glif(g, ad, a); DockPanel.SetDock(b, Dock.Right); return b; }
    static Button Yazi(string ust, string alt, string ad, Action a, FrameworkElement simge, bool uzun = false)
    {
        var i = new StackPanel(); i.Children.Add(new TextBlock { Text = ust, TextTrimming = TextTrimming.CharacterEllipsis }); uzun = uzun || alt.Contains("\n");
        i.Children.Add(new TextBlock { Text = alt, FontSize = 13, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = uzun ? TextWrapping.Wrap : TextWrapping.NoWrap });
        var d = Uygulama.Dugme(DosyaSimge.Satir(simge, i), ad, a); d.ToolTip = null; d.Padding = new Thickness(10, 6, 6, 6); d.HorizontalContentAlignment = HorizontalAlignment.Stretch; return d;
    }
    void Ayrac(string s) { satirlar.Children.Add(new TextBlock { Text = s, FontSize = 13, Opacity = .8, Margin = new Thickness(10, 6, 0, 2) }); }
    void Satir(Belge b, bool yakin)
    {
        var k = Evrak.Kalan(b, DateTime.Now); string not_, alt = string.Join(" · ", new[] { Soz.C(b.Tur ?? ""), k == null ? "" : yakin ? Evrak.KalanYazi(k.Value) : Soz.C("bitiş ") + Evrak.Goster(b.Bitis), b.Kurum }.Where(s => !string.IsNullOrEmpty(s)));
        if (!yakin && yeniler.TryGetValue(b, out not_) && ara.Text.Trim() == "") alt = string.Join("\n", new[] { Soz.C(b.Tur ?? "") + (string.IsNullOrEmpty(b.Kurum) ? "" : " · " + b.Kurum), string.IsNullOrEmpty(b.Tarih) ? "" : Soz.C("Belge tarihi ") + Evrak.Goster(b.Tarih), k == null ? Soz.C("Bitiş tarihi bulunamadı") : Soz.C("Bitiş ") + Evrak.Goster(b.Bitis), not_ }.Where(s => !string.IsNullOrEmpty(s)));
        var r = new DockPanel(); r.Children.Add(Kucuk(Ikonlar.Duzenle, Soz.C("Düzenle: ") + b.Ad, () => Duzenle(b)));
        if (yakin || k < 0) { var n = Uygulama.Nokta(k < 0 ? "YMercan" : "YLime", Soz.C(k < 0 ? "süresi geçti" : "süresi yaklaşıyor")); n.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(n, Dock.Left); r.Children.Add(n); }
        r.Children.Add(Yazi(b.Ad, alt, Soz.C("Aç: ") + b.Ad, () => { if (File.Exists(E.Yol(b))) { Baslat(E.Yol(b)); Hide(); } else Uyar(Soz.C("Dosya çekmece klasöründe yok. Taşınmış ya da silinmiş olabilir:") + "\n" + E.Yol(b)); }, DosyaSimge.Glif(TurGlif(b.Tur)))); satirlar.Children.Add(r);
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
        var d = new Microsoft.Win32.OpenFileDialog { Title = Soz.C("Belge seç"), Multiselect = true, Filter = Soz.C("Belge") + "|" + string.Join(";", Evrak.Uzantilar.Select(u => "*" + u)) };
        tut = true; bool? t = d.ShowDialog(this); tut = false; if (t == true) Al(d.FileNames);
    }
    public void Al(string[] l, bool inen = false)
    {
        if (!inen) sekme.SelectedIndex = 0; isler.RemoveAll(x => x.Hata != null && l.Contains(x.Dosya));
        foreach (var f in l.Where(f => Tanidik(f) && isler.All(x => x.Dosya != f))) { var i = new Is { Dosya = f, Tasi = inen }; if (U.A.HemenOku) isler.Add(i); else sira.Enqueue(i); }
        if (yeni == null && eski == null && sira.Count > 0) Siradaki(); // açık kart varsa sırada bekler
        Calis(); if (inen && IsVisible) { if (cekmece.IsVisible) Doldur(); } else Ac(2); if (!l.Any(Tanidik)) Uyar(Soz.C("Çekmeceye yalnız PDF ve fotoğraf konabiliyor."));
    }
    /// Sıradakileri Claude'a okutur ve çekmeceye koyar; pencere kapalıyken de sürer
    async void Calis()
    {
        if (calisiyor) return; calisiyor = true; Is i;
        while ((i = isler.FirstOrDefault(x => x.Hata == null)) != null)
        {
            try
            {
                var s = await Task.Run(() => Okuyucu.Oku(i.Dosya, i.Iptal.Token)); if (!isler.Contains(i)) continue;
                if (s.B.Ad == "") s.B.Ad = Path.GetFileNameWithoutExtension(i.Dosya); E.Ekle(i.Dosya, s.B, i.Tasi); isler.Remove(i); yeniler[s.B] = s.Aciklama;
            }
            catch (OperationCanceledException) { isler.Remove(i); }
            catch (OkumaHatasi e) { i.Hata = e.Message; }
            catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; i.Hata = Soz.C("Çekmeceye konamadı: ") + e.Message; }
            if (cekmece.IsVisible) Doldur(); U.Yenile();
        }
        calisiyor = false;
    }
    /// Karttaki "Claude okusun": bu belge, bekleyenler ve bundan sonrakiler kendiliğinden okunur
    void KendiOkusun() { U.A.HemenOku = true; yeni.Hata = null; isler.Add(yeni); isler.AddRange(sira); sira.Clear(); Liste(); Calis(); Doldur(); }
    void Siradaki()
    {
        if (okuma != null) okuma.Cancel(); eski = null; yeni = null;
        if (sira.Count == 0) { Liste(); return; }
        yeni = sira.Dequeue(); YeniKart();
    }
    void YeniKart() { Kart(new Belge { Ad = Path.GetFileNameWithoutExtension(yeni.Dosya), Tur = "Diğer" }, Path.GetFileName(yeni.Dosya)); if (yeni.Hata != null) Mesaj(yeni.Hata, true); }
    void Duzenle(Belge b) { yeni = null; eski = b; Kart(b, b.Dosya); }
    void Kart(Belge b, string dosya)
    {
        baslik.Text = eski != null ? Soz.C("Belgeyi düzenle") : sira.Count > 0 ? string.Format(Soz.C("Yeni belge, sırada {0} tane daha"), sira.Count) : Soz.C("Yeni belge");
        cekmece.Visibility = Visibility.Collapsed; kart.Visibility = Visibility.Visible; claude.Visibility = Visibility.Visible; cop.Visibility = eski != null ? Visibility.Visible : Visibility.Collapsed;
        dosyaAdi.Text = dosya; kaydet.Content = eski != null ? Soz.C("Kaydet") : Soz.C("Çekmeceye koy"); OkumaDurumu(false); Mesaj("", false); Yerlestir(b, ""); UstBak();
    }
    void Yerlestir(Belge b, string not_)
    {
        ad.Text = b.Ad; tur.SelectedIndex = Math.Max(0, Array.IndexOf(Evrak.Turler, b.Tur)); kurum.Text = b.Kurum ?? ""; tarih.Text = Evrak.Goster(b.Tarih); bitis.Text = Evrak.Goster(b.Bitis);
        bitisNot.Text = not_; bitisNot.Visibility = not_ == "" ? Visibility.Collapsed : Visibility.Visible;
    }
    void Mesaj(string s, bool hata) { mesaj.Text = s; mesaj.Visibility = s == "" ? Visibility.Collapsed : Visibility.Visible; mesaj.SetResourceReference(TextBlock.ForegroundProperty, hata ? "HataYazi" : "Yazi"); }
    void OkumaDurumu(bool v) { okut.Content = v ? Soz.C("Okumayı durdur") : Soz.C("Claude okusun"); okutNot.Text = v ? Soz.C("Claude okuyor, birkaç saniye sürer…") : U.A.HemenOku || eski != null ? Soz.C("Belge okunmak için Claude'a gönderilir.") : Soz.C("Bu belge ve bundan sonra bırakacakların Claude'a gönderilir, alanları o doldurur. Ayarlar'dan kapatabilirsin."); }

    async void Okut()
    {
        string f = E.Yol(eski); var o = okuma = new CancellationTokenSource(); OkumaDurumu(true); Mesaj("", false);
        try
        {
            var s = await Task.Run(() => Okuyucu.Oku(f, o.Token)); if (okuma != o || o.IsCancellationRequested) return;
            if (s.B.Ad == "") s.B.Ad = ad.Text; Yerlestir(s.B, s.Aciklama); claude.Visibility = Visibility.Collapsed; Mesaj(s.B.Bitis == "" ? Soz.C("Claude okudu. Bitiş tarihi bulamadı, varsa sen yaz.") : Soz.C("Claude okudu. Kontrol edip kaydet."), false);
        }
        catch (OperationCanceledException) { }
        catch (OkumaHatasi e) { if (okuma == o && !o.IsCancellationRequested) Mesaj(e.Message, true); }
        finally { if (okuma == o) { okuma = null; OkumaDurumu(false); } }
    }
    void Kaydet()
    {
        string t = Evrak.Anla(tarih.Text), s = Evrak.Anla(bitis.Text);
        if (ad.Text.Trim() == "") { Mesaj(Soz.C("Belgeye bir ad ver."), true); ad.Focus(); return; }
        if (t == null || s == null) { Mesaj(Soz.C("Bu tarihi anlayamadım. Gün.ay.yıl olarak yaz, örneğin 05.03.2027."), true); (t == null ? tarih : bitis).Focus(); return; }
        var b = new Belge { Ad = ad.Text.Trim(), Tur = Evrak.Turler[Math.Max(0, tur.SelectedIndex)], Kurum = kurum.Text.Trim(), Tarih = t, Bitis = s };
        try { if (eski != null) E.Degistir(eski, b); else E.Ekle(yeni.Dosya, b, yeni.Tasi); }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Mesaj(Soz.C("Kaydedilemedi: ") + e.Message, true); return; }
        Siradaki(); U.Yenile();
    }
    void CopeAt()
    {
        var b = eski; if (File.Exists(E.Yol(b))) { tut = true; bool t = Kabuk.CopeAt(E.Yol(b), H); tut = false; if (!t) { Mesaj(Soz.C("Çöpe atılamadı. Dosya başka bir programda açık olabilir."), true); return; } }
        try { E.Liste.Remove(b); yeniler.Remove(b); E.Yaz(); }
        catch (Exception e) { Mesaj(Soz.C("Atılamadı: ") + e.Message, true); return; }
        Siradaki(); U.Yenile();
    }

    // ---- haber ----
    /// Saatte bir bakar; tarihi yaklaşan belge için Windows bildirimi gösterir
    public void HaberBak()
    {
        if ((DateTime.Now - sonBakis).TotalMinutes < 60) return; sonBakis = DateTime.Now; List<Belge> l;
        try { l = E.HaberVerilecek(DateTime.Now); } catch (IOException) { return; } // disk yoksa bir saat sonra yine dener
        if (l.Count > 0) Bildir(l.Count == 1 ? l[0].Ad : string.Format(Soz.C("{0} belgenin tarihi yaklaşıyor"), l.Count), string.Join("\n", l.Take(3).Select(b => (l.Count == 1 ? "" : b.Ad + ": ") + Evrak.KalanYazi(Evrak.Kalan(b, DateTime.Now).Value))));
    }
    static void Bildir(string baslik, string metin)
    {
        Func<string, string> k = System.Security.SecurityElement.Escape; string x = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("<toast><visual><binding template=\"ToastGeneric\"><text>" + k(baslik) + "</text><text>" + k(metin) + "</text></binding></visual></toast>"));
        string b = "[Windows.UI.Notifications.ToastNotificationManager,Windows.UI.Notifications,ContentType=WindowsRuntime]>$null;[Windows.Data.Xml.Dom.XmlDocument,Windows.Data.Xml.Dom.XmlDocument,ContentType=WindowsRuntime]>$null;$x=New-Object Windows.Data.Xml.Dom.XmlDocument;$x.LoadXml([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + x + "')));[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier('{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe').Show([Windows.UI.Notifications.ToastNotification]::new($x))";
        try { Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(b))) { UseShellExecute = false, CreateNoWindow = true }); } catch (System.ComponentModel.Win32Exception) { } // turuncu nokta yine durur
    }
}
