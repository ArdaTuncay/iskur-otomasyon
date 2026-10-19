# Durum Raporu — İŞKUR Öğrenci Çalışma Takip Otomasyonu

Tarih: 12 Ekim 2026, 13 Ekim'de güncellendi. Bu dosya, projeye yeni katılan bir geliştiricinin ya da yapay zekâ asistanının projenin nerede olduğunu tek seferde anlaması için yazıldı. Ayrıntılı kurallar `CLAUDE.md`'de, sayfa sayfa anlatım `PROJE-REHBERI.md`'de, ilk plan `docs/PLAN.md`'de.

## 1. Proje özeti

- **Ne:** Selçuk Üniversitesi'nde İŞKUR kapsamında çalışan öğrenciler için web uygulaması. Öğrenci haftalık çalışma günü seçer, personel onaylar. Öğrenci birimdeki ekranda gösterilen QR ile giriş/çıkış yapar. Personel devam, kontenjan, rapor ve ayarları yönetir.
- **Bağlam:** Ders projesi (2026–2027 Güz). Tek geliştirici: Arda Tuncay. ASP.NET Core'u ilk kez kullanıyor. Proje hocaya sunulacak; geliştirici kodun her parçasını anlatabilmeli. Bu yüzden **sadelik, tasarımdan önce gelen tek kuraldır**.
- **Repo:** https://github.com/ArdaTuncay/iskur-otomasyon.git (private), dal `main`. 23 commit.

## 2. Teknoloji

| Konu | Seçim |
|---|---|
| Çatı | ASP.NET Core MVC, Razor view, .NET 10 (`net10.0`) |
| Veri | EF Core 10.0.12, Code First, iki migration (`InitialCreate`, `NotificationPreferences`) |
| Veritabanı | SQL Server LocalDB `(localdb)\MSSQLLocalDB`, veritabanı adı `IskurOtomasyon` |
| Kimlik | Cookie authentication, iki rol: `Student`, `Staff`; şifreler `PasswordHasher<User>` ile hash'li |
| QR | QRCoder 1.8.0 (sunucuda SVG üretir) |
| Ön yüz | Tek `wwwroot/css/site.css` (CSS değişkenleri) + sayfa başına küçük vanilla JS. Bootstrap/jQuery yok. |
| Dil/saat | `UseRequestLocalization("tr-TR")`; zamanlar veritabanında UTC, ekranda yerel saat |
| NuGet paketleri | Uygulama: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `QRCoder`. Test projesi: `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` (onaylı). **Yeni paket eklemeden önce kullanıcıya sorulur.** |
| E-posta | .NET'in kendi `SmtpClient`'ı; geliştirmede mailler `App_Data/mails/` klasörüne `.eml` olarak yazılır |
| Araç | `dotnet-ef` yerel araç (`dotnet-tools.json`) |

## 3. Çalıştırma

Proje kökünde (PowerShell):

```powershell
dotnet build
dotnet run --launch-profile http          # http://localhost:5166
```

