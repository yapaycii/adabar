"""Paylaşılacak zip'i yazar: uygulamalar/_paketler/AdaBar.zip. Önce paketleme/derle.cmd çalışmış olmalı.

Çalıştırma:  python paketleme/paketle.py
"""
import zipfile
from pathlib import Path

UYG = Path(__file__).resolve().parents[1]
HEDEF = UYG.parent / '_paketler' / 'AdaBar.zip'

exe = UYG / 'AdaBar.exe'
assert exe.stat().st_mtime >= max(f.stat().st_mtime for f in (UYG / 'uygulama').iterdir()), 'Kaynak exe\'den yeni: önce paketleme/derle.cmd'
HEDEF.parent.mkdir(exist_ok=True)
with zipfile.ZipFile(HEDEF, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for ad in ('AdaBar.exe', 'BENIOKU.txt'):  # veri/ kişisel, hiç girmez
        z.write(UYG / ad, f'AdaBar/{ad}')
print(HEDEF, HEDEF.stat().st_size // 1024, 'KB')
