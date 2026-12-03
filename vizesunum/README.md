# Vize Teslim Klasörü

**Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu**
Selçuk Üniversitesi Teknoloji Fakültesi · 2026–2027 Güz · Arda Tuncay

Bu klasör, "Vizeye Kadar Tamamlanması Gereken Çalışmalar ve Teslim Esasları" belgesinde ([docs/VIZE-ESASLARI.md](../docs/VIZE-ESASLARI.md)) istenen belge ve dosyaları içerir. Uygulamanın kendisi projenin kök klasöründedir (ASP.NET Core MVC, SQL Server). Buradaki ekran görüntüleri çalışan uygulamadan, örnek test verisiyle alınmıştır.

**Vize raporu:** Word ve PDF dosyaları kişisel bilgi (özgeçmiş) içerdiği için bu public repoda yer almıyor; içeriği bu klasördeki belgelerde (1–5) bulunur. Raporu hoca istedi: bitirme projesi şablonunda ve yazım kılavuzuna göre hazırlandı. Başlıklar Giriş, Kaynak Araştırması, Materyal ve Yöntem, Geliştirilen Uygulama, Sonuçlar ve Öneriler ile Kaynaklar. Raporda kod yoktur. Sarı vurgulu yerler (danışman ve jüri adları, özgeçmiş bilgileri) elle doldurulacaktır.

## Vize maddeleri ve karşılayan dosyalar

| Vize maddesi | Karşılayan dosya |
|---|---|
| 1. Sistemin amacı ve kapsamı | [1-gereksinim-analizi-ve-sistem-tasarimi.md](1-gereksinim-analizi-ve-sistem-tasarimi.md) · 1.1, 1.2 |
| 1. Kullanıcı rolleri ve her rolün işlemleri | aynı belge · 1.3, 1.4 |
| 1. Öğrenci kaydı, aylık plan, danışman ataması, izin, devam ve raporlama iş akışları | aynı belge · 1.5 ve [diyagramlar/](diyagramlar/) (`akis-1` … `akis-6`) |
| 1. Temel ekranlar ve ekran taslakları | aynı belge · 1.6 ve [ekranlar/](ekranlar/) (41 ekran görüntüsü) |
| 1. Vize sonrasında geliştirilecek özellikler | aynı belge · 1.7 ve [4-final-gelistirme-plani.md](4-final-gelistirme-plani.md) |
| 2. Tablolar, alanlar, ilişkiler, birincil ve yabancı anahtarlar | [2-veritabani-tasarimi.md](2-veritabani-tasarimi.md) · 2.3–2.5 ve [veritabani/sema.sql](veritabani/sema.sql) |
| 2. ER diyagramı | [diyagramlar/er-iliskiler.png](diyagramlar/er-iliskiler.png), [diyagramlar/er-tablolar.png](diyagramlar/er-tablolar.png) |
| 2. Örnek test verileri | [2-veritabani-tasarimi.md](2-veritabani-tasarimi.md) · 2.7 (20 öğrenci, personel hesapları, planlar) |
| 2. Farklı ay ve yıllara ait kayıtların ayrımı | [2-veritabani-tasarimi.md](2-veritabani-tasarimi.md) · 2.6 |
| 3. Temel uygulama (giriş, roller, profil, plan, liste, filtre, ekleme, güncelleme) | çalışan uygulama · durumu [3-durum-raporu.md](3-durum-raporu.md) · 3.2 |
| 4. Uygulamayı test verileriyle gösterme, kaydın arayüzden veritabanına gidişi | [5-sunum-senaryosu.md](5-sunum-senaryosu.md) ve [veritabani/ornek-sorgular.sql](veritabani/ornek-sorgular.sql) |
| 4. Tamamlanan ve henüz geliştirilmeyen özellikler | [3-durum-raporu.md](3-durum-raporu.md) · 3.4, 3.5 |
| 4. Final dönemine yönelik geliştirme planı | [4-final-gelistirme-plani.md](4-final-gelistirme-plani.md) |

## Klasörün içeriği

| Dosya | İçerik |
|---|---|
| `1-gereksinim-analizi-ve-sistem-tasarimi.md` | Amaç, kapsam, roller, işlemler, iş akışları, temel ekranlar |
| `2-veritabani-tasarimi.md` | 21 tablo, anahtarlar, ilişkiler, ER diyagramı, ay/yıl ayrımı, örnek veri |
| `3-durum-raporu.md` | Vize tablosuna göre durum, asgari başarı ölçütü, tamamlanan ve geliştirilmeyen özellikler |
| `4-final-gelistirme-plani.md` | Vize sonrasında geliştirilecek özellikler ve final dönemi takvimi |
| `5-sunum-senaryosu.md` | Sunumda adım adım gösterilecekler |
| `6-vize-raporu.docx`, `.pdf` | Bitirme projesi şablonunda vize raporu (60 sayfa, kodsuz) |
| `diyagramlar/` | İş akışları ve ER diyagramı: PNG görüntüleri ve mermaid kaynakları (`is-akislari.html`, `er-diyagrami.html`, tarayıcıda açılır) |
| `ekranlar/` | Çalışan uygulamanın ekran görüntüleri; öğrenci ekranları telefon boyutunda |
| `veritabani/sema.sql` | Veritabanının son şeması (CREATE TABLE, PK, FK, indeksler); `dotnet ef dbcontext script` ile üretildi |
| `veritabani/ornek-sorgular.sql` | Sunumda SQL Server Management Studio'da çalıştırılacak sorgular |

## Uygulamayı çalıştırma

Proje kökünde (Windows, .NET 10, SQL Server LocalDB):

- Sunum kurulumu: `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1`. Bu komut sunum veritabanını sıfırdan kurar ve örnek veriyi ekler. Ardından uygulamayı `http://0.0.0.0:5166` adresinde başlatır ve telefon için adresi ekrana yazar.
- Geliştirme: `dotnet run --launch-profile http` → http://localhost:5166
- Testler: `dotnet test tests/IskurOtomasyon.Tests` (186 otomatik test)

Daha ayrıntılı belgeler projenin `docs/` klasöründedir:
- [GEREKSINIM-ANALIZI.md](../docs/GEREKSINIM-ANALIZI.md): gereksinimin her maddesinin nasıl karşılandığı,
- [VERITABANI.md](../docs/VERITABANI.md): tabloların bütün alanları,
- [KULLANIM-KILAVUZU.md](../docs/KULLANIM-KILAVUZU.md): rol rol kullanım.
