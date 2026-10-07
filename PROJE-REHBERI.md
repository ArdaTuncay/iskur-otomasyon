# Proje Rehberi

Sunumda projeyi anlatmak için kısa harita. Her adımdan sonra güncellenir.

**Şu anki durum:** İskelet, veritabanı (12 tablo + örnek veri), ortak CSS ve iki düzen hazır. Sayfalar henüz boş (sadece başlık), giriş ve kimlik doğrulama yok.

## Klasörler ve önemli dosyalar

| Yer | Ne işe yarar |
|---|---|
| `Program.cs` | Uygulamanın başlangıç noktası: servisleri kurar, örnek veriyi ekler, adres kurallarını tanımlar. |
| `IskurOtomasyon.csproj` | Proje ayarı ve paket listesi (EF Core, SQL Server). |
| `appsettings.json` | Genel ayarlar (log düzeyi gibi). |
| `appsettings.Development.json` | Bağlantı dizesi ve demo şifreler; `.gitignore`'da, GitHub'a gitmez. |
| `appsettings.Development.example.json` | Yukarıdakinin şifresiz örneği; klonlayan kişi bunu kopyalar. |
| `dotnet-tools.json` | Projeye özel `dotnet ef` aracını tanımlar. |
| `Properties/launchSettings.json` | `dotnet run` adresi: http://localhost:5166. |
| `Controllers/` | Gelen isteği karşılayan sınıflar: `StudentController` (öğrenci sayfaları), `StaffController` (personel sayfaları), `HomeController` (sadece hata sayfası). |
| `Models/` | Her dosya bir veritabanı tablosu (C# sınıfı); `Enums.cs` sabit seçenekleri tutar. |
| `Data/AppDbContext.cs` | Uygulamanın veritabanıyla konuştuğu sınıf; tabloları ve kuralları (benzersizlik, silme davranışı) tanımlar. |
| `Data/DbSeeder.cs` | Veritabanı boşsa örnek veriyi (bölüm, birim, dönem, ayar, demo kullanıcı, ders) ekler. |
| `Migrations/` | Şemayı veritabanına kuran kod; `dotnet ef` üretir, elle düzenlenmez. |
| `Views/Student/`, `Views/Staff/` | Sayfaların HTML şablonları (Razor); klasör adı controller adıyla aynı. |
| `Views/Shared/` | Ortak parçalar: düzenler, menü simgeleri, hata sayfası. |
| `Views/_ViewImports.cshtml` | Bütün view'larda geçerli ortak `using` ve tag helper tanımı. |
| `Views/_ViewStart.cshtml` | Her sayfadan önce çalışır, varsayılan düzeni seçer. |
| `wwwroot/css/site.css` | Tek stil dosyası: tasarım değişkenleri, ortak bileşenler, iki düzenin stili. |
| `wwwroot/js/site.js` | Küçük JavaScript'ler için ayrıldı, şimdilik boş. |
| `design/` | Tasarım dosyaları ve kuralları (kod değil, referans). |
| `docs/` | Plan ve komut listesi. |
| `CLAUDE.md` | Claude Code'un okuduğu proje kuralları. |
| `BASLA.md` | Başlangıç paketinin ilk kullanım notu (artık eski). |

## Bir isteğin yolu

Örnek: tarayıcıda `/Student/Qr` açılır.

1. **Tarayıcı** `http://localhost:5166/Student/Qr` adresini ister.
2. **Program.cs** içindeki adres kuralı (`{controller}/{action}`) bunu `StudentController.Qr` metoduna eşler.
3. **Controller** metodu çalışır. Veri gerekiyorsa `AppDbContext` ile **SQL Server**'dan okur. Şu an sayfalar boş olduğu için bu adım henüz yapılmıyor.
4. Controller `View()` döner, `Views/Student/Qr.cshtml` işlenir.
5. Sayfa, `Views/Student/_ViewStart.cshtml`'in seçtiği `_StudentLayout` içine yerleşir; o da `_Layout` içine yerleşir.
6. Ortaya çıkan **HTML**, `site.css` ile birlikte tarayıcıya döner.

## İç içe düzenler

Bir sayfa üç katman halinde sarılır, dıştan içe:

- **`_Layout.cshtml`**: Sadece HTML iskeleti (`<head>`, yazı tipi, `site.css`, `<body>`). Her sayfada ortak.
- **`_StudentLayout.cshtml`**: 390 px mobil sütun ve altta 5 sekmeli menü. Açık sayfanın sekmesini vurgular.
- **`_StaffLayout.cshtml`**: Solda koyu lacivert yan menü (7 öğe), sağda içerik. Açık sayfanın öğesini vurgular.

Hangi sayfanın hangi düzeni kullandığını `Views/Student/_ViewStart.cshtml` ve `Views/Staff/_ViewStart.cshtml` belirler. `_Icon.cshtml` menülerdeki simgeleri çizer.

## Tablolar

| Tablo | Tek satırlık özet |
|---|---|
| `Users` | Giriş yapan herkes (öğrenci veya personel): numara, hash'li şifre, ad. |
| `Departments` | 5 bölüm. |
| `Units` | 22 çalışma birimi ve günlük kontenjanı. |
| `Terms` | Dönemler (örn. 2026–2027 Güz); aynı anda tek aktif dönem. |
| `Students` | Öğrenci profili: bölüm, öğretim türü, birim; bir `User`'a bağlı. |
| `Lessons` | Öğrencinin haftalık dersleri (kilitli günler buradan hesaplanır). |
| `WorkDaySelections` | Öğrencinin seçtiği gerçek tarihler ve onay durumu (Pending/Approved/Rejected). |
| `Attendances` | Günlük QR giriş/çıkış kaydı; geç mi, ders çakışması var mı. |
| `AbsenceRequests` | İzin veya mazeret talebi ve onay durumu. |
| `Holidays` | Tatil ve muafiyet günleri (seçim yapılamaz, devamsızlık yazılmaz). |
| `Settings` | Anahtar-değer ayarlar (gün sınırları, çalışma saati, QR süresi, tolerans). |
| `AuditLogs` | "Kim neyi ne zaman değiştirdi" kaydı (yazma Aşama 6'da). |

Ek olarak EF'in kendi tuttuğu `__EFMigrationsHistory` tablosu var: hangi migration'ların uygulandığını söyler.

## Demo kullanıcılar

Giriş numaraları: personel `1001`; öğrenciler `2401018` (Elif Kaya), `2401034` (Mert Yıldız), `2401052` (Zeynep Aydın). Şifreler `appsettings.Development.json` içinde.
