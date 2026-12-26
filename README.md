# Görev Adası (geçici ad)

Windows görev çubuğunun yerine geçen tek sıralık, minimal bir çubuk. Bir uygulamayı diğerinin üstüne bırakınca telefondaki gibi klasör olur.

**Durum:** 1.1.1, yayınlanmadı. Yalnız Windows. Türkçe ve İngilizce; dil Ayarlar > İçerik'ten değişir.

## Çalıştır
`GorevAdasi.exe` dosyasına çift tıkla. Yoksa önce `derle.cmd` çalıştır; Windows'un kendi derleyicisini kullanır, bir şey kurmaz. Açıkken yeniden çift tıklarsan ayarlar açılır.

## Kullanım
- **Tıkla:** uygulama açılır; açıksa öne gelir, zaten öndeyse küçülür. Birden fazla penceresi varsa önizlemeleri çıkar.
- **Üstünde bekle:** açık pencerelerin canlı önizlemesi çıkar; onun üstünde durunca pencerenin kendisi ekrana gelir, çekilince geri gider. Tıklayınca o pencere öne gelir; çarpı ya da orta tuş kapatır, sağ tık pencerenin kendi menüsünü açar. Spotify gibi uygulamaların oynat ve sonraki düğmeleri de burada.
- **Sürükle:** başka bir simgenin ortasına bırak, klasör olsun; iki simgenin arasına bırak, yeri değişsin; klasörün içinden çubuğa bırak, dışarı çıksın. Uzağa bırakmak vazgeçmektir.
- **Sağ tık, simgede:** Windows'un kendi listesi (son kullanılanlar, görevler), yeni pencere, çubukta tut ya da kaldır, pencereyi kapat. Klasörde adını değiştir ve dağıt.
- **Sağ tık, boş yerde:** uygulama ekle, ayarlar, görev görünümü, Görev Yöneticisi, kapat.
- **Simge altındaki işaret:** nokta açık, uzun çizgi önde, turuncu dikkat istiyor. Köşedeki sayı okunmamışları gösterir. İndirme ya da kopyalama sürerken işaret dolan yeşil çizgi olur (turuncu durdu, kırmızı hata).
- **Tuşla tıklama:** Shift ya da orta tuş yeni pencere açar, Ctrl+Shift yönetici olarak açar, Ctrl pencereler arasında geçer.
- **Dosya sürüklerken:** simgenin üstünde yarım saniye bekle, uygulama öne gelir ve dosyayı içine bırakabilirsin.
- **Çizgi:** yerinde durur. Arkasına sürüklediğin uygulama orada kalır; açık programlar da onun arkasında belirir.
- **Görünme:** "Hep" seçiliyken pencereler çubuğun altında kalmaz. "Kenara gelince" seçiliyken çubuk gizlenir, istersen yerinde küçük bir çentik kalır; rengini Ayarlar > Yer'den seçersin. Bir uygulama dikkat isterse çentik turuncu olur.
- **Masaüstü:** ekranın sağ köşesine tıkla ya da çubuğun boş yerine çift tıkla. Aynısı pencereleri geri getirir, en son kullandığın öne geçer.
- **Görünüm:** sekiz hazır tema var. Çubuk rengini, iki renk arası geçişi, simge arkasındaki vurgunun rengini ve gücünü, saydamlığı ve köşeleri kendin de ayarlarsın.
- **Simgeler:** özgün, çizgi, koyu, açık ya da kendi paketin. Paket için PNG, ICO, JPG ya da zip yükle; dosya adı uygulamanın adı olsun (`Spotify.png`, `Google Chrome.png`). Eşleşmeyen uygulama kendi simgesiyle görünür.
- **Pano:** kopyaladığın son 30 metin, resim ve dosya. Tıklayınca yeniden panoya girer, Ctrl+V ile yapıştırırsın. Yalnız bellekte durur, program kapanınca ya da "Temizle" deyince silinir. Parola yöneticilerinin gizli işaretlediği kopyalar alınmaz.
- **Klavye:** Win+1..9 çubuktaki sıraya göre açar, Shift ile yeni pencere, Alt ile sağ tık listesi. Win+T çubuğa geçer; oklarla gez, Enter ile aç, Esc ile dön. Windows'un görev çubuğu gizliyken çalışır.
- **İkinci ekran:** orada da çubuk çıkar; istemezsen Ayarlar > Yer'den kapat.
- **Sağ taraf:** gizli simgeler, klavye dili, ağ, ses ve pil, saat. Windows'un kendi panellerini çubuğun yanından açar. Ses simgesinde tekerlek sesi değiştirir, orta tuş susturur. Sağ tık ilgili Windows ayarlarını açar. Saatin yanındaki turuncu nokta yeni bildirim demek.
- **Tam ekranda** gizlenir; fareyi kenara dayayınca gelir.

