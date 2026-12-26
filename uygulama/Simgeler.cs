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
    public static int Tema, Boy = 28; public static Color Yazi = Colors.White; // Tema: özgün, çizgi, koyu, açık
    static readonly Dictionary<string, ImageSource> bellek = new Dictionary<string, ImageSource>();
    static string Klasor { get { return Path.Combine(Path.GetDirectoryName(Program.VeriDosyasi), "simgeler"); } }

    public static ImageSource Al(Oge o)
    {
        ImageSource r;
        if (o.Resim != null)
        {
            string a = "r:" + o.Resim; if (!bellek.TryGetValue(a, out r)) { try { r = Oku(Path.Combine(Klasor, o.Resim)); } catch (Exception) { r = null; } bellek[a] = r; }
            if (r != null) return r; // dosyası kaybolduysa uygulamanın kendi simgesi
        }
        if (o.KlasorMu) return null;
        if (Tema == 0) return Kabuk.Simge(o.Id);
        string k = Tema + ":" + Boy + ":" + (Tema == 1 ? Yazi.ToString() : "") + ":" + o.Id;
        if (!bellek.TryGetValue(k, out r)) bellek[k] = r = Ciz(Bul(o.Ad), Kabuk.Simge(o.Id) as BitmapSource);
        return r;
    }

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
    public static string Bul(string ad)
    {
        Ac(); var k = ad.Split(new[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries).Select(Sade).Where(x => x != "").ToList();
        for (int n = k.Count; n > 0; n--)
        {
            string s = string.Concat(k.Take(n)), e; if (n < k.Count && (s.Length < 4 || firma.Contains(s) || s == "windows")) break;
            if (karsilik.TryGetValue(s, out e) && sira.ContainsKey(e)) return Cizim(e);
            var aday = new[] { s }.Concat(firma.Select(f => f + s)).Concat(firma.Where(f => s.StartsWith(f)).Select(f => s.Substring(f.Length)));
            var b = aday.FirstOrDefault(sira.ContainsKey); if (b != null) return Cizim(b);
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
    static BitmapSource Gri(BitmapSource s)
    {
        int n = s.PixelWidth * 4; var p = new byte[n * s.PixelHeight]; new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0).CopyPixels(p, n, 0);
        for (int i = 0; i < p.Length; i += 4) p[i] = p[i + 1] = p[i + 2] = (byte)(.0722 * p[i] + .7152 * p[i + 1] + .2126 * p[i + 2]);
        return BitmapSource.Create(s.PixelWidth, s.PixelHeight, 96, 96, PixelFormats.Bgra32, null, p, n);
    }

    /// Seçilen resmin küçük bir kopyasını veri klasörüne koyar, dosya adını döndürür
    public static string Kopyala(string dosya)
    {
        var s = Oku(dosya); Directory.CreateDirectory(Klasor); string ad = Guid.NewGuid().ToString("N") + ".png";
        double k = Math.Min(1, 128.0 / Math.Max(s.PixelWidth, s.PixelHeight));
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(new TransformedBitmap(s, new ScaleTransform(k, k))));
        using (var f = File.Create(Path.Combine(Klasor, ad))) e.Save(f);
        return ad;
    }
    static BitmapSource Oku(string dosya)
    {
        using (var f = File.OpenRead(dosya)) // .ico içinde birçok boy olur, en büyüğü
            return BitmapDecoder.Create(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.OrderByDescending(x => x.PixelWidth).First();
    }
}
