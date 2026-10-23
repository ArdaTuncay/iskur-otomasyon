# 4. Final Dönemi Geliştirme Planı

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · 2026–2027 Güz · Arda Tuncay

Vizeye kadar istenenlerin tamamı ve gereksinim belgesindeki modüllerin hepsi çalışır durumdadır ([3-durum-raporu.md](3-durum-raporu.md)). Final dönemi şunlara ayrılmıştır:
- uygulamanın gerçek kullanıma açılması,
- henüz kesinleşmemiş kuralların netleştirilmesi,
- kullanım kolaylığı.

Her iş tek başına bitirilip test edilir ve belgelere işlenir. Bu yöntem vizeye kadar da kullanıldı.

## 4.1 Vize sonrasında geliştirilecek özellikler

| Öncelik | Özellik | Neden | Bağımlılık |
|---|---|---|---|
| 1 | Uygulamanın HTTPS ile sunucuda yayına alınması | Şu an yerel ağda çalışıyor; gerçek kullanım için sabit adres ve güvenli bağlantı gerekir | Fakülteden sunucu ya da barındırma, alan adı, sertifika |
| 2 | QR'ın uygulama içinden kamerayla okutulması ("Kamerayı aç" düğmesi) | Öğrenci kendi kamera uygulamasına geçmeden okutabilsin. Tarayıcı kamerayı yalnız HTTPS'te açar. | 1. madde. Okuma için küçük bir açık kaynak kitaplık (jsQR, Apache-2.0) ya da tarayıcının kendi barkod okuyucusu |
| 3 | Öğrencinin geçmiş ay ve yıl planlarını kendi ekranında görmesi | Gereksinim §2.4 "kendisine ait geçmiş ay ve yılların kayıtlarını inceleme". Veri zaten saklı; yalnız ay/yıl seçici eklenecek. | Yok |
| 4 | Yeni dönem oluşturma ekranı (Ayarlar) | Şu an dönem kurulumdan geliyor; yeni dönemde ders programı ve tatiller o döneme bağlanmalı | Yok |
| 5 | Dini bayramların yıllık hazır listeden eklenmesi | Ramazan ve Kurban bayramı tarihleri her yıl değişiyor; şu an Ayarlar'dan elle ekleniyor | Resmî tatil takvimi |
| 6 | Ödeme kuralının kesinleştirilmesi | Ödeme listesindeki tutar şu an temsilî (saat × saatlik ücret). Günlük ya da saatlik ödeme, izinli günün ödenip ödenmemesi netleşmeli. | İŞKUR / fakülte sekreterliği |
| 7 | Gerçek e-posta sunucusu (SMTP) ile bildirim | Onay sonucu, hatırlatma ve "Şifremi unuttum" postaları hazır; geliştirmede klasöre yazılıyor | Kurumsal e-posta hesabı |
| 8 | SMS bildirimi (isteğe bağlı) | Ayarlar'da anahtarı var, sağlayıcı yok | SMS sağlayıcısı ve maliyeti |
| 9 | Excel (.xlsx) dışa aktarma (gerekirse) | CSV Excel'de açılıyor; biçimli dosya istenirse eklenecek | Yeni paket gerekir (onaylanırsa) |

## 4.2 Takvim

Hafta numaraları vizeden sonrasını gösterir. Dönem 31 Ocak 2027'de biter.

| Hafta | İş | Çıktı |
|---|---|---|
| 1–2 | Sunucu kurulumu, HTTPS, Production ayarları, otomatik yedekleme (zamanlanmış görev) | Uygulama sabit bir adresten açılır; günlük yedek alınır |
| 2–3 | QR için kamera düğmesi; birkaç telefonda deneme | Öğrenci uygulamadan çıkmadan QR okutur |
| 3–4 | Öğrencinin geçmiş ay ve yıl planları; Devam kayıtlarım'da ay filtresi | Öğrenci geçmiş kayıtlarını ay ay inceler |
| 4–5 | Yeni dönem ekranı; dini bayram listesi | Yeni dönem sistemden açılır |
| 5–6 | Ödeme kuralı ve gerçek e-posta (bağımlılıklar netleştikçe) | Kesin ödeme listesi; e-postalar gerçekten gider |
| 6–7 | Bir bölümle deneme kullanımı; geri bildirime göre düzeltmeler; çok sayıda öğrenciyle performans ve güvenlik gözden geçirmesi | Düzeltilmiş sürüm, deneme notları |
| 8 | Final belgeleri (gereksinim analizi, veritabanı şeması, kullanım kılavuzu, test raporu), final sunumu | Teslim |

## 4.3 Netleştirilecek kararlar

Gereksinimde açık bırakılan noktalarda önerilen seçenek uygulandı. Final öncesinde yetkiliyle netleştirilecekler:

- **Plan girme dönemi:** gelecek ayın planı her ayın 15–25'i arasında giriliyor (Ayarlar'dan değişir).
- **Yarım gün ve kontenjan:** yarım gün birim kontenjanında bir yer tutuyor.
- **Devamsızlık sınırı:** katılım dönemi başına 5 gün; 4. günde uyarı veriliyor. Sistem yalnızca uyarıyor, ilişik kesme kararını Fakülte Yönetimi veriyor.
- **İzin hakkı:** katılım dönemi başına 10 gün; 2 gün kalınca uyarı veriliyor.
- **Ödeme tutarı:** 4.1'deki 6. madde.
- **Devam düzeltmesinde saat:** çıkış girilince vardiyanın saati yazılıyor (erken ayrılışta da 7 saat). Gerçek süre istenirse küçük bir değişiklik.

## 4.4 Final teslim belgeleri

- Güncellenmiş gereksinim analizi ve bu klasördeki belgelerin son hâli.
- Veritabanı şemasının son hâli (ER diyagramı ve şema betiği).
- Kullanım kılavuzu (rol rol).
- Test raporu (otomatik testler ve deneme kullanımının sonuçları).
