// Çubuktaki öğeler ve ayarlar. Tek dosyada durur: veri\cubuk.json
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Web.Script.Serialization;
using System.Windows.Media;

/// Uygulama ya da (Ic doluysa) klasör
public class Oge
{
    public string Id { get; set; } public string Ad { get; set; } public string Exe { get; set; } public List<Oge> Ic { get; set; }
    [ScriptIgnore] public bool KlasorMu { get { return Ic != null; } }
    [ScriptIgnore] public bool CizgiMi { get { return Id == "cizgi"; } }
    /// Aynı uygulama mı: kimlik, yoksa dosya yolu
    public bool Ayni(Oge o) { return string.Equals(Id, o.Id, StringComparison.OrdinalIgnoreCase); }
}

/// Telefondaki gibi: bırakınca klasör olur, tek uygulama kalınca klasör dağılır
public static class Dizi
{
    /// Klasör en az kaç uygulamayla durur. Windows çubuğunda 1: klasörden çıkan uygulamanın görüneceği başka yer yok
    public static int EnAz = 2;
    /// Sırada her zaman tek çizgi olur; açık programlar onun arkasında belirir
    public static void CizgiKoy(List<Oge> l) { var c = l.FirstOrDefault(o => o.CizgiMi) ?? new Oge { Id = "cizgi", Ad = "Çizgi" }; l.RemoveAll(o => o.CizgiMi && o != c); if (!l.Contains(c)) l.Add(c); }
    /// Yeni uygulama çizginin önüne gelir
    public static void Ekle(List<Oge> l, Oge o) { int i = l.FindIndex(x => x.CizgiMi); l.Insert(i < 0 ? l.Count : i, o); }
    public static void Cikar(List<Oge> l, Oge o)
    {
        if (l.Remove(o)) return;
        var k = l.FirstOrDefault(x => x.KlasorMu && x.Ic.Contains(o)); if (k == null) return;
        k.Ic.Remove(o); if (k.Ic.Count < EnAz) { int i = l.IndexOf(k); l.RemoveAt(i); l.InsertRange(i, k.Ic); }
    }
    /// once: hangi öğenin önüne (yoksa sona)
    public static void Tasi(List<Oge> l, Oge o, Oge once)
    {
        if (o == once) return;
        Cikar(l, o); int i = once == null ? -1 : l.IndexOf(once); l.Insert(i < 0 ? l.Count : i, o);
    }
    public static Oge Birlestir(List<Oge> l, Oge hedef, Oge o)
    {
        if (hedef == o || o.KlasorMu || o.CizgiMi || hedef.CizgiMi || !l.Contains(hedef) || (hedef.KlasorMu && hedef.Ic.Contains(o))) return null;
        Cikar(l, o);
        if (hedef.KlasorMu) { hedef.Ic.Add(o); return hedef; }
        var k = new Oge { Id = "klasor:" + Guid.NewGuid().ToString("N").Substring(0, 8), Ad = Soz.C("Klasör"), Ic = new List<Oge> { hedef, o } };
        l[l.IndexOf(hedef)] = k; return k;
    }
}

