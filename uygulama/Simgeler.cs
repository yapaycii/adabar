// Simge temaları (Arcticons çizimleri) ve elle seçilen simgeler.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Simgeler
{
    public static int Tema, Boy = 28; public static Color Yazi = Colors.White; // Tema: özgün, çizgi, koyu, açık, kullanıcının paketi
    static readonly Dictionary<string, ImageSource> bellek = new Dictionary<string, ImageSource>();

    public static ImageSource Al(Oge o)
    {
        ImageSource r;
        if (o.KlasorMu) return null;
        if (Tema == 0) return Okunur(o.Id, Kabuk.Simge(o.Id));
        if (Tema == 4) return Benim(o) ?? Okunur(o.Id, Kabuk.Simge(o.Id));
        var asil = Kabuk.Simge(o.Id); string k = Tema + ":" + Boy + ":" + (Tema == 1 ? Yazi.ToString() : "") + ":" + Kabuk.SimgeNo(o.Id) + ":" + o.Id;
        if (!bellek.TryGetValue(k, out r)) bellek[k] = r = Ciz(Bul(o.Ad), asil as BitmapSource);
        return r;
    }

    // ---- kullanıcının paketi: dosya adı uygulamanın adıdır ----
    public static string PaketKlasoru { get { return Path.Combine(Path.GetDirectoryName(Program.VeriDosyasi), Program.Ad("simge-paketi", "icon-pack")); } }
    static Dictionary<string, string> benim;
    static Dictionary<string, string> Paketim { get { return benim ?? (benim = Directory.Exists(PaketKlasoru) ? Directory.GetFiles(PaketKlasoru, "*.png").ToDictionary(f => Path.GetFileNameWithoutExtension(f).TrimStart('_')) : new Dictionary<string, string>()); } }
    public static int PaketSayisi { get { return Paketim.Count; } }
    /// Tam adla ya da program dosyasının adıyla; ikisi de yoksa null
    public static ImageSource Benim(Oge o)
    {
        ImageSource r; string k = "4:" + o.Id; if (bellek.TryGetValue(k, out r)) return r;
        string s = Sade(o.Ad); s = Paketim.ContainsKey(s) ? s : Ara(o.Ad, Paketim.ContainsKey) ?? (o.Exe == null ? null : Sade(Path.GetFileNameWithoutExtension(o.Exe)));
        if (s != null && Paketim.ContainsKey(s)) try { r = Coz(File.ReadAllBytes(Paketim[s])); r.Freeze(); } catch (Exception) { r = null; } // dosya bozulduysa uygulamanın kendi simgesi
        bellek[k] = r; return r;
    }
    static BitmapSource Coz(byte[] v) { return BitmapDecoder.Create(new MemoryStream(v), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.OrderByDescending(x => x.PixelWidth).First(); } // .ico içinde birçok boy olur, en büyüğü
    /// Resimleri ve zip içindeki resimleri küçültüp pakete koyar; kaç tanesinin alındığını döndürür. Arka planda çağrılır
    public static int Yukle(IEnumerable<string> dosyalar)
    {
        int n = 0; Directory.CreateDirectory(PaketKlasoru);
        foreach (var d in dosyalar)
        {
            if (!d.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) { if (new FileInfo(d).Length < EnBuyuk && Koy(Path.GetFileNameWithoutExtension(d), File.ReadAllBytes(d))) n++; continue; }
            using (var z = ZipFile.OpenRead(d)) foreach (var e in z.Entries.Where(e => resim.Contains(Path.GetExtension(e.Name).ToLowerInvariant()) && e.Length < EnBuyuk).Take(5000)) // yalnız dosya adı kullanılır, zip içindeki yol değil
                using (var a = e.Open()) using (var m = new MemoryStream()) { a.CopyTo(m); if (Koy(Path.GetFileNameWithoutExtension(e.Name), m.ToArray())) n++; }
        }
        return n;
    }
    const int EnBuyuk = 10 << 20; static readonly string[] resim = { ".png", ".ico", ".jpg", ".jpeg", ".bmp" };
    static bool Koy(string ad, byte[] v)
    {
        ad = Sade(ad); if (ad == "") return false; if (ad.Length > 80) ad = ad.Substring(0, 80);
        try
        {
            var s = Coz(v); double k = Math.Min(1, 128.0 / Math.Max(s.PixelWidth, s.PixelHeight)); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(new TransformedBitmap(s, new ScaleTransform(k, k))));
            using (var f = File.Create(Path.Combine(PaketKlasoru, "_" + ad + ".png"))) e.Save(f); return true;
        }
        catch (Exception x) { if (x is IOException || x is UnauthorizedAccessException) throw; return false; } // resim değilse atlanır
    }
    public static void PaketTazele() { benim = null; foreach (var k in bellek.Keys.Where(k => k.StartsWith("4:")).ToList()) bellek.Remove(k); }

    // ---- paket: tek satırda "ad<TAB>çizim"; yalnız tema seçilince açılır ----
    static byte[] paket; static Dictionary<string, int> sira;
    static void Ac()
    {
        if (sira != null) return;
        using (var g = new GZipStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("simgeler.gz"), CompressionMode.Decompress)) using (var m = new MemoryStream()) { g.CopyTo(m); paket = m.ToArray(); }
        sira = new Dictionary<string, int>();
        for (int i = 0; i < paket.Length; i++) { int t = Array.IndexOf(paket, (byte)9, i); sira[Encoding.ASCII.GetString(paket, i, t - i)] = t + 1; i = Array.IndexOf(paket, (byte)10, t); if (i < 0) break; }
    }
    static string Cizim(string ad) { int i; if (!sira.TryGetValue(ad, out i)) return null; int s = Array.IndexOf(paket, (byte)10, i); return Encoding.ASCII.GetString(paket, i, (s < 0 ? paket.Length : s) - i); }
    public static IEnumerable<string> Hepsi() { Ac(); return sira.Keys.Select(Cizim); }

    // Windows'un kendi uygulamaları, Türkçe ve İngilizce adlarıyla
    static readonly Dictionary<string, string> karsilik = ("dosyagezgini fileexplorer windowsgezgini=files|ayarlar denetimmasasi controlpanel=settings|hesapmakinesi=calculator|notdefteri=notepad|fotograflar photos=gallery|takvim calendar=calendar1|saat=clock|kamera=camera|"
        + "haritalar=maps|havadurumu=weather|ekranalintisiaraci snippingtool=screenshots|komutistemi commandprompt windowspowershell powershell windowsterminal=terminal|posta=mail|seskaydedicisi soundrecorder=recorder|yapiskannotlar stickynotes=notes|winrar=rar|chatgpt codex=openaichatgpt|grok=grokio|adobepremierepro=adobepremiererush")
        .Split('|').SelectMany(s => s.Split('=')[0].Split(' ').Select(a => new[] { a, s.Split('=')[1] })).ToDictionary(x => x[0], x => x[1]);
    static readonly string[] firma = { "google", "microsoft", "adobe" };
    static string Sade(string s)
    {
        s = s.Replace('ı', 'i').Replace('İ', 'I').Normalize(NormalizationForm.FormD);
        return new string(s.ToLowerInvariant().Where(c => c < 128 && char.IsLetterOrDigit(c)).ToArray());
    }
    /// Addan çizimi bulur: tam ad, bilinen karşılık, firma adı eklenmiş ya da çıkarılmış hali; olmadı sondan kelime atarak ("DeepSeek Harness" → deepseek)
    public static string Bul(string ad) { Ac(); var a = Ara(ad, sira.ContainsKey); return a == null ? null : Cizim(a); }
    static string Ara(string ad, Func<string, bool> var_)
    {
        var k = ad.Split(new[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries).Select(Sade).Where(x => x != "").ToList();
        for (int n = k.Count; n > 0; n--)
        {
            string s = string.Concat(k.Take(n)), e; if (n < k.Count && (s.Length < 4 || firma.Contains(s) || s == "windows")) break;
            if (karsilik.TryGetValue(s, out e) && var_(e)) return e;
            var aday = new[] { s }.Concat(firma.Select(f => f + s)).Concat(firma.Where(f => s.StartsWith(f)).Select(f => s.Substring(f.Length)));
            var b = aday.FirstOrDefault(var_); if (b != null) return b;
        }
        return null;
    }

    static ImageSource Ciz(string cizim, BitmapSource asil)
    {
        if (cizim == null && asil == null) return null;
        bool karo = Tema > 1; var renk = new SolidColorBrush(Tema == 1 ? Yazi : Tema == 2 ? Colors.White : Color.FromRgb(20, 22, 21)); double oran = karo ? .64 : .92;
        var v = new DrawingGroup();
        using (var c = v.Open())
        {
            c.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 48, 48)); // boyu sabit tutar
            if (karo) c.DrawRoundedRectangle(new SolidColorBrush(Tema == 2 ? Color.FromRgb(38, 40, 42) : Color.FromRgb(246, 247, 246)), null, new Rect(1.5, 1.5, 45, 45), 11, 11);
            c.PushTransform(new ScaleTransform(oran, oran, 24, 24));
            if (cizim == null) c.DrawImage(Gri(asil), new Rect(0, 0, 48, 48)); // pakette yoksa kendi simgesi, renksiz
            else
            {
                // Küçük simgede çizgi bir pikselin altına inip silikleşmesin
                var kalem = new Pen(renk, Math.Max(1, Math.Min(2.8, 1.15 * 48 / Boy / oran))) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                foreach (var p in cizim.Split('|')) { var g = Geometry.Parse(p.Substring(1)); if (p[0] == 'F') c.DrawGeometry(renk, null, g); else c.DrawGeometry(null, kalem, g); }
            }
            c.Pop();
        }
        var r = new DrawingImage(v); r.Freeze(); return r;
    }
    static ImageSource Okunur(string id, ImageSource s)
    {
        ImageSource r; string k = "0:" + Yazi + ":" + Kabuk.SimgeNo(id) + ":" + id; if (!(s is BitmapSource) || bellek.TryGetValue(k, out r)) return s is BitmapSource ? bellek[k] : s;
        return bellek[k] = TekRenk((BitmapSource)s, Yazi);
    }
    /// Bütünüyle beyaz simge açık zeminde, bütünüyle siyah olan koyu zeminde kaybolur; yalnız onlar yazı rengine boyanır
    public static BitmapSource TekRenk(BitmapSource s, Color yazi)
    {
        int n = s.PixelWidth * 4, dolu = 0, ters = 0; var p = new byte[n * s.PixelHeight]; new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0).CopyPixels(p, n, 0); bool koyu = yazi.R < 128;
        for (int i = 0; i < p.Length; i += 4) if (p[i + 3] > 128) { dolu++; int az = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2])), cok = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])); if (koyu ? az > 225 : cok < 40) ters++; }
        if (dolu == 0 || ters < dolu * .97) return s;
        for (int i = 0; i < p.Length; i += 4) { p[i] = yazi.B; p[i + 1] = yazi.G; p[i + 2] = yazi.R; } var r = BitmapSource.Create(s.PixelWidth, s.PixelHeight, 96, 96, PixelFormats.Bgra32, null, p, n); r.Freeze(); return r;
    }
    static BitmapSource Gri(BitmapSource s)
    {
        int n = s.PixelWidth * 4; var p = new byte[n * s.PixelHeight]; new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0).CopyPixels(p, n, 0);
        for (int i = 0; i < p.Length; i += 4) p[i] = p[i + 1] = p[i + 2] = (byte)(.0722 * p[i] + .7152 * p[i + 1] + .2126 * p[i + 2]);
        return BitmapSource.Create(s.PixelWidth, s.PixelHeight, 96, 96, PixelFormats.Bgra32, null, p, n);
    }
}
