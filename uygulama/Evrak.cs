// Evrak Çekmecesi'nin kayıtları. Belgeler normal klasörde durur, liste de yanlarında: evrak.json (İngilizce pakette documents.json)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public class Belge
{
    public string Dosya { get; set; } // çekmece klasörüne göre
    public string Ad { get; set; } public string Tur { get; set; } public string Kurum { get; set; }
    public string Tarih { get; set; } public string Bitis { get; set; } // yyyy-MM-dd ya da boş
    /// En son kaç günlük eşikte haber verildi (30, 7, 0); 999: hiç
    public int Haber { get; set; }
    /// Çubuktaki nokta bu bitiş tarihi için görüldü
    public string Goruldu { get; set; }
    public Belge() { Haber = 999; }
}

public class Evrak
{
    public static readonly string[] Turler = { "Garanti", "Fatura", "Sözleşme", "Kimlik", "Araç", "Sağlık", "Diğer" };
    public static readonly string[] Uzantilar = { ".pdf", ".jpg", ".jpeg", ".png", ".webp", ".heic", ".bmp", ".tif", ".tiff" };
    public readonly string Klasor; public List<Belge> Liste = new List<Belge>();
    string Kayit { get { return new[] { "evrak.json", "documents.json" }.Select(a => Path.Combine(Klasor, a)).FirstOrDefault(File.Exists) ?? Path.Combine(Klasor, Soz.Ilk == "en" ? "documents.json" : "evrak.json"); } } // var olan liste, hangi paket yazdıysa o

    /// Klasörün adı ilk açılıştaki dilde konur; sonra dil değişse de aynı klasör kullanılır
    public static string Yeri(string ust) { return new[] { "Evrak Çekmecesi", "Document Drawer" }.Select(a => Path.Combine(ust, a)).FirstOrDefault(Directory.Exists) ?? Path.Combine(ust, Soz.C("Evrak Çekmecesi")); }
    public Evrak(string klasor)
    {
        Klasor = klasor; if (!File.Exists(Kayit)) return;
        string metin = File.ReadAllText(Kayit); // kilitliyse hata yükselsin, boş listeyle üstüne yazılmasın
        try { Liste = new JavaScriptSerializer().Deserialize<List<Belge>>(metin) ?? new List<Belge>(); Liste.RemoveAll(b => b == null || b.Ad == null || b.Dosya == null); }
        catch (Exception) { File.Copy(Kayit, Kayit + Program.Ad(".bozuk-", ".damaged-") + DateTime.Now.ToString("yyyyMMdd-HHmmss")); }
    }
    public void Yaz()
    {
        Directory.CreateDirectory(Klasor); string Kayit = this.Kayit; File.WriteAllText(Kayit + ".yeni", new JavaScriptSerializer().Serialize(Liste));
        if (File.Exists(Kayit)) File.Replace(Kayit + ".yeni", Kayit, null); else File.Move(Kayit + ".yeni", Kayit);
    }
    public string Yol(Belge b) { return Path.Combine(Klasor, b.Dosya); }

