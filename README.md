# Görev Adası (geçici ad)

Windows görev çubuğunun yerine geçen tek sıralık, minimal bir çubuk. Bir uygulamayı diğerinin üstüne bırakınca telefondaki gibi klasör olur.

**Durum:** dördüncü deneme (0.4), yayınlanmadı. Yalnız Windows.

## Çalıştır
`GorevAdasi.exe` dosyasına çift tıkla. Yoksa önce `derle.cmd` çalıştır; Windows'un kendi derleyicisini kullanır, bir şey kurmaz. Açıkken yeniden çift tıklarsan ayarlar açılır.

## Kullanım
- **Tıkla:** uygulama açılır; açıksa öne gelir, zaten öndeyse küçülür. Birden fazla penceresi varsa liste çıkar.
- **Sürükle:** başka bir simgenin ortasına bırak, klasör olsun; iki simgenin arasına bırak, yeri değişsin; klasörün içinden çubuğa bırak, dışarı çıksın. Uzağa bırakmak vazgeçmektir.
- **Sağ tık, simgede:** pencereler, yeni pencere, çubukta tut ya da kaldır, klasörün adı.
- **Sağ tık, boş yerde:** uygulama ekle, ayarlar, görev görünümü, Görev Yöneticisi, kapat.
- **Simge altındaki işaret:** nokta açık, uzun çizgi önde, turuncu dikkat istiyor.
- **Çizgi:** sürüklenir. Arkasına bıraktığın uygulama orada kalır; açık programlar da onun arkasında belirir.
- **Görünme:** "Hep" seçiliyken pencereler çubuğun altında kalmaz. "Kenara gelince" seçiliyken çubuk gizlenir, istersen yerinde küçük bir çentik kalır.
- **Masaüstü:** ekranın sağ köşesine tıkla ya da çubuğun boş yerine çift tıkla. Aynısı pencereleri geri getirir.
- **Simgeler:** Ayarlar > Görünüm'den tema seç (özgün, çizgi, koyu, açık). Pakette olmayan uygulama kendi simgesiyle, renksiz görünür. Tek uygulama için sağ tık > Simgeyi değiştir.
- **Sağ taraf:** gizli simgeler, klavye dili, ağ, ses ve pil, saat. Windows'un kendi panellerini çubuğun yanından açar.
- **Tam ekranda** gizlenir; fareyi kenara dayayınca gelir.

## Windows görev çubuğu
Program açıkken gizlenir, kapanınca eski haline döner. Program çökerse küçük bir bekçi süreci geri getirir. Yine de görünmezse programı açıp Ayarlar > İçerik'ten "Windows görev çubuğunu gizle"yi kapat.

## Veriler
Her şey `veri` klasöründe, bu bilgisayarda durur. İnternete bağlanmaz.

## Sınırlar
- Yalnız ana ekranda durur; ikinci ekrandaki Windows çubuğuna dokunmaz.
- Simge üstündeki okunmamış sayısı, indirme ilerlemesi ve pencere önizlemesi yok.
- Takvim ekran boyunca uzanır, yeri değişmez.
- Program çökerse taşınan paneller oturum yeniden açılana kadar o yerde kalabilir.

## Simgelerin kaynağı
Çizgi simgeler [Arcticons](https://github.com/Arcticons-Team/Arcticons) paketinden, lisansı [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/deed.tr). Çizimler uygulamanın okuduğu biçime çevrildi, çizgi kalınlığı simge boyuna göre değişir. Antigravity simgesi [Lobe Icons](https://github.com/lobehub/lobe-icons) paketinden (MIT). `uygulama/simgeler.gz` aynı lisansla paylaşılır; `paketleme/simge-paketi.py` ile yeniden üretilir. Logolar sahiplerinin markasıdır.

## Geliştirme
Test: `GorevAdasi.exe --test` (çıkış kodu 0 olmalı; hata `test-sonucu.txt` içine yazılır). Ayrı veriyle deneme: `GorevAdasi.exe --veri=<klasör>`.
