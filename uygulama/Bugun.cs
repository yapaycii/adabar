// "Bugün" düğmesi: Hedef Adaları ile Nereye Gitti'nin bugünkü özeti. Yalnız okur; ikisi de bu bilgisayarda kendi adresinde çalışır.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

static class Bugun
{
    public class Satir { public string Ust, Alt; public bool Uyar; }
    /// Not: satırların altındaki söz
    public class Ozet { public readonly List<Satir> Satirlar = new List<Satir>(); public string Not = ""; }
    // shortcut: varsayılan kapılar; uygulama --port ile başka kapıda açılırsa kapalı görünür
    class Kaynak { public string Ad, Kimlik; public int Kapi; public Func<Dictionary<string, object>, DateTime, Ozet> Coz; public string Adres { get { return "http://127.0.0.1:" + Kapi + "/"; } } }
    static readonly Kaynak[] kaynaklar = { new Kaynak { Ad = "Hedef Adaları", Kimlik = "hedef-adalari", Kapi = 4180, Coz = Ada }, new Kaynak { Ad = "Nereye Gitti", Kimlik = "nereye-gitti", Kapi = 4190, Coz = Para } };

    static Oge Kurulu(Uygulama u, Kaynak k) { return u.Yuklu.FirstOrDefault(o => string.Equals(o.Ad, k.Ad, StringComparison.OrdinalIgnoreCase)); }
    /// İkisi de kurulu değilse düğme çıkmaz
    public static bool Var(Uygulama u) { return kaynaklar.Any(k => Kurulu(u, k) != null); }

