# Proje Rehberi

Sunumda projeyi anlatmak için kısa harita. Her adımdan sonra güncellenir.

**20 Ekim 2026:** yeni gereksinim dokümanı geldi (`docs/GEREKSINIMLER.md`); proje buna göre A–G aşamalarıyla değiştirildi (`docs/PLAN.md`). İlk sürüm (iki rol, haftalık gün seçimi) `v1-haftalik` etiketinde durur. **Bütün aşamalar bitti (21 Ekim 2026).**

**23 Ekim 2026 (sunum sonrası istekler, `docs/PLAN.md` > H):** Filtreli raporlar'a ödeme listesi (ad soyad, T.C., IBAN, çalışma saati, ödenecek tutar; saatlik ücret Ayarlar'da); yan menüye Aylık planlar sayfası (seçilen ayda bütün öğrencilerin plan günleri, üç personel rolünde kendi kapsamıyla); Öğrenciler'e danışman filtresi; örnek veri 20 kayıtlı öğrenci; vize teslim klasörü `vizesunum/` (belgeler, diyagramlar, ekran görüntüleri, şema betiği, sunum senaryosu, sunumda dikkat notları).

**Şu anki durum:** veritabanı 21 tablo + örnek veri; dört rol (Öğrenci, Fakülte Yönetimi, Bölüm Başkanı, Danışman), her rol kendi veri kapsamını görür (`StudentScope`). Öğrenci: ilk giriş kayıt formu, aylık Çalışma Planı (tam/yarım gün, dersli günde not, sınav haftası), QR ile giriş/çıkış, izin/mazeret/sağlık raporu ve izin hakkı, Devam kayıtlarım, Görevlerim, Profil, Ders Programı. Fakülte Yönetimi: Genel Bakış (uyarılarla), Öğrenciler (birim, katılım durumu ve ilişik kesme, kişisel veri, devam düzeltme), Kullanıcılar, Birimler, Onaylar (plan ve talepler), Aylık planlar, Bildirimler, QR Ekranı, Raporlar, Filtreli raporlar (ay sonu dökümü, ödeme listesi), Ayarlar. Bölüm başkanı: danışman atama, bildirimleri iletme/kapatma, aylık planlar, raporlar. Danışman: görev ve not, devamsızlık bildirimi, aylık planlar, raporlar. Teslim belgeleri: `docs/GEREKSINIM-ANALIZI.md`, `docs/VERITABANI.md`, `docs/KULLANIM-KILAVUZU.md`; 158 otomatik test; yedekleme betikleri.

## Aşama durumu

Yeni gereksinimlere göre aşamalar (A–G) `docs/PLAN.md`'de ve hepsi bitti: A analiz, B roller ve profil, C aylık plan, D izin hakkı ve devam, E danışman ve görev, F raporlar ve filtreler, G güvenlik ve teslim. Aşağıdaki tablo ilk sürümün aşamalarıdır (0–6), geçmiş olarak durur.

| Aşama | Kapsam | Durum |
|---|---|---|
| 0 · Kurulum | İskelet, git, veritabanı bağlantısı | Bitti |
| 1 · Temel | Şema + migration, örnek veri, giriş ve roller, iki düzen | Bitti |
| 2 · Çekirdek | Ana Sayfa, Gün Seçimi, QR giriş/çıkış, Onaylar, QR Ekranı | Bitti (QR telefonla da denendi) |
| 3 · Yönetim | Genel Bakış, Öğrenciler, Birimler, Ayarlar | Bitti |
| 4 · Öğrenci tarafı | İzin / Mazeret, Ders Programı, Profil | Bitti |
| 5 · Raporlar | Puantaj, doluluk, birim grafiği, Excel (CSV) / PDF (yazdır) | Bitti |
| 6 · Cila | Bildirimler, işlem kayıtları, içe aktarma, hata mesajları, temizlik | Büyük ölçüde bitti (aşağıda kalanlar) |