## Evrak Çekmecesi
Garanti, fatura, sözleşme, muayene gibi belgeler için. İstemezsen çekmeceye sağ tıklayıp kaldır ya da Ayarlar > İçerik'ten kapat; belgelerin yerinde kalır.
- PDF ya da fotoğrafı çubuktaki çekmeceye bırak. İlk seferde "Claude okusun" dersen o belge ve sonrakiler kendiliğinden okunur: ad, tür, kurum ve tarihler dolar, belge çekmeceye girer. Yanlış varsa kalemle düzelt. Ayarlar > İçerik'ten kapatırsan alanları kendin doldurursun.
- **İndirilenler** sekmesi son inen dosyaları gösterir. Belgeyi çekmeceye taşı ya da dosyayı Geri Dönüşüm Kutusu'na at. Sen basmadan hiçbir dosyaya dokunulmaz.
- Çekmeceye tıklayınca liste ve arama açılır; tarihi yaklaşanlar üstte durur.
- Bitişe 30 ve 7 gün kala ve son gün Windows bildirimi gelir, çekmecede turuncu nokta çıkar. Program açık olmalı.
- Belgeler `Belgeler\Evrak Çekmecesi` içinde, türüne göre normal klasörlerde durur. Bıraktığın dosya kopyalanır, aslına dokunulmaz; İndirilenler sekmesinden alınan taşınır.
- Okutma için Claude Code kurulu ve girişi açık olmalı. Yalnız o belge gönderilir; Claude bilgisayardaki başka dosyayı göremez.

## Windows görev çubuğu
Program açıkken gizlenir, kapanınca eski haline döner. Program çökerse küçük bir bekçi süreci geri getirir. Yine de görünmezse programı açıp Ayarlar > İçerik'ten "Windows görev çubuğunu gizle"yi kapat.

## Veriler
Ayarlar ve simge paketin `veri` klasöründe, belgeler `Belgeler\Evrak Çekmecesi` içinde durur. Program internete bağlanmaz; izin verdiysen çekmeceye koyduğun belge okunmak için Claude'a gider.

## Sınırlar
- Gizli simgeler, ses, ağ ve pil yalnız ana ekrandaki çubukta.
- Okunmamış sayısı, uygulama bunu Windows'a bildiriyorsa ya da pencere başlığına yazıyorsa görünür. Yeni bildirim noktası yalnız saate tıklayınca söner.
- İlerleme, uygulama işareti ve önizleme düğmeleri yalnız Windows'un görev çubuğu gizliyken gelir.
- Gizli simgeler tek tek çubuğa sabitlenemez; araç takımları (widget) yok.
- Simge paketinde SVG okunmaz.
- Takvim ekran boyunca uzanır, yeri değişmez.
- Program çökerse taşınan paneller oturum yeniden açılana kadar o yerde kalabilir.

## Simgelerin kaynağı
Çizgi simgeler [Arcticons](https://github.com/Arcticons-Team/Arcticons) paketinden, lisansı [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/deed.tr). Çizimler uygulamanın okuduğu biçime çevrildi, çizgi kalınlığı simge boyuna göre değişir. Antigravity simgesi [Lobe Icons](https://github.com/lobehub/lobe-icons) paketinden (MIT). `uygulama/simgeler.gz` aynı lisansla paylaşılır; `paketleme/simge-paketi.py` ile yeniden üretilir. Logolar sahiplerinin markasıdır.

## Geliştirme
Uygulamaların görev çubuğuna bildirdiklerini okuma yöntemi [ManagedShell](https://github.com/cairoshell/ManagedShell) projesinden öğrenildi (Apache-2.0). Paylaşılacak zip: `python paketleme/paketle.py`.

Test: `GorevAdasi.exe --test` (çıkış kodu 0 olmalı; hata `test-sonucu.txt` içine yazılır). Ayrı veriyle deneme: `GorevAdasi.exe --veri=<klasör>` (çekmece de o klasörde olur). Bir belgeyi yalnız okutmak: `GorevAdasi.exe --oku <dosya>`, sonuç yanına `.txt` olarak yazılır.
