# İŞKUR Öğrenci Çalışma Takip Otomasyonu

## Proje
Selçuk Üniversitesi'nde İŞKUR kapsamında çalışan öğrencilerin çalışma günü seçimi, QR ile giriş-çıkış ve devam takibi için web uygulaması. Ders projesi (2026–2027 Güz). Tek geliştirici: Arda Tuncay.

## Teknoloji
- ASP.NET Core MVC (Razor views), güncel LTS .NET sürümü
- Entity Framework Core, Code First + migrations
- SQL Server (geliştirmede LocalDB veya SQL Server Express)
- Kimlik doğrulama: cookie auth, iki rol: `Student` ve `Staff`
- Ön yüz: Razor + tek `wwwroot/css/site.css` (tasarım değişkenleri CSS variable olarak) + az miktarda vanilla JS. Ağır JS framework kullanma.
- QR: sunucuda QRCoder (NuGet) ile üret, öğrenci tarafında tarayıcı kamerasıyla oku

## En önemli kural: tasarım birebir aynı olacak
- Tüm ekranlar `design/screens/` altında. Bir sayfayı yapmadan önce ilgili `.dc.html` dosyasını oku, ayrıca `design/README.md`'deki kurallara uy.
- Renk, boşluk, yazı tipi, köşe yuvarlaklığı, metinler ve etiketler (Türkçe) tasarımdaki gibi olacak.
- `.dc.html` dosyaları özel bir biçim (`<x-dc>`, `<sc-if>`, `<sc-for>`, `{{ }}` delikleri). Çalıştırılmazlar, referanstır: stilleri ve yerleşimi al, Razor'a çevir. `{{ }}` yerleri veritabanından gelecek veridir.
- Tasarımdaki örnek veriler (isimler, sayılar) uydurmadır, gerçek veri değil.
- Tasarımda olmayan bir şey eklemeden veya değiştirmeden önce bana sor.
- `Kapak.dc.html` ve `Ogrenci-Panel.dc.html` uygulamaya dahil değil (teslim için hazırlanmış kapak ve birleşik prototip).

## Çalışma şekli
- Bir seferde bir sayfa veya özellik. İş bitince derle, çalıştır, tasarımla karşılaştır ve farkları madde madde yaz.
- Her özellikten sonra git commit (kısa, Türkçe mesaj).
- Şema değişikliği her zaman yeni migration ile. Elle SQL ile şema değiştirme.
- Şifreler hash'li (ASP.NET Core `PasswordHasher`). Gerçek öğrenci verisi repoya konmaz. Seed yalnızca örnek veri içerir. Demo şifreleri `appsettings.Development.json` veya user-secrets'ta tut, repoya düz yazma.
- Sınıf, özellik ve değişken adları İngilizce, arayüz metinleri Türkçe.
- Kod kısa ve okunur olsun. Hoca kodu soracak, anlatabilmem gerekiyor. Büyük bir karar aldığında nedenini bir cümleyle yaz.

## Sadelik kuralları
Bu proje sunulacak, her parçasını ben anlatabilmeliyim.
- Ekstra katman yok: repository, generic servis, gereksiz soyutlama kullanma. Controller → DbContext → View yeterli. Bir iş kuralı birden fazla yerde kullanılıyorsa tek bir küçük sınıfa koy (örn. `WorkDayRules`).
- Yeni NuGet paketi eklemeden önce sor.
- Bir dosya tek iş yapsın ve kod dosyaları 150 satırı geçmesin (`wwwroot/css/site.css` hariç). Geçecekse nedenini söyle.
- Akıllı kısayol yerine okunur kod yaz (karmaşık LINQ zinciri yerine adım adım).
- Her controller ve sınıfın başına 1-2 satır Türkçe yorum yaz: ne işe yarar.
- Sadece tasarımdaki özellikleri yap. Ekstra özellik, ayar veya soyutlama ekleme.
- Her adımdan sonra `PROJE-REHBERI.md` dosyasını güncelle.

## İş kuralları (özet, ayrıntı `design/README.md`'de)
- Haftada en az 1, en fazla 3 çalışma günü seçilir (sınırlar Ayarlar'dan değişir).
- Çalışma saati sabit: 09:00–16:00 (günde 7 saat).
- Öğrencinin dersi 09:00–16:00 ile çakışan gün seçilemez (kilitli).
- Her birimin günlük kontenjanı var, dolan gün seçilemez.
- Seçimler personel onayına gider, personel onaylar veya reddeder.
- Giriş/çıkış QR ile: birimdeki ekranda düzenli yenilenen QR gösterilir (varsayılan 60 sn, Ayarlar'dan 15/30/60), öğrenci okutur.
- Seçimleri hafta/gün şeklinde değil, **gerçek tarih** olarak sakla. Hoca aylık seçime geçmeyi isteyebilir.

## Komutlar
Proje kökünde çalıştır (proje adı `IskurOtomasyon`, .NET 10).

- Derle: `dotnet build`
- Çalıştır: `dotnet run --launch-profile http` → http://localhost:5166
- Yerel ayar: `appsettings.Development.example.json` dosyasını `appsettings.Development.json` olarak kopyala (bağlantı dizesi LocalDB için hazır, dosya .gitignore'da).
- Production (demo/sunum) ayarı: `appsettings.Production.example.json` → `appsettings.Production.json` (gitignore'da); `BURAYA-...` yer tutucularını doldur (QR anahtarı, personel ve örnek öğrenci şifreleri en az 8 karakter). Production'da ağa açık çalıştırma: `$env:ASPNETCORE_ENVIRONMENT = "Production"; dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"`
- Migration ekle: `dotnet ef migrations add <Ad>` (dotnet-ef aracı migration adımında projeye yerel araç olarak eklenecek)
- Veritabanını güncelle: `dotnet ef database update`
- Sıfırdan kurulum (sunum günü sabahı; örnek öğrencinin "bugün" onaylı günü kurulum gününe göre hesaplanır): `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1` (uygulamayı durdurur, veritabanını Production ayarlarıyla silip kurar, App_Data'yı temizler, telefon adreslerini yazar, uygulamayı Production'da `http://0.0.0.0:5166` ile başlatır). Kurulum verisi açılışta `SetupSeeder` / `SampleStudentsSeeder` ile eklenir.
- Test: `dotnet test tests/IskurOtomasyon.Tests` (xUnit, kuralların birim testleri; veritabanı gerekmez)

## Planlar
- Aşamalar ve veritabanı taslağı: `docs/PLAN.md`
- Kullanılacak komutlar: `docs/PROMPTLAR.md`