    /// Belgeyi kopyalar; aslına yalnız İndirilenler'den alınırken dokunur, o zaman taşır
    public void Ekle(string kaynak, Belge b, bool tasi = false) { b.Dosya = Yer(b, Path.GetExtension(kaynak)); Directory.CreateDirectory(Path.GetDirectoryName(Yol(b))); if (tasi) File.Move(kaynak, Yol(b)); else File.Copy(kaynak, Yol(b)); Liste.Add(b); Yaz(); }
    /// Ad ya da tür değiştiyse dosyanın adı ve klasörü de değişir
    public void Degistir(Belge b, Belge yeni)
    {
        if ((yeni.Ad != b.Ad || yeni.Tur != b.Tur) && File.Exists(Yol(b))) { string d = Yer(yeni, Path.GetExtension(b.Dosya)); Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Klasor, d))); File.Move(Yol(b), Path.Combine(Klasor, d)); b.Dosya = d; }
        if (yeni.Bitis != b.Bitis) b.Haber = 999;
        b.Ad = yeni.Ad; b.Tur = yeni.Tur; b.Kurum = yeni.Kurum; b.Tarih = yeni.Tarih; b.Bitis = yeni.Bitis; Yaz();
    }
    string Yer(Belge b, string uzanti)
    {
        string t = Soz.C(Turler.Contains(b.Tur) ? b.Tur : "Diğer"), a = DosyaAdi(b.Ad), d = Path.Combine(t, a + uzanti);
        for (int i = 2; File.Exists(Path.Combine(Klasor, d)); i++) d = Path.Combine(t, a + " (" + i + ")" + uzanti);
        return d;
    }
    public static string DosyaAdi(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, ' ');
        s = Regex.Replace(s, @"\s+", " ").Trim(' ', '.'); if (s.Length > 80) s = s.Substring(0, 80).Trim(' ', '.');
        return s == "" ? Soz.C("Belge") : Regex.IsMatch(s, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase) ? "_" + s : s;
    }

    // ---- tarihler ----
    static CultureInfo tr { get { return Soz.Kultur; } }
    static string Bicim { get { return Soz.En ? "d MMM yyyy" : "dd.MM.yyyy"; } }
    public static DateTime? Gun(string s) { DateTime t; return DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) ? t : (DateTime?)null; }
    public static string Goster(string s) { var t = Gun(s); return t == null ? "" : t.Value.ToString(Bicim, tr); }
    /// Elle yazılan tarih: 5.3.2027, 05/03/2027, 2027-03-05. Boşsa "", anlaşılmazsa null
    public static string Anla(string s)
    {
        s = s.Trim(); if (s == "") return ""; DateTime t;
        if (Soz.En && DateTime.TryParseExact(s, "d", CultureInfo.CurrentCulture, DateTimeStyles.None, out t)) return t.ToString("yyyy-MM-dd"); // 3/5/2027: gün mü ay mı önce, Windows'un ayarı bilir
        return DateTime.TryParseExact(s, Soz.En ? new[] { "d MMM yyyy", "d MMMM yyyy", "MMM d yyyy", "MMM d, yyyy", "MMMM d yyyy", "MMMM d, yyyy", "yyyy-MM-dd", "d.M.yyyy" } : new[] { "d.M.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-MM-dd", "d MMM yyyy", "d MMMM yyyy" }, tr, DateTimeStyles.None, out t) ? t.ToString("yyyy-MM-dd") : null;
    }
    public static int? Kalan(Belge b, DateTime bugun) { var t = Gun(b.Bitis); return t == null ? (int?)null : (int)(t.Value - bugun.Date).TotalDays; }
    public static string KalanYazi(int g) { return Soz.C(g > 1 ? "{0} gün kaldı" : g == 1 ? "yarın bitiyor" : g == 0 ? "bugün bitiyor" : g == -1 ? "dün bitti" : "bitti, {0} gün önce").Replace("{0}", Math.Abs(g).ToString()); }
    static bool Yakin(Belge b, DateTime bugun) { var k = Kalan(b, bugun); return k != null && k <= 30 && k >= -30; }
    public List<Belge> Yaklasan(DateTime bugun) { return Liste.Where(b => Yakin(b, bugun)).OrderBy(b => b.Bitis).ToList(); }
    public bool Nokta(DateTime bugun) { return Yaklasan(bugun).Any(b => b.Goruldu != b.Bitis); }
    public void Gor(DateTime bugun) { var l = Yaklasan(bugun).Where(b => b.Goruldu != b.Bitis).ToList(); if (l.Count == 0) return; foreach (var b in l) b.Goruldu = b.Bitis; Yaz(); }
    /// Bitişe 30 ve 7 gün kala ve son gün birer kez
    public List<Belge> HaberVerilecek(DateTime bugun)
    {
        var l = new List<Belge>();
        foreach (var b in Liste) { var k = Kalan(b, bugun); if (k == null || k < 0 || k > 30) continue; int esik = k == 0 ? 0 : k <= 7 ? 7 : 30; if (esik < b.Haber) { b.Haber = esik; l.Add(b); } }
        if (l.Count > 0) Yaz(); return l;
    }

    // ---- İndirilenler ----
    static readonly string[] yarim = { ".crdownload", ".part", ".partial", ".download", ".tmp", ".ini" };
    /// Son inen en üstte; gizli dosyalar ve yarım inenler yok
    public static List<FileInfo> Inenler(string klasor, string q)
    {
        if (!Directory.Exists(klasor)) return new List<FileInfo>(); var k = Sade(q).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return new DirectoryInfo(klasor).EnumerateFiles().Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !yarim.Contains(f.Extension.ToLowerInvariant()) && k.All(Sade(f.Name).Contains)).OrderByDescending(f => f.CreationTimeUtc).ToList();
    }
    public static string DosyaBilgi(FileInfo f, DateTime bugun)
    {
        int g = (int)(bugun.Date - f.CreationTime.Date).TotalDays; double m = f.Length / 1048576.0;
        return (g == 0 ? Soz.C("bugün") : g == 1 ? Soz.C("dün") : f.CreationTime.ToString(Bicim, tr)) + " · " + (m >= 1000 ? (m / 1024).ToString("0.0", tr) + " GB" : m >= 1 ? m.ToString("0.0", tr) + " MB" : Math.Max(1, f.Length / 1024) + " KB");
    }

    public static string Sade(string s) { return new string((s ?? "").Replace('ı', 'i').Replace('İ', 'I').Normalize(NormalizationForm.FormD).ToLowerInvariant().Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()); }
    /// Bütün kelimeler ad, tür, kurum ya da tarihte geçmeli
    public List<Belge> Ara(string q)
    {
        var k = Sade(q).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return Liste.Where(b => { string m = Sade(b.Ad + " " + b.Tur + " " + Soz.C(b.Tur ?? "") + " " + b.Kurum + " " + Goster(b.Tarih) + " " + Goster(b.Bitis)); return k.All(m.Contains); }).OrderBy(b => b.Ad, StringComparer.Create(tr, true)).ToList();
    }
}
