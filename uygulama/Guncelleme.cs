// Ayarlar'daki güncelleme: GitHub'daki son sürüme bakar, istenirse programın dosyasını değiştirip yeniden açar. Günde bir kez kendiliğinden bakar, kurmak için düğme gerekir; veri klasörüne dokunmaz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

static class Guncelleme
{
    const string Son = "https://api.github.com/repos/yapaycii/adabar/releases/latest", Indirme = "https://github.com/yapaycii/adabar/releases/download/";
    public class Yeni { public Version Surum; public string Notlar, Adres, Ozet; }
    public static Version Surum { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }
    static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }

    /// GitHub aynı internet bağlantısına saatte 60 soru hakkı verir; bitince 403 ya da 429 döner
    public static bool Yogun(Exception e) { var w = e as WebException; var y = w == null ? null : w.Response as HttpWebResponse; return y != null && ((int)y.StatusCode == 403 || (int)y.StatusCode == 429); }
    /// Yeni sürüm yoksa null
    public static Yeni Bak() { return Oku(System.Text.Encoding.UTF8.GetString(Indir(Son, 10000)), Surum); }
    public static Yeni Oku(string json, Version simdi)
    {
        var m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); object o; var v = new Version(((string)m["tag_name"]).TrimStart('v')); if (v <= simdi) return null;
        var d = ((System.Collections.IEnumerable)m["assets"]).Cast<Dictionary<string, object>>().FirstOrDefault(x => (string)x["name"] == "AdaBar.zip"); if (d == null) throw new InvalidDataException();
        string adres = (string)d["browser_download_url"], ozet = d.TryGetValue("digest", out o) ? o as string : null;
        if (!adres.StartsWith(Indirme, StringComparison.OrdinalIgnoreCase) || ozet == null || !ozet.StartsWith("sha256:")) throw new InvalidDataException();
        return new Yeni { Surum = v, Adres = adres, Ozet = ozet.Substring(7), Notlar = Not(m["body"] as string ?? "") };
    }
    /// Sürüm notu önce Türkçe, "**English:**" sonrası İngilizce
    static string Not(string s)
    {
        var p = Regex.Split(s, @"\*\*English:\*\*"); s = (Soz.En && p.Length > 1 ? p[1] : p[0]).Replace("**", "").Trim(); return s.Length > 280 ? s.Substring(0, 279).TrimEnd() + "…" : s;
    }
    static byte[] Indir(string adres, int sure)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; // eski .NET varsayılanı GitHub'a bağlanamıyor
        var r = (HttpWebRequest)WebRequest.Create(adres); r.UserAgent = "AdaBar"; r.Timeout = r.ReadWriteTimeout = sure;
        using (var y = r.GetResponse()) using (var s = y.GetResponseStream())
        {
            var m = new MemoryStream(); var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 50 << 20) throw new InvalidDataException(); } return m.ToArray();
        }
    }

    /// Dosyayı indirir, değiştirir ve yeni sürümü başlatır; dönünce çağıran programı kapatmalı. Olmazsa eskisi yerinde kalır
    public static void Kur(Yeni y)
    {
        var zip = Indir(y.Adres, 30000); using (var s = SHA256.Create()) if (!BitConverter.ToString(s.ComputeHash(zip)).Replace("-", "").Equals(y.Ozet, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
        Degistir(zip, y.Surum, Exe, () =>
        {
            string arg = string.Join(" ", Environment.GetCommandLineArgs().Skip(1).Where(a => a.StartsWith("--veri=")).Select(a => "\"" + a + "\""));
            Process.Start(new ProcessStartInfo(Exe, "--bekle " + Process.GetCurrentProcess().Id + " " + arg) { UseShellExecute = false, WorkingDirectory = Program.Klasor });
        });
    }
    public static void Degistir(byte[] zip, Version surum, string exe, Action baslat)
    {
        string yeni = exe + ".yeni", eski = exe + ".eski";
        using (var z = new ZipArchive(new MemoryStream(zip))) { var g = z.Entries.FirstOrDefault(e => e.Name == "AdaBar.exe"); if (g == null) throw new InvalidDataException(); g.ExtractToFile(yeni, true); }
        try
        {
            var b = FileVersionInfo.GetVersionInfo(yeni); if (b.ProductName != "AdaBar" || new Version(b.FileMajorPart, b.FileMinorPart, b.FileBuildPart) != surum) throw new InvalidDataException();
            File.Delete(eski); File.Move(exe, eski); // çalışan dosya silinemez ama adı değişebilir
            try { File.Move(yeni, exe); baslat(); } catch (Exception) { File.Delete(exe); File.Move(eski, exe); throw; }
        }
        finally { File.Delete(yeni); }
    }
    /// Güncellemeden sonra açılan kopya önce eskisinin kapanmasını bekler
    public static void Bekle(int pid)
    {
        try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(15000); } catch (ArgumentException) { }
        new Thread(() => { for (int i = 0; i < 20; i++) try { File.Delete(Exe + ".eski"); return; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(500); } }) { IsBackground = true }.Start(); // bekçi süreci biraz sonra bırakır
    }
}
