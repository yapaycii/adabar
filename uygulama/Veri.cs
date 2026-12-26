// Klasörler ve ayarlar. Tek dosyada durur: veri\ayarlar.json
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Web.Script.Serialization;
using System.Windows.Media;

public class Uyg { public string Id { get; set; } public string Ad { get; set; } }
public class Klasor
{
    public string Id { get; set; } public string Ad { get; set; } public List<Uyg> Uyg { get; set; }
    public Klasor() { Id = Guid.NewGuid().ToString("N").Substring(0, 8); Ad = "Klasör"; Uyg = new List<Uyg>(); }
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
    public int Saydam { get { return Al(8); } set { Koy(value, 0, 85); } }
    public int Simge { get { return Al(40); } set { Koy(value, 24, 64); } }
    public int Kose { get { return Al(22); } set { Koy(value, 0, 36); } }
    public bool Adlar { get { return Al(true); } set { Koy(value); } }
    public int Yer { get { return Al(0); } set { Koy(value, 0, 1); } }          // üst, alt
    public int Hiza { get { return Al(1); } set { Koy(value, 0, 2); } }         // sol, orta, sağ
    public int Bosluk { get { return Al(8); } set { Koy(value, 0, 80); } }
    public int Sutun { get { return Al(5); } set { Koy(value, 3, 8); } }
    public int Acilma { get { return Al(0); } set { Koy(value, 0, 1); } }       // üstüne gelince, tıklayınca
    public int Kapali { get { return Al(0); } set { Koy(value, 0, 1); } }       // simgeler, çizgi
    public int Buyuk { get { return Al(0); } set { Koy(value, 0, 2); } }        // çizgi, aynı, gizli
    public bool Ada { get { return Al(true); } set { Koy(value); } }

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
    public Ayar Ayar { get; set; } public List<Klasor> Klasorler { get; set; }
    public Veri() { Ayar = new Ayar(); Klasorler = new List<Klasor>(); }

    public static Veri Oku(string dosya)
    {
        if (!File.Exists(dosya)) return null;
        try
        {
            var v = new JavaScriptSerializer().Deserialize<Veri>(File.ReadAllText(dosya));
            if (v == null || v.Ayar == null || v.Klasorler == null) throw new InvalidDataException();
            v.Klasorler.RemoveAll(k => k == null || k.Id == null || k.Uyg == null);
            foreach (var k in v.Klasorler) { k.Ad = k.Ad ?? "Klasör"; k.Uyg.RemoveAll(u => u == null || u.Id == null || u.Ad == null); }
            return v;
        }
        catch (Exception e)
        {
            if (e is IOException && !(e is InvalidDataException)) throw; // dosya kilitliyse üstüne yazma
            File.Copy(dosya, dosya + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            return null;
        }
    }
    public void Yaz(string dosya)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dosya));
        File.WriteAllText(dosya + ".yeni", new JavaScriptSerializer().Serialize(this));
        if (File.Exists(dosya)) File.Replace(dosya + ".yeni", dosya, null); else File.Move(dosya + ".yeni", dosya);
    }
}
