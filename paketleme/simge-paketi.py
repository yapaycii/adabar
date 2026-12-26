"""Arcticons (CC BY-SA 4.0) çizimlerini uygulamanın okuduğu simgeler.gz dosyasına çevirir.

Kullanım: python simge-paketi.py <arcticons icons.json> <lobe antigravity.svg> <çıktı.gz>
Satır: ad<TAB>S<yol>|F<yol>...   S: çizgi, F: dolu. Alan 48x48.
Kaynak: npm @iconify-json/arcticons ve @lobehub/icons-static-svg (MIT, yalnız Antigravity).
"""
import gzip, json, re, sys
import xml.etree.ElementTree as ET

def sayi(e, ad, ilk=0.0): return float(e.get(ad, ilk))
def y(*a): return ' '.join(v if isinstance(v, str) else format(round(v, 3), 'g') for v in a)
def elips(cx, cy, rx, ry): return y('M', cx - rx, cy, 'A', rx, ry, '0 1 0', cx + rx, cy, 'A', rx, ry, '0 1 0', cx - rx, cy, 'Z')
def dikdortgen(e):
    x, u, w, h = (sayi(e, k) for k in ('x', 'y', 'width', 'height')); rx = sayi(e, 'rx', e.get('ry', 0)); ry = min(sayi(e, 'ry', rx), h / 2); rx = min(rx, w / 2)
    if not rx or not ry: return y('M', x, u, 'h', w, 'v', h, 'h', -w, 'Z')
    k = lambda a, b: y('a', rx, ry, '0 0 1', a, b)
    return y('M', x + rx, u, 'h', w - 2 * rx, k(rx, ry), 'v', h - 2 * ry, k(-rx, ry), 'h', 2 * rx - w, k(-rx, -ry), 'v', 2 * ry - h, k(rx, -ry), 'Z')

def cevir(govde):
    out = []
    def gez(e, dolu, cizgi):
        if e.get('transform') or e.get('stroke-dasharray') or e.tag in ('use', 'defs'): raise ValueError # az sayıda, atlanır
        dolu, cizgi = e.get('fill', dolu), e.get('stroke', cizgi)
        yol = {'path': lambda: e.get('d'), 'circle': lambda: elips(sayi(e, 'cx'), sayi(e, 'cy'), sayi(e, 'r'), sayi(e, 'r')), 'ellipse': lambda: elips(sayi(e, 'cx'), sayi(e, 'cy'), sayi(e, 'rx'), sayi(e, 'ry')), 'rect': lambda: dikdortgen(e)}.get(e.tag)
        if yol:
            if dolu != 'none': out.append('FF1' + yol())
            if cizgi != 'none': out.append('S' + yol())
        for c in e: gez(c, dolu, cizgi)
    gez(ET.fromstring('<svg>' + govde + '</svg>'), 'currentColor', 'none')
    return '|'.join(out)

d = json.load(open(sys.argv[1], encoding='utf-8')); satir, atlanan = {}, 0
for ad, i in d['icons'].items():
    try: satir.setdefault(ad.replace('-', ''), cevir(i['body']))
    except ValueError: atlanan += 1
for ad, a in d['aliases'].items():
    if a['parent'].replace('-', '') in satir: satir.setdefault(ad.replace('-', ''), satir[a['parent'].replace('-', '')])
yol = re.search(r' d="([^"]+)"', open(sys.argv[2], encoding='utf-8').read())[1]
assert not re.search('[aA]', yol); satir['antigravity'] = 'S' + re.sub(r'-?(?:\d*\.\d+|\d+)', lambda m: ' ' + format(round(float(m[0]) * 2, 3), 'g'), yol) # 24 -> 48
with gzip.GzipFile(sys.argv[3], 'wb', 9, mtime=0) as f: f.write('\n'.join(k + '\t' + v for k, v in sorted(satir.items())).encode())
print(len(satir), 'simge,', atlanan, 'atlandı')
for ad in 'files settings calculator notepad gallery calendar clock camera maps weather screenshot terminal store email recorder notes rar taskmanager remotedesktop movies xbox solitaire edge microsoftword paint printer java antigravity googlechrome claude deepseek openaichatgpt whatsapp spotify googleplaystore microsoftstore galaxystore mediaplayer videoplayer'.split(): 
    if ad not in satir: print('  yok:', ad)
