// Simge temaları ve elle seçilen simgeler.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Simgeler
{
    public static int Tema; public static Color Yazi = Colors.White; // Tema: özgün, koyu, açık, tek renk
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
        var s = Kabuk.Simge(o.Id) as BitmapSource; if (s == null || Tema == 0) return s;
        string k = Tema + ":" + (Tema == 3 ? Yazi.ToString() : "") + ":" + o.Id;
        if (!bellek.TryGetValue(k, out r)) bellek[k] = r = Boya(s, Tema, Yazi);
        return r;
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

    static byte[] Pikseller(BitmapSource s, int n, double oran)
    {
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
        double b = n * oran, k = b / Math.Max(s.PixelWidth, s.PixelHeight), en = s.PixelWidth * k, boy = s.PixelHeight * k;
        using (var c = v.RenderOpen()) c.DrawImage(s, new Rect((n - en) / 2, (n - boy) / 2, en, boy));
        var r = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); r.Render(v);
        var p = new byte[n * n * 4]; new FormatConvertedBitmap(r, PixelFormats.Bgra32, null, 0).CopyPixels(p, n * 4, 0); return p;
    }
    static double Isik(double r, double g, double b) { return (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255; }
    static double Uzak(byte[] p, int i, double[] c) { return Math.Sqrt(Math.Pow(p[i] - c[0], 2) + Math.Pow(p[i + 1] - c[1], 2) + Math.Pow(p[i + 2] - c[2], 2)); }

    /// Zemini düz renkli simgede (WhatsApp, Claude) şekli zeminden ayırır, ötekilerde simgeyi küçültüp karonun üstüne koyar
    public static BitmapSource Boya(BitmapSource s, int tema, Color yazi)
    {
        const int n = 96; var p = Pikseller(s, n, 1); int x0 = n, y0 = n, x1 = -1, y1 = -1, dolu = 0;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (p[(y * n + x) * 4 + 3] > 40) { dolu++; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        if (x1 < 0) return s;
        int en = x1 - x0 + 1, boy = y1 - y0 + 1, pay = Math.Max(2, en / 14);
        var kenar = new[] { (y0 + pay) * n + (x0 + x1) / 2, (y1 - pay) * n + (x0 + x1) / 2, (y0 + y1) / 2 * n + x0 + pay, (y0 + y1) / 2 * n + x1 - pay }.Select(i => i * 4).ToArray();
        var zemin = new double[3]; for (int k = 0; k < 3; k++) zemin[k] = kenar.Average(i => (double)p[i + k]);
        bool karo = Math.Abs(en - boy) < en * .07 && dolu > en * boy * .74 && kenar.All(i => p[i + 3] > 200 && Uzak(p, i, zemin) < 45);
        var ort = new double[n * n]; // şeklin her pikseldeki örtüsü
        if (karo)
        {
            for (int i = 0; i < ort.Length; i++) ort[i] = p[i * 4 + 3] < 200 ? 0 : Math.Max(0, Math.Min(1, (Uzak(p, i * 4, zemin) - 45) / 70));
            double pay_ = ort.Sum() / dolu; if (pay_ < .03 || pay_ > .7) karo = false; // şekil bulunamadı
        }
        if (!karo) { p = Pikseller(s, n, .72); for (int i = 0; i < ort.Length; i++) ort[i] = p[i * 4 + 3] / 255.0; }

        bool renkli = karo && zemin.Max() - zemin.Min() > 50; double top = ort.Sum(), isik = 0, enAz = 1, enCok = 0;
        if (renkli) for (int i = 0; i < ort.Length; i++) for (int k = 0; k < 3; k++) p[i * 4 + k] = (byte)zemin[k]; // zeminin rengi şekle geçer
        for (int i = 0; i < ort.Length; i++) { double l = Isik(p[i * 4 + 2], p[i * 4 + 1], p[i * 4]); isik += l * ort[i] / top; if (ort[i] > .9) { enAz = Math.Min(enAz, l); enCok = Math.Max(enCok, l); } }
        // Koyu karoda koyu, açık karoda açık şekil kaybolmasın
        double ac = tema == 1 && isik < .3 ? (renkli ? .4 : .85) : 0, koyu = tema == 2 && isik > .75 ? (renkli ? .3 : .8) : 0;

        var o = new byte[n * n * 4]; double yari = n * .46, kose = n * .22;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            int i = y * n + x, j = i * 4; double dx = Math.Max(0, Math.Abs(x + .5 - n / 2.0) - (yari - kose)), dy = Math.Max(0, Math.Abs(y + .5 - n / 2.0) - (yari - kose));
            double ic = Math.Max(0, Math.Min(1, kose - Math.Sqrt(dx * dx + dy * dy) + .5)), m = ort[i] * ic;
            if (tema == 3)
            {
                double l = karo || enCok - enAz < .15 ? 1 : .3 + .7 * Math.Max(0, Math.Min(1, (Isik(p[j + 2], p[j + 1], p[j]) - enAz) / (enCok - enAz)));
                double a = Math.Max(.14 * ic, m * l); o[j] = yazi.B; o[j + 1] = yazi.G; o[j + 2] = yazi.R; o[j + 3] = (byte)(255 * a); continue;
            }
            double z = tema == 1 ? 44 - 18.0 * y / n : 252 - 14.0 * y / n;
            for (int k = 0; k < 3; k++) { double c = p[j + k]; c += (255 - c) * ac; c *= 1 - koyu; o[j + k] = (byte)(z + (c - z) * m); }
            o[j + 3] = (byte)(255 * ic);
        }
        var r = BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, o, n * 4); r.Freeze(); return r;
    }
}
