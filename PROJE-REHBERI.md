# Proje Rehberi

Sunumda projeyi anlatmak için kısa harita. Her adımdan sonra güncellenir.

**Şu anki durum:** İskelet, veritabanı (12 tablo + örnek veri), ortak CSS, iki düzen, giriş sayfası ve cookie ile kimlik doğrulama hazır. Rol kontrolü çalışıyor (öğrenci sadece öğrenci sayfalarına, personel sadece personel sayfalarına girer). İç sayfalar henüz boş (sadece başlık).

## Klasörler ve önemli dosyalar

| Yer | Ne işe yarar |
|---|---|
| `Program.cs` | Uygulamanın başlangıç noktası: servisleri ve cookie girişini kurar, örnek veriyi ekler, adres kurallarını tanımlar. |
| `IskurOtomasyon.csproj` | Proje ayarı ve paket listesi (EF Core, SQL Server). |
| `appsettings.json` | Genel ayarlar (log düzeyi gibi). |
| `appsettings.Development.json` | Bağlantı dizesi ve demo şifreler; `.gitignore`'da, GitHub'a gitmez. |
| `appsettings.Development.example.json` | Yukarıdakinin şifresiz örneği; klonlayan kişi bunu kopyalar. |
| `dotnet-tools.json` | Projeye özel `dotnet ef` aracını tanımlar. |
| `Properties/launchSettings.json` | `dotnet run` adresi: http://localhost:5166. |
| `Controllers/` | Gelen isteği karşılayan sınıflar: `AccountController` (giriş ve çıkış), `HomeController` (ana adres yönlendirmesi ve hata sayfası), `StudentController` (öğrenci sayfaları), `StaffController` (personel sayfaları). |
| `Models/` | Her dosya bir veritabanı tablosu (C# sınıfı); `Enums.cs` sabit seçenekleri tutar. Tablo olmayanlar: `LoginViewModel` (giriş formu), `ErrorViewModel` (hata sayfası). |
| `Data/AppDbContext.cs` | Uygulamanın veritabanıyla konuştuğu sınıf; tabloları ve kuralları (benzersizlik, silme davranışı) tanımlar. |
| `Data/DbSeeder.cs` | Veritabanı boşsa örnek veriyi ekler: `AddBasics` (bölüm, birim, dönem, ayar), `AddUsers` (personel ve 3 öğrenci), `AddLessons` (dersler). Tekrar çalışınca çiftlemez. |
| `Migrations/` | Şemayı veritabanına kuran kod; `dotnet ef` üretir, elle düzenlenmez. |
| `Views/Account/Login.cshtml` | Giriş sayfası; menüsüz, sadece `_Layout` kullanır. |
| `Views/Student/`, `Views/Staff/` | Sayfaların HTML şablonları (Razor); klasör adı controller adıyla aynı. |
| `Views/Shared/` | Ortak parçalar: düzenler, menü simgeleri, hata sayfası. |
| `Views/_ViewImports.cshtml` | Bütün view'larda geçerli ortak `using` ve tag helper tanımı. |
| `Views/_ViewStart.cshtml` | Her sayfadan önce çalışır, varsayılan düzeni seçer. |
| `wwwroot/css/site.css` | Tek stil dosyası: tasarım değişkenleri, ortak bileşenler, iki düzenin ve giriş sayfasının stili. Henüz JavaScript dosyası yok, gerekince `wwwroot/js/` açılır. |
| `design/` | Tasarım dosyaları ve kuralları (kod değil, referans). |
| `docs/` | Plan ve komut listesi. |
| `CLAUDE.md` | Claude Code'un okuduğu proje kuralları. |

## Bir isteğin yolu

Örnek: giriş yapmış bir öğrenci tarayıcıda `/Student/Qr` açar.

1. **Tarayıcı** `http://localhost:5166/Student/Qr` adresini ister ve giriş cookie'sini de gönderir.
2. **Program.cs**'teki adres kuralı (`{controller}/{action}`) bunu `StudentController.Qr` metoduna eşler.
3. **Kimlik doğrulama** cookie'den kullanıcıyı tanır, `[Authorize(Roles = "Student")]` rolü kontrol eder. Giriş yoksa ya da rol uymuyorsa istek burada biter ve tarayıcı giriş sayfasına yönlendirilir.
4. **Controller** metodu çalışır. Veri gerekiyorsa `AppDbContext` ile **SQL Server**'dan okur. Şu an iç sayfalar boş olduğu için bu adım henüz yapılmıyor.
5. Controller `View()` döner, `Views/Student/Qr.cshtml` işlenir.
6. Sayfa, `Views/Student/_ViewStart.cshtml`'in seçtiği `_StudentLayout` içine yerleşir; o da `_Layout` içine yerleşir.
7. Ortaya çıkan **HTML**, `site.css` ile birlikte tarayıcıya döner.

## Giriş ve yetkilendirme

- **Giriş:** `AccountController.Login` seçilen role ve numaraya göre `Users` tablosundan kullanıcıyı bulur, şifreyi `PasswordHasher` ile doğrular. Hatalıysa her durumda tek mesaj verir: "Numara veya şifre hatalı".
- **Cookie authentication:** Giriş doğruysa tarayıcıya kimlik bilgisi taşıyan bir cookie verilir; sonraki isteklerde kullanıcı bununla tanınır, şifre tekrar sorulmaz.
- **Claim:** Cookie'nin içindeki tek satırlık kimlik bilgileri: kullanıcı numarası (Id), ad ve rol (`Student` ya da `Staff`).
- **`[Authorize(Roles = ...)]`:** `StudentController` sadece `Student`, `StaffController` sadece `Staff` rolüne açıktır. Girişsiz ya da yanlış roldeki kişi giriş sayfasına yönlendirilir.
- **Antiforgery:** Giriş ve çıkış formları gizli bir rastgele değer taşır, controller bunu doğrular; başka bir sitenin bizim adımıza sahte form göndermesi engellenir.
- **Ana adres (`/`):** `HomeController.Index` girişi yoksa giriş sayfasına, varsa rolün sayfasına yönlendirir. Girişten sonra da kullanıcı buraya yönlendirilir.
- **Çıkış:** Personel menüsündeki "Çıkış Yap" bir POST formudur. Öğrenci tarafındaki çıkış Profil sayfası yapılırken bağlanacak.
- **Şifremi unuttum:** Şimdilik pasif.

## İç içe düzenler

Bir sayfa üç katman halinde sarılır, dıştan içe:

- **`_Layout.cshtml`**: Sadece HTML iskeleti (`<head>`, yazı tipi, `site.css`, `<body>`). Her sayfada ortak.
- **`_StudentLayout.cshtml`**: 390 px mobil sütun ve altta 5 sekmeli menü. Açık sayfanın sekmesini vurgular.
- **`_StaffLayout.cshtml`**: Solda koyu lacivert yan menü (7 öğe), sağda içerik. Açık sayfanın öğesini vurgular.

Hangi sayfanın hangi düzeni kullandığını `Views/Student/_ViewStart.cshtml` ve `Views/Staff/_ViewStart.cshtml` belirler. `_Icon.cshtml` menülerdeki simgeleri çizer. Giriş sayfası menü istemediği için sadece `_Layout` kullanır.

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

Giriş sayfasında kullanılır (öğrenci için "Öğrenci", personel için "Personel" sekmesi). Giriş numaraları: personel `1001`; öğrenciler `2401018` (Elif Kaya), `2401034` (Mert Yıldız), `2401052` (Zeynep Aydın). Şifreler `appsettings.Development.json` içinde.
