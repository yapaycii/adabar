// Kısa notlar. Ayarların yanında, notlar.json dosyasında durur; Hedef Adaları kuruluysa oraya da kopyalanır (Bugun.NotGonder).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

public class Not { public string Metin { get; set; } public string Zaman { get; set; } public string Ada { get; set; } public string Giden { get; set; } public string Hedef { get; set; } public string HedefAd { get; set; } public string GidenHedef { get; set; } public Not Kopya() { return (Not)MemberwiseClone(); } } // Zaman: 2027-03-05T14:05. Ada: Hedef Adaları'ndaki kimliği. Giden: oraya en son yazılan metin. Hedef: seçilen ada, GidenHedef: orada bulunduğu ada

public class Notlar
{
    readonly string dosya; public List<Not> Liste = new List<Not>(); public Action Yazildi = delegate { };
    public Notlar(string dosya)
    {
        this.dosya = dosya; if (!File.Exists(dosya)) return;
        string metin = File.ReadAllText(dosya); // kilitliyse hata yükselsin, boş listeyle üstüne yazılmasın
        try { Liste = Coz(metin); }
        catch (Exception)
        {
            File.Copy(dosya, dosya + Program.Ad(".bozuk-", ".damaged-") + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
            try { Liste = Coz(File.ReadAllText(dosya + Program.Onceki)); } catch (Exception) { } // bir önceki kayıt da yoksa boş başlar
        }
    }
    static List<Not> Coz(string s) { var l = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<List<Not>>(s); if (l == null) throw new InvalidDataException(); l.RemoveAll(n => n == null || n.Metin == null); return l; }
    /// Önce diske yazar; yazılamazsa liste eski halinde kalır
    public void Yaz(List<Not> l)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dosya)); File.WriteAllText(dosya + ".yeni", new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(l));
        if (File.Exists(dosya)) File.Replace(dosya + ".yeni", dosya, dosya + Program.Onceki); else File.Move(dosya + ".yeni", dosya); Liste = l; Yazildi();
    }
    public static string ZamanYazi(string z, DateTime simdi)
    {
        DateTime t; if (!DateTime.TryParse(z, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out t)) return ""; int g = (int)(simdi.Date - t.Date).TotalDays;
        return g == 0 ? Soz.C("bugün") + " " + t.ToString("HH:mm") : g == 1 ? Soz.C("dün") : Evrak.Goster(t.ToString("yyyy-MM-dd"));
    }
}