public class Ayar : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    readonly Dictionary<string, object> d = new Dictionary<string, object>();
    T Al<T>(T ilk, [CallerMemberName] string ad = null) { object v; return d.TryGetValue(ad, out v) ? (T)v : ilk; }
    void Koy(object v, [CallerMemberName] string ad = null) { d[ad] = v; Bildir(ad); }
    void Koy(int v, int en, int cok, [CallerMemberName] string ad = null) { d[ad] = Math.Max(en, Math.Min(cok, v)); Bildir(ad); }
    void Bildir(string ad) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(ad)); }
    public void Sifirla() { var dil = Dil; d.Clear(); d["Dil"] = dil; Bildir(""); }

    public string Renk { get { return Al("#FFFEFA"); } set { if (RenkMi(value)) Koy(value); } }
    public bool Gecis { get { return Al(false); } set { Koy(value); } }      // zemin iki renk arasında geçiş yapar
    public string Renk2 { get { return Al("#1F4E79"); } set { if (RenkMi(value)) Koy(value); } }
    public string Vurgu { get { return Al(""); } set { if (value == "" || RenkMi(value)) Koy(value); } } // simge arkasındaki işaret; boş: yazı rengi
    public int VurguGuc { get { return Al(14); } set { Koy(value, 0, 100); } }
    public int Saydam { get { return Al(0); } set { Koy(value, 0, 85); } }
    public int Simge { get { return Al(28); } set { Koy(value, 18, 56); } }
    public int Kose { get { return Al(16); } set { Koy(value, 0, 36); } }
    public int Yer { get { return Al(1); } set { Koy(value, 0, 1); } }      // üst, alt
    public int Hiza { get { return Al(1); } set { Koy(value, 0, 2); } }     // sol, orta, sağ
    /// Windows'un kendi çubuğu kalır; üstünde yalnız klasörler, Bugün ve Notlar düğmesi durur
    public bool WinCubuk { get { return Al(false); } set { if (value == WinCubuk) return; d["WinCubuk"] = value; Bildir(""); } }
    [ScriptIgnore] public int CubukSira { get { return WinCubuk ? 1 : 0; } set { if (value >= 0) WinCubuk = value == 1; } }
    [ScriptIgnore] public bool Ustte { get { return Yer == 0 && !WinCubuk; } }
    [ScriptIgnore] public bool Gizler { get { return CubukGizle && !WinCubuk; } }
    public bool Tam { get { return Al(false); } set { Koy(value); } }       // ekranın bütün genişliği, kenara yapışık
    public int Bosluk { get { return Al(6); } set { Koy(value, 0, 40); } }
    public int Gorunme { get { return Al(0); } set { Koy(value, 0, 1); } }  // hep, kenara gelince
    public bool CubukGizle { get { return Al(true); } set { Koy(value); } } // Windows görev çubuğu
    public int Tema { get { return Al(0); } set { Koy(value, 0, 4); } }     // özgün, çizgi, koyu, açık, kullanıcının paketi
    public bool Centik { get { return Al(true); } set { Koy(value); } }     // çubuk gizliyken kenarda iz
    public string BildirimRenk { get { return Al("#FF7B61"); } set { if (RenkMi(value)) Koy(value); } } // okunmamış sayısı, yeni bildirim noktası
    public string CentikRenk { get { return Al(""); } set { if (value == "" || RenkMi(value)) Koy(value); } } // boş: yazı rengi
    public bool Cekmece { get { return Al(true); } set { Koy(value); } }    // Evrak Çekmecesi
    public bool HemenOku { get { return Al(false); } set { Koy(value); } }  // bırakılan belge sormadan Claude'a gitsin
    public bool Masaustu { get { return Al(true); } set { Koy(value); } }   // köşeden masaüstü
    public bool Baslat { get { return Al(true); } set { Koy(value); } }
    public bool Sistem { get { return Al(true); } set { Koy(value); } }
    public bool Saat { get { return Al(true); } set { Koy(value); } }
    public bool Not { get { return Al(true); } set { Koy(value); } }        // Notlar sekmesi
    public int SonSekme { get { return Al(0); } set { Koy(value, 0, 2); } } // paneldeki son sekme: notlar, pano, çekmece
    public bool Bugun { get { return Al(true); } set { Koy(value); } }      // öteki iki uygulamanın özeti
    public bool Pano { get { return Al(true); } set { Koy(value); } }       // kopyalananların geçici listesi
    public bool Muzik { get { return Al(true); } set { Koy(value); } }      // çalan parça
    public bool Ekranlar { get { return Al(true); } set { Koy(value); } }   // öteki ekranlarda da çubuk
    public string Dil { get { return Al(""); } set { if (value == "" || value == "tr" || value == "en") Koy(value); } } // boş: hiç seçilmedi, paketin dili
    [ScriptIgnore] public int DilSira { get { return Soz.En ? 0 : 1; } set { if (value >= 0) Dil = value == 0 ? "en" : "tr"; } }
    /// Seçili hazır tema; elle değiştirildiyse -1
    [ScriptIgnore] public int Hazir
    {
        get { return HazirTema.Hepsi.FindIndex(t => t.Renk == Renk && t.Gecis == Gecis && (!Gecis || t.Renk2 == Renk2) && t.Vurgu == Vurgu && t.Guc == VurguGuc && t.Saydam == Saydam); }
        set { if (value < 0 || value == Hazir) return; var t = HazirTema.Hepsi[value]; d["Renk"] = t.Renk; d["Gecis"] = t.Gecis; if (t.Gecis) d["Renk2"] = t.Renk2; d["Vurgu"] = t.Vurgu; d["VurguGuc"] = t.Guc; d["Saydam"] = t.Saydam; Bildir(""); }
    }

    public static bool RenkMi(string s) { try { return ColorConverter.ConvertFromString(s) is Color; } catch (Exception) { return false; } }
    public static Color Renge(string s) { return (Color)ColorConverter.ConvertFromString(s); }
    public static Color Orta(Color a, Color b) { return Color.FromRgb((byte)((a.R + b.R) / 2), (byte)((a.G + b.G) / 2), (byte)((a.B + b.B) / 2)); }
    public static Brush Boya(Color a, Color b, byte opak) { a.A = b.A = opak; return a == b ? (Brush)new SolidColorBrush(a) : new LinearGradientBrush(a, b, new System.Windows.Point(0, 0), new System.Windows.Point(1, 1)); }
    /// Zemin rengi üstünde daha okunaklı olan: beyaz mı siyah mı
    public static Color YaziRengi(Color c)
    {
        double p = Parlak(c); return 1.05 / (p + .05) >= (p + .05) / .06 ? Colors.White : Color.FromRgb(28, 27, 24);
    }
    public static double Parlak(Color c) { return 0.2126 * c.ScR + 0.7152 * c.ScG + 0.0722 * c.ScB; } // Sc değerleri zaten doğrusal
}