    public static FrameworkElement Govde(Uygulama u, Action<Oge> git)
    {
        var s = new StackPanel { Margin = new Thickness(8, 8, 8, 10), Width = 300 };
        foreach (var k in kaynaklar)
        {
            var o = Kurulu(u, k); if (o == null) continue;
            if (s.Children.Count > 0) { var c = new Border { Height = 1, Margin = new Thickness(8) }; c.SetResourceReference(Border.BackgroundProperty, "Ust"); s.Children.Add(c); }
            var ust = new DockPanel { Margin = new Thickness(8, 0, 0, 2) }; var b = Uygulama.Dugme(Soz.C("Aç"), Soz.C("Aç: ") + k.Ad, () => git(o)); DockPanel.SetDock(b, Dock.Right); ust.Children.Add(b);
            ust.Children.Add(new TextBlock { Text = k.Ad, FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center }); s.Children.Add(ust);
            var ic = new StackPanel(); ic.Children.Add(Soluk(Soz.C("Bakılıyor…"))); s.Children.Add(ic); Doldur(ic, k);
        }
        return s;
    }
    static TextBlock Soluk(string m) { return new TextBlock { Text = m, FontSize = 12, Opacity = .8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 4, 8, 4) }; }
    static async void Doldur(StackPanel ic, Kaynak k)
    {
        var o = await Task.Run(() => Al(k)); ic.Children.Clear();
        foreach (var x in o.Satirlar)
        {
            var y = new StackPanel { Margin = new Thickness(8, 5, 8, 5) }; y.Children.Add(new TextBlock { Text = x.Ust, TextTrimming = TextTrimming.CharacterEllipsis }); if (x.Alt != "") y.Children.Add(new TextBlock { Text = x.Alt, FontSize = 12, Opacity = .8, TextTrimming = TextTrimming.CharacterEllipsis });
            var r = new DockPanel(); if (x.Uyar) { var n = new Border { Width = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(2, 8, 0, 8), Background = Uygulama.Turuncu }; DockPanel.SetDock(n, Dock.Left); r.Children.Add(n); }
            r.Children.Add(y); ic.Children.Add(r);
        }
        if (o.Not != "") ic.Children.Add(Soluk(o.Not));
    }
    static Ozet Al(Kaynak k)
    {
        try
        {
            if (Metin(Oku(k.Adres + "api/ben"), "uygulama") != k.Kimlik) return new Ozet { Not = Soz.C("Özeti okuyamadım.") }; // bu kapıda başka bir program var
            return k.Coz(Oku(k.Adres + "api/veri")["veri"] as Dictionary<string, object>, DateTime.Today);
        }
        catch (WebException e) { return new Ozet { Not = e.Response == null ? Soz.C("Şu an kapalı. Açınca özeti burada görünür.") : Soz.C("Özeti okuyamadım.") }; }
        catch (Exception) { return new Ozet { Not = Soz.C("Özeti okuyamadım.") }; } // verinin biçimi değişmiş olabilir
    }
    static Dictionary<string, object> Oku(string adres)
    {
        var q = (HttpWebRequest)WebRequest.Create(adres); q.Proxy = null; q.Timeout = q.ReadWriteTimeout = 3000;
        using (var c = q.GetResponse()) using (var r = new StreamReader(c.GetResponseStream())) return Coz(r.ReadToEnd());
    }
    public static Dictionary<string, object> Coz(string s) { return (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(s); }
    static string Metin(Dictionary<string, object> d, string a) { object v; return d.TryGetValue(a, out v) ? v as string ?? "" : ""; }
    static double Sayi(Dictionary<string, object> d, string a) { object v; return d.TryGetValue(a, out v) && v != null ? Convert.ToDouble(v, CultureInfo.InvariantCulture) : 0; }
    static List<Dictionary<string, object>> Dizi(Dictionary<string, object> d, string a) { object v; return d.TryGetValue(a, out v) && v is object[] ? ((object[])v).OfType<Dictionary<string, object>>().ToList() : new List<Dictionary<string, object>>(); }

    /// Hedef Adaları: bugün kalan görevler, öncelikliler önde
    public static Ozet Ada(Dictionary<string, object> v, DateTime bugun)
    {
        var o = new Ozet(); object gunler, gun = null; if (v != null && v.TryGetValue("days", out gunler)) ((Dictionary<string, object>)gunler).TryGetValue(bugun.ToString("yyyy-MM-dd"), out gun);
        if (gun == null) { o.Not = Soz.C("Bugünün görevleri, uygulamayı açınca hazırlanır."); return o; }
        var hepsi = Dizi((Dictionary<string, object>)gun, "tasks"); var adalar = Dizi(v, "goals").ToDictionary(g => Metin(g, "id"), g => Metin(g, "name")); object b;
        var kalan = hepsi.Where(t => !(t.TryGetValue("done", out b) && true.Equals(b))).OrderByDescending(t => Sayi(t, "onc")).ThenBy(t => Metin(t, "saat") == "" ? "99" : Metin(t, "saat"), StringComparer.Ordinal).ToList();
        foreach (var t in kalan.Take(5)) { string ada; adalar.TryGetValue(Metin(t, "g"), out ada); o.Satirlar.Add(new Satir { Ust = Metin(t, "t"), Alt = string.Join(" · ", new[] { Metin(t, "saat"), ada, Sayi(t, "min") > 0 ? string.Format(Soz.C("{0} dk"), Sayi(t, "min")) : "" }.Where(x => !string.IsNullOrEmpty(x))) }); }
        o.Not = hepsi.Count == 0 ? Soz.C("Bugün için görev yok.") : kalan.Count == 0 ? Soz.C("Bugünün görevleri bitti.") : (kalan.Count > 5 ? string.Format(Soz.C("{0} görev daha var. "), kalan.Count - 5) : "") + string.Format(Soz.C("Biten: {0}/{1}"), hepsi.Count - kalan.Count, hepsi.Count);
        return o;
    }
    /// Nereye Gitti: bu ay sınırını aşan gruplar ve yedi gün içindeki abonelik ödemeleri
    public static Ozet Para(Dictionary<string, object> v, DateTime bugun)
    {
        var o = new Ozet(); var islem = v == null ? null : Dizi(v, "islemler"); if (v == null || islem.Count + Dizi(v, "abonelikler").Count == 0) { o.Not = Soz.C("Henüz ekstre eklenmemiş."); return o; }
        object ay; string para = v.TryGetValue("ayar", out ay) && ay is Dictionary<string, object> ? Metin((Dictionary<string, object>)ay, "para") : ""; string bu = bugun.ToString("yyyy-MM"); if (para == "" || para == "TRY") para = "TL";
        Func<double, string> tutar = n => n.ToString("N0", Soz.Kultur) + " " + para;
        foreach (var g in Dizi(v, "gruplar"))
        {
            double sinir = Sayi(g, "sinir"), t = islem.Where(x => Metin(x, "g") == Metin(g, "id") && Metin(x, "tarih").StartsWith(bu)).Sum(x => Sayi(x, "tutar"));
            if (sinir > 0 && t > sinir) o.Satirlar.Add(new Satir { Ust = Soz.C(Metin(g, "ad")), Alt = string.Format(Soz.C("bu ayki sınırını {0} aştı"), tutar(t - sinir)), Uyar = true });
        }
        foreach (var x in Dizi(v, "abonelikler").Select(a => new { A = a, G = (Sonraki(a, bugun) - bugun).Days }).Where(x => x.G <= 7).OrderBy(x => x.G))
            o.Satirlar.Add(new Satir { Ust = Metin(x.A, "ad"), Alt = (x.G == 0 ? Soz.C("bugün yenilenir") : x.G == 1 ? Soz.C("yarın yenilenir") : string.Format(Soz.C("{0} gün sonra yenilenir"), x.G)) + " · " + tutar(Sayi(x.A, "tutar")) });
        if (o.Satirlar.Count == 0) o.Not = Soz.C("Bir hafta içinde yenilenecek abonelik yok, sınırını aşan grup da yok."); return o;
    }
    /// Bilinen ödeme gününden başlayarak bugün ya da sonrasındaki ilk ödeme (uygulamadaki hesabın aynısı)
    static DateTime Sonraki(Dictionary<string, object> a, DateTime bugun)
    {
        var son = DateTime.ParseExact(Metin(a, "son"), "yyyy-MM-dd", CultureInfo.InvariantCulture); int adim = Metin(a, "donem") == "ay" ? 1 : 12, k = 0; var t = son;
        while (t < bugun && k < 1200) t = son.AddMonths(adim * ++k); return t;
    }
}