- **Yerel ayar dosyası:** `appsettings.Development.example.json` → `appsettings.Development.json` olarak kopyalanır (git'e girmez). İçinde bağlantı dizesi, demo şifreleri (`DemoPasswords:Staff`, `DemoPasswords:Student`) ve QR imza anahtarı (`QrSigningKey`) var. **Şifre ve anahtar hiçbir yere (sohbet, commit, rapor) yazılmaz.**
- **Örnek veri:** sadece `Development` ortamında, uygulama açılırken veritabanı boşsa eklenir. Tarihler eklendiği güne göre hesaplanır, birkaç gün sonra bayatlar. (19 Ekim'den itibaren) Demo verisi yerine kurulum: `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1` — ayrıntı `PROJE-REHBERI.md` ve `docs/sunum-durum-raporu.md`.
- **Telefonla test (QR):** bilgisayar ve telefon aynı ağda (iPhone hotspot'u kullanıldı) olmalı. Bilgisayarda güvenlik duvarına 5166 için gelen bağlantı kuralı bir kez eklendi (`Iskur Otomasyon 5166`, Public+Private). Uygulama ağa açık başlatılır:
  `$env:ASPNETCORE_ENVIRONMENT = "Development"; dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"`.
  Bilgisayarda sayfa **IP adresiyle** açılmalı, çünkü QR'ın içindeki adres istekteki adresten üretiliyor. Ağ ve güvenlik duvarı komutlarını kullanıcı kendisi çalıştırır.
- **Demo kullanıcılar:**
  - Personel: `1001`.
  - Öğrenciler: `101` Elif Kaya, `102` Mert Yıldız, `103` Zeynep Aydın, `104`–`109` 6 örnek öğrenci (`Data/ExtraStudentsSeeder.cs`).
  - Örnek veriler uydurmadır, gerçek kişi verisi değildir.

## 4. Mimari

Katman yok: **Controller → AppDbContext → View**. Repository, generic servis ya da DI ile kaydedilen servis yok. Birden fazla yerde kullanılan iş kuralı `Rules/` altında küçük bir sınıfta, bir sayfanın uzun veri hazırlığı `Data/` altında küçük bir "loader" sınıfında.

| Klasör | İçerik |
|---|---|
| `Controllers/` | 15 controller. Personel ve öğrenci sayfaları attribute routing ile (`[Route("Staff/Units")]` gibi). Her controller `[Authorize(Roles = "...")]`. |
| `Data/` | `AppDbContext`, seed sınıfları (`DbSeeder`, `ActivitySeeder`, `ExtraStudentsSeeder`), sayfa yükleyicileri (`DashboardLoader`, `ApprovalRowLoader`, `StudentListLoader`, `SettingsPageLoader`, `ReportLoader`, `QrScanEvaluator`, `AttendanceHistory`). |
| `Rules/` | `WorkDayRules` (Settings'ten okunan kurallar, gün durumu, kontenjan, doğrulama), `AbsenceRules`, `RequestRules`, `SettingsRules`, `QrToken`, `DateText`, `TurkishText`. |
| `Models/` | 12 tablo sınıfı + `Enums.cs` + sayfa başına bir ViewModel dosyası. |
| `Views/` | Klasör adı controller adıyla aynı. Düzenler: `_Layout` (iskelet) → `_StudentLayout` (390 px mobil, alt menü) / `_StaffLayout` (sol yan menü). |
| `wwwroot/js/` | `selection.js`, `qr.js`, `units.js`, `requests.js`, `settings.js`, `reports.js` — her biri tek sayfanın küçük ekran işi. Asıl doğrulama her zaman sunucuda. |
| `design/screens/` | Tasarım referansı (`.dc.html`, çalıştırılmaz). `Kapak` ve `Ogrenci-Panel` uygulamaya dahil değil. |

Ortak kalıplar: POST + `[ValidateAntiForgeryToken]`, Post-Redirect-Get, tek seferlik mesaj için `TempData`, hata varsa view'a yazılan değerlerle geri dönme. Eşzamanlılık için:
- Gün Seçimi'nde birim satırı `UPDLOCK` ile kilitlenir.
- Onaylar'da koşullu `ExecuteUpdate` kullanılır.
- QR'da `(öğrenci, gün)` unique index'i aynı günün ikinci kaydını engeller.

## 5. Veritabanı (12 tablo)

`Users`, `Departments`, `Units` (DailyQuota 1–30), `Terms` (filtreli unique index: tek aktif dönem), `Students` (UserId unique), `Lessons`, `WorkDaySelections` (gerçek tarih; `(StudentId, WorkDate)` unique; UnitId ve TermId var), `Attendances` (`(StudentId, WorkDate)` unique; IsLate, HasLessonConflict), `AbsenceRequests` (Leave/Excuse, AttachmentPath şimdilik kullanılmıyor), `Holidays` (OfficialHoliday/Exemption), `Settings` (anahtar-değer metin), `AuditLogs`.

- Bütün yabancı anahtarlarda `DeleteBehavior.Restrict` (zincirleme silme yok).
- `Users` üzerinde `(Role, LoginNo)` unique.
- `docs/PLAN.md`'deki taslaktan farklar: `QrTokens` tablosu yok (imzalı süreli token kullanılıyor); `StudentNo` ayrı alan değil, `Users.LoginNo`; seçim ve giriş tablolarında `UnitId` var.
- **Şema değişikliği her zaman yeni migration ile yapılır**, elle SQL ile değil.

Settings anahtarları (`SettingKeys`): `MinDaysPerWeek`=1, `MaxDaysPerWeek`=3, `WorkStart`=09:00, `WorkEnd`=16:00, `QrRefreshSeconds`=60 (19 Ekim'e kadar 30), `LateToleranceMinutes`=15. Bütün sayfalar bunları `new WorkDayRules(settings)` ile okur. Ayarlar sayfasında değişince her yere hemen yansır.

## 6. Sayfalar

| Adres | Sayfa | Durum |
|---|---|---|
| `/Account/Login` | Giriş (Öğrenci/Personel sekmesi), ReturnUrl sadece yerel adres | Bitti |
| `/Student` | Ana Sayfa: bugünün durumu, bu hafta, son hareketler, bu ay saat | Bitti |
| `/Student/Selection` | Gün Seçimi (gelecek hafta Pzt–Cum) | Bitti |
| `/Student/Qr` | QR okutunca açılan onay ve sonuç sayfası | Bitti |
| `/Student/Requests` | İzin / Mazeret talebi ve Taleplerim | Bitti |
| `/Student/Schedule` | Ders Programı | Bitti |
| `/Student/Profile` | Profil, çıkış | Bitti |
| `/Staff` | Genel Bakış | Bitti |
| `/Staff/Students` | Öğrenciler: arama, filtre, detay paneli | Bitti |
| `/Staff/Units` | Birimler ve Kontenjan | Bitti |
| `/Staff/Approvals` | Onaylar: gün seçimleri ve izin/mazeret, geri al, toplu onay | Bitti |
| `/Staff/Qr` | QR Ekranı (birim seçimi, 30 sn'de yenilenen QR, tam ekran) | Bitti |
| `/Staff/Reports` (+ `/Csv`) | Raporlar: ay başından bugüne sayılar, puantaj, doluluk, CSV, yazdır | Bitti |
| `/Staff/Settings` | Ayarlar: dönem tarihleri, çalışma kuralları, tatiller, işlem kayıtları | Bitti |

## 7. Uygulanan iş kuralları

- **Gün seçimi:**
  - Haftada en az 1, en fazla 3 gün (Ayarlar'dan değişir).
  - Gerçek tarih olarak saklanır.
  - Geçmiş tarih seçilemez.
  - Onaylı gün öğrenci tarafından değiştirilemez.
- **Kilitli günler (öncelik sırasıyla):** onaylı, tatil/muafiyet, ders çakışması ("Yoğun gün": dersi çalışma saatiyle bir dakika bile kesişen gün), kontenjan dolu.
- **Kontenjan:** birimin o güne **bekleyen + onaylı** seçimleri sayılır, reddedilen sayılmaz. Kontenjan sonradan düşürülürse öğrencinin mevcut bekleyen seçimi korunur, sadece yeni seçim engellenir.
- **Onay:**
  - Personel onaylar, reddeder ya da geri alır. Karar `DecidedByUserId` ve `DecidedAt` alanlarına yazılır.
  - Girişi olan günün kararı geri alınamaz.
  - Listede bekleyenler ve bugün karar verilenler görünür.
- **QR:**
  - Token biçimi `birimNo.pencereNo.imza` (HMAC-SHA256). Pencere `QrRefreshSeconds` kadardır; şimdiki ve bir önceki pencere geçerlidir.
  - Okutmada sırayla kontrol edilir: token, bugün için onaylı seçim, doğru birim, giriş/çıkış sırası.
  - Yön otomatiktir: kayıt yoksa giriş, açık kayıt varsa çıkış. Aynı kodla hem giriş hem çıkış yapılamaz.
  - `WorkStart` + tolerans sonrası giriş geç sayılır. Ders saatine denk gelen giriş işaretlenir ama engellenmez.
- **Çalışılan saat:** çıkışı yapılmış her gün = (WorkEnd − WorkStart) saat. Bu hesap tek yerde: `AttendanceHistory.GetWorkedHoursThisMonthAsync`.
- **Devamsızlık:** tabloda tutulmaz, `AbsenceRules.CountAbsences` ile hesaplanır. Devamsız gün şunların hepsini taşır:
  - Bugünden önceki onaylı gün.
  - O gün giriş kaydı yok.
  - Tatil ya da muafiyet değil.
  - Onaylı bir izin/mazeret o günü kapsamıyor.
- **İzin/Mazeret:**
  - Açıklama zorunlu (en fazla 500 karakter).
  - İzin bugün ya da sonrası; mazeret bugün ya da son 7 gün.
  - Bekleyen ya da onaylı başka bir talep ile tarihleri çakışamaz.
- **Ayarlar:**
  - Hepsi birlikte doğrulanır: 1 ≤ en az ≤ en fazla ≤ 5, başlangıç saati < bitiş, QR 15/30/60 sn, tolerans 5/15/30 dk, dönem başlangıcı < bitiş.
  - Biri bile geçersizse hiçbir şey kaydedilmez.
  - Değişen her değer için bir `AuditLogs` satırı yazılır (aynı `SaveChanges` içinde).
- **Raporlar:**
  - Her zaman bu ayın 1'inden bugüne.
  - CSV: noktalı virgül ayırıcı, UTF-8 BOM, `= + - @` ile başlayan hücreye tek tırnak eklenir (formül enjeksiyonu). Ek paket yok.
  - "PDF olarak indir" düğmesi `window.print()` çağırır; `@media print` menüyü ve düğmeleri gizler.
- **Yetki:**
  - Öğrenci personel sayfalarına giremez (giriş sayfasına yönlendirilir).
  - Öğrenci sadece kendi verisini görür; öğrenci kimliği formdan değil giriş yapan kullanıcıdan alınır.

## 8. Kullanıcının verdiği kararlar (değiştirmeden önce sorulmalı)

- Kontenjana Pending + Approved sayılır.
- Çalışma saati Settings'te; günlük saat sabit (varsayılan 7).
- Devamsızlık hesaplanır, saklanmaz.
- Gün Seçimi **gelecek haftayı** gösterir.
- Ders programı CSV ile yüklenir (Excel paketi yok). E-postalar geliştirmede klasöre yazılır. SMS pasif.
- Tasarımdan bilerek ayrılınanlar (onaylandı):
  - QR öğrenci sayfasında kamera çerçevesi ve "Kodu okut (demo)" düğmesi yok. Telefonun kendi kamerası kullanılır, Giriş/Çıkış seçici yok.
  - Pasif kalan tek anahtar: Ayarlar'da "SMS ile bildirim gönder".
  - Tasarımda sadece düğmesi olan özellikler için formlar mevcut bileşenlerle yapıldı: yeni birim formu, belge seçici, CSV yükleme notu, "Belgeyi görüntüle" bağlantısı, Şifremi unuttum / Yeni şifre sayfaları, 404 sayfası. "Ders programını yükle (Excel / PDF)" etiketi tasarımdaki gibi kaldı.
  - Tatil satırında "Sil" düğmesi ve satır içi ekleme formu var. Tatil tarihleri yılla yazılır. İşlem kayıtlarında gerçek kullanıcı adı görünür.
  - Raporlar'da "Excel olarak indir" CSV indirir, "PDF olarak indir" yazdırma penceresini açar; düğme adları tasarımdaki gibi kaldı.
  - Ders Programı sayfasında alt menüde Profil sekmesi aktif görünür.
  - Genel Bakış'ta ve Birimler'de tasarımda olmayan küçük açıklama/boş durum metinleri var.
- Raporlar'daki yorumlar:
  - "Çalışan öğrenci" = bu ay çıkışı yapılmış en az bir günü olan öğrenci.
  - Puantajda sadece bu ay kaydı (giriş ya da onaylı gün) olan öğrenciler yer alır; CSV tablonun tamamını yazar.
  - Devamsızlık kutusu sadece bu ayı sayar, Öğrenciler sayfasındaki devamsızlık ise aktif dönemin tamamını. Arşivden açılan Raporlar o dönemin tarihlerini kullanır.

## 9. Test durumu

- Otomatik test: `dotnet test tests/IskurOtomasyon.Tests` (xUnit, 55 test, sadece `Rules/` altındaki kurallar, veritabanı gerekmez).
- Ayrıca her özellikten sonra PowerShell + `curl.exe` + SQL sorgularıyla uçtan uca betikler yazıldı ve çalıştırıldı. Betikler projede değil, geçiciydi.
- Denenenler:
  - Sunucu doğrulamaları (geçersiz girişler hiçbir şey kaydetmez).
  - Antiforgery olmadan istek 400 döner; yetkisiz rol giriş sayfasına yönlendirilir.
  - XSS kaçışı ve CSV formül enjeksiyonu.
  - Kontenjan yarışı (aynı anda iki öğrenci son yeri alamaz).
  - Ayarların sisteme yansıması (gün sınırı, saat, QR süresi, tolerans, tatil).
  - Raporlardaki sayıların Öğrenciler ve Onaylar sayfalarıyla tutarlılığı.
- Kullanıcı 12 Ekim'de genel testi kendisi yaptı: bilgisayar + iPhone (hotspot üzerinden) ile QR giriş/çıkış dahil başarılı.

## 10. Aşama durumu ve kalan işler

`docs/PLAN.md` aşamaları: 0 Kurulum, 1 Temel, 2 Çekirdek, 3 Yönetim, 4 Öğrenci tarafı, 5 Raporlar — **hepsi bitti**. **Aşama 6 · Cila büyük ölçüde bitti** (13 Ekim):

- Bitenler: Onaylar işlem kaydı, Geri al kontenjan kontrolü, 404 sayfası, yeni birim ekleme, izin/mazeret belgesi, ders programı CSV yükleme, aktif dönem değiştirme ve arşiv raporu, e-posta bildirimleri (onay sonucu, çalışma günü hatırlatması), Şifremi unuttum, xUnit test projesi.
- Demo öğrenci numaraları artık `101`–`109`.
- İkinci tur (13 Ekim): Gün Seçimi'nde dönem dışı günler kilitli; Ayarlar'da sadece aktif dönemin tatilleri (yeni tatil dönem içinde olmalı); tarihi geçmiş bekleyen gün onaylanamaz; giriş ve şifre yenilemeye deneme sınırı (IP başına dakikada 10); personel öğrenci ekler/düzenler (geçici şifre bir kez gösterilir); Şifre değiştir (öğrenci + personel); `ornek-veri-yenile.ps1`.
- Kalanlar: SMS (sağlayıcı yok), yeni dönem oluşturma ekranı (tasarımda yok), internete yayınlama (HTTPS yönlendirmesi o zaman eklenmeli), genel hata mesajı gözden geçirmesi.

Hocayla konuşulacak kararlar (`PROJE-REHBERI.md` → "Değişebilecek kararlar"):
- Gün Seçimi gelecek hafta mı, bu hafta mı, aylık mı?
- Yoğun gün eşiği.
- Kontenjana bekleyenlerin sayılması.
- Onaylı izinli günlerin Gün Seçimi'nde kilitlenip kilitlenmeyeceği.

Bilinen sınırlar:
- Örnek veri birkaç gün sonra bayatlar.

## 11. Çalışma kuralları (yeni katılan için özet; tamamı `CLAUDE.md`'de)

- **Tasarım birebir:**
  - Bir sayfaya dokunmadan önce ilgili `design/screens/*.dc.html` dosyası ve `design/README.md` okunur.
  - Tasarımda olmayan bir şey eklemeden ya da değiştirmeden önce kullanıcıya sorulur.
  - Farklar madde madde raporlanır.
- **Sadelik:**
  - Ekstra katman ya da soyutlama yok.
  - Kod dosyaları en fazla 150 satır (`site.css` hariç).
  - Karmaşık LINQ zinciri yerine adım adım kod.
  - Her sınıfın başında 1–2 satır Türkçe yorum.
  - Sadece tasarımdaki özellikler yapılır.
- **Adlar:** sınıf, özellik ve değişken adları İngilizce; arayüz metinleri ve yorumlar Türkçe.
- **Akış:** bir seferde tek sayfa ya da özellik. Her adım şu sırayla biter:
  1. Derle, çalıştır, test et, tasarımla karşılaştır.
  2. `PROJE-REHBERI.md`'yi güncelle.
  3. Kısa Türkçe mesajla commit at.
  4. **Push için kullanıcıya sor**, push'tan sonra dur.
- **Kullanıcıya sormadan yapılmayacaklar:**
  - git push
  - program kurmak ya da sistem ayarı (ağ, güvenlik duvarı) değiştirmek
  - dosya silmek ya da proje klasörü dışına dokunmak
  - birden fazla makul seçeneği olan kararlar
  - yeni NuGet paketi eklemek
- **İletişim:** kullanıcı kısa yanıt istiyor. Her adımda en fazla ~10 satır, sadece kendisinin karar vermesi gereken sorular.

## 12. Geliştirme ortamı notları

- Windows 11, PowerShell 5.1. Türkçe metin içeren `.ps1` dosyaları UTF-8 **BOM'lu** kaydedilmeli.
- LocalDB arada "Boru sonlandı" (named pipe) hatası verebiliyor. Geçici bir hata; işlemi tekrar dene ve sonucu doğrula.
- Razor, C# string'lerindeki Türkçe karakterleri ve `+` işaretini HTML-encode eder (`&#x2B;`). Test ederken HTML decode edilmeli.
- Satır sonları: depo CRLF'e çeviriyor ("LF will be replaced by CRLF" uyarıları normal).