/// Görünüm sekmesindeki hazır temalar
public class HazirTema
{
    public string Ad, Renk, Renk2, Vurgu; public int Guc, Saydam; public bool Gecis { get { return Renk2 != null; } }
    HazirTema(string ad, string renk, string renk2, string vurgu, int guc, int saydam) { Ad = ad; Renk = renk; Renk2 = renk2; Vurgu = vurgu; Guc = guc; Saydam = saydam; }
    public static readonly List<HazirTema> Hepsi = new List<HazirTema>
    {
        new HazirTema("Açık", "#FFFEFA", null, "", 14, 0), new HazirTema("Gece", "#0B0D0C", null, "", 14, 12), new HazirTema("Cam", "#0B0D0C", null, "", 18, 60), new HazirTema("Grafit", "#2A2E35", null, "#8AB4F8", 28, 8),
        new HazirTema("Okyanus", "#0C2340", "#14596B", "#6FD6E8", 26, 8), new HazirTema("Orman", "#10291F", "#2C5C40", "#A8E08A", 24, 8), new HazirTema("Akşam", "#33173F", "#8F3A3A", "#FFB37A", 30, 8), new HazirTema("Lavanta", "#E9E3F8", "#CFE4F6", "#6B4FBB", 20, 6)
    };
    public string Gorunen { get { return Soz.C(Ad); } }
    public Color Yazi { get { return Ayar.YaziRengi(Ayar.Orta(Ayar.Renge(Renk), Ayar.Renge(Renk2 ?? Renk))); } }
    public Brush Firca { get { return Ayar.Boya(Ayar.Renge(Renk), Ayar.Renge(Renk2 ?? Renk), 255); } }
    public Brush YaziFirca { get { return new SolidColorBrush(Yazi); } }
    public Brush VurguFirca { get { var c = Vurgu == "" ? Yazi : Ayar.Renge(Vurgu); return new SolidColorBrush(Color.FromArgb((byte)(Math.Min(100, Guc * 2) * 2.55), c.R, c.G, c.B)); } }
}

public class Veri
{
    public Ayar Ayar { get; set; } public List<Oge> Ogeler { get; set; }
    /// Windows görev çubuğunun bizden önceki durumu; -1: şu an gizlemiyoruz
    public int OncekiCubuk { get; set; }
    /// Ortak açık tasarıma geçildi (1); ilk açılış kısayolları kuruldu
    public int Tasarim { get; set; } public bool Kisayol { get; set; }
    /// Eski sürümün kaydı ya da ilk açılış. Eski kullanıcı bugüne kadar gördüğü dilde kalır; eski varsayılan koyu renk açık tasarıma geçer, kendi seçtiği renge dokunulmaz
    public bool Gec(bool yeni, bool windowsTurkce)
    {
        var a = Ayar; if (a.Dil == "") a.Dil = yeni ? Soz.Ilk : windowsTurkce ? "tr" : "en"; if (Tasarim > 0) return false; Tasarim = 1;
        if (yeni || a.Gecis || a.Renk != "#0B0D0C" || a.Saydam >= 30) return false;
        a.Hazir = 0; if (a.Kose == 14) a.Kose = 16; if (a.BildirimRenk == "#FF852E" || Ayar.Parlak(Ayar.Renge(a.BildirimRenk)) > .6) a.BildirimRenk = "#FF7B61"; if (a.CentikRenk != "" && Ayar.Parlak(Ayar.Renge(a.CentikRenk)) > .6) a.CentikRenk = ""; return true;
    }
    public Veri() { Ayar = new Ayar(); Ogeler = new List<Oge>(); OncekiCubuk = -1; }

    public static Veri Oku(string dosya)
    {
        if (!File.Exists(dosya)) return null;
        try
        {
            var v = new JavaScriptSerializer().Deserialize<Veri>(File.ReadAllText(dosya));
            if (v == null || v.Ayar == null || v.Ogeler == null) throw new InvalidDataException();
            v.Ogeler.RemoveAll(Bozuk); foreach (var k in v.Ogeler.Where(k => k.KlasorMu)) k.Ic.RemoveAll(o => Bozuk(o) || o.KlasorMu);
            return v;
        }
        catch (Exception e)
        {
            if (e is IOException && !(e is InvalidDataException)) throw; // dosya kilitliyse üstüne yazma
            File.Copy(dosya, dosya + Program.Ad(".bozuk-", ".damaged-") + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
            return dosya.EndsWith(Program.Onceki) ? null : Oku(dosya + Program.Onceki); // bir önceki kayıt
        }
    }
    static bool Bozuk(Oge o) { return o == null || o.Id == null || o.Ad == null; }
    public void Yaz(string dosya)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dosya));
        var b = new System.Text.UTF8Encoding(false).GetBytes(new JavaScriptSerializer().Serialize(this));
        using (var f = new FileStream(dosya + ".yeni", FileMode.Create, FileAccess.Write)) { f.Write(b, 0, b.Length); f.Flush(true); } // diske insin: bilgisayar birden kapanırsa ayar kaybolmasın
        if (File.Exists(dosya)) File.Replace(dosya + ".yeni", dosya, dosya + Program.Onceki); else File.Move(dosya + ".yeni", dosya);
    }
}
