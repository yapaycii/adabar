# Görev Adası (geçici ad)

Uygulamalarını klasörlere toplar. Klasörler ekranın kenarında duran küçük bir adada ya da görev çubuğunda açılır.

**Durum:** ilk deneme, yayınlanmadı. Yalnız Windows.

## Çalıştır
`GorevAdasi.exe` dosyasına çift tıkla. Yoksa önce `derle.cmd` çalıştır; Windows'un kendi derleyicisini kullanır, bir şey kurmaz. Açıkken yeniden çift tıklarsan ayarlar açılır.

## Kullanım
- **Ada:** üstüne gel, açılır. Tam ekran oyun ve videoda gizlenir.
- **Kalem:** klasör ekle, adını değiştir, uygulama ekle ya da çıkar, sürükleyip sırala ya da başka klasöre taşı.
- **Çark:** renk, saydamlık, boyut, köşe, yer, açılma şekli, Windows ile başlama.
- **Dosya ekleme:** bir dosyayı ya da programı adanın üstüne sürükle.
- **Görev çubuğu:** Çark > Davranış > Görev çubuğuna klasör ekle. Açılan kısayolu çubuğa kendin sabitlersin; Windows bunu uygulamaya yaptırmaz. Sabitledikten sonra program klasörünü taşıma.

## Veriler
Her şey `veri` klasöründe, bu bilgisayarda durur. İnternete bağlanmaz.

## Sınırlar
- Açık uygulamanın simgesi görev çubuğunda görünmeye devam eder.
- Ada yalnız ana ekranda durur.

## Geliştirme
Test: `GorevAdasi.exe --test` (çıkış kodu 0 olmalı; hata `test-sonucu.txt` içine yazılır). Ayrı veriyle deneme: `GorevAdasi.exe --veri=<klasör>`.
