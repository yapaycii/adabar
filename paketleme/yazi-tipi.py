"""Ortak yazı tipini (Gabarito, woff2) WPF'in okuduğu biçime çevirir: uygulama/font/yazi.resources. Yalnız yazı tipi değişince çalıştırılır.
Gerekir: fonttools ve brotli.   python paketleme/yazi-tipi.py
"""
import subprocess, tempfile
from pathlib import Path
from fontTools.merge import Merger
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

UYG = Path(__file__).resolve().parents[1]; KAYNAK = UYG.parent / 'ortak' / 'tasarim' / 'font'; HEDEF = UYG / 'uygulama' / 'font' / 'yazi.resources'
with tempfile.TemporaryDirectory() as g:
    g = Path(g); satir = []
    for kalin, ad in ((400, 'Regular'), (500, 'Medium'), (600, 'SemiBold')):
        parca = []
        for p in ('latin', 'latin-ext'):  # Türkçe harflerin bir kısmı ikinci dosyada; WPF aynı adlı iki dosyayı birleştirmez
            f = instantiateVariableFont(TTFont(KAYNAK / f'gabarito-{p}.woff2'), {'wght': kalin}); f.flavor = None; parca.append(g / f'{p}-{kalin}.ttf'); f.save(parca[-1])
        f = Merger().merge([str(x) for x in parca]); f['OS/2'].usWeightClass = kalin
        for no in (16, 17, 21, 22, 25): f['name'].removeNames(nameID=no)
        for no, s in ((1, 'Gabarito'), (2, ad), (4, f'Gabarito {ad}'), (6, f'Gabarito-{ad}')): f['name'].removeNames(nameID=no); f['name'].setName(s, no, 3, 1, 0x409)
        eksik = [c for c in 'abcçğıiİöşüABCÇĞIÖŞÜ0123456789.,:;%()' if ord(c) not in f.getBestCmap()]; assert not eksik, eksik
        y = g / f'gabarito-{kalin}.ttf'; f.save(y); satir.append(f"$w.AddResource('font/{y.name}', [IO.Stream][IO.MemoryStream]::new([IO.File]::ReadAllBytes('{y}')))")
    subprocess.run(['powershell', '-NoProfile', '-Command', f"$w = New-Object Resources.ResourceWriter '{HEDEF}'; " + '; '.join(satir) + '; $w.Close()'], check=True)
print(HEDEF, HEDEF.stat().st_size // 1024, 'KB')
