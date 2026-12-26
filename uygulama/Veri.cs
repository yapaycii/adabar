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
    public string Id { get; set; } public string Ad { get; set; } public string Exe { get; set; } public string Resim { get; set; } public List<Oge> Ic { get; set; }
    [ScriptIgnore] public bool KlasorMu { get { return Ic != null; } }
    [ScriptIgnore] public bool CizgiMi { get { return Id == "cizgi"; } }
    /// Aynı uygulama mı: kimlik, yoksa dosya yolu
    public bool Ayni(Oge o) { return string.Equals(Id, o.Id, StringComparison.OrdinalIgnoreCase); }
}

/// Telefondaki gibi: bırakınca klasör olur, tek uygulama kalınca klasör dağılır
public static class Dizi
{
    /// Sırada her zaman tek çizgi olur; açık programlar onun arkasında belirir
    public static void CizgiKoy(List<Oge> l) { var c = l.FirstOrDefault(o => o.CizgiMi) ?? new Oge { Id = "cizgi", Ad = "Çizgi" }; l.RemoveAll(o => o.CizgiMi && o != c); if (!l.Contains(c)) l.Add(c); }
    /// Yeni uygulama çizginin önüne gelir
    public static void Ekle(List<Oge> l, Oge o) { int i = l.FindIndex(x => x.CizgiMi); l.Insert(i < 0 ? l.Count : i, o); }
    public static void Cikar(List<Oge> l, Oge o)
    {
        if (l.Remove(o)) return;
        var k = l.FirstOrDefault(x => x.KlasorMu && x.Ic.Contains(o)); if (k == null) return;
        k.Ic.Remove(o); if (k.Ic.Count < 2) { int i = l.IndexOf(k); l.RemoveAt(i); l.InsertRange(i, k.Ic); }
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
        var k = new Oge { Id = "klasor:" + Guid.NewGuid().ToString("N").Substring(0, 8), Ad = "Klasör", Ic = new List<Oge> { hedef, o } };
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
    public void Sifirla() { d.Clear(); Bildir(""); }

    public string Renk { get { return Al("#0B0D0C"); } set { if (RenkMi(value)) Koy(value); } }
    public int Saydam { get { return Al(12); } set { Koy(value, 0, 85); } }
    public int Simge { get { return Al(28); } set { Koy(value, 18, 56); } }
    public int Kose { get { return Al(14); } set { Koy(value, 0, 36); } }
    public int Yer { get { return Al(1); } set { Koy(value, 0, 1); } }      // üst, alt
    public int Hiza { get { return Al(1); } set { Koy(value, 0, 2); } }     // sol, orta, sağ
    public int Bosluk { get { return Al(6); } set { Koy(value, 0, 40); } }
    public int Gorunme { get { return Al(0); } set { Koy(value, 0, 1); } }  // hep, kenara gelince
    public bool CubukGizle { get { return Al(true); } set { Koy(value); } } // Windows görev çubuğu
    public int Tema { get { return Al(0); } set { Koy(value, 0, 3); } }     // özgün, çizgi, koyu, açık
    public bool Centik { get { return Al(true); } set { Koy(value); } }     // çubuk gizliyken kenarda iz
    public string CentikRenk { get { return Al(""); } set { if (value == "" || RenkMi(value)) Koy(value); } } // boş: yazı rengi
    public bool Cekmece { get { return Al(true); } set { Koy(value); } }    // Evrak Çekmecesi
    public bool HemenOku { get { return Al(false); } set { Koy(value); } }  // bırakılan belge sormadan Claude'a gitsin
    public bool Masaustu { get { return Al(true); } set { Koy(value); } }   // köşeden masaüstü
    public bool Baslat { get { return Al(true); } set { Koy(value); } }
    public bool Sistem { get { return Al(true); } set { Koy(value); } }
    public bool Saat { get { return Al(true); } set { Koy(value); } }

    public static bool RenkMi(string s) { try { return ColorConverter.ConvertFromString(s) is Color; } catch (Exception) { return false; } }
    /// Zemin rengi üstünde daha okunaklı olan: beyaz mı siyah mı
    public static Color YaziRengi(Color c)
    {
        double p = 0.2126 * c.ScR + 0.7152 * c.ScG + 0.0722 * c.ScB; // Sc değerleri zaten doğrusal
        return 1.05 / (p + .05) >= (p + .05) / .05 ? Colors.White : Color.FromRgb(17, 20, 18);
    }
}

public class Veri
{
    public Ayar Ayar { get; set; } public List<Oge> Ogeler { get; set; }
    /// Windows görev çubuğunun bizden önceki durumu; -1: şu an gizlemiyoruz
    public int OncekiCubuk { get; set; }
    public Veri() { Ayar = new Ayar(); Ogeler = new List<Oge>(); OncekiCubuk = -1; }

    // 0.1 denemesinin dosyası (veri\ayarlar.json); yalnız okunur
    public class Eski { public Ayar Ayar { get; set; } public List<EskiKlasor> Klasorler { get; set; } }
    public class EskiKlasor { public string Ad { get; set; } public List<Oge> Uyg { get; set; } }

    public static Veri Oku(string dosya)
    {
        if (!File.Exists(dosya)) return EskidenAl(Path.Combine(Path.GetDirectoryName(dosya), "ayarlar.json"));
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
            File.Copy(dosya, dosya + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            return null;
        }
    }
    static bool Bozuk(Oge o) { return o == null || o.Id == null || o.Ad == null; }
    static Veri EskidenAl(string dosya)
    {
        if (!File.Exists(dosya)) return null;
        Eski e; try { e = new JavaScriptSerializer().Deserialize<Eski>(File.ReadAllText(dosya)); } catch (Exception) { return null; }
        if (e == null || e.Ayar == null || e.Klasorler == null) return null;
        var v = new Veri { Ayar = e.Ayar }; var var_ = new HashSet<string>();
        foreach (var k in e.Klasorler.Where(k => k != null && k.Uyg != null))
        {
            var l = k.Uyg.Where(o => !Bozuk(o) && var_.Add(o.Id)).ToList();
            // "Sabitler" bizim açtığımız klasördü, yeni düzende tek sıraya yayılır
            if (k.Ad == "Sabitler" || l.Count < 2) v.Ogeler.AddRange(l); else v.Ogeler.Add(new Oge { Id = "klasor:" + v.Ogeler.Count, Ad = k.Ad ?? "Klasör", Ic = l });
        }
        return v;
    }
    public void Yaz(string dosya)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dosya));
        File.WriteAllText(dosya + ".yeni", new JavaScriptSerializer().Serialize(this));
        if (File.Exists(dosya)) File.Replace(dosya + ".yeni", dosya, null); else File.Move(dosya + ".yeni", dosya);
    }
}
