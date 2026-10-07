# Proje Rehberi

Sunumda projeyi anlatmak için kısa harita. Her adımdan sonra güncellenir.

**Şu anki durum:** İskelet, veritabanı (12 tablo + örnek veri), ortak CSS, iki düzen, giriş sayfası ve cookie ile kimlik doğrulama hazır. Rol kontrolü çalışıyor (öğrenci sadece öğrenci sayfalarına, personel sadece personel sayfalarına girer). Öğrenci Ana Sayfa, Gün Seçimi ve Personel Onaylar gerçek veriyle çalışıyor; diğer iç sayfalar henüz boş (sadece başlık).

## Klasörler ve önemli dosyalar

| Yer | Ne işe yarar |
|---|---|
| `Program.cs` | Uygulamanın başlangıç noktası: servisleri ve cookie girişini kurar, tarih/saati Türkçe yapar (`tr-TR`), örnek veriyi ekler, adres kurallarını tanımlar. |
| `IskurOtomasyon.csproj` | Proje ayarı ve paket listesi (EF Core, SQL Server). |
| `appsettings.json` | Genel ayarlar (log düzeyi gibi). |
| `appsettings.Development.json` | Bağlantı dizesi ve demo şifreler; `.gitignore`'da, GitHub'a gitmez. |
| `appsettings.Development.example.json` | Yukarıdakinin şifresiz örneği; klonlayan kişi bunu kopyalar. |
| `dotnet-tools.json` | Projeye özel `dotnet ef` aracını tanımlar. |
| `Properties/launchSettings.json` | `dotnet run` adresi: http://localhost:5166. |
| `Controllers/` | Gelen isteği karşılayan sınıflar: `AccountController` (giriş ve çıkış), `HomeController` (ana adres yönlendirmesi ve hata sayfası), `StudentController` (öğrenci sayfaları; Ana Sayfa'nın veri hazırlığı burada), `StudentSelectionController` (Gün Seçimi, adresi `/Student/Selection`), `StaffController` (personel sayfaları), `StaffApprovalsController` (Onaylar, adresi `/Staff/Approvals`). |
| `Models/` | Her dosya bir veritabanı tablosu (C# sınıfı); `Enums.cs` sabit seçenekleri tutar. Tablo olmayanlar (ekrana veri taşıyan sınıflar): `LoginViewModel` (giriş formu), `StudentHomeViewModel` (Ana Sayfa), `StudentSelectionViewModel` (Gün Seçimi), `StaffApprovalsViewModel` (Onaylar), `ErrorViewModel` (hata sayfası). |
| `Rules/WorkDayRules.cs` | İş kuralları tek yerde (Ana Sayfa, Gün Seçimi ve Onaylar kullanır): ders çakışması ("yoğun gün"), tatil/muafiyet, dolu kontenjan (bekleyen + onaylı), günün durumu, kayıt öncesi doğrulama (1–3 gün, geçmiş tarih), çalışma saati ve gün sınırları (Settings'ten), haftanın Pazartesi'si. |
| `Rules/DateText.cs` | Tarihleri ekranda yazılacak Türkçe metne çevirir: "19 – 23 Ekim", "19 – 23 Ekim haftası". |
| `Data/AppDbContext.cs` | Uygulamanın veritabanıyla konuştuğu sınıf; tabloları ve kuralları (benzersizlik, silme davranışı) tanımlar. |
| `Data/DbSeeder.cs` | Veritabanı boşsa örnek veriyi ekler: `AddBasics` (bölüm, birim, dönem, ayar), `AddUsers` (personel ve 3 öğrenci), `AddLessons` (dersler). Tekrar çalışınca çiftlemez. |
| `Data/ActivitySeeder.cs` | Elif Kaya için örnek hareketler: geçen haftanın onaylı günleri + giriş/çıkış kayıtları, bu haftanın onaylı Salı/Perşembe seçimleri. Ayrıca iki örnek talep: Mert için gelecek haftaya izin, Zeynep için bugüne mazeret. Tarihler seed'in çalıştığı güne göre hesaplanır. |
| `Data/ApprovalRowLoader.cs` | Onaylar sayfasının listelerini veritabanından okuyup hazırlar (gün seçimlerini öğrenci + hafta + durum bazında gruplar, notları üretir). Controller küçük kalsın diye ayrıldı. |
| `Migrations/` | Şemayı veritabanına kuran kod; `dotnet ef` üretir, elle düzenlenmez. |
| `Views/Account/Login.cshtml` | Giriş sayfası; menüsüz, sadece `_Layout` kullanır. |
| `Views/Student/`, `Views/StudentSelection/`, `Views/Staff/`, `Views/StaffApprovals/` | Sayfaların HTML şablonları (Razor); klasör adı controller adıyla aynı. |
| `Views/Shared/` | Ortak parçalar: düzenler, menü simgeleri, hata sayfası. |
| `Views/_ViewImports.cshtml` | Bütün view'larda geçerli ortak `using` ve tag helper tanımı. |
| `Views/_ViewStart.cshtml` | Her sayfadan önce çalışır, varsayılan düzeni seçer. |
| `wwwroot/css/site.css` | Tek stil dosyası: tasarım değişkenleri, ortak bileşenler, iki düzenin ve giriş sayfasının stili.  |
| `wwwroot/js/selection.js` | Gün Seçimi'nde bir gün işaretlenince sayaç, çubuk, çipler ve düğmeyi anında günceller. Sadece ekranı hızlandırır; asıl doğrulama sunucudadır. |
| `design/` | Tasarım dosyaları ve kuralları (kod değil, referans). |
| `docs/` | Plan ve komut listesi. |
| `CLAUDE.md` | Claude Code'un okuduğu proje kuralları. |

## Bir isteğin yolu

Örnek: giriş yapmış bir öğrenci tarayıcıda `/Student/Qr` açar.

1. **Tarayıcı** `http://localhost:5166/Student/Qr` adresini ister ve giriş cookie'sini de gönderir.
2. **Program.cs**'teki adres kuralı (`{controller}/{action}`) bunu `StudentController.Qr` metoduna eşler.
3. **Kimlik doğrulama** cookie'den kullanıcıyı tanır, `[Authorize(Roles = "Student")]` rolü kontrol eder. Giriş yoksa ya da rol uymuyorsa istek burada biter ve tarayıcı giriş sayfasına yönlendirilir.
4. **Controller** metodu çalışır. Veri gerekiyorsa `AppDbContext` ile **SQL Server**'dan okur (şu an sadece Ana Sayfa okuyor, aşağıya bakın; `/Student/Qr` henüz boş).
5. Controller `View()` döner (veri varsa bir ViewModel ile), `Views/Student/Qr.cshtml` işlenir.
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

## Öğrenci Ana Sayfa (`/Student`) verisi nereden gelir

`StudentController.Index` sırayla şunları yapar:

1. Cookie'deki kullanıcı numarasından (claim) giriş yapan öğrenciyi bulur (bölüm ve birimiyle birlikte, `Include`).
2. `Settings` tablosunu `WorkDayRules`'a verir (çalışma saatleri, haftalık gün sınırı).
3. Bu haftanın seçimlerini (`WorkDaySelections`), derslerini (`Lessons`) ve bugünkü kaydı (`Attendances`) okur.
4. Pzt–Cuma her gün için durumu belirler: önce seçim (Onaylı/Bekliyor), yoksa ders çakışması varsa Yoğun, yoksa Açık.
5. Bu ayın saatini hesaplar: çıkışı yapılmış gün sayısı × günlük çalışma saati (7).
6. Son 3 giriş/çıkış hareketini alır (zamanlar UTC saklanır, ekranda yerel saat gösterilir).
7. Hepsini `StudentHomeViewModel` içine koyar; `Views/Student/Index.cshtml` sadece gösterir.

Kurallar: Bugün kartı yalnızca bugün **onaylı** bir seçim varsa görünür; düğme giriş yapılmadıysa "QR ile Giriş Yap", giriş yapıldıysa "QR ile Çıkış Yap" olur, çıkış da yapıldıysa gizlenir. "x / 3 gün" ve "Kalan seçim hakkı" bekleyen ve onaylı seçimleri birlikte sayar (kontenjan kuralıyla aynı mantık).

## Gün Seçimi (`/Student/Selection`)

**Gösterilen hafta:** gelecek haftanın Pazartesi–Cuma günleri (bu hafta onaylı günler zaten belli). Başlıkta tarih aralığı yazar ("12 – 16 Ekim haftası"). *Bu bir karardır, hoca farklı isteyebilir (bkz. "Değişebilecek kararlar").*

**Bir gün kartının durumu** (`WorkDayRules.GetDayStatus`, bu sırayla):
1. Onaylandı: personel onayladı, öğrenci değiştiremez (işaretli, kilitli).
2. Resmi tatil / Muafiyet: `Holidays` tablosundaki bir aralığa düşüyor, seçilemez.
3. Yoğun gün: dersi çalışma saatiyle çakışıyor (Ana Sayfa ile aynı kural), seçilemez.
4. Limit doldu: aynı birimdeki diğer öğrencilerin bekleyen + onaylı seçimleri kontenjana ulaştı.
5. Seçilebilir. 3 gün işaretlenince seçili olmayan seçilebilir günler de "Limit doldu" olur.

**Kayıt (`Submit`) sunucuda yeniden kontrol eder:** geçmiş tarih, haftanın dışındaki gün, yoğun gün, tatil, kontenjan ve en az/en fazla gün (Settings'ten). Onaylı günler toplama sayılır. Bir hata varsa hiçbir şey kaydedilmez, hata mesajı gösterilir.

**Kaydederken:** yeni gün `Pending` olarak eklenir; reddedilmiş gün yeniden seçilirse eski satır `Pending`'e çevrilir (aynı öğrenci + tarih tek satır olabilir); işareti kaldırılan `Pending` gün silinir; onaylı güne dokunulmaz.

**Eşzamanlılık:** kayıt bir *transaction* içinde yapılır ve önce öğrencinin biriminin satırı `UPDLOCK` ile kilitlenir. Aynı birimden iki öğrenci aynı anda gönderirse ikincisi birincisi bitene kadar bekler, sonra güncel kontenjanı görür; son yer iki kişiye birden verilmez (8 turluk denemede her turda tam bir kişi kazandı).

**Yapılmayanlar / not:** "Ders programımı gör" bağlantısı Ders Programı sayfası olmadığı için pasif. Tatil/muafiyet kontrolü yazıldı ama `Holidays` tablosu boş olduğu için denenmedi.

## Personel Onaylar (`/Staff/Approvals`)

- **İki sekme:** "Gün seçimleri (n)" ve "İzin / Mazeret (n)"; n = bekleyen satır sayısı. Sekme bir bağlantıdır (`?tab=day` / `?tab=request`), JavaScript gerekmez.
- **Gün seçimleri gruplanır:** aynı öğrencinin aynı haftadaki, aynı durumdaki günleri tek satırdır ("Salı, Perşembe · 19 – 23 Ekim haftası"). Not satırı: ders çakışması var/yok (Ana Sayfa ile aynı `WorkDayRules` kuralı) ve birimin o günlerdeki dolu kontenjanı (bekleyen + onaylı, öğrencinin kendisi dahil).
- **Karar:** Onayla / Reddet grubun bütün günlerini birlikte günceller ve `DecidedByUserId` ile `DecidedAt` alanlarını doldurur. Geri al durumu `Pending` yapar ve bu iki alanı temizler. Girişi (`Attendance`) olan günün kararı geri alınamaz: düğme gösterilmez, sunucu da reddeder.
- **Listede ne görünür:** bekleyen kayıtlar + **bugün karar verilenler** (çip + "Geri al" ile). Önceki günlerde verilen kararlar listeden çıkar; yani Geri al sadece karar günü içinde yapılabilir.
- **Toplu onay:** sayfada görünen bekleyen kayıtların numaraları forma gizli alan olarak eklenir. Bu sırada liste başka bir personel tarafından değiştirilmişse hiçbir şey yapılmaz.
- **Eşzamanlılık:** karar tek komutla ve koşullu yazılır (`UPDATE ... WHERE Status = beklenen durum`, bir transaction içinde). İki personel aynı kaydı aynı anda değiştirmeye çalışırsa ikincisinin koşulu tutmaz, o kayıtlar değişmez, işlem iptal edilir ve "Bazı kayıtlar başka bir personel tarafından değiştirilmişti..." uyarısı çıkar. Sonuç her zaman tutarlıdır: bir grubun bütün günleri aynı durumda kalır.
- **Güvenlik:** controller sadece `Staff` rolüne açık, kararlar POST ve antiforgery korumalı.
- **Tasarımda olmayan durumlar:** liste boşsa "Bekleyen kayıt yok" satırı, bekleyen yoksa "Bu sekmedekilerin tümünü onayla" pasif, çakışma uyarısı sayfanın üstünde hata renkli kutuda görünür.
- **Bilinen sınır:** reddedilmiş bir günü Geri al ile bekliyora döndürürken kontenjan yeniden kontrol edilmez (arada başkası yeri doldurmuşsa kontenjan aşılabilir).

## Değişebilecek kararlar (hocayla konuşulacak)

- **Gün Seçimi hangi haftayı gösterir:** şu an gelecek hafta. Hoca "bu hafta" ya da aylık seçim isterse `StudentSelectionController.LoadWeekAsync` içindeki Pazartesi hesabı (`.AddDays(7)`) ve 5 günlük döngü değişir. Seçimler gerçek tarih olarak saklandığı için veritabanı değişmez.
- **Yoğun gün eşiği:** şu an 09:00–16:00 ile bir dakika bile çakışan ders günü kilitler (`WorkDayRules.HasLessonConflict`).
- **Kontenjana bekleyen seçimler de sayılır** (sahipsiz yer tutmasın diye).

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