**Aşama 6'da kalanlar:**
- **Pasif kalan:** sadece Ayarlar'daki "SMS ile bildirim gönder" (SMS sağlayıcısı yok).
- **Hata mesajları ve temizlik:** genel gözden geçirme.
- **Plan dışı:** uygulama internete yayınlanmadı. Yeni dönem oluşturma ekranı yok (tasarımda yok; dönemler seed'den gelir).

**Testler:** `tests/IskurOtomasyon.Tests` (xUnit, 158 test). Veritabanı testleri (`SetupSeederTests`, `SampleStudentsSeederTests`, `SampleStaffSeederTests`, `StudentScopeTests`, `ReportDataTests`, `PlanListLoaderTests`) LocalDB'de geçici bir veritabanını gerçek migration'larla kurar ve siler; geri kalanı `Rules/` altındaki kuralları dener, veritabanı gerekmez. Kapsam (G2): hatalı veri (kayıt, öğrenci, personel, talep, ayar, görev, bildirim formları), yetkisiz erişim (her controller'da rol, öğrenci sayfaları yalnız öğrenciye, form gönderen her action'da antiforgery: `AuthorizationTests`; veri kapsamı: `StudentScopeTests`), gün sınırları ve aylık plan (`PlanRulesTests`), izin hakkı ve devamsızlık (`AbsenceAndRequestRulesTests`), QR geçerliliği (`QrTokenTests`: pencere, süre, bozuk/başka anahtarlı kod; `WorkDayRulesTests`: çalışma saati penceresi), rapor doğruluğu (`ReportDataTests`: örnek veride planlanan/gerçekleşen gün ve saat, filtreler, ay sonu dökümünde maskeleme, ödeme listesinde saat × ücret; Aylık planlar listesinde satırlar, durum filtresi ve danışman kapsamı: `PlanListLoaderTests`). Çalıştırma: `dotnet test tests/IskurOtomasyon.Tests`. Ana proje `tests/` klasörünü derlemez (`IskurOtomasyon.csproj` içinde `Compile Remove`). Sayfaların uçtan uca denemeleri her özellikten sonra elle yazılan betiklerle yapıldı.

## Klasörler ve önemli dosyalar

| Yer | Ne işe yarar |
|---|---|
| `Program.cs` | Uygulamanın başlangıç noktası: servisleri ve cookie girişini kurar, tarih/saati Türkçe yapar (`tr-TR`), örnek veriyi ekler, adres kurallarını tanımlar. |
| `IskurOtomasyon.csproj` | Proje ayarı ve paket listesi (EF Core, SQL Server). |
| `appsettings.json` | Genel ayarlar (log düzeyi gibi). |
| `appsettings.Development.json` | Bağlantı dizesi, demo şifreler ve QR imza anahtarı (`QrSigningKey`); `.gitignore`'da, GitHub'a gitmez. |
| `appsettings.Development.example.json` | Yukarıdakinin şifresiz örneği; klonlayan kişi bunu kopyalar. |
| `dotnet-tools.json` | Projeye özel `dotnet ef` aracını tanımlar. |
| `Properties/launchSettings.json` | `dotnet run` adresi: http://localhost:5166. |
| `Controllers/` | Gelen isteği karşılayan sınıflar: `AccountController` (giriş ve çıkış), `HomeController` (ana adres yönlendirmesi ve hata sayfası), `StudentController` (öğrenci sayfaları; Ana Sayfa'nın veri hazırlığı burada), `StudentSelectionController` (aylık Çalışma Planı, adresi `/Student/Selection`), `StaffController` (personel sayfaları; Genel Bakış `/Staff`), `StaffApprovalsController` (Onaylar, adresi `/Staff/Approvals`), `StaffUnitsController` (Birimler ve Kontenjan, adresi `/Staff/Units`), `StaffStudentsController` (Öğrenciler, adresi `/Staff/Students`), `StaffQrController` (QR Ekranı, adresi `/Staff/Qr`), `StudentQrController` (QR ile giriş/çıkış, adresi `/Student/Qr`), `StudentProfileController` (Profil, adresi `/Student/Profile`), `StudentRequestsController` (İzin / Mazeret, adresi `/Student/Requests`), `StudentScheduleController` (Ders Programı, adresi `/Student/Schedule`), `StaffSettingsController` (Ayarlar, adresi `/Staff/Settings`), `StaffReportsController` (Raporlar ve CSV indirme, adresi `/Staff/Reports`), `StaffHolidaysController` (Ayarlar'daki tatil ekle/sil), `PasswordResetController` (Şifremi unuttum, adresi `/Account/ForgotPassword`), `StaffStudentFormController` (öğrenci ekle/düzenle), `PasswordChangeController` (Şifre değiştir, adresi `/Account/ChangePassword`), `StaffUsersController` ve `StaffUserFormController` (Kullanıcılar listesi ve personel hesabı formu, adresi `/Staff/Users`), `StaffAdvisorController` (danışman atama, adresi `/Staff/Students/{id}/Advisor`), `StaffStudentUnitController` (birim atama, adresi `/Staff/Students/{id}/Unit`), `StudentRegistrationController` (kayıt formu, adresi `/Student/Register`), `StudentContactController` (Profil > Bilgilerimi düzenle, adresi `/Student/Profile/Edit`), `StaffProgramController` (katılım durumu, adresi `/Staff/Students/{id}/Program`), `StaffPersonalDataController` (kişisel bilgilerin tam hâli, adresi `/Staff/Students/{id}/Personal`), `StaffAttendanceController` (devam kayıtları ve düzeltme, adresi `/Staff/Students/{id}/Attendance`), `StudentAttendanceController` (Devam kayıtlarım, adresi `/Student/Attendance`), `StaffTasksController` (görevler ve danışman notları, adresi `/Staff/Students/{id}/Tasks`), `StudentTasksController` (Görevlerim, adresi `/Student/Tasks`), `StaffAbsenceReportController` (danışmanın devamsızlık bildirimi, adresi `/Staff/Students/{id}/AbsenceReport`), `StaffNotificationsController` (Bildirimler, adresi `/Staff/Notifications`), `StaffReportListsController` (Filtreli raporlar ve CSV, adresi `/Staff/Reports/Lists`), `StaffPlansController` (Aylık planlar, adresi `/Staff/Plans`). |
| `Models/` | Her dosya bir veritabanı tablosu (C# sınıfı); `Enums.cs` sabit seçenekleri tutar. Tablo olmayanlar (ekrana veri taşıyan sınıflar): `LoginViewModel` (giriş formu), `StudentHomeViewModel` (Ana Sayfa), `StudentPlanViewModel` (Çalışma Planı takvimi), `StaffApprovalsViewModel` (Onaylar), `StaffDashboardViewModel` (Genel Bakış), `StudentProfileViewModel` (Profil), `StaffUnitsViewModel` (Birimler), `StaffStudentsViewModel` (Öğrenciler), `StudentRequestsViewModel` (İzin / Mazeret formu ve Taleplerim), `StudentScheduleViewModel` (Ders Programı), `StaffSettingsViewModel` (Ayarlar: iki form, tatil ve işlem kaydı satırları), `StaffReportsViewModel` (Raporlar), `QrViewModels.cs` (iki QR sayfası), `AttendanceViewModels.cs` (devam kayıtları: düzeltme sayfası ve öğrencinin listesi), `TaskViewModels.cs` (görevler ve notlar, Görevlerim), `AbsenceReportViewModels.cs` (bildirim formu ve Bildirimler), `ReportListViewModels.cs` (rapor filtresi, ortak rapor tablosu), `StaffPlansViewModel` (Aylık planlar: filtreler, özet, plan satırları ve gün çipleri), `ErrorViewModel` (hata sayfası). |
| `Rules/WorkDayRules.cs`, `Rules/PlanRules.cs` | `WorkDayRules`: Settings'i okuyan tek yer (gün sınırları, çalışma saatleri, yarım gün saati, plan girme günleri, QR süresi, tolerans, bildirim anahtarları) ve genel gün kuralları (tam günlük ders çakışması, tatil, haftanın Pazartesi'si, QR'ın üretildiği gün ve saat). `PlanRules`: aylık plan kuralları (vardiya saatleri ve ağırlığı, vardiyaya göre ders çakışması ve geç giriş, plan girme dönemi, düzenlenebilirlik, haftalık sınır, sınav günü, kayıt öncesi kontrol); testi `PlanRulesTests`. |
| `Rules/QrToken.cs` | QR'ın içindeki imzalı, süreli değeri üretir ve doğrular (`birimNo.pencereNo.imza`, HMAC-SHA256). Veritabanında saklanmaz. |
| `Rules/RequestRules.cs`, `Rules/LeaveRules.cs`, `Data/LeaveData.cs` | İzin / mazeret / sağlık raporu talebinin kuralları (gerekçe zorunlu, tarih kuralları, çakışan talep yasağı); izin hakkı (tür adları, süre = planlı çalışma günleri, kullanılan/bekleyen/kalan/rapor özeti); bunlar için veritabanı okumaları (süre, katılım dönemindeki talepler). |
| `Data/ReportData.cs`, `Data/WorkReports.cs`, `Data/StatusReports.cs`, `Rules/ReportCatalog.cs`, `Rules/CsvText.cs` | Filtreli raporlar: filtrelere uyan öğrenciler ve aralıktaki veriler bir kez okunur (`ReportData`, öğrenci başına planlanan/gerçekleşen gün, saat, geç giriş, devamsızlık, izinli gün); çalışma raporları ve durum raporları bu veriden aynı biçimde (başlıklar + satırlar) üretilir; rapor listesi ve yetkisi; CSV yazımı (noktalı virgül, BOM, formül kaçışı; iki rapor sayfası da kullanır). |
| `Data/AbsenceReportLoader.cs`, `Data/ReportMailer.cs`, `Rules/AbsenceReportRules.cs` | Bildirimler listesi (role göre: danışman kendi bildirdiklerini, bölüm başkanı bölümününkileri, Fakülte Yönetimi dekanlığa iletilenleri; açık ve kapatılan ayrı); bildirim e-postaları (yeni → bölüm başkanı, iletilen → Fakülte Yönetimi); kurallar (tarih geçmiş olmalı, açıklama zorunlu, kim iletir/kapatır, kapatma notu zorunlu). |
| `Data/TaskLoader.cs`, `Rules/TaskRules.cs` | Öğrencinin görevleri (değerlendirmeleriyle ya da onlarsız) ve danışman notları; yazma yetkisi (güncel danışman); görev kuralları (başlık zorunlu, hedef tarih geçmiş olamaz, durum metni: Tamamlandı · tarih / Tamamlanmadı / Tamamlanmadı · hedef geçti). |
| `Data/AttendanceDays.cs`, `Rules/CorrectionRules.cs` | Öğrencinin katılım dönemindeki onaylı plan günleri ve devam durumu (Tamamladı, Çıkış yok, Gelmedi, İzinli, Tatil, Bekleniyor, Plan onayından önce; düzeltildiyse not); devam düzeltmesinin kuralları (neden zorunlu, giriş zorunlu, çıkış girişten sonra, gelecek gün olmaz). |
| `Rules/AbsenceRules.cs`, `Data/StudentStandings.cs` | Devamsızlık kuralı (tabloda tutulmaz, hesaplanır): bugünden önceki onaylı gün; o gün giriş yok, tatil/muafiyet değil, onaylı izin/mazeret/rapor kapsamıyor; yarım gün 0,5. `Standing`: devamsızlık ve izin hakkından tek uyarı metni (öncelik: devamsızlık sınırı > izin hakkı aşıldı > devamsızlığa yaklaştı > izin hakkı azaldı). `StudentStandings`: öğrencilerin güncel katılım dönemindeki devamsızlığı ve izin hakkı (Genel Bakış, Öğrenciler). |
| `Rules/ScheduleCsv.cs` | Ders programı CSV dosyasını okur (kodlama, ayırıcı, başlık satırı) ve satır satır kontrol eder. |
| `Rules/PasswordResetToken.cs` | "Şifremi unuttum" bağlantısının şifreli, 30 dakika geçerli, tek kullanımlık değeri. |
| `Rules/PasswordRules.cs` | Yeni şifre kuralı (en az 4 karakter, iki kez aynı): Yeni şifre ve Şifre değiştir sayfaları kullanır. |
| `Rules/StudentFormRules.cs`, `Rules/TemporaryPassword.cs` | Öğrenci ekle/düzenle formunun kuralları ve yeni öğrencinin (ve yeni personelin) rastgele geçici şifresi. |
| `Rules/UserFormRules.cs`, `Rules/EmailRules.cs` | Personel hesabı formunun kuralları ve rol adları; iki formun ortak e-posta kuralı ve adresi kaydetmeye hazırlama (`EmailRules.Clean`). |
| `Data/StudentScope.cs`, `Data/UserLookup.cs`, `Data/CurrentUser.cs` | Personelin görebileceği öğrenciler (veri kapsamı); giriş ekranında numaradan kullanıcıyı bulma (bkz. "Roller ve veri kapsamı"); giriş yapan kullanıcının numarasını cookie'den okuma (`CurrentUser.Id(User)`, bütün controller'lar bunu kullanır). |
| `Rules/SettingsRules.cs` | Ayarlar kaydedilmeden önceki kontroller: gün sayısı 1–5 ve en az ≤ en fazla, başlangıç saati < bitiş, izin verilen QR (15/30/60) ve tolerans (5/15/30) değerleri, dönem ve tatil tarihleri. |
| `Rules/TurkishText.cs` | Sayılara doğru Türkçe eki getirir: "8'den 10'a", "10'dan 1'e" (işlem kayıtlarındaki cümle için); listeleri Türkçe alfabe sırasıyla sıralayan `TurkishText.Comparer`. |
| `Rules/DateText.cs` | Tarihleri ekranda yazılacak Türkçe metne çevirir: "19 – 23 Ekim", "19 – 23 Ekim haftası". |
| `Filters/RegistrationRequiredFilter.cs` | Kayıt formunu doldurmamış öğrenciyi öğrenci sayfalarından kayıt formuna yönlendirir (bütün controller'lara `Program.cs`'te eklenir). |
| `Rules/RegistrationRules.cs` | Kayıt formu kuralları: T.C. ve IBAN kontrol haneleri, telefon, kayıt yılı; IBAN/telefonun ekranda gösterimi. |
| `Data/AppDbContext.cs` | Uygulamanın veritabanıyla konuştuğu sınıf; tabloları ve kuralları (benzersizlik, silme davranışı) tanımlar. |
| `Data/SetupSeeder.cs` | İlk kurulum verisi; uygulama her açılışta çağırır, sadece eksik olanı ekler (veri çiftlenmez): eksik ayar anahtarları varsayılanlarıyla (QR yenileme 30 sn, yarım gün 12:30, plan girme 15–25, izin hakkı 10, devamsızlık sınırı 5...); bölüm yoksa 5 bölüm, 22 birim (kontenjanlarıyla), aktif dönem ve dönemin içine düşen sabit tarihli resmî tatiller (`Rules/OfficialHolidays.cs`: 1 Ocak, 23 Nisan, 1 Mayıs, 19 Mayıs, 15 Temmuz, 30 Ağustos, 29 Ekim; dini bayramlar her yıl değiştiği için Ayarlar'dan eklenir); hiç personel yoksa ilk personel hesabı. Personelin numarası, adı ve şifresi (en az 4 karakter) yapılandırmadan gelir: `appsettings.{Ortam}.json` > `Setup`. Şifre yoksa hesap oluşturulmaz, log'a uyarı yazılır. Testi: `SetupSeederTests` (LocalDB'de geçici veritabanı). |
| `Data/SampleStaffSeeder.cs` | Demo için örnek bölüm başkanı (2001 Ahmet Demir) ve danışman (2002 Ayşe Şahin), Bilgisayar Mühendisliği; sadece `Setup:SampleStudents` açıksa ve hiç bölüm başkanı/danışman yokken. Ayşe Şahin 101, 103, 104 ve 108'in danışmanı; 113'ün danışmanı bölüm başkanı (bölüm başkanı danışman da olabilir); 118 danışmansız (sunumda "Danışman ata"). Şifre `Setup:SamplePassword`. Testi: `SampleStaffSeederTests`. |
| `Data/SampleStudentsSeeder.cs`, `Data/SampleRoster.cs`, `Data/SampleWorkPlans.cs` | Demo için **20 örnek öğrenci** (101–120, liste `SampleRoster`'da; kullanıcı isteği, 23 Ekim); sadece `Setup:SampleStudents` açıksa ve hiç öğrenci yokken. Hepsinin kayıt formu dolu: T.C. (numaranın üç kez yazılışı + iki kontrol hanesi), IBAN (mod 97 kontrol haneli), telefon ve kayıt yılı numaradan üretilir, kurallardan geçer, gerçek kişilere ait değildir. Şifreleri aynı: `Setup:SamplePassword` (en az 4). Tarihler kurulum gününe göre: 101 Elif Kaya'nın bu ayın onaylı planında **bugün** (QR demosu) ve önceki iki iş günü giriş-çıkışlı, sonraki iki iş günü planlı; bir haftaya en fazla 3 gün girer, sığmayan gün eklenmez; 102 Mert Yıldız'ın gelecek ayın planı onay bekliyor (her hafta Salı tam gün + Perşembe öğleden sonra, ilk Pazartesi sabahı dersli ve açıklamalı); 103 Zeynep Aydın gelecek Pazartesi–Salı için izin istemiş, bu ay planı yok (sunumda plan girer). 104–120 (`SampleWorkPlans`): haftada iki gün (dört gün düzeninden biri, her üçüncüsünün ikinci günü öğleden sonra), geçen ayın (dönemin içinde kalan) ve bu ayın planı onaylı, bugünden önceki günler giriş-çıkışlı; 107 ve 114'ün bu ay planı yok; 104, 109, 112, 117'nin gelecek ay planı bekliyor; 110'unki gerekçeyle reddedilmiş; 116 son 4 planlı gününe gelmemiş (devamsızlık uyarısı); 106 ve 118 son günlerinde geç girmiş. Kurulum günü hafta sonu, tatil ya da dönem dışıysa log'a uyarı yazar. Her örnek öğrenciye aktif dönemin başından açık bir katılım dönemi açılır (aktif). Testi: `SampleStudentsSeederTests`. |
| `Data/StudentListLoader.cs` | Öğrenciler sayfası: arama/filtre sonucu, tablo satırları, durum çipi ve seçili öğrencinin detayı (saat, katılım dönemindeki devamsızlık ve izin hakkı, haftalık yoğunluk). |
| `Data/ApprovalDecision.cs` | Onaylar'daki Onayla / Reddet / Geri al kararını yazar, Geri al kurallarını (giriş, kontenjan) kontrol eder ve her karar için işlem kaydı ekler. |
| `Data/AttachmentStore.cs` | İzin / mazeret belgelerini `App_Data/uploads/` klasörüne kaydeder ve okur; dosya türü ve boyut kuralları burada. |
| `Data/MailSender.cs`, `Data/DecisionMailer.cs`, `Data/ReminderService.cs` | E-posta: gönderim (klasöre ya da SMTP), onay sonucu bildirimi, arka planda çalışan çalışma günü hatırlatması. |
| `Data/PlanMonthLoader.cs`, `Data/PlanWriter.cs`, `Data/PlanDayQueries.cs`, `Data/CurrentUnit.cs` | Çalışma Planı'nın ayını hazırlar (her iş gününün durumu, dersle çakışan vardiyalar, sınav günü, öğrencinin seçimi; gösterirken ve kaydederken aynı kod); gönderilen planı yazar; onaylı ve yer tutan plan günü sorguları tek yerde; öğrencinin güncel birimi (birim geçmişinden). |
| `Data/ApprovalRowLoader.cs` | Onaylar sayfasının listelerini hazırlar: aylık plan satırları (gün/saat özeti, dersli günler ve öğrenci açıklaması, birim ve kontenjanı aşan günler) ve izin/mazeret satırları. Controller küçük kalsın diye ayrıldı. |
| `Data/PlanListLoader.cs` | Aylık planlar sayfasının satırlarını hazırlar: seçilen ayda kapsamdaki öğrencilerin planı (durum, gün ve saat, günler çip olarak), planı olmayan aktif öğrenci "Plan yok"; ayın özeti ve durum filtresi. |
| `Data/DashboardLoader.cs` | Genel Bakış'ın dört sayısını, bugünün çalışma listesini ve bekleyen onay sayılarını hazırlar. Bekleyen sayılar Onaylar sayfasıyla aynı olsun diye `ApprovalRowLoader`'dan alınır. |
| `Data/QrScanEvaluator.cs` | Bir QR okutmasının kurallarını sırayla uygular (öğrenci aktif mi, token, bugünün onaylı plan günü, birim, giriş/çıkış sırası) ve hata mesajlarını üretir. |
| `Data/ReportLoader.cs` | Raporlar sayfasının bütün hesapları (bu ayın başından bugüne): dört sayı, puantaj, haftalık doluluk, en kalabalık 5 birim. Saat, devamsızlık ve kontenjan için mevcut kuralları çağırır. |
| `Data/SettingsPageLoader.cs` | Ayarlar sayfasını doldurur: dönemler, mevcut ayarlar (`WorkDayRules` ile okunur, okuma kodu tek yerde), tatiller, son 10 işlem kaydı. |
| `Data/AttendanceHistory.cs` | Öğrencinin "Son hareketler" listesi (Ana Sayfa, QR) ve "Bu ay çalışılan" saati (Ana Sayfa, Öğrenciler); hepsi tek koddan. |
| `Migrations/` | Şemayı veritabanına kuran kod; `dotnet ef` üretir, elle düzenlenmez. `StudentUnitOptional` (B4) öğrencinin birimini boş bırakılabilir yapar. Tek istisna, veri kopyalaması gereken migration'a eklenen kısa SQL: `RolesAndProfile` mevcut öğrencilere aktif dönemin başından açık katılım dönemi açar (şema değil, veri). |
| `Views/Account/Login.cshtml` | Giriş sayfası; menüsüz, sadece `_Layout` kullanır. |
| `Views/Shared/_LogoutForm.cshtml` | "Çıkış Yap" formu (POST + antiforgery). Personel yan menüsü ve öğrenci Profil sayfası aynı formu kullanır. |
| `Views/Student/`, `Views/StudentSelection/`, `Views/StudentQr/`, `Views/StudentProfile/`, `Views/Staff/`, `Views/StaffApprovals/`, `Views/StaffQr/`, `Views/StaffSettings/`, `Views/StaffReports/` | Sayfaların HTML şablonları (Razor); klasör adı controller adıyla aynı. |
| `Views/Shared/` | Ortak parçalar: düzenler, menü simgeleri, hata sayfası. Olmayan bir adres açılınca (404) aynı sayfa "Sayfa bulunamadı" gösterir (`Program.cs` → `UseStatusCodePagesWithReExecute`). Tasarımda yok, kullanıcı onayıyla eklendi. |
| `Views/_ViewImports.cshtml` | Bütün view'larda geçerli ortak `using` ve tag helper tanımı. |
| `Views/_ViewStart.cshtml` | Her sayfadan önce çalışır, varsayılan düzeni seçer. |
| `wwwroot/css/site.css` | Tek stil dosyası: tasarım değişkenleri, ortak bileşenler, iki düzenin ve giriş sayfasının stili.  |
| `wwwroot/js/selection.js` | Çalışma Planı'nda bir günün vardiyası değişince toplam gün sayısını (yarım gün 0,5) ve seçili hücreyi anında günceller, dersli vardiya seçildiyse açıklamayı zorunlu yapar. Sadece ekranı hızlandırır; asıl kontrol sunucudadır. |
| `wwwroot/js/requests.js` | İzin / Mazeret sayfasında tür değişince Bitiş alanını gösterir/gizler (mazeret tek gün), etiketi ve yardım metnini değiştirir; belge seçilince dosya adını yazar. |
| `wwwroot/js/units.js` | Birimler sayfasında − / + düğmeleriyle kontenjanı ve toplamı anında günceller, sınırda düğmeyi pasifleştirir; "Yeni birim ekle" formunu açar. |
| `wwwroot/js/settings.js` | Ayarlar: en az / en fazla gün − / + düğmeleri (1 ≤ en az ≤ en fazla ≤ 5), sınırda düğme soluk; "Tatil / muafiyet günü ekle" formunu açar. |
| `wwwroot/js/schedule.js` | Ders Programı: dosya seçilince yükleme formunu gönderir. |
| `wwwroot/js/profile.js` | Profil > Bildirimler: anahtar değişince tercihi kaydeden formu gönderir. |
| `wwwroot/js/reports.js` | Raporlar: "PDF olarak indir" düğmesi tarayıcının yazdır penceresini açar (`window.print()`). |
| `wwwroot/js/qr.js` | Personel QR Ekranı: geri sayım, kodu süre dolmadan yenileme (saat dışında dakikada bir bakar), birim seçimi, tam ekran. |
| `design/` | Tasarım dosyaları ve kuralları (kod değil, referans). |
| `docs/` | `PLAN.md`: aşamalar ve kararlar. `GEREKSINIMLER.md`: 20 Ekim'de gelen yeni gereksinim dokümanı (4 rol, aylık plan, izin hakkı, görevler); `GEREKSINIM-FARK-RAPORU.md`: mevcut projeyle farkları, karar soruları ve aşama önerisi. `VERITABANI.md`: yeni sürümün veritabanı şeması (21 tablo, diyagram, migration sırası). |
| `CLAUDE.md` | Claude Code'un okuduğu proje kuralları. |
| `kurulum.ps1` | Sıfırdan kurulum (sunum günü sabahı): `appsettings.Production.json` var ve doldurulmuş mu bakar, 5166'daki IskurOtomasyon sürecini durdurur, veritabanını Production ayarlarıyla silip migration'larla kurar, `App_Data`'yı siler, "Sunum bilgileri" yazar (Wi-Fi IP'si, telefon adresi, QR Ekranı adresi `http://<IP>:5166/Staff/Qr`, şifrelerin bulunduğu ayar anahtarları; şifrelerin kendisi yazılmaz) ve uygulamayı Production'da `http://0.0.0.0:5166` ile başlatır. Kurulum verisi açılışta eklenir. Çalıştırma: `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1`. 19 Ekim'de boş veritabanında uçtan uca denendi. |

## Bir isteğin yolu

Örnek: giriş yapmış bir öğrenci tarayıcıda `/Student` (Ana Sayfa) açar.

1. **Tarayıcı** `http://localhost:5166/Student` adresini ister ve giriş cookie'sini de gönderir.
2. **Program.cs**'teki adres kuralı (`{controller}/{action}`) bunu `StudentController.Index` metoduna eşler.
3. **Kimlik doğrulama** cookie'den kullanıcıyı tanır, `[Authorize(Roles = "Student")]` rolü kontrol eder. Giriş yoksa ya da rol uymuyorsa istek burada biter ve tarayıcı giriş sayfasına yönlendirilir.
4. **Controller** metodu çalışır. Veri gerekiyorsa `AppDbContext` ile **SQL Server**'dan okur (Ana Sayfa bölümüne bakın).
5. Controller `View()` döner (veri varsa bir ViewModel ile), `Views/Student/Index.cshtml` işlenir.
6. Sayfa, `Views/Student/_ViewStart.cshtml`'in seçtiği `_StudentLayout` içine yerleşir; o da `_Layout` içine yerleşir.
7. Ortaya çıkan **HTML**, `site.css` ile birlikte tarayıcıya döner.

## Ortamlar ve ayar dosyaları

- **Development** (`dotnet run --launch-profile http`): `appsettings.Development.json`. Hata olursa geliştirici hata sayfası (kod ayrıntısı) görünür. Veritabanı `IskurOtomasyon_Dev`; Production `IskurOtomasyon` kullanır, böylece `kurulum.ps1` geliştirme verisine dokunmaz.
- **Production** (sunum/demo): `appsettings.Production.json`. Hata olursa kullanıcı dostu hata sayfası görünür, QR Ekranı'ndaki "deneme bağlantısı" gizlenir. Veritabanı sorgu kayıtları (`Microsoft.EntityFrameworkCore`) yalnız uyarı seviyesinde yazılır, böylece kurulumun "Sunum bilgileri" kutusu terminalin sonunda kalır.
- İki dosya da `.gitignore`'dadır; repoda sadece yer tutuculu `*.example.json` dosyaları var. İçerik: bağlantı dizesi, `QrSigningKey`, `Setup` bölümü (ilk personel, örnek öğrenciler, aktif dönem). Şifreler en az 4 karakter.
- **HTTP ile çalışma:** uygulamada HTTPS'e yönlendirme yok. HSTS başlığı sadece HTTPS isteklerine eklenir. Cookie'ler isteğe uyar (`SameAsRequest`), HTTP'de `Secure` bayrağı konmaz. Bu yüzden `http://0.0.0.0:5166` ile Production'da telefondan giriş ve QR çalışır. 19 Ekim'de Wi-Fi IP'si üzerinden denendi: giriş, cookie bayrakları, CSS, QR ile giriş ve çıkış, süresi dolmuş/sahte kod, 404 sayfası.
- İnternete yayınlanırsa HTTPS yönlendirmesi ve `Secure` cookie eklenmeli (şimdilik bilerek yok).
- **Statik dosyalar (CSS/JS) Production'da:** demo publish edilmeden, derleme çıktısından çalışır. CSS/JS'nin sıkıştırılmış kopyaları `obj` klasöründedir; ASP.NET Core onları sadece Development'ta kendiliğinden bulur. `Program.cs`'teki `builder.WebHost.UseStaticWebAssets()` bunu her ortamda açar. Bu satır olmadan tarayıcı sıkıştırılmış CSS istediğinde 0 baytlık cevap gelir ve sayfa stilsiz görünür (19 Ekim'de görüldü ve düzeltildi).
- **Yedekleme (G1):** `yedekle.ps1` bağlantı dizesini `appsettings.<Ortam>.json`'dan okur ve SQL Server'ın `BACKUP DATABASE ... WITH CHECKSUM` komutuyla `yedekler\<veritabanı>-<yıl-ay-gün-saat>.bak` yazar (ek araç yok). `geri-yukle.ps1 -Yedek <dosya>` asıl veritabanının üzerine yazar (önce "EVET" onayı, uygulamayı durdurur); `-Hedef YeniAd` ile yedek ayrı bir veritabanı olarak açılır (denemek için, dosyalar yeni adla taşınır). Yedek gerçek kişi verisi içerdiği için `yedekler\` `.gitignore`'dadır; `kurulum.ps1` App_Data'yı temizlediği için yedekler onun dışında durur. Veritabanı adı komuta parametre olarak verilir (`QUOTENAME`).
- **Kişisel veri erişim kaydı (G1 kontrolü):** T.C./IBAN'ın tam hâli görüntülenince (Kişisel bilgiler sayfası, personel düzenleme formu), değiştirilince (kayıt formu, Profil > Bilgilerimi düzenle, personel formu) ve dışa aktarılınca (ay sonu dökümü ve ödeme listesi CSV) öğrenciye bağlı işlem kaydı yazılır. Öğrencinin kendi Profil'inde görmesi kaydedilmez.

## Giriş ve yetkilendirme

- **Giriş:** `AccountController.Login` seçilen sekmeye ve numaraya göre `Users` tablosundan kullanıcıyı bulur (`Data/UserLookup.cs`: "Öğrenci" sekmesi öğrencileri, "Personel" sekmesi Fakülte Yönetimi, bölüm başkanı ve danışmanı arar; "Şifremi unuttum" da aynı aramayı kullanır), şifreyi `PasswordHasher` ile doğrular. Hatalıysa her durumda tek mesaj verir: "Numara veya şifre hatalı".
- **Şifre değiştir** (`PasswordChangeController`, `/Account/ChangePassword`, tasarımda yok; kullanıcı onayıyla): giriş yapmış öğrenci Profil'deki "Şifre değiştir" bağlantısından, personel yan menünün altındaki "Şifre değiştir"den açar. Sayfa rolüne göre öğrenci ya da personel düzeniyle çizilir. Mevcut şifre doğrulanır; yeni şifre `PasswordRules` kuralına uymalı ve mevcut şifreyle aynı olamaz. Kullanıcı formdan değil cookie'den bulunur. Başarılıysa "Şifreniz değiştirildi" mesajı ve işlem kaydı; hash değiştiği için açıktaki "Şifremi unuttum" bağlantıları da geçersiz olur. POST, giriş gibi deneme sınırına tabidir.
- **Deneme sınırı:** giriş, Şifremi unuttum ve Yeni şifre POST'ları aynı IP adresinden dakikada en fazla 10 kez yapılabilir (`Program.cs` > `AddRateLimiter`, "login" kuralı; controller'da `[EnableRateLimiting("login")]`). ASP.NET Core'un kendi özelliği, ek paket yok. Aşılırsa 429 döner ve hata sayfası "Çok fazla deneme · Bir dakika bekleyip tekrar deneyin" yazar. Sayaç bellektedir, uygulama yeniden başlayınca sıfırlanır.
- **Cookie authentication:** Giriş doğruysa tarayıcıya kimlik bilgisi taşıyan bir cookie verilir; sonraki isteklerde kullanıcı bununla tanınır, şifre tekrar sorulmaz.
- **Claim:** Cookie'nin içindeki tek satırlık kimlik bilgileri: kullanıcı numarası (Id), ad ve rol (`Student`, `Staff`, `DepartmentHead` ya da `Advisor`).
- **`[Authorize(Roles = ...)]`:** öğrenci sayfaları (`Student...` controller'ları) yalnız `Student` rolüne açıktır. Üç personel rolüne (`Staff`, `DepartmentHead`, `Advisor`) açık olanlar: Öğrenciler, Aylık planlar, Bildirimler, Filtreli raporlar, Devam kayıtları (bölüm başkanı ve danışman salt okur) ve Görevler ve notlar. Danışman atama yalnız `DepartmentHead`'e, devamsızlık bildirimi `Advisor` ve `DepartmentHead`'e açıktır; diğer personel sayfaları yalnız `Staff`'a. Girişsiz ya da yanlış roldeki kişi giriş sayfasına yönlendirilir.
- **Antiforgery:** Giriş ve çıkış formları gizli bir rastgele değer taşır, controller bunu doğrular; başka bir sitenin bizim adımıza sahte form göndermesi engellenir.
- **Ana adres (`/`):** `HomeController.Index` girişi yoksa giriş sayfasına, varsa rolün sayfasına yönlendirir (öğrenci Ana Sayfa'ya, Fakülte Yönetimi Genel Bakış'a, bölüm başkanı ve danışman Öğrenciler'e). Girişten sonra da kullanıcı buraya yönlendirilir.

## Aktif/pasif ve kişisel veri (B6)

- **Katılım durumu (`StaffProgramController`, `/Staff/Students/{id}/Program`, yalnız Fakülte Yönetimi, tasarımda yok, kullanıcı onayıyla):** öğrencinin dönemleri listelenir. Aktifse "Programdan çıkar" (bitiş tarihi, tür: Tamamladı / Ayrıldı, isteğe bağlı açıklama), pasifse "Programa yeniden başlat" (yeni başlangıç, önceki bitişten sonra). Kurallar `Rules/ProgramPeriodRules.cs`. **İlişik kesildi** (E4) Fakülte Yönetimi'nin karar kaydıdır: karar gerekçesi zorunlu, işlem kaydına gerekçesiyle yazılır; diğer türlerde açıklama isteğe bağlı. Sistem bu kararı kendisi vermez, yalnızca uyarır (Genel Bakış > Uyarılar, Bildirimler). Kayıt silinmez, her işlem öğrenciye bağlı işlem kaydına yazılır.
- **Pasif öğrenci (`Data/ProgramStatus.cs`):** giriş yapıp geçmişini görebilir; Çalışma Planı kapalıdır (`Views/StudentSelection/Closed.cshtml`, birimi olmayan öğrenciyle aynı sayfa, mesaj farklı), QR ile giriş/çıkış yapamaz (`QrScanEvaluator`), yeni izin/mazeret talebi gönderemez.
- **Öğrenciler sayfası:** yeni "Tüm durumlar / Aktif / Pasif" filtresi; pasif öğrencinin çipi "Pasif"; detayda "Durum" satırı ("Aktif · 21 Eyl 2026 başladı" ya da "Pasif · Ayrıldı (...)"). Detay paneli artık `Data/StudentDetailLoader.cs`'te (liste dosyası 150 satırı geçmesin diye ayrıldı).
- **Kişisel veri:** T.C. ve IBAN detay panelinde yalnız Fakülte Yönetimi'ne, maskeli görünür (`Rules/PersonalDataRules.cs`: "*******0146", "TR** **** ... **56 78"); bölüm başkanı ve danışman hiç görmez. Tam hâli "Kişisel bilgileri göster" sayfasında (`StaffPersonalDataController`, `/Staff/Students/{id}/Personal`, tarayıcı önbelleğine yazılmaz) ve "Bilgileri düzenle" formunda; ikisinin her açılışı "Kişisel veri görüntülendi" olarak öğrenciye bağlı işlem kaydına yazılır. Dışa aktarma kaydı Filtreli raporlar'dadır (ay sonu dökümü ve ödeme listesi CSV'si).
- **İşlem kaydı tek yerde (`Data/Audit.cs`):** bütün controller'lar `Audit.Add(db, kullanıcı, işlem, açıklama, öğrenci)` çağırır; dört controller'daki tekrarlanan `Log` metotları kaldırıldı. Öğrenciyle ilgili kayıtlar (atama, profil, kişisel veri, katılım) öğrenciye bağlanır.

## Kayıt formu ve profil (B5)

- **Kayıt formu (`StudentRegistrationController`, `/Student/Register`, tasarımda yok, kullanıcı onayıyla):** öğrenci ilk girişte T.C. kimlik no, IBAN, cep telefonu, e-posta (zorunlu) ve üniversiteye kayıt yılını girer; ad, numara ve bölüm Fakülte Yönetimi'nden gelir, salt okunur gösterilir. Formda alt menü yoktur (`ViewData["HideNav"]`). Tamamlanınca `Students.RegisteredAt` dolar, işlem kaydı yazılır ve öğrenci girişte açmak istediği sayfaya (örn. QR bağlantısı) döner.
- **Yönlendirme (`Filters/RegistrationRequiredFilter.cs`, `Program.cs`'te bütün controller'lara eklenir):** formu doldurmamış öğrenci bir öğrenci sayfası (`Student...` controller'ları) açarsa kayıt formuna yönlendirilir; açmak istediği adres `returnUrl` ile saklanır. Giriş/çıkış ve şifre değiştirme açık kalır. Tek yerde olduğu için yeni öğrenci sayfaları da kendiliğinden korunur.
- **Kurallar (`Rules/RegistrationRules.cs`, testi `RegistrationRulesTests`):** T.C. 11 hane ve iki kontrol hanesi; IBAN "TR" + 24 rakam ve 97'ye bölüm kontrolü (boşluklar silinir, büyük harf); cep telefonu 05 ile başlayan 11 rakam ("+90 532..." gibi yazımlar düzeltilir); kayıt yılı 1990 ile bu yıl arası. T.C. öğrenciler arasında tektir. Ekranda IBAN dörtlü gruplarla, telefon "0555 000 00 01" biçiminde gösterilir.
- **Profil:** kişisel bilgiler kartı (öğrenci kendi bilgilerinin tam hâlini görür) ve "Bilgilerimi düzenle" (`StudentContactController`, `/Student/Profile/Edit`): öğrenci yalnız IBAN, telefon ve e-postayı değiştirir (kullanıcı kararı); T.C., ad, numara, bölüm ve kayıt yılını Fakülte Yönetimi "Bilgileri düzenle" formundan düzeltir (boş bırakılabilir, doluysa aynı kurallar).
- **Örnek veri:** 20 örnek öğrencinin hepsinin kayıt formu uydurma ama kurallardan geçen bilgilerle doldurulmuş sayılır (kullanıcı isteği, 23 Ekim). Kayıt formu demosu için sunumda "Yeni öğrenci" ile bir öğrenci eklenir ve onunla giriş yapılır.

## Roller ve veri kapsamı (B2)

- **Dört rol, kişi başına tek rol:** `Student`, `Staff` (Fakülte Yönetimi), `DepartmentHead`, `Advisor`. Rol, cookie'ye girişte claim olarak yazılır; bölüm başkanı ve danışmanın bölüm adı da (yalnız menüde gösterilmek için).
- **Veri kapsamı (`Data/StudentScope.cs`):** personelin görebileceği öğrenciler. Fakülte Yönetimi hepsini, bölüm başkanı kendi bölümündekileri, danışman güncel olarak kendisine atanmış öğrencileri (`AdvisorAssignments`, bitişi boş) görür. Rol ve bölüm cookie'den değil veritabanından okunur. Öğrenciler sayfası listeyi bu sorgudan başlatır; kapsam dışındaki bir öğrencinin adresi (`?id=`) 404 verir. Testi: `StudentScopeTests`.
- **Menü (`_StaffLayout`):** Fakülte Yönetimi bütün öğeleri görür (Öğrenciler'in altında yeni "Kullanıcılar"); bölüm başkanı ve danışman Öğrenciler, Aylık planlar, Bildirimler ve Filtreli raporlar'ı. Menünün altında tasarımdaki "Personel Girişi" yerine rol yazar: "Fakülte Yönetimi", "Bölüm Başkanı · Bölüm", "Danışman · Bölüm" (kullanıcı onayıyla). Öğrenciler sayfasında "Yeni öğrenci" ve "Bilgileri düzenle" yalnız Fakülte Yönetimi'ne görünür.
- **Kullanıcılar (`/Staff/Users`, tasarımda yok, kullanıcı onayıyla):** yalnız Fakülte Yönetimi. Liste (`StaffUsersController`): ad soyad, sicil no, rol çipi, bölüm, e-posta, Düzenle. Form (`StaffUserFormController`, öğrenci formunun düzeni): ad soyad, sicil no, e-posta, rol (Fakülte Yönetimi / Bölüm Başkanı / Danışman), bölüm. Yeni hesabın geçici şifresi bir kez gösterilir. Silme yok. Kurallar: `Rules/UserFormRules.cs` (biçim, rol, bölüm zorunluluğu; testi `UserFormRulesTests`) ve controller'da veritabanına bakanlar (sicil no personel arasında tek, bölümün tek başkanı, kişi kendi rolünü değiştiremez). Her ekleme ve düzenleme işlem kaydına yazılır.
- **Danışman atama (B3, `StaffAdvisorController`, `/Staff/Students/{id}/Advisor`, tasarımda yok, kullanıcı onayıyla):** yalnız bölüm başkanı, yalnız kendi bölümünün öğrencisi için (başka bölümün öğrencisi 404). Öğrenciler detay panelinde "Danışman" satırı, "Danışman ata" / "Danışmanı değiştir" bağlantısı ve birden fazla atama varsa "Danışman geçmişi" (`Data/AdvisorHistory.cs`). Formda bölümün danışmanları ve bölüm başkanı listelenir (`Rules/AdvisorRules.cs`: danışman, Danışman ya da Bölüm Başkanı rolünde ve öğrencinin bölümünden olmalı). Kayıtta eski atama bugün kapanır, yenisi bugün başlar; ikisi tek transaction'da, önce kapanış kaydedilir ("tek güncel danışman" indeksi yüzünden). Her atama öğrenciye bağlı işlem kaydına yazılır. Kullanıcılar formunda öğrencisi olan danışmanın rolü Fakülte Yönetimi'ne ya da bölümü başka bölüme çevrilemez.
- **Bilinen sınır:** rol değiştirilirse sayfa erişimi (`[Authorize]`, cookie'deki rol) kullanıcı yeniden giriş yapınca değişir; öğrenci kapsamı ise hemen değişir (veritabanından okunur).
- **Çıkış:** Personel menüsündeki ve öğrenci Profil sayfasındaki "Çıkış Yap" aynı POST formudur (`_LogoutForm.cshtml`).
- **Şifremi unuttum** (`PasswordResetController`, tasarımda yok; giriş sayfasının düzeniyle yapıldı, sol tanıtım alanı ortak `_LoginIntro` parçası):
  - `/Account/ForgotPassword`: hesap türü + numara. Kullanıcı varsa kayıtlı e-postasına bağlantı yazılır. Numara kayıtlı olsun olmasın **aynı mesaj** gösterilir; sayfadan hangi numaraların kayıtlı olduğu öğrenilemez.
  - Bağlantının değeri (`Rules/PasswordResetToken.cs`): ASP.NET Core'un **Data Protection** özelliğiyle şifrelenir, **30 dakika** geçerlidir. İçinde kullanıcı Id'si ve şifre hash'inin son 16 karakteri vardır; şifre değişince hash değişir ve bağlantı bir daha kullanılamaz. Tablo gerekmez.
  - `/Account/ResetPassword?token=...`: yeni şifre en az 4 karakter ve iki kez aynı yazılmalı (`Rules/PasswordRules.cs`, Şifre değiştir ile ortak). Başarılıysa `PasswordHasher` ile hash'lenir, işlem kaydı yazılır, giriş sayfasında "Şifreniz değiştirildi" mesajı çıkar. Geçersiz/süresi dolmuş/kullanılmış bağlantıda "Bağlantı geçersiz" ve "Yeni bağlantı iste".

## Öğrenci Ana Sayfa (`/Student`) verisi nereden gelir

`StudentController.Index` sırayla şunları yapar:

1. Cookie'deki kullanıcı numarasından (claim) giriş yapan öğrenciyi bulur (bölümüyle, `Include`); güncel birimi `CurrentUnit`'ten.
2. `Settings` tablosunu `WorkDayRules`'a verir (çalışma saatleri, haftalık gün sınırı).
3. Bu haftanın plan günlerini (bekleyen ve onaylı planlardan, `PlanDayQueries.Holding`) ve derslerini okur.
4. Pzt–Cuma her gün için durumu belirler: önce plan (Onaylı / Bekliyor, yarım günse "½"), yoksa ders çakışması varsa Yoğun, yoksa Açık.
5. Bu ayın saatini hesaplar: çıkışı yapılmış devam kayıtlarının saatleri toplanır (tam gün 7, yarım gün 3,5).
6. Son 3 giriş/çıkış hareketini alır (zamanlar UTC saklanır, ekranda yerel saat gösterilir).
7. Hepsini `StudentHomeViewModel` içine koyar; `Views/Student/Index.cshtml` sadece gösterir.

Kurallar: Bugün kartı yalnızca bugün **onaylı** bir plan günü varsa görünür; saat o günün vardiyasıdır (yarım günde 09:00–12:30 ya da 12:30–16:00). Düğme giriş yapılmadıysa "QR ile Giriş Yap", giriş yapıldıysa "QR ile Çıkış Yap" olur, çıkış da yapıldıysa gizlenir. "x / 3 gün" ve "Bu hafta kalan hak" bekleyen ve onaylı plan günlerini birlikte sayar, yarım gün 0,5.

## Çalışma Planı (`/Student/Selection`, C aşaması)

Gereksinim gereği haftalık gün seçiminin yerine **aylık plan** geldi (tasarımdaki Gün Seçimi ekranı değişti, kullanıcı onayıyla). Alt menüdeki "Günlerim" sekmesi bu sayfayı açar.

- **Ay:** üstte "Bu ay / Gelecek ay" segmenti. Varsayılan: plan girme dönemindeyse gelecek ay, değilse bu ay.
- **Takvim:** ayın Pazartesi–Cuma günleri ızgara hâlinde (`PlanMonthLoader`). Renk + metin birlikte: yeşil "Uygun", sarı "Dersli" (tam gün dersle çakışıyor; seçilirse açıklama gerekir), kırmızı "Tatil" / "Dolu" (birim kontenjanı), gri "Dönem dışı" / "Geçti". Sınav dönemindeki günde "· Sınav" yazar. Durum sırası: tatil, dönem dışı, geçmiş/bugün, kontenjan, ders. Kontenjan sonradan düşse de öğrencinin mevcut günü korunur.
- **Seçim:** her uygun günde bir açılır liste: "—", "Tam", "Ö. önce", "Ö. sonra". Seçili gün çerçeveyle vurgulanır, alttaki toplam yarım günü 0,5 sayar (`selection.js`).
- **Düzenlenebilirlik (`PlanRules.CanEdit`):** gelecek ayın planı yalnız plan girme döneminde (Ayarlar > `PlanOpenDay`–`PlanCloseDay`, varsayılan 15–25); onaylı plan bu dönemde değiştirilirse yeniden onaya düşer. Bu ayın planı yalnız hiç planı olmayan ya da planı reddedilen öğrenci için (ay ortasında katılan), kalan günlere.
- **Kayıt (`Submit`) sunucuda yeniden kontrol eder (`PlanRules.Validate`):** en az bir gün; tatil, dönem dışı, geçmiş ve kontenjanı dolu gün seçilemez; dersle çakışan vardiya seçildiyse açıklama zorunlu; haftalık sınır: her hafta en fazla 3 gün (ay başı/sonundaki yarım haftalarda komşu ayın günleri de sayılır), en az 1 gün yalnız ayın içinde tam kalan, sınav günü olmayan ve en az bir seçilebilir günü olan haftalarda aranır. Girişi olan planın değişmesi engellenir.
- **Kaydederken (`PlanWriter`):** plan bekliyora döner, önceki karar ve ret gerekçesi temizlenir (geçmişi işlem kaydında), günler baştan yazılır; birim plan anındaki güncel birimdir. "Plan gönderildi" öğrenciye bağlı işlem kaydına yazılır.
- **Eşzamanlılık:** kayıt transaction içinde, önce öğrencinin biriminin satırı `UPDLOCK` ile kilitlenir; aynı birimden iki öğrenci aynı anda gönderirse ikincisi güncel kontenjanı görür.
- **Kapalı durumlar:** pasif öğrenci ve birimi atanmamış öğrenci bu sayfa yerine uyarı görür (`Views/StudentSelection/Closed.cshtml`).

## Öğrenci İzin / Mazeret (`/Student/Requests`)

- **İzin hakkı özeti (D1, tasarımda yok, gereksinim):** formun üstünde İzin hakkı (Ayarlar'dan, varsayılan 10 gün), Kullanılan (onaylı izin + mazeret), Onay bekleyen, Kalan (yeşil; uyarı eşiğine inince sarı "hakkınız azaldı", aşılınca kırmızı "hak aşıldı") ve Sağlık raporu (haktan düşmez). Hak **katılım dönemi başınadır** (kullanıcı kararı): öğrencinin en son katılım döneminde başlayan talepler sayılır (`Data/LeaveData.cs`, hesap `Rules/LeaveRules.cs`). Hak aşılsa da talep gönderilebilir; sistem yalnızca uyarır, kararı personel verir.
- **Talebin süresi (`DurationDays`):** aralıktaki **planlı çalışma günleri** (öğrencinin gönderilmiş ya da onaylı planı; tam gün 1, yarım gün 0,5; tatil ve plansız gün sayılmaz). Gönderimde hesaplanır, **onayda yeniden hesaplanıp sabitlenir** (izin, ayın planı girilmeden istenmiş olabilir; o zaman gönderimde 0 görünür).
- **Form:** İzin / Mazeret / Sağlık raporu segment düğmesi (gizli radyo düğmeleri; tasarımda iki seçenekti, sağlık raporu gereksinimle eklendi). İzinde ve raporda Başlangıç + Bitiş, mazerette tek "Tarih". Gerekçe (zorunlu, 200) ve Açıklama (isteğe bağlı, 500). Türe göre alanı ve yardım metnini `requests.js` değiştirir; sunucu türleri kendisi doğrular (mazerette gelen Bitiş yok sayılır, bitiş = tarih).
- **Kurallar (`RequestRules`):** gerekçe zorunlu. İzin: başlangıç bugün veya sonrası, bitiş başlangıçtan önce olamaz. Mazeret: bugün veya son 7 gün, gelecek tarih olamaz. Sağlık raporu: tarih aralığı, başlangıç en fazla 7 gün geride (rapor sonradan getirilir); belge yükleme zorunlu değil (kullanıcı kararı). Aynı öğrencinin tarihleri çakışan **bekleyen veya onaylı** başka talebi varsa reddedilir ("Bu tarihlerde zaten bir talebin var."); reddedilmiş talep çakışma sayılmaz.
- **Kayıt:** POST + antiforgery, `Pending`, `CreatedAt` dolu. Öğrenci formdan değil giriş yapan kullanıcıdan bulunur; formdaki başka bir öğrenci kimliği yok sayılır. Başarılıysa yeşil "Talebiniz personele iletildi.", hatalıysa kırmızı kutu ve yazılan değerler yerinde kalır.
- **Taleplerim:** son 10 talep, en yeniden eskiye: tür, tarih ve süre ("19 – 23 Ekim · 3 gün"), durum çipi (Bekliyor / Onaylandı / Reddedildi). Açıklama listede görünmez (tasarımdaki gibi). Talep yoksa "Henüz talebin yok."
- **Belge ekle (isteğe bağlı):** tasarımdaki düğme, gizli bir dosya seçiciyi açan etikettir; seçilince düğmede "Belge: dosya.pdf" yazar (`requests.js`). Form `multipart/form-data` ile gönderilir. Kurallar sunucuda (`Data/AttachmentStore.cs`): sadece PDF, JPG, PNG; en fazla 5 MB. Dosya `App_Data/uploads/` klasörüne **rastgele bir adla** kaydedilir (öğrencinin verdiği ad kullanılmaz, "../" gibi adlarla başka yere yazılamasın diye); veritabanında `AttachmentPath` alanında sadece bu ad durur. Klasör `wwwroot` dışında olduğu için adresle açılamaz ve `.gitignore`'dadır. Hata olursa tarayıcı dosyayı geri dolduramadığı için mesajın sonuna "Belgeyi yeniden seçin." eklenir.
- **Onaylı izin ile plan günü:** izin plan gününü değiştirmez; o gün devamsızlıktan düşer ve izin hakkından planlı gün kadar düşer (aşağıda "Değişebilecek kararlar").

## Öğrenci Devam kayıtlarım (`/Student/Attendance`, D4)

Tasarımda yok (gereksinim §5); Profil'deki "Devam kayıtlarım" bağlantısıyla açılır, Profil ve İzin / Mazeret sayfalarının bileşenleriyle yapıldı.
- **Özet:** bu katılım dönemindeki planlanan ve gerçekleşen gün/saat ("5 gün · 35 saat" / "2 gün · 14 saat"; gereksinim §2.4), devamsızlık ("1 / 5 gün", yarım gün 0,5) ve varsa uyarı çipi (Genel Bakış ile aynı kural, `StudentStandings`).
- **Plan günleri:** personelin düzeltme sayfasıyla aynı liste (`AttendanceDays`): tarih, vardiya, giriş, çıkış, durum; düzeltilen günde "düzeltildi" notu. Öğrenci giriş yapan kullanıcıdan bulunur; pasif öğrenci de görebilir.

## Öğrenci Görevlerim (`/Student/Tasks`, E2)

Tasarımda yok (gereksinim §2.4); Profil'deki "Görevlerim" bağlantısıyla açılır, "Taleplerim" listesinin bileşenleriyle yapıldı. Danışmanın verdiği görevler en yeni önce: başlık, açıklama, "Atandı 20 Eki 2026 · Hedef 30 Eki 2026 · danışman" ve durum çipi (Tamamlandı · tarih yeşil, Tamamlanmadı sarı, hedefi geçmişse kırmızı). Değerlendirme notları ve genel notlar gösterilmez (`TaskLoader.TasksAsync(..., withUpdates: false)`).

## Öğrenci Ders Programı (`/Student/Schedule`)

- Profil'den ("Ders programım") ve Çalışma Planı'ndan ("Ders programımı gör") açılır; üstte "Profil" geri bağlantısı. Alt menüde **Profil** sekmesi aktif görünür: sayfa `ViewData["NavController"]` ile düzene hangi sekmenin aktif olacağını söyler.
- Başlık altı: aktif dönem · bölüm. Yeşil bilgi kutusundaki çalışma saati Settings'ten gelir.
- Pazartesi–Cuma her gün bir kart, dersler başlangıç saatine göre sıralı. Dersi çalışma saatiyle çakışan gün "Yoğun gün · n saat" (`WorkDayRules.HasLessonConflict`), değilse "Seçilebilir · n saat" ve "Çalışma saatiyle çakışma yok."; ders yoksa "Seçilebilir · Ders yok" ve "Bu gün için ders kaydı yok." n = o günün toplam ders saati.
- Öğrenci giriş yapan kullanıcıdan bulunur, sadece kendi programını görür.
- **Ders programını yükle:** tasarımdaki düğme gizli bir dosya seçiciyi açar; dosya seçilince form kendiliğinden gönderilir (`schedule.js`). Yükleme **CSV** ile yapılır (Excel okumak yeni paket isterdi; kullanıcı kararı). Düğmenin etiketi tasarımdaki gibi "(Excel / PDF)" kaldı; altındaki küçük not biçimi anlatır (tasarımda yok).
  - Biçim: her satır `Gün;Başlangıç;Bitiş;Ders`, örn. `Pazartesi;09:00;11:00;Veri Yapıları`. Virgül de ayırıcı olabilir, ilk satır "Gün" ile başlıyorsa başlık sayılır, tırnak içindeki ayırıcı bölmez.
  - Kurallar (`Rules/ScheduleCsv.cs`): sadece `.csv`, en fazla 100 KB ve 40 ders; gün Pazartesi–Cuma ("Sali" gibi Türkçe harfsiz yazım da olur); saat `09:00` biçiminde ve başlangıç < bitiş; ders adı 1–100 karakter. Bir satır bile hatalıysa satır numarasıyla hata yazılır ve program değişmez.
  - Kodlama: Excel CSV'yi bazen UTF-8, bazen Türkçe Windows kodlamasıyla (1254) kaydeder; önce UTF-8 denenir, olmazsa 1254 kullanılır.
  - Geçerli dosya öğrencinin aktif dönemdeki **bütün derslerinin yerine geçer** (silme ve ekleme tek `SaveChanges`'ta). Gönderilmiş planlara dokunulmaz; yeni program sonraki planlarda ve "Yoğun gün" hesabında kullanılır.

## Öğrenci Profil (`/Student/Profile`)

- Üstte baş harfler, ad soyad ve "Öğrenci no". Baş harf ve ilk ad hesabı `User` sınıfında (`Initials`, `FirstName`), Ana Sayfa da aynısını kullanır.
- Bilgi satırları: Bölüm, Çalıştığı birim, Öğrenim türü, Dönem (aktif dönem), Çalışma saati (Settings'ten), Seçili günler (bu haftanın **onaylı** günleri, yoksa "Henüz seçili gün yok").
- "Ders programım" `/Student/Schedule`'a, "İzin / mazeret taleplerim" `/Student/Requests`'e gider.
- **Bildirimler:** "Çalışma günü hatırlatması" ve "Onay sonucu bildirimi" öğrencinin kendi tercihidir (`Students.NotifyReminder`, `NotifyDecision`, varsayılan açık). Anahtar gizli bir onay kutusudur; değişince form kendiliğinden gönderilir (`profile.js`), ayrı "Kaydet" düğmesi yok. Mail gitmesi için Ayarlar'daki genel anahtarların da açık olması gerekir.
- "Çıkış Yap": kırmızı çerçeveli düğme, ortak çıkış formu.

## Personel Genel Bakış (`/Staff`)

- **Başlık altı:** bugünün tarihi ve "Tüm birimler" ("Perşembe, 8 Ekim · Tüm birimler").
- **Bugün çalışacak:** bugün onaylı seçimi olan öğrenci sayısı; alt metin tüm birimlerin günlük kontenjan toplamı.
- **Çalışıyor:** bugün girişi var, çıkışı yok.
- **Henüz gelmedi:** bugün onaylı ama girişi yok; alt metin, bugün onaylı çalışma günü olan öğrencilerin bugüne denk gelen (bekleyen ya da onaylı) mazeret sayısı. Bugün çalışma günü olmayan öğrencinin mazereti burada sayılmaz, Onaylar sayfasında kalır.
- **Bekleyen onay:** Onaylar sayfasındaki bekleyen satırların toplamı ("x aylık plan, y talep"). Sağdaki "Bekleyen onaylar" kartı aynı sayıları aylık plan / izin / mazeret diye ayırır.
- **Bugünün çalışma listesi:** onaylı öğrenciler. Durum: girişi yoksa "Bekleniyor" (sarı), girişi yok ve bugüne mazereti varsa "Mazeret bildirdi" (kırmızı), girişi var çıkışı yoksa "Çalışıyor" (yeşil), çıkışı da varsa "Tamamladı" (nötr gri çip). Sıra: gelmeyenler, çalışanlar, tamamlayanlar; ilk 20 satır.
- **Tasarımda olmayan durumlar:** liste boşsa "Bugün çalışacak öğrenci yok"; 20'den fazla öğrenci varsa tablonun altında "İlk 20 öğrenci gösteriliyor (toplam n)". "Aylık rapor al" Raporlar sayfasına gider.
- **Uyarılar kartı (D2, tasarımda yok, gereksinim):** sağ sütunda, devamsızlık sınırına ya da izin hakkına yaklaşan/aşan **aktif** öğrenciler (önce kırmızılar, en fazla 8): ad, "Devamsızlık 4 / 5 · izin kalan 8 gün" ve uyarı çipi; satır Öğrenciler sayfasında o öğrenciyi açar. Uyarı yoksa "Devamsızlık ya da izin hakkı uyarısı yok". Öğrenciler listesinde de durum çipi uyarıyı gösterir (pasiften sonra, talep çiplerinden önce). Bekleyen onaylar kartında sağlık raporu ayrı satırdır; "Henüz gelmedi" kutusunun alt yazısı "mazeret / rapor bildirimi".

## Personel Öğrenciler (`/Staff/Students`)

- **Arama ve filtreler:** ad veya numara + Birim, Bölüm, Danışman (vize isteği, 23 Ekim: kapsamdaki öğrencilerin güncel danışmanları; seçenek listesi Filtreli raporlar'la ortak, `AdvisorHistory.CurrentAdvisorsAsync`), Öğrenim türü, Durum. Tek bir GET formu ve "Ara" düğmesi; süzme sunucuda, JavaScript yok. Değerler adreste kaldığı için sayfa yenilenince korunur. Sayı beklenen alanlara metin gelirse (`?id=<script>`) değer boş sayılır; arama metni ekrana kaçışlanarak yazılır.
- **Tablo:** öğrenci, bölüm, birim, çalışma günleri (bu haftanın onaylı günleri, yoksa "—"), durum çipi. İlk 25 sonuç; fazlası varsa "n sonuç, ilk 25 gösteriliyor". Sonuç yoksa "Sonuç bulunamadı" ve sağ panel gizlenir.
- **Durum çipi kuralı:** bitmemiş (bitiş tarihi bugün ya da sonrası) bekleyen veya onaylı bir **izin** talebi varsa "İzin talebi"; yoksa aynı koşulda bir **mazeret** varsa "Mazeret var"; ikisi de yoksa "Aktif". İkisi birden varsa izin önce gelir.
- **Detay paneli:** ada tıklayınca sayfa `?id=` ile yenilenir (filtreler korunur). Seçili yoksa ya da id sonuçlarda değilse listedeki ilk öğrenci. Panel: baş harfler, ad, numara, bölüm, öğrenim türü, birim, çalışma günleri, bu ay çalışılan (Ana Sayfa ile aynı kod), devamsızlık ("2 / 5 gün", katılım dönemi, yarım gün 0,5) ve izin hakkı ("kalan 8 / 10 gün"); uyarı varsa "Uyarı" satırı (D2), haftalık ders yoğunluğu (Pzt–Cum: dersi çakışıyorsa Yoğun, bu hafta onaylıysa Çalışma, değilse Müsait).
- **Öğrenci ekle / düzenle** (tasarımda yok, kullanıcı onayıyla; `StaffStudentFormController`): başlıktaki "Yeni öğrenci" (`/Staff/Students/New`) ve detay panelindeki "Bilgileri düzenle" (`/Staff/Students/{id}/Edit`) aynı formu açar: ad soyad, öğrenci numarası, e-posta (isteğe bağlı), bölüm, öğrenim türü. Birim bu formda yoktur (B4): öğrenci birimsiz eklenir, birimi detay panelindeki "Birim ata" / "Birimi değiştir" ile atanır (`StaffStudentUnitController`, `/Staff/Students/{id}/Unit`, yalnız Fakülte Yönetimi; her değişiklik öğrenciye bağlı işlem kaydına yazılır; birim değişirse yeni planlar yeni birime yazılır, gönderilmiş planların günleri ve girişler eski biriminde kalır; atamalar birim geçmişiyle saklanır (`UnitAssignments`)). Birimi olmayan öğrenci listede, detayda, Ana Sayfa'da ("Birim atanmadı") ve Profil'de "Atanmadı" görünür; Çalışma Planı yerine uyarı sayfası (`Views/StudentSelection/Closed.cshtml`) açılır, sunucu da plan göndermeyi reddeder. Yeni öğrenciye bugünden başlayan açık bir katılım dönemi de açılır (öğrenci aktif).
  - Kurallar (`Rules/StudentFormRules.cs`): ad zorunlu (en fazla 100), numara sadece rakam (en fazla 20) ve başka öğrencide olamaz, e-posta yazıldıysa geçerli olmalı, bölüm seçilmeli. Hata varsa form yazılan değerlerle yeniden gösterilir.
  - **Geçici şifre:** yeni öğrenci için `Rules/TemporaryPassword.cs` 10 karakterlik rastgele bir şifre üretir (karışan 0/O, 1/l/I yok). Şifre sadece kayıttan hemen sonraki "Öğrenci eklendi" sayfasında **bir kez** gösterilir: yönlendirme yapılmaz, TempData'ya ya da veritabanına düz yazılmaz (veritabanında sadece hash'i var), cevap `no-store` ile önbelleğe alınmaz. Öğrenci girişten sonra Profil > Şifre değiştir ile kendi şifresini belirler.
  - Birim değişirse yeni planlar yeni birime yazılır; gönderilmiş planların günleri ve girişler eski biriminde kalır. Öğrenci silme yok (planlar, girişler, talepler öğrenciye bağlı).
  - Ekleme ve düzenleme işlem kaydı yazar ("Deniz Ak öğrenci olarak eklendi (110)").

## Birimler ve Kontenjan (`/Staff/Units`)

- Üstte birim sayısı, birimlere bağlı öğrenci toplamı ve toplam günlük kontenjan. Listede her birimin öğrenci sayısı (güncel birim atamalarından, `UnitAssignments`) ve − / + ile değiştirilen günlük kontenjanı (1–30).
- Düğmeler `units.js` ile sayıyı ve toplamı anında günceller; değerler forma gizli alan olarak yazılır (`quotas[birimNo]`).
- "Değişiklikleri kaydet" POST + antiforgery. Sunucu önce bütün değerleri kontrol eder: biri bile 1–30 dışındaysa (ya da birim yoksa) hiçbir şey kaydedilmez ve hata yazılır. Sadece değişen birimler güncellenir; kayıttan sonra yeşil "Kontenjanlar kaydedildi" çipi çıkar.
- **İşlem kaydı:** her değişiklik `AuditLogs`'a bir satır olarak, birimle aynı `SaveChanges` içinde yazılır: kim (`UserId`), ne zaman (`CreatedAt`), "Öğrenci İşleri kontenjanı 8'den 10'a değiştirildi". Ayarlar > İşlem kayıtları bunu gösterir.
- **Kontenjan düşürülürse:** gönderilmiş ve onaylı planlar olduğu gibi kalır, sadece yeni planlarda o gün seçilemez. Bu not sayfada "Kontenjan nasıl çalışır?" kartının altında ayrı küçük bir satırdır.
- "Genel kurallar"daki haftalık gün sayısı ve çalışma saati Settings'ten gelir.
- **Yeni birim ekle:** düğme sayfanın üstünde gizli bir formu açar (tasarımda sadece düğme var; form Ayarlar'daki tatil formuyla aynı biçimde). Kurallar sunucuda: ad zorunlu, en fazla 100 karakter, başka birimle aynı olamaz (büyük/küçük harf farkı sayılmaz), kontenjan 1–30. Hata varsa form açık kalır, girilen değerler korunur. Eklenince "X birimi eklendi" çipi çıkar ve işlem kaydı yazılır. Yeni birim QR Ekranı'nın birim listesinde de görünür. Birim silme yok (tasarımda yok; seçim ve giriş kayıtları birime bağlı).
- "Kuralları ayarlardan değiştir" Ayarlar sayfasına gider.

## Personel Raporlar (`/Staff/Reports`)

- **Dönem:** içinde bulunulan ayın 1'inden bugüne (ay seçici yok). Alt başlık: "Ekim 2026 · 1 – 8 Ekim · Tüm birimler". Bütün hesaplar `Data/ReportLoader.cs` içinde.
- **Arşiv görünümü:** Ayarlar > Geçmiş dönemler > "Kayıtları görüntüle" aynı sayfayı `?termId=` ile açar. Bütün hesaplar o dönemin başlangıcından bitişine (bitmediyse bugüne) yapılır. Alt başlık "2025–2026 Bahar · 16 Şubat – 12 Haziran 2026 · Tüm birimler" olur, tablo başlığı "Dönem puantajı" olur. "Excel olarak indir" o dönemin CSV'sini verir. Gün bazlı doluluk ve birim grafiği her zaman bugünü gösterir. Olmayan dönem 404 döner.
- **Dört sayı:** *Toplam çalışma saati* = her öğrencinin `AttendanceHistory.GetWorkedHoursAsync` (tarih aralığıyla) sonucunun toplamı (Öğrenciler > "Bu ay çalışılan" ile aynı kod). *Çalışan öğrenci* = bu ay en az bir tamamlanmış (çıkışı yapılmış) günü olan öğrenci. *Geç giriş* = bu ayki `IsLate` kayıtları. *Devamsızlık* = `AbsenceRules.CountAbsences`, sadece bu ayın onaylı günleriyle çağrılır.
- **Aylık puantaj:** bu ay kaydı (giriş ya da onaylı gün) olan öğrenciler, ada göre. Çalışılan gün = tamamlanmış gün; saat, geç giriş ve devamsızlık yukarıdakiyle aynı kuralla. İlk 25 satır; fazlası varsa "n öğrenci, ilk 25 gösteriliyor"; kayıt yoksa "Bu ay için kayıt yok."
- **Gün bazlı doluluk:** bu haftanın Pzt–Cum günleri; her gün için bütün birimlerin `WorkDayRules.CountQuotaUsed` (bekleyen + onaylı) toplamı. Kesikli çizgi toplam günlük kontenjandır (174 px); çubuk yüksekliği = kullanılan ÷ toplam × 174 px. Sadece HTML ve CSS, grafik kütüphanesi yok.
- **En çok öğrenci çalışan birimler:** güncel birim atamalarına (`UnitAssignments`) göre en kalabalık 5 birim (eşitlikte ada göre), çubuk genişliği en kalabalık birime oranlı. Öğrencisi olmayan birim listelenmez.
- **"Excel olarak indir":** puantajın tamamını CSV olarak verir (`raporlar-2026-10.csv`). Ek paket yok, metin elle yazılır: noktalı virgül ayırıcı (Türkçe Excel), UTF-8 BOM (Türkçe harfler bozulmasın). `=`, `+`, `-`, `@` ile başlayan hücrenin başına tek tırnak konur: Excel onu formül olarak çalıştırmaz (formül enjeksiyonu).
- **"PDF olarak indir":** tarayıcının yazdır penceresini açar, oradan PDF kaydedilir. `@media print` kuralı yan menüyü ve düğmeleri gizler.
- **Tasarımdan fark:** düğme adları tasarımdaki gibi kaldı ama işi tam anlatmıyor: "Excel" aslında CSV indirir (Excel açar), "PDF" yazdır penceresini açar.
- **Not:** Devamsızlık kutusu sadece bu ayı sayar (yarım gün 0,5), Öğrenciler sayfasındaki devamsızlık ise katılım dönemini. Önceki ayda devamsızlık yoksa ikisi aynıdır.

## Filtreli raporlar (`/Staff/Reports/Lists`, F)

Tasarımda yok (gereksinim §7). Tasarımdaki Raporlar sayfası (aylık özet) olduğu gibi kalır; başlığına "Filtreli raporlar" düğmesi eklendi. Yan menüde "Filtreli raporlar" üç personel rolünde de var; her rol kendi kapsamını görür (`StudentScope`).
- **Filtreler (tek GET formu):** rapor, yıl, ay (boşsa bütün yıl), bölüm (yalnız Fakülte Yönetimi), danışman (kapsamdaki güncel danışmanlar), öğrenci (ad ya da no), program durumu (aktif/pasif); görev raporunda ayrıca görev durumu. "Göster" tabloyu, "CSV indir" **aynı alanlarla** dosyayı verir. İlk açılışta bu yılın bu ayı.
- **Raporlar:** öğrenci bazında aylık; bölüm bazında aylık; fakülte geneli aylık (satır başına ay); öğrenci bazında yıllık (ay filtresi yok sayılır); planlanan–gerçekleşen (fark, oran); toplam çalışma saati (en çoktan aza, toplam satırı); izin ve devamsızlık (katılım dönemi); danışman bazında öğrenci ve görev; aktif ve pasif öğrenciler (program başlangıç/bitiş); izin hakkı sınırına yaklaşanlar; ilişik kesme değerlendirmesi gerekenler (devamsızlık sınırı, izin hakkı aşımı ya da dekanlıkta açık bildirim; karar yine Fakülte Yönetimi'nin); **ay sonu dökümü**; **ödeme listesi**.
- **Sayılar:** planlanan gün = aralıktaki onaylı plan günleri (yarım 0,5; ayın ileri günleri dahil), gerçekleşen = çıkışı yapılmış günler, saat = devam kayıtlarının saati, izinli gün = girişi olmayan ve onaylı izin/mazeret/raporla kapsanan plan günleri; devamsızlık `AbsenceRules` (bugünden önceki günler).
- **Ay sonu dökümü:** yalnız Fakülte Yönetimi. T.C., ad soyad, IBAN, bölüm, birim, ay/yıl, planlanan gün, gerçekleşen gün, toplam saat, izinli gün. Ekranda T.C. ve IBAN maskeli; CSV'de tam ve indirme **işlem kaydına** yazılır ("Kişisel veri dışa aktarıldı").
- **Ödeme listesi (H1, kullanıcı isteği):** yalnız Fakülte Yönetimi ve yalnız beş sütun: ad soyad, T.C., IBAN, çalışma saati, ödenecek tutar (TL). Tutar = gerçekleşen çalışma saati × Ayarlar'daki saatlik ücret (varsayılan 100 TL, temsili; tam gün 700 TL). Çalışma saati olmayan öğrenci listeye girmez; tablonun altındaki notta formül, ücret ve toplam yazar. Maskeleme ve işlem kaydı ay sonu dökümündeki gibi; ikisi de aylıktır (ay boşsa bu ay). Ay sonu dökümü ayrı kaldı, çünkü gereksinim §2.1 dökümde en az on alan istiyor (`WorkReports.Payment`, `ReportCatalog.HasPersonalData`).

## Personel Ayarlar (`/Staff/Settings`)

- **Dönem:** "Aktif dönem" seçici aktif dönemi ve henüz bitmemiş dönemleri gösterir (`SettingsRules.IsSelectableTerm`). Seçici değişince Başlangıç/Bitiş ve sınav tarihleri o dönemin tarihlerini gösterir (`settings.js`); kayıt "Ayarları kaydet" ile yapılır ve tarihler seçilen döneme yazılır. Dönem kartı `Views/StaffSettings/_Term.cshtml` dosyasındadır (Index 150 satırı geçmesin diye).
- **İzin ve devamsızlık (D1, tasarımda yok, gereksinim; `_Limits.cshtml`):** izin hakkı (varsayılan 10 gün) ve uyarı için kalan gün (2), devamsızlık sınırı (5 gün) ve uyarı günü (4). İkisi de katılım dönemi başına (kullanıcı kararı). Kurallar: 1–60 gün; izin uyarısı haktan küçük, devamsızlık uyarısı 1 ile sınır arasında.
- **Sınav tarihleri (C3, tasarımda yok, gereksinim):** Dönem kartında vize ve final başlangıç/bitiş (boş bırakılabilir; ikisi birlikte girilir, bitiş başlangıçtan önce olamaz, dönemin içinde kalır). Bu günlerin olduğu haftada Çalışma Planı'nın haftalık en az gün kuralı aranmaz. Değişiklik ve kaldırma işlem kaydına yazılır.
  - **Aktif dönem değişince:** eski dönem pasif yapılıp kaydedilir, sonra yenisi aktif olur, ikisi tek transaction içinde. İki adım gerekiyor çünkü veritabanındaki unique index aynı anda iki aktif dönemi engeller. İşlem kaydı: "Aktif dönem X yerine Y yapıldı". Bitmiş ya da olmayan bir dönem gönderilirse "Seçilen dönem geçersiz." yazar, hiçbir şey kaydedilmez.
  - **Etkisi:** dersler ve tatiller döneme bağlıdır, plan günleri gerçek tarihtir. Yeni dönemde öğrencinin dersi yoktur; öğrenci programını Ders Programı sayfasından CSV ile yükler. Yeni dönem oluşturma tasarımda yok; dönemler şimdilik seed'den gelir.
  - **Geçmiş dönemler (arşiv):** bitmiş ve aktif olmayan dönemler, en yeni üstte; yoksa "Arşivlenmiş dönem yok.". "Kayıtları görüntüle" Raporlar sayfasını o dönemin tarihleriyle açar (`/Staff/Reports?termId=3`).
- **Çalışma kuralları:** en az / en fazla gün (− / +, 1–5, en az ≤ en fazla), çalışma başlangıç / bitiş saati, QR yenileme süresi (15/30/60 sn), geç giriş toleransı (5/15/30 dk); C3'te eklenenler (tasarımda yok, gereksinim): yarım gün ayrımı (12:30, çalışma saatlerinin arasında olmalı) ve plan girme başlangıcı/bitişi (ayın günü, 1–28, varsayılan 15–25); H1'de eklenen (kullanıcı isteği): saatlik ücret (TL, 1–10000, varsayılan 100; yarım gün ayrımının yanındaki boş yerde), ödeme listesindeki tutarı belirler. Hepsi `Settings` tablosundan okunur ve oraya yazılır; diğer sayfalar zaten `WorkDayRules` ile buradan okuduğu için değişiklik hemen her yere yansır (Çalışma Planı sayacı, haftalık kuralı ve plan girme dönemi, yarım gün saatleri, Ana Sayfa saati, ders çakışması, QR penceresi, geç giriş kararı).
- **"Ayarları kaydet":** tek POST + antiforgery, sadece `Staff`. Önce her şey doğrulanır (`SettingsRules`); biri bile geçersizse hiçbir şey kaydedilmez, kırmızı kutu çıkar ve yazılan değerler yerinde kalır. Başarılıysa yeşil "Ayarlar kaydedildi" çipi. Düğme başlıkta, form aşağıda; HTML'in `form="settingsForm"` özelliği ikisini bağlar.
- **İşlem kaydı:** değişen her ayar ya da dönem tarihi için bir `AuditLogs` satırı, ayarlarla aynı `SaveChanges` içinde ("Haftalık en fazla gün 3'ten 2'ye değiştirildi"). Değişiklik yoksa satır yazılmaz.
- **Tatil ve muafiyet günleri:** `Holidays` tablosundan **aktif dönemin** tatilleri: ad, tarih ("29 Ekim 2026", aralıksa "19 – 23 Ekim 2026") ve çip (Resmi tatil gri, Muafiyet sarı). "Tatil / muafiyet günü ekle" aynı kartın içinde küçük bir form açar (ad, başlangıç, bitiş, tür); ad zorunlu, bitiş başlangıçtan önce olamaz, tarihler aktif dönemin içinde olmalı (tatil aktif döneme bağlanır). Ekleme ve silme de işlem kaydı yazar. Eklenen gün Çalışma Planı'nda seçilemez (kırmızı) ve devamsızlıktan düşer.
- **Bildirimler:** "E-posta ile bildirim gönder" ve "Çalışma günü hatırlatması (bir gün önce)" sistem genelidir, `Settings`'te `EmailNotifications` / `WorkDayReminders` olarak durur ve "Ayarları kaydet" ile kaydedilir (değişiklik işlem kaydına yazılır). E-posta kapalıysa hiçbir bildirim gitmez. "SMS ile bildirim gönder" pasif (sağlayıcı yok).
- **Tatil ekle / sil** `StaffHolidaysController`'dadır (Ayarlar controller'ı 150 satırı geçmesin diye ayrıldı). Hata olunca aynı Ayarlar görünümü çizildiği için görünümdeki partial'lar tam yolla çağrılır.
- **İşlem kayıtları:** son 10 kayıt, en yeni üstte: "{işlem}" ve "{kullanıcı} · {gün ay · saat}". Kayıt yoksa "Henüz işlem kaydı yok." Altta KVKK notu.
- **Tasarımdan farklar:** her tatil satırında küçük "Sil" düğmesi (yanlış girileni geri almak için); ekleme formu ve hata kutuları tasarımda yok.

## Personel Onaylar (`/Staff/Approvals`)

- **İki sekme:** "Aylık planlar (n)" ve "İzin / Mazeret (n)"; n = bekleyen satır sayısı. Sekme bir bağlantıdır (`?tab=plan` / `?tab=request`).
- **Plan satırı (her plan bir satır):** "Kasım 2026 planı · 5 gün (2 yarım) · 31,5 saat". Not: dersli günler ("Dersli gün: 9 Kasım (öğleden önce)") ve öğrencinin açıklaması, birim ve günlük kontenjanı, kontenjanı aşan günler, reddedildiyse gerekçe.
- **Çalışma günlerini göster (kullanıcı isteği):** plan satırındaki bağlantı tıklanınca planın günleri hafta hafta açılır ("2 – 6 Kasım haftası: Salı (tam gün), Perşembe (öğleden sonra, dersli)"). HTML'in `<details>` öğesiyle, JavaScript yok.
- **Karar (`Data/ApprovalDecision.cs`):** onay ay bazındadır; Onayla / Reddet planın tamamını günceller. **Ret gerekçesi zorunludur** (satırdaki kutu; öğrenci plan sayfasında görür, e-postayla da gider). Geri al planı bekliyora döndürür; girişi olan planın kararı geri alınamaz, reddedilen plan bekliyora dönerken günlerinin kontenjanında yer olmalı (birim satırı `UPDLOCK`). Ayı tamamen geçmiş bekleyen plan onaylanamaz ("Ayı geçti" notu, sadece reddedilir). Ay ortasında onaylanan planda onaydan önceki günler devamsızlık sayılmaz (`AbsenceRules`).
- **İşlem kaydı:** her karar öğrenciye bağlı yazılır: "Mert Yıldız'ın 11/2026 planı reddedildi (gerekçe: ...)".
- **Listede ne görünür:** bekleyen kayıtlar + **bugün karar verilenler** (çip + "Geri al"). Önceki günlerin kararları listeden çıkar.
- **Talep satırı:** tür çipi (İzin / Mazeret / Sağlık raporu), "3 Kasım · 1 gün", gerekçe ve varsa açıklama. Bekleyen izin/mazeret onaylanırsa hak aşılıyorsa ("İzin hakkını aşıyor: kalan 1 gün, bu talep 2 gün.") ya da kalan hak uyarı eşiğine iniyorsa ("Onaylanırsa kalan izin hakkı 2 gün olur.") satırda sarı not çıkar; onay engellenmez. Onayda süre yeniden hesaplanır.
- **Belge:** öğrenci belge eklediyse talep satırında "Belgeyi görüntüle" (yeni sekme, yalnız personel, `nosniff`).
- **Toplu onay ve eşzamanlılık:** görünen bekleyen kayıtlar gizli alanlarla gönderilir; karar tek komutla ve koşullu yazılır (`UPDATE ... WHERE Status = beklenen durum`). İki personel aynı anda değiştirirse ikincisinin işlemi iptal edilir ve uyarı çıkar.

## Aylık planlar (`/Staff/Plans`, H2)

Tasarımda yok (kullanıcı isteği, onaylanan yerleşim): Filtreli raporlar'daki başlık, filtre çubuğu, kart ve tablo; durumlar ve günler mevcut çiplerle. Yan menüde Onaylar'ın altında; üç personel rolünde de var, her rol kendi kapsamını görür (`StudentScope`). Salt okunurdur: onay ve ret Onaylar'da.
- **Filtreler (tek GET formu):** ay, yıl, bölüm (yalnız Fakülte Yönetimi), plan durumu (Onaylandı / Bekliyor / Reddedildi / Plan yok), öğrenci adı ya da no. İlk açılışta bu ay; geçersiz ay ya da yıl bu aya döner.
- **Satır (öğrenci başına bir):** ad ve numara, bölüm, birim (planın birimi, yani plan anındaki; plan yoksa güncel birim), durum çipi (yeşil Onaylandı, sarı Bekliyor, kırmızı Reddedildi, gri Plan yok), gün (yarım 0,5) ve planlanan saat, günler çip olarak ("3 Sal", yarım günde "5 Per · öö" / "· ös", dersle çakışan gün sarı ve "· dersli"). Tablonun altında kısaltmaların ve sarının açıklaması (yarım gün saatleri Ayarlar'dan).
- **Kimler listede:** o ay planı olan herkes (pasif öğrenci de) ve planı olmayan aktif öğrenciler ("Plan yok"). Başlıktaki özet ("3 öğrenci · 1 onaylı · 2 plan yok") durum filtresinden önce sayılır, filtre yalnız tabloyu daraltır.

## Vize teslim klasörü (`vizesunum/`, H5)

Vize teslim esaslarındaki her madde için bir belge; hangi maddenin nerede karşılandığı `vizesunum/README.md`'deki tabloda.
- **Belgeler:** `1-gereksinim-analizi-ve-sistem-tasarimi.md`, `2-veritabani-tasarimi.md`, `3-durum-raporu.md`, `4-final-gelistirme-plani.md`, `5-sunum-senaryosu.md`. `SUNUMDA-DIKKAT.md` hocaya değil sunumu yapana yöneliktir: kurulum, şifrelerin yeri, tarih ve saat koşulları, hazır değerler, olası sorular.
- **Diyagramlar:** iş akışları ve ER diyagramı mermaid ile `diyagramlar/is-akislari.html` ve `er-diyagrami.html`'de yazılı. ER, `docs/VERITABANI.md`'deki diyagramın aynısıdır. Tarayıcıda açılınca çizilir (mermaid internetten yüklenir). PNG'leri bu sayfalardan alındı.
- **Ekran görüntüleri (`ekranlar/`, 36 adet):** geçici bir veritabanında kurulum verisiyle (kurulum günü 23 Ekim), çalışan uygulamadan, görünmez (headless) Chrome ile tam sayfa alındı. Öğrenci ekranları telefon boyutunda (390 px). QR ekranının açık hâli için geçici veritabanında çalışma bitiş saati kısa süre uzatılıp geri alındı (görüntü 19:30'da alındı; personel QR ekranı kod açıkken saat yazmaz).
- **Veritabanı:** `veritabani/sema.sql` son şemadır (`dotnet ef dbcontext script`; migration geçmişini değil, son hâli verir: 21 tablo, 35 FK, 14 benzersiz indeks). `veritabani/ornek-sorgular.sql` sunumda SSMS'te çalıştırılacak sorgulardır; hepsi geçici veritabanında denendi.

## Devamsızlık bildirimi ve Bildirimler (`/Staff/Notifications`, E3)

Tasarımda yok (gereksinim §8). Yan menüde "Bildirimler" (çan simgesi) üç personel rolünde de görünür; bölüm başkanı ve danışmanın menüsü Öğrenciler, Aylık planlar, Bildirimler ve Filtreli raporlar'dır.
- **Bildirme:** öğrencinin güncel danışmanı detay panelindeki "Devamsızlık bildir" ile form açar (`/Staff/Students/{id}/AbsenceReport`): başlangıç, bitiş (bugünden sonra olamaz), açıklama; formun üstünde katılım dönemindeki devamsızlık ("2 / 5 gün") görünür. Bildirim "Bölüm başkanında" durumuyla kaydedilir, öğrencinin bölüm başkanına e-posta gider.
- **Bölüm başkanı:** açık bildirimde "Dekanlığa ilet" (isteğe bağlı not; Fakülte Yönetimi'ndeki herkese e-posta) ya da "Kapat" (sonuç notu zorunlu).
- **Fakülte Yönetimi:** yalnız dekanlığa iletilmiş bildirimleri görür ve sonuç notuyla kapatır. İlişik kesme kararı ayrıca öğrencinin Katılım durumu sayfasından kaydedilir (E4).
- **Geçmiş:** satırda yol yazılı ("Bildirdi: … · tarih", "Dekanlığa iletti: … · not", "Kapattı: … · not"); kayıt silinmez, her adım öğrenciye bağlı işlem kaydına da yazılır. Kapatılanların son 20'si ayrı listededir.
- **Yetki:** rol ve bölüm veritabanından okunur, öğrenci kapsamı `StudentScope`'tan; durum uymayan işlem ("Bu bildirim iletilemez/kapatılamaz") sunucuda reddedilir.
- **E-posta:** adresi olmayan kullanıcıya gitmez; kurulumdaki ilk personel hesabının adresi `Setup:StaffEmail` ile verilir.

## Görevler ve notlar (`/Staff/Students/{id}/Tasks`, E1)

Tasarımda yok (gereksinim §8). Öğrenciler > detay panelindeki "Görevler ve notlar" bağlantısıyla açılır; üç personel rolü de açar, kapsam `StudentScope`'tan (kapsam dışı öğrenci 404).
- **Kim yazar:** yalnız öğrencinin **güncel danışmanı** (bölüm başkanı danışmansa o da). Bölüm başkanı ve Fakülte Yönetimi salt okur (kullanıcı kararı); formlar onlara gösterilmez, sunucu da yazmayı reddeder.
- **Yeni görev:** başlık (zorunlu, 100), hedef tarih (isteğe bağlı, bugün ya da sonrası), açıklama (isteğe bağlı). Atanma tarihi bugündür.
- **Değerlendirme:** her görevin altında durum (Tamamlandı / Tamamlanmadı) ve isteğe bağlı not; her kayıt `TaskUpdates`'e yeni satırdır, eski değerlendirmeler silinmez ve tarihleriyle listelenir. Tamamlandı ilk işaretlendiği gün `CompletedAt` olur; Tamamlanmadı'ya dönülürse boşalır.
- **Değerlendirme notları:** göreve bağlı olmayan tarihli notlar (`StudentNotes`). Öğrenci notları ve değerlendirmeleri görmez, yalnız görevlerini ve durumunu görür (kullanıcı kararı, E2).

## Devam kaydı düzeltme (`/Staff/Students/{id}/Attendance`, D3)

Tasarımda yok (gereksinim §6). Öğrenciler > detay panelindeki "Devam kayıtları" bağlantısıyla açılır. Fakülte Yönetimi düzeltir; bölüm başkanı ve danışman kendi kapsamlarındaki öğrencinin kayıtlarını **salt okur** (G3: gereksinim §2.2–2.3 "devam durumunu takip etme"; düzeltme formu ve POST yalnız `Staff`).
- **Plan günleri tablosu:** öğrencinin güncel katılım dönemindeki onaylı plan günleri, bugüne kadar, en yeni önce (en fazla 40): tarih, vardiya, giriş, çıkış, durum çipi (`Data/AttendanceDays.cs`; durumlar devamsızlık kuralıyla aynı) ve "Düzelt".
- **Düzeltme formu:** "Düzelt" sayfayı `?day=` ile açar; giriş saati (zorunlu), çıkış saati (isteğe bağlı), neden (zorunlu). Kayıt yoksa (öğrenci geldi ama okutamadı) yeni devam kaydı açılır. Çıkış girilirse saat QR'daki gibi vardiyanın saatidir (tam gün 7, yarım gün 3,5); geç giriş yeniden hesaplanır. Saatler yerel girilir, UTC saklanır.
- **Güvenlik:** plan günü bu öğrencinin **onaylı** planından olmalı (formdaki kimliğe güvenilmez; başka öğrencinin günü "Listeden bir gün seçin." hatası verir).
- **Geçmiş:** her düzeltme `AttendanceCorrections`'a yeni satırdır (eski ve yeni değerler, neden, düzelten kullanıcı, zaman) ve öğrenciye bağlı işlem kaydına yazılır; sayfanın altında "Düzeltme geçmişi" listelenir. Silme yok.

## QR ile giriş / çıkış

**Akış (yöntem A: telefonun kendi kamerası):**
1. Personel, birimdeki ekranda **QR Ekranı**'nı (`/Staff/Qr`) açar ve birimi seçer. Sayfa o birim için imzalı bir token üretir ve **QR olarak çizer** (QRCoder, SVG). QR'ın içinde öğrenci sayfasının adresi vardır: `https://sunucu/Student/Qr?t=<token>`. Sayfa kodu süre dolmadan JavaScript ile yeniler (`qr.js`). Kod yalnızca çalışma günü (hafta içi, tatil değil) ve çalışma saatinde üretilir: başta ve sonda 30 dk pay ile 08:30–16:30 (`WorkDayRules.IsQrOpen`). Dışında çip "Kod kapalı" olur, QR yerine "QR kodu yalnızca çalışma günlerinde 08:30–16:30 arasında üretilir." yazar ve sayfa dakikada bir yeniden bakar. Kod en fazla iki pencere geçerli olduğu için saat dışında okutma da olamaz.
2. Öğrenci telefonunun kamerasıyla QR'ı okutur, bağlantı açılır. Girişi yoksa önce giriş sayfasına gider, giriş yapınca bağlantıya geri döner (`ReturnUrl`, sadece bu sitenin kendi adreslerine izin verilir).
3. `/Student/Qr?t=...` token'ı kontrol eder ve **özet kartı** gösterir: "{Birim} birimine giriş yapmak üzeresin" + "Girişi Onayla" (çıkışta "biriminden çıkış yapmak üzeresin" + "Çıkışı Onayla"). Bağlantıyı açmak kayıt oluşturmaz.
4. Düğme **POST + antiforgery** ile kaydeder. Token burada **yeniden** doğrulanır (sayfa açıkken süresi dolmuş olabilir). Sonuç kartı: "Giriş kaydedildi · 09:04 · {Birim} Birimi", varsa uyarılarla.

**Token (`Rules/QrToken.cs`):** `birimNo.pencereNo.imza`. Pencere no = UTC zamanın saniyesi ÷ `QrRefreshSeconds` (30). İmza = HMAC-SHA256(birimNo.pencereNo), gizli anahtar `appsettings.Development.json` içindeki `QrSigningKey`. Veritabanında tablo yok. Geçerli sayılan pencereler: şimdiki ve bir önceki (en fazla ~60 sn). Daha eskisi "Kod süresi doldu", bozuk/gelecekteki "Geçersiz kod".

**Okutmada sunucu kontrolleri** (`Data/QrScanEvaluator.cs`, bu sırayla): öğrenci aktif mi → token → bugün için **onaylı plan günü** → token'ın birimi plan gününün birimiyle aynı → sıra. **Yön otomatiktir:** bugün kayıt yoksa giriş; girişli ve çıkışsızsa çıkış; ikisi de doluysa "tamamlandı". Bu yüzden çift giriş ya da girişsiz çıkış oluşamaz. **Aynı kodla** (aynı pencere) hem giriş hem çıkış yapılamaz. Giriş anında: vardiyanın başlangıcı (tam gün ve öğleden önce 09:00, öğleden sonra 12:30) + `LateToleranceMinutes` sonrasıysa `IsLate`, giriş anı bir dersin saat aralığındaysa `HasLessonConflict` işaretlenir ve uyarı gösterilir (giriş engellenmez). Çıkışta vardiyanın saati (7 ya da 3,5) devam kaydına (`Attendances.Hours`) yazılır. Devam kaydı plan gününe bağlıdır ve her plan gününe en fazla bir kayıt olabilir; aynı anda iki onay gelirse ikincisi engellenir.

**Tasarımdan farklar (öğrenci sayfası):** kamera çerçevesi ve "Kodu okut (demo)" düğmesi yok (telefonun kamerası kullanılır), Giriş/Çıkış seçici yok (yön otomatik). Yerlerine kısa bir yönerge, özet kartı ve sonuç kartı var. Sarı bilgi kutusu ve "Son hareketler" aynen duruyor.

**Geliştirme ortamı:** Personel QR Ekranı'nda QR'ın altında okutma bağlantısı yazı olarak görünür (telefon olmadan denemek için). Sadece `Development` ortamında; canlıda gösterilmez.

**Telefonla deneme (ağda açma) — şimdilik yapılmadı, sırayla ve kendin çalıştırarak:**
1. PC'nin ağ adresini bul: `ipconfig` (Wi-Fi bağdaştırıcısının IPv4 adresi, örn. `192.168.1.20`).
2. Uygulamayı tüm ağ arayüzlerinde dinleyecek şekilde çalıştır (proje klasöründe): `$env:ASPNETCORE_ENVIRONMENT = "Development"; dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"`
3. Windows Güvenlik Duvarı'nda 5166 için gelen bağlantıya izin ver (yönetici PowerShell): `New-NetFirewallRule -DisplayName "Iskur Otomasyon 5166" -Direction Inbound -Protocol TCP -LocalPort 5166 -Action Allow -Profile Public`. Ağ türünü `Get-NetConnectionProfile` gösterir; iPhone hotspot'u genelde "Public" görünür, ağ "Private" ise `-Profile Private` kullan.
4. PC'de tarayıcıdan **localhost değil, ağ adresiyle** aç: `http://192.168.1.20:5166` (QR içindeki adres istekteki adrese göre yazılır). Personel (`1001`) olarak gir, "QR Ekranı"nda birimi seç.
5. Telefon aynı Wi-Fi'da olmalı. Telefon kamerasıyla QR'ı okut, öğrenci olarak giriş yap. Öğrencinin bugün o birimde **onaylı** çalışma günü olmalı (Onaylar sayfasından onaylanabilir).
6. İş bitince kuralı kaldır: `Remove-NetFirewallRule -DisplayName "Iskur Otomasyon 5166"`.

## E-posta bildirimleri

- **Gönderim** (`Data/MailSender.cs`, .NET'in kendi `SmtpClient`'ı, ek paket yok): `appsettings.json` > `Mail:SmtpHost` boşsa mail gönderilmez, `App_Data/mails/` klasörüne `.eml` dosyası olarak yazılır (çift tıklayınca posta programında açılır; klasör `.gitignore`'da). `SmtpHost` doldurulursa gerçek SMTP kullanılır; kullanıcı adı/şifre user-secrets'a (`Mail:SmtpUser`, `Mail:SmtpPassword`) yazılır. Gönderilemeyen mail asıl işlemi (onay, kayıt) bozmaz.
- **Adresler:** `Users.Email`. Seed her kullanıcıya örnek adres verir: `ogrenci101@example.com`, `personel1001@example.com` (example.com gerçek kimseye gitmez).
- **Onay sonucu** (`Data/DecisionMailer.cs`): Onaylar'da onay ya da ret kaydedildikten sonra öğrenciye mail ("Kasım 2026 çalışma planın onaylandı" / "... reddedildi. Gerekçe: ..." / "İzin talebin reddedildi"). Geri al için mail yok.
- **Çalışma günü hatırlatması** (`Data/ReminderService.cs`, `Program.cs`'te `AddHostedService` ile kayıtlı): uygulama açıkken arka planda 15 dakikada bir bakar. Saat `Mail:ReminderHour`'u (17) geçtiyse ve bugün gönderilmediyse, **yarın onaylı plan günü olan** öğrencilere vardiyanın saatiyle mail yazar; yarın tatilse göndermez. Gönderildiği gün `Settings.LastReminderDate`'e yazılır, uygulama yeniden başlasa da aynı gün tekrar gitmez. Denemek için uygulama `$env:Mail__ReminderHour = "0"` ile başlatılabilir.
- **Kurallar:** genel anahtar (Ayarlar) **ve** öğrencinin anahtarı (Profil) açık olmalı.
- **Migration:** `NotificationPreferences` (`Students.NotifyReminder`, `NotifyDecision`). Migration'daki varsayılan değer `false`; sadece migration'dan önce var olan satırları etkiler, yeni öğrenciler C# tarafında `true` başlar.

## Değişebilecek kararlar (hocayla konuşulacak)

20 Ekim kararlarının listesi ve nedenleri `docs/PLAN.md` > Kararlar'da. Uygulama sırasında önerilen seçenekle verilenler (hocaya sorulabilir):

- **Plan girme dönemi** her ayın 15–25'i (Ayarlar'dan değişir); bu dönemde onaylı plan değiştirilirse yeniden onaya düşer.
- **Ay ortasında katılan öğrenci:** hiç planı olmayan ya da planı reddedilen öğrenci bu ayın kalan günlerine plan girebilir; onaydan önceki günler devamsızlık sayılmaz.
- **Ay sınırındaki yarım haftalar:** en fazla kuralı komşu ayın günleriyle birlikte sayılır, en az kuralı aranmaz.
- **Kontenjan:** yarım gün de o gün için bir yer tutar; bekleyen ve onaylı planlar sayılır.
- **Onaylı izin ile plan günü:** izin plan gününü değiştirmez, devamsızlıktan düşer ve izin hakkından planlı gün kadar düşer (sağlık raporu haktan düşmez).
- **Düzeltmede saat (D3):** çıkış girilince QR'daki gibi vardiyanın saati yazılır (erken ayrılsa da 7 saat). Gerçek süreye göre yazılması istenirse tek satırlık değişiklik.
- **Devamsızlık sınırı (D2):** "sınırında" = sınıra eşit, "aşıldı" = sınırın üstü; ikisi de kırmızı. Uyarı eşiği ve sınır Ayarlar'da. Sistem yalnızca uyarır, ilişik kesme kararını Fakülte Yönetimi verir (Aşama E).
- **Ödeme tutarı (H1):** saat × saatlik ücret, ücret temsili (100 TL). Gerçek kural (günlük ya da saatlik ücret, izinli günün ödenip ödenmediği) İŞKUR'a göre kesinleşince yalnız `WorkReports.Payment` değişir.

## İç içe düzenler

Bir sayfa üç katman halinde sarılır, dıştan içe:

- **`_Layout.cshtml`**: Sadece HTML iskeleti (`<head>`, yazı tipi, `site.css`, `<body>`). Her sayfada ortak.
- **`_StudentLayout.cshtml`**: 390 px mobil sütun ve altta 5 sekmeli menü. Açık sayfanın sekmesini vurgular.
- **`_StaffLayout.cshtml`**: Solda koyu lacivert yan menü (Fakülte Yönetimi'nde 11 öğe; bölüm başkanı ve danışmanda 4), sağda içerik. Açık sayfanın öğesini vurgular.

Hangi sayfanın hangi düzeni kullandığını `Views/Student/_ViewStart.cshtml` ve `Views/Staff/_ViewStart.cshtml` belirler. `_Icon.cshtml` menülerdeki simgeleri çizer. Giriş sayfası menü istemediği için sadece `_Layout` kullanır.

## Tablolar

| Tablo | Tek satırlık özet |
|---|---|
| `Users` | Giriş yapan herkes: numara, hash'li şifre, ad, rol (öğrenci, Fakülte Yönetimi, bölüm başkanı, danışman); bölüm başkanı ve danışmanın bölümü. Öğrenci numarası öğrenciler arasında, sicil numarası personel arasında benzersiz; bir bölümün tek başkanı olur. |
| `Departments` | 5 bölüm (ad benzersiz). |
| `Units` | 22 çalışma birimi ve günlük kontenjanı (ad benzersiz). |
| `Terms` | Dönemler (örn. 2026–2027 Güz); aynı anda tek aktif dönem. |
| `Students` | Öğrenci profili: bölüm, öğretim türü, birim; ilk girişteki kayıt formunun alanları (T.C. benzersiz, IBAN, kayıt yılı, formun tamamlandığı an); bir `User`'a bağlı. |
| `ProgramPeriods` | Öğrencinin programa katılım dönemleri (başlangıç, bitiş, bitişin türü ve gerekçesi). Bitişi boş dönem açıktır, öğrenci aktiftir; öğrencinin en fazla bir açık dönemi olur. |
| `AdvisorAssignments` | Öğrencinin danışmanı ve danışman geçmişi (başlangıç–bitiş); bitişi boş satır güncel danışmandır. Ekranı B3'te. |
| `Lessons` | Öğrencinin haftalık dersleri (kilitli günler buradan hesaplanır). |
| `MonthlyPlans` | Öğrencinin aylık planı (yıl, ay, durum, öğrenci açıklaması, karar, ret gerekçesi); öğrenci + ay tekil. |
| `PlanDays` | Plandaki gün: gerçek tarih, vardiya (tam / öğleden önce / öğleden sonra), plan anındaki birim, dersle çakışma. |
| `UnitAssignments` | Öğrencinin birim geçmişi; bitişi boş satır güncel birim. |
| `Attendances` | Günlük QR giriş/çıkış kaydı; geç mi, ders çakışması var mı. |
| `AbsenceRequests` | İzin, mazeret ya da sağlık raporu talebi: tarih aralığı, gerekçe, isteğe bağlı açıklama, süre (planlı gün, yarım 0,5), onay durumu. |
| `StudentTasks` | Danışmanın verdiği görev: başlık, açıklama, atanma ve hedef tarihi, tamamlanma tarihi (doluysa Tamamlandı). |
| `TaskUpdates` | Göreve her değerlendirme ve durum değişikliği yeni satır (yazan, durum, not, tarih); silinmez. |
| `StudentNotes` | Danışmanın öğrenci hakkındaki tarihli notları; öğrenci görmez. |
| `AbsenceReports` | Danışmanın devamsızlık bildirimi ve yolu (bölüm başkanında → dekanlıkta → kapatıldı), ileten/kapatan, tarihleri ve notları. Bildirimler listesi bu tablodur. |
| `AttendanceCorrections` | Yetkilinin devam kaydında yaptığı düzeltmeler: eski/yeni giriş-çıkış, neden, düzelten kullanıcı. Satırlar silinmez. |
| `Holidays` | Tatil ve muafiyet günleri (seçim yapılamaz, devamsızlık yazılmaz). |
| `Settings` | Anahtar-değer ayarlar (gün sınırları, çalışma saati, yarım gün, plan girme günleri, QR süresi, tolerans, izin hakkı, devamsızlık sınırı ve uyarı eşikleri). |
| `AuditLogs` | "Kim neyi ne zaman değiştirdi" kaydı (Birimler ve Ayarlar yazar, Ayarlar listeler). Kayıt bir öğrenciye bağlanabilir (`StudentId`): öğrencinin işlem geçmişi ve kişisel verisine erişim listesi için. |

Ek olarak EF'in kendi tuttuğu `__EFMigrationsHistory` tablosu var: hangi migration'ların uygulandığını söyler.

## Demo kullanıcılar

Kurulumda tek hesap oluşur: ilk personel (`Setup:StaffLoginNo`, varsayılan `1001`). Şifresi `appsettings.{Ortam}.json` > `Setup:StaffPassword` içinde (repoya girmez). Öğrenciler personel tarafından "Yeni öğrenci" ile eklenir. `Setup:SampleStudents` açıksa kurulumda 20 örnek öğrenci de oluşur: `101`–`120` (ilk üçü `101` Elif Kaya, `102` Mert Yıldız, `103` Zeynep Aydın; hepsinin kayıt formu dolu, şifre `Setup:SamplePassword`); ayrıca bölüm başkanı `2001` Ahmet Demir ve danışman `2002` Ayşe Şahin (Bilgisayar Mühendisliği, aynı şifre; Ayşe Şahin dört öğrencinin, bölüm başkanı bir öğrencinin danışmanı). Eski 9 kişilik demo verisi ve geçmiş dönem kayıtları 19 Ekim'de kaldırıldı (kullanıcı onayıyla); yerine tek kurulum yolu var.