/// Paneldeki Notlar sekmesi: üstte yazma yeri, altında liste. Nota tıklayınca yerinde düzenlenir
class NotSayfa : DockPanel
{
    readonly Uygulama u; readonly Notlar n; readonly Action<string> uyar; readonly TextBox yeni = Kutu(); readonly TextBlock ipucu = new TextBlock { Opacity = .7, Margin = new Thickness(19, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
    readonly StackPanel satirlar = new StackPanel(); readonly DockPanel geri = new DockPanel { Margin = new Thickness(10, 6, 0, 0) }; Not silinen, acik, adali; List<KeyValuePair<string, string>> adalar; bool adaBakiyor; int yer; TextBox acikKutu;
    public NotSayfa(Uygulama u, Notlar n, Action<string> uyar)
    {
        this.u = u; this.n = n; this.uyar = uyar; ipucu.Text = Soz.C("Not yaz, Enter ile ekle"); AutomationProperties.SetName(yeni, Soz.C("Yeni not"));
        var ust = new Grid { Margin = new Thickness(0, 0, 0, 8) }; ust.Children.Add(yeni); ust.Children.Add(ipucu); SetDock(ust, Dock.Top); Children.Add(ust);
        var b = Uygulama.Dugme(Soz.C("Geri al"), Soz.C("Silinen notu geri al"), GeriAl); SetDock(b, Dock.Right); geri.Children.Add(b); geri.Children.Add(new TextBlock { Text = Soz.C("Not silindi."), VerticalAlignment = VerticalAlignment.Center }); SetDock(geri, Dock.Bottom); Children.Add(geri);
        Children.Add(new ScrollViewer { Content = satirlar, MaxHeight = 330, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalAlignment = VerticalAlignment.Top, Focusable = false });
        yeni.TextChanged += delegate { ipucu.Visibility = yeni.Text == "" ? Visibility.Visible : Visibility.Collapsed; };
        yeni.PreviewKeyDown += (o, e) => { if (Gonder(e)) Ekle(); }; yeni.GotKeyboardFocus += delegate { Bitir(); }; Doldur();
    }
    /// Yapıştırılan satırlar kaybolmasın diye çok satırlı
    static TextBox Kutu() { return new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = double.NaN, MinHeight = 34, MaxHeight = 120, MaxLength = 20000, Padding = new Thickness(8, 3, 8, 3), VerticalScrollBarVisibility = ScrollBarVisibility.Hidden }; }
    static bool Gonder(KeyEventArgs e) { if (e.Key != Key.Enter || (Keyboard.Modifiers & ModifierKeys.Shift) != 0) return false; e.Handled = true; return true; }
    public bool TaslakVar { get { return yeni.Text != "" || acik != null; } }
    public void Odaklan() { yeni.Focus(); }

    bool Kaydet(List<Not> l)
    {
        try { n.Yaz(l); return true; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; uyar(Soz.C("Not kaydedilemedi: ") + e.Message); return false; }
    }
    void Ekle()
    {
        string m = yeni.Text.Trim(); if (m == "" || !Bitir()) return; var l = n.Liste.ToList(); l.Insert(0, new Not { Metin = m, Zaman = DateTime.Now.ToString("yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture) });
        if (Kaydet(l)) { yeni.Text = ""; Doldur(); if (Bugun.AdaVar(u)) AdaAc(l[0], true); }
    }
    void Sil(Not x)
    {
        if (!Bitir()) return; int i = n.Liste.IndexOf(x); if (i < 0) return;
        var l = n.Liste.ToList(); l.RemoveAt(i); if (Kaydet(l)) { silinen = x; yer = i; } Doldur();
    }
    void GeriAl() { if (silinen == null || !Bitir()) return; var l = n.Liste.ToList(); l.Insert(Math.Min(yer, l.Count), silinen); if (Kaydet(l)) silinen = null; Doldur(); yeni.Focus(); }
    /// Açık düzenlemeyi kaydeder; boş bırakılan not eski haliyle kalır. Yazılamazsa düzenleme açık kalır
    public bool Bitir()
    {
        if (acik == null) return true; string m = acikKutu.Text.Trim();
        if (m != "" && m != acik.Metin) { var a = acik; if (!Kaydet(n.Liste.Select(x => x == a ? Degis(x, y => y.Metin = m) : x).ToList())) return false; }
        acik = null; Doldur(); return true;
    }
    /// Boşluğa tıklanınca düzenleme kaydedilip kapanır
    public void Bosluga() { if (acik != null && Bitir()) yeni.Focus(); }
    /// Esc: önce düzenlemeden çıkar
    public bool Vazgec() { if (acik == null) return false; acik = null; Doldur(); yeni.Focus(); return true; }
    public void Kapandi() { Bitir(); silinen = adali = null; Doldur(); }
    static Not Degis(Not x, Action<Not> is_) { var y = x.Kopya(); is_(y); return y; }
    /// Notun altında ada seçme düğmelerini açar. kendi: not eklenince kendiliğinden açıldı; uygulama kapalıysa sessizce kapanır
    async void AdaAc(Not x, bool kendi)
    {
        if (!Bitir()) return; adali = x; adaBakiyor = true; Doldur(); var l = await Bugun.Adalar(); if (adali != x) return;
        adalar = l; adaBakiyor = false; if (kendi && (l == null || l.Count == 0)) adali = null; Doldur();
    }
    void AdaSec(Not x, string id, string ad)
    {
        if (n.Liste.Contains(x) && x.Hedef != id && !Kaydet(n.Liste.Select(y => y == x ? Degis(y, z => { z.Hedef = id; z.HedefAd = ad; }) : y).ToList())) return;
        adali = null; Doldur(); yeni.Focus();
    }
    UIElement AdaSecici(Not x)
    {
        if (adaBakiyor || adalar == null || adalar.Count == 0) return new TextBlock { Text = adaBakiyor ? Soz.C("Bakılıyor…") : adalar == null ? Soz.C("Hedef Adaları kapalı. Açınca ada seçebilirsin.") : Soz.C("Hedef Adaları'nda henüz ada yok."), FontSize = 13, Opacity = .8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 0, 10, 8) };
        var w = new WrapPanel { Margin = new Thickness(6, 0, 6, 8) };
        foreach (var a in new[] { new KeyValuePair<string, string>(null, Soz.C("Ada yok")) }.Concat(adalar))
        {
            var k = a; bool secili = x.Hedef == k.Key; var b = Uygulama.Dugme(new TextBlock { Text = k.Value, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 200 }, Soz.C("Ada seç: ") + k.Value, () => AdaSec(x, k.Key, k.Key == null ? null : k.Value));
            b.ToolTip = null; b.Padding = new Thickness(9, 4, 9, 4); b.Margin = new Thickness(2); if (secili) { b.SetResourceReference(Control.BackgroundProperty, "Yazi"); b.SetResourceReference(Control.ForegroundProperty, "Zemin"); AutomationProperties.SetItemStatus(b, Soz.C("seçili")); } else b.SetResourceReference(Control.BackgroundProperty, "Ust"); w.Children.Add(b);
        }
        return w;
    }
    public void Doldur()
    {
        geri.Visibility = silinen != null ? Visibility.Visible : Visibility.Collapsed; satirlar.Children.Clear();
        if (n.Liste.Count == 0) satirlar.Children.Add(new TextBlock { Text = Soz.C("Aklında kalmasın, buraya yaz. Notların yalnız bu bilgisayarda durur."), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Opacity = .8, Margin = new Thickness(12, 20, 12, 20) });
        foreach (var y in n.Liste)
        {
            var x = y; string kisa = x.Metin.Length > 60 ? x.Metin.Substring(0, 60) + "…" : x.Metin;
            if (x == acik) { acikKutu = Kutu(); acikKutu.Text = x.Metin; acikKutu.Margin = new Thickness(0, 2, 0, 2); AutomationProperties.SetName(acikKutu, Soz.C("Notu düzenle")); acikKutu.PreviewKeyDown += (o, e) => { if (Gonder(e) && Bitir()) yeni.Focus(); }; satirlar.Children.Add(acikKutu); continue; }
            var s = new StackPanel(); s.Children.Add(new TextBlock { Text = x.Metin, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 54 }); s.Children.Add(new TextBlock { Text = Notlar.ZamanYazi(x.Zaman, DateTime.Now) + (x.HedefAd == null ? "" : " · " + x.HedefAd), FontSize = 13, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis });
            var r = new DockPanel(); var c = Uygulama.Glif(Ikonlar.Sil, Soz.C("Notu sil: ") + kisa, () => Sil(x)); SetDock(c, Dock.Right); r.Children.Add(c);
            if (Bugun.AdaVar(u)) { var a = Uygulama.Glif(Ikonlar.Ekle, Soz.C("Notun adasını seç: ") + kisa, () => { if (adali == x) { adali = null; Doldur(); } else AdaAc(x, false); }); a.ToolTip = Soz.C("Ada seç"); a.Content = new Viewbox { Child = Cubuk.Cizim(Cubuk.AdaCizimi), Width = 14, Height = 14 }; SetDock(a, Dock.Right); r.Children.Add(a); }
            var b = Uygulama.Dugme(s, Soz.C("Notu düzenle: ") + kisa, () => Duzenle(x)); b.ToolTip = null; b.Padding = new Thickness(10, 6, 6, 6); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; r.Children.Add(b); satirlar.Children.Add(r); if (x == adali) satirlar.Children.Add(AdaSecici(x));
        }
    }
    void Duzenle(Not x) { if (!Bitir()) return; acik = n.Liste.FirstOrDefault(y => y == x); Doldur(); if (acik != null) { acikKutu.Focus(); acikKutu.CaretIndex = acikKutu.Text.Length; } }
}
