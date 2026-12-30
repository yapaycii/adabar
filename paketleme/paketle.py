"""Paylaşılacak iki zip'i yazar: uygulamalar/_paketler/AdaBar.zip (Türkçe) ve AdaBar-English.zip. İkisi de aynı GitHub sürümüne eklenir.
Önce paketleme/derle.cmd ve paketleme/derle.cmd en çalışmış olmalı.

Çalıştırma:  python paketleme/paketle.py
"""
import zipfile
from pathlib import Path

UYG = Path(__file__).resolve().parents[1]
for ad, exe, oku, okuad, lisans in (('AdaBar.zip', 'AdaBar.exe', 'BENIOKU.txt', 'BENIOKU.txt', 'lisanslar'), ('AdaBar-English.zip', 'en/AdaBar.exe', 'paketleme/en/README.txt', 'README.txt', 'licenses')):
    exe, hedef = UYG / exe, UYG.parent / '_paketler' / ad
    assert exe.stat().st_mtime >= max(f.stat().st_mtime for f in (UYG / 'uygulama').iterdir()), f"Kaynak {exe}'den yeni: önce paketleme/derle.cmd (İngilizce için: derle.cmd en)"
    hedef.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(hedef, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:  # veri/ kişisel, hiç girmez
        z.write(exe, 'AdaBar/AdaBar.exe')
        z.writestr('AdaBar/' + okuad, b'\xef\xbb\xbf' + (UYG / oku).read_text('utf-8-sig').replace('\n', '\r\n').encode())
        for k, y in (('LICENSE-Lucide.txt', 'Lucide'), ('LICENSE-LobeIcons.txt', 'Lobe-Icons'), ('font/OFL.txt', 'Gabarito-OFL')): z.write(UYG / 'uygulama' / k, f'AdaBar/{lisans}/{y}.txt')
    print(hedef, hedef.stat().st_size // 1024, 'KB')
