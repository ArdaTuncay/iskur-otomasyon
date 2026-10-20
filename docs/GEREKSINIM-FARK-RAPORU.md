# Gereksinim Fark Raporu

Yeni gereksinim dokümanı (`docs/GEREKSINIMLER.md`) ile mevcut projenin (20 Ekim 2026, commit `e14c516`) karşılaştırması. Amaç: projeyi bu dokümana göre değiştirmeden önce neyin kalacağını, neyin değişeceğini ve hangi kararların gerektiğini görmek.

Durum etiketleri: **Var** (istendiği gibi çalışıyor) · **Kısmen** (temeli var, eksik ya da farklı) · **Yok** · **Çelişiyor** (mevcut kural istenenin tersi).

## 1. Özet

Mevcut proje **iki rollü** (Öğrenci / Personel), **haftalık gün seçimi** yapan, QR ile giriş-çıkış, izin/mazeret ve onay akışı olan bir sistem. Yeni doküman bunu **dört rollü**, **aylık planlı**, **izin hakkı, danışman ve görev takibi olan** bir fakülte otomasyonuna büyütüyor.

- **Korunacak sağlam kısımlar:** giriş ve şifre altyapısı, QR token ve okutma kuralları, tatiller, ders programı ve CSV içe aktarma, onay akışı (eşzamanlılık korumalı), e-posta, işlem kaydı, CSV dışa aktarma, kurulum betiği, testler, `site.css`.
- **Köklü değişecekler:** rol yapısı ve veri kapsamı (bölüm başkanı sadece kendi bölümü, danışman sadece kendi öğrencileri), gün seçimi → aylık plan (yarım gün, not, sınav günleri), öğrenci profili (T.C., IBAN, aktif/pasif, katılım dönemi), raporlar ve filtreler.
- **Tamamen yeni:** danışman atamaları (geçmişli), görev ve değerlendirme modülü, devamsızlık bildirimi zinciri (danışman → bölüm başkanı → dekanlık), izin hakkı hesabı ve uyarıları, ilişik kesme karar kaydı, devam kaydı düzeltme, yedekleme.
- **En büyük engel:** `CLAUDE.md`'deki "tasarım birebir aynı" ve "iki rol" kuralları. Yeni ekranların çoğunun (danışman, bölüm başkanı, görevler, aylık takvim, kayıt formu) `design/screens/` altında tasarımı yok. Önce bu karar verilmeli (bkz. Bölüm 5).

## 2. Bölüm bölüm karşılaştırma

### 2.1 Roller (Doküman §2)

| İstenen | Mevcut | Durum |
|---|---|---|
| 4 rol: Dekanlık/Fakülte Sekreterliği, Bölüm Başkanı, Danışman, Öğrenci | `UserRole`: `Student`, `Staff` | Çelişiyor |
| Bölüm başkanı yalnızca kendi bölümünü görür | Personel her şeyi görür; personelin bölümü tutulmuyor | Yok |
| Danışman yalnızca kendi öğrencilerini görür | Danışman kavramı yok | Yok |
| Dekanlık birim atar, değiştirir, mevcut atamaları görür | Personel öğrenci formundan birim değiştirir; atama geçmişi yok (`Student.UnitId` tek alan, sadece `WorkDaySelection.UnitId` o günkü birimi saklar) | Kısmen |
| Dekanlık çalışma günü, devam ve izin bilgilerini **değiştirebilir** | Sadece onay/ret/geri al; devam kaydı düzeltme ekranı yok | Kısmen |
| Kullanıcı, bölüm, danışman kayıtlarını yönetme | Öğrenci ekle/düzenle var; personel hesabı ekleme yok, bölümler seed'den sabit | Kısmen |
| Devamsızlık sınırına yaklaşan/aşan öğrenciler | Devamsızlık sayısı hesaplanıyor (`AbsenceRules`), sınır ve uyarı yok | Kısmen |
| İlişik kesme süreci ve karar kaydı | Yok | Yok |
| Bölüm başkanı danışman notlarını ve devamsızlık bildirimlerini görür, dekanlığa iletir | Yok | Yok |

### 2.2 Öğrenci kayıt ve profil (Doküman §3)

| İstenen | Mevcut | Durum |
|---|---|---|
| İlk girişte öğrencinin kendi kaydı | Personel ekler, rastgele geçici şifre verir | Çelişiyor |
| Ad soyad, öğrenci no, e-posta | `User.FullName`, `User.LoginNo`, `User.Email` | Var |
| Cep telefonu | `User.Phone` alanı var ama hiçbir formda/ekranda kullanılmıyor | Kısmen |
| T.C. kimlik no, IBAN | Yok | Yok |
| Kayıt yılı | Yok | Yok |
| Aktif/Pasif durumu | Yok (öğrenciler listesindeki "Aktif" sabit metin) | Yok |
| Programa başlangıç/bitiş, farklı dönemlerde tekrar katılım | Yok (`Terms` akademik dönem, katılım dönemi değil) | Yok |
| Birim ve danışman ilk kayıtta değil, atamadan sonra profilde görünür | `Student.UnitId` zorunlu, kayıtta seçiliyor | Çelişiyor |
| Öğrenci profilini düzenler | Sadece bildirim tercihi ve şifre değiştirebiliyor | Kısmen |
| Öğrenim türü (1./2. Öğretim) | Mevcutta var, dokümanda geçmiyor | Fazla (karar) |

### 2.3 Aylık çalışma planı (Doküman §4)

| İstenen | Mevcut | Durum |
|---|---|---|
| Her ay ayrı plan, ay/yıl ile ilişkili | Haftalık seçim, sadece gelecek hafta. Seçimler gerçek tarih olarak saklandığı için veri buna hazır; plan tablosu (ay, durum, değişiklik tarihi) yok | Kısmen |
| "Belirlenen vakitlerde" plan girişi ve düzeltme süresi | Seçim penceresi yok, gelecek hafta her zaman açık | Yok |
| Haftada en az 1, en fazla 3 gün | Var (Ayarlar'dan değişir). Aylık takvimde ayın yarım haftaları için kural netleşmeli | Var |
| Resmî tatil seçilemez | Var (`Holidays`) | Var |
| Dersli gün seçilmemeli, ama boş gün yoksa **seçip not yazabilmeli**; yetkili değerlendirir | Dersli gün **kilitli**, seçilemez ("Yoğun gün") | Çelişiyor |
| Ders programı otomatik değilse öğrenci beyanı + bilgilendirme notu | Ders programı öğrenciden CSV ile alınıyor, çakışma otomatik bulunuyor | Var (fazlası) |
| Vize/final günlerini öğrenci isteğe bağlı plan dışı bırakabilir | Sadece personelin tanımladığı "Muafiyet" günü var; öğrenci seçeneği ve sınav dönemi yok | Kısmen |
| Yarım gün: Öğleden önce / Öğleden sonra | Yok. Sabit 09:00–16:00, günde 7 saat, günde tek devam kaydı | Yok |
| Önceki ayların planları korunur | Seçimler silinmez ama öğrenci bekleyen seçimini kaldırınca satır siliniyor; reddedilen gün yeniden seçilince aynı satır Pending'e dönüyor (geçmiş kaybolur) | Kısmen |
| Takvim görünümü, Yeşil/Kırmızı/Sarı/Gri + metin/simge | Haftalık kartlar ve durum çipleri (metinli). Aylık takvim yok, renk anlamları farklı | Kısmen |
| Planın onay durumu ve değiştirildiği tarih | Gün bazında `Status`, `CreatedAt`, `DecidedAt`; plan bazında onay ve değişiklik geçmişi yok | Kısmen |
| Birim günlük kontenjanı | Mevcutta var, dokümanda geçmiyor | Fazla (karar) |

### 2.4 İzin ve devamsızlık (Doküman §5)

| İstenen | Mevcut | Durum |
|---|---|---|
| Başlangıç–bitiş, başvuru tarihi, belge, onay durumu, onaylayan, onay tarihi | `AbsenceRequest`: hepsi var | Var |
| İzin türü | İki tür: İzin / Mazeret. Sağlık raporu gibi türler yok | Kısmen |
| İzin gerekçesi + ayrıca açıklama | Tek `Description` alanı | Kısmen |
| Süresinin gün veya saat karşılığı | Hesaplanmıyor, gösterilmiyor | Yok |
| Bekliyor / Onaylandı / Reddedildi | Var | Var |
| Toplam izin hakkı (parametre, varsayılan 10 gün) | Yok | Yok |
| Kullanılan, bekleyen, kalan izin | Yok | Yok |
| Formda kalan günü gösterme | Yok | Yok |
| Devamsızlık günleri | Hesaplanıyor, Öğrenciler detayında ve raporda sayı olarak | Var |
| Sağlık raporu / özel durumlar | Yok | Yok |
| Sınıra yaklaşan/aşan için uyarı, dekanlık ekranında belirgin | Yok | Yok |
| Sistem karar vermez, sadece uyarır | Mevcut sistem zaten otomatik karar vermiyor | Var |

### 2.5 Dinamik karekod (Doküman §6)

| İstenen | Mevcut | Durum |
|---|---|---|
| 30 saniyede yenilenen, süresi dolunca geçersiz QR | HMAC imzalı token, 15/30/60 sn; kurulum varsayılanı **60 sn** | Kısmen (varsayılan farklı) |
| QR yalnızca belirlenen çalışma günü ve saat aralığında | QR Ekranı her zaman açık, saat aralığı kontrolü yok (sadece geç giriş işaretleniyor) | Kısmen |
| Öğrenci kendi hesabıyla okutur; öğrenci, tarih, saat, plan, geçerlilik kontrolü | `QrScanEvaluator` (token, onaylı gün, birim, sıra) | Var |
| Aynı aralıkta çift kayıt engeli | (öğrenci, gün) unique index. Yarım gün gelirse aralık "gün" değil "vardiya" olmalı | Var (değişecek) |
| Hatalı kaydı yetkili düzeltir, neden ve kullanıcı kaydedilir | Yok | Yok |
| Devam kaydı izin ve planla ilişkili, plan ile gerçekleşen karşılaştırılır | Devamsızlık hesabı plan + izin + tatile bakıyor; karşılaştırma raporu yok | Kısmen |
| Yetkili günlük, aylık, yıllık devam görür | Günlük (Genel Bakış), bu ay / dönem (Raporlar). Geçmiş ay ve yıllık seçimi yok | Kısmen |
| Öğrenci kendi devam kayıtlarını profilde görür | Ana Sayfa'da son 3 hareket; tam liste yok | Kısmen |

### 2.6 Raporlama (Doküman §7)

| İstenen rapor | Mevcut | Durum |
|---|---|---|
| Öğrenci bazında aylık | Puantaj tablosunda satır (gün, saat, geç, devamsızlık), sadece bu ay | Kısmen |
| Bölüm bazında aylık | Yok | Yok |
| Fakülte geneli aylık | Puantaj tüm fakülte, sadece bu ay ya da arşivdeki dönem | Kısmen |
| Öğrenci bazında yıllık | Yok | Yok |
| Planlanan ve gerçekleşen karşılaştırması | Planlanan sütunu yok | Yok |
| Toplam çalışma saati | Var | Var |
| İzin ve devamsızlık | Devamsızlık sayısı var, izin yok | Kısmen |
| Danışman bazında öğrenci ve görev | Yok | Yok |
| Aktif ve pasif öğrenciler listesi | Yok | Yok |
| İzin hakkı sınırına yaklaşanlar | Yok | Yok |
| İlişik kesme değerlendirmesi gerekenler | Yok | Yok |
| Filtre: ay, yıl, bölüm, danışman, öğrenci, program durumu | Sadece "bu ay" ya da bir dönem | Kısmen |
| Ay sonu döküm: T.C., ad soyad, IBAN, bölüm, birim, ay/yıl, planlanan gün, gerçekleşen gün, toplam saat, izinli gün | CSV sütunları: Öğrenci; Çalışılan gün; Toplam saat; Geç giriş; Devamsızlık | Kısmen |
| Tek öğrenci / bölüm / fakülte toplu | Sadece fakülte | Kısmen |
| Excel veya CSV | CSV (Excel açar), PDF için yazdır | Var |

### 2.7 Görev ve danışman değerlendirme (Doküman §8)

Modülün tamamı **yok**: görev atama, açıklama, atanma ve hedef tarih, danışman notu, Tamamlandı/Tamamlanmadı, durum güncelleme, geçmişin korunması, bölüm başkanının görmesi, danışmanın devamsızlık bildirimi.

### 2.8 Veritabanı (Doküman §9)

| İstenen veri grubu | Mevcut tablo | Durum |
|---|---|---|
| Kullanıcılar ve yetkiler | `Users` (2 rol) | Kısmen |
| Öğrenci profilleri | `Students` (T.C., IBAN, kayıt yılı, durum yok) | Kısmen |
| Bölümler | `Departments` (bölüm başkanı bağlantısı yok) | Kısmen |
| Danışman atamaları | Yok | Yok |
| İŞKUR programı ve katılım dönemleri | `Terms` akademik dönem; katılım dönemi yok | Yok |
| Aylık çalışma planları | Yok (seçimler tek tek) | Yok |
| Çalışma günü ve saatleri | `WorkDaySelections` (tam gün) | Kısmen |
| Karekod devam kayıtları | `Attendances` (düzeltme alanı yok) | Kısmen |
| İzin talepleri ve izin hareketleri | `AbsenceRequests`; hak/hareket yok | Kısmen |
| Görevler ve değerlendirmeler | Yok | Yok |
| İşlem ve değişiklik geçmişi | `AuditLogs` (birim, ayar, onay, şifre işlemleri yazılıyor) | Kısmen |

| İlke | Durum | Not |
|---|---|---|
| 1. Her kayda benzersiz kimlik | Var | Her tabloda `Id` |
| 2. Farklı yıl/ay kayıtları ayırt edilir | Var | Gerçek tarih saklanıyor |
| 3. Danışman değişince geçmiş korunur | Yok | Atama tablosu gerekiyor |
| 4. Önceki ay verisi üzerine yazılmaz | Kısmen | Reddedilen gün yeniden seçilince satır üzerine yazılıyor |
| 5. İzin, onay ve düzeltme geçmişi | Kısmen | Karar tek alan; "Geri al" önceki kararı alanlardan siliyor (sadece işlem kaydında kalıyor) |
| 6. Ayrılan öğrencinin kaydı silinmez, durumu güncellenir | Kısmen | Silme zaten yok ve FK'ler `Restrict`; pasif durumu yok |
| 7. Mükerrer kayıt engeli | Kısmen | `LoginNo` benzersiz; T.C. yok |
| 8. Yedekleme ve kurtarma | Yok | Betik ve belge yok |

### 2.9 Sorgulama ve filtreleme (Doküman §10)

Öğrenciler sayfasında olanlar: ad/numara arama, birim, bölüm, öğrenim türü. **Eksik filtreler:** yıl, ay, danışman, program başlangıç/bitiş, aktif/pasif, çalışma günü, çalışma saati, devam durumu, izin durumu, görev tamamlama, izin hakkı ve devamsızlık sınırı. Filtreler şu an rapor ve dışa aktarmayla bağlı değil (doküman bunu açıkça istiyor).

### 2.10 Güvenlik ve kişisel veri (Doküman §11)

| İstenen | Mevcut | Durum |
|---|---|---|
| Rol tabanlı erişim | `[Authorize(Roles)]`, 2 rol | Kısmen |
| Görev kadar veri (bölüm/danışman kapsamı) | Yok; her sorguya kapsam filtresi gerekecek | Yok |
| Öğrenci başkasını göremez | Öğrenci kimliği cookie'den, formdan değil | Var |
| Parolalar hash'li | `PasswordHasher` | Var |
| Kişisel veri görüntüleme / değiştirme / dışa aktarma kaydı | `AuditLogs` var ama bu olaylar yazılmıyor | Kısmen |
| Yetkisiz erişim önlemi | Antiforgery, deneme sınırı, `nosniff`; HTTPS bilerek yok | Kısmen |
| Yedekleme ve geri yükleme | Yok | Yok |
| Gerçek veriyle test tedbirleri | Seed sadece örnek veri, şifreler repoda değil | Var |

### 2.11 Beklenen çıktılar (Doküman §12)

| Çıktı | Mevcut | Durum |
|---|---|---|
| 1. Gereksinim analizi dokümanı | `design/README.md` ve ilk sürümün durum raporu (eski kapsam; rapor 20 Ekim temizliğinde kaldırıldı) | Kısmen |
| 2. Veritabanı şeması (PK/FK) | `PROJE-REHBERI.md` tablo listesi; şema diyagramı yok | Kısmen |
| 3. Dört rolün arayüzü | Öğrenci + Personel | Kısmen |
| 4. Aylık plan modülü | Haftalık | Kısmen |
| 5. İzin hakkı ve QR devam | QR var, izin hakkı yok | Kısmen |
| 6. Görev ve değerlendirme | Yok | Yok |
| 7. Aylık/yıllık raporlama ve dışa aktarma | Bu ay / dönem, CSV | Kısmen |
| 8. Rol bazlı yetkilendirme | 2 rol | Kısmen |
| 9. Test senaryoları | 55 birim testi (kurallar). Yetkisiz erişim, izin hesabı, rapor doğruluğu testleri yok | Kısmen |
| 10. Kullanım ve teknik dokümantasyon | Teknik: `PROJE-REHBERI.md`. Kullanım kılavuzu yok | Kısmen |

## 3. Mevcut kurallarla çelişen noktalar

Bunlar `CLAUDE.md` ya da daha önce verdiğin kararlardır; değişmeden önce onayın gerekiyor.

| Mevcut kural / karar | Yeni doküman |
|---|---|
| Tasarım birebir; tasarımda olmayan eklenmez | Yeni ekranların çoğunun tasarımı yok |
| İki rol: `Student`, `Staff` | Dört rol |
| Gün seçimi haftalık, gelecek hafta | Aylık plan, belirli dönemde açık |
| Dersi çakışan gün kilitli | Seçilebilir, sarı + not, yetkili değerlendirir |
| Çalışma saati sabit 09:00–16:00, günde 7 saat | Yarım gün (öğleden önce / sonra) |
| QR varsayılanı 60 sn (telefonla rahat okutmak için) | 30 sn |
| Öğrenciyi personel ekler, geçici şifre | Öğrenci ilk girişte kendisi kaydolur |
| Birim kayıtta zorunlu | Birim ve danışman sonradan atanır |
| Onaylı izin gün seçimini etkilemez | Devam, izin ve plan ilişkilendirilmeli |
| Kontenjan, öğrenim türü | Dokümanda yok (kalabilir, çelişmiyor) |

## 4. Önerilen veri modeli değişiklikleri (taslak)

**Not:** bu ilk taslaktır, kesin hâli `docs/VERITABANI.md`'de. Oradaki farklar: rol adı `Staff` olarak kaldı; aktif/pasif durumu ve ilişik kesme kararı `ProgramPeriods`'a, sınav dönemi `Terms`'e girdi; devam kaydı doğrudan plan gününe bağlandı; ayrı bildirim ve ilişik kesme tabloları yok.

Her biri yeni migration ile. Mevcut veri sadece örnek olduğu için `kurulum.ps1` ile sıfırdan kurulabilir.

- **Users:** `Role` dört değer: `Student`, `Faculty` (Dekanlık/Fakülte Sekreterliği), `DepartmentHead`, `Advisor`. Personel için `DepartmentId` (bölüm başkanı ve danışmanın bölümü).
- **Students:** + `NationalId` (benzersiz), `Iban`, `EnrollmentYear`, `IsActive`. `UnitId` atama tablosuna taşınır.
- **ProgramPeriods** (yeni): öğrenci, başlangıç, bitiş, durum, ayrılma nedeni. Tekrar katılım yeni satır.
- **UnitAssignments**, **AdvisorAssignments** (yeni): öğrenci, birim/danışman, başlangıç, bitiş, atayan. Geçmiş silinmez, geçerli atama = bitişi boş olan.
- **MonthlyPlans** (yeni): öğrenci, yıl, ay, durum (Taslak/Bekliyor/Onaylandı/Reddedildi), gönderme, değişiklik, karar tarihi, karar veren.
- **PlanDays** (`WorkDaySelections` yerine): plan, tarih, vardiya (`Full`/`Morning`/`Afternoon`), ders çakışması, öğrenci notu.
- **Attendances:** + vardiya; unique (öğrenci, tarih, vardiya). Düzeltmeler **AttendanceCorrections** (eski/yeni değer, neden, düzelten, tarih).
- **AbsenceRequests:** tür listesi genişler (izin, mazeret, sağlık raporu…), `Reason` + `Description` ayrılır, gün/saat karşılığı hesaplanır. İzin hakkı Ayarlar'da parametre (`LeaveAllowanceDays`, uyarı eşiği). Kullanılan/kalan, devamsızlık gibi **sorguyla hesaplanır** (tablo gerekmez, mevcut kararla uyumlu).
- **StudentTasks**, **TaskEvaluations** (yeni): görev (atayan danışman, açıklama, atanma, hedef tarih, durum) ve tarihli not/durum değişiklikleri.
- **AttendanceReports** (yeni): danışmanın devamsızlık bildirimi, bölüm başkanının dekanlığa iletmesi (durum + tarih + kullanıcı).
- **DismissalDecisions** (yeni): ilişik kesme karar kaydı (öğrenci, tarih, gerekçe, karar veren, belge).
- **AuditLogs:** kişisel veri görüntüleme, değiştirme ve dışa aktarma olayları da yazılır.

## 5. Karar gerektiren sorular

Öncelik sırasıyla. İlk dördü olmadan kodlamaya başlanamaz.

1. **Tasarım:** yeni ekranlar için `design/screens/` altına tasarım gelecek mi, yoksa mevcut tasarım dilinde (aynı renkler, bileşenler, düzenler) ben mi üreteyim? `CLAUDE.md`'deki "tasarım birebir" kuralı buna göre güncellenmeli.
2. **Roller:** Dekanlık ve Fakülte Sekreterliği tek rol mü? Bir kişi hem bölüm başkanı hem danışman olabilir mi (gerçekte olası)?
3. **Kayıt akışı:** öğrenci nasıl ilk girişe ulaşacak? Öneri: dekanlık onaylı öğrencinin numarasını ekler (mevcut "Yeni öğrenci" + geçici şifre), öğrenci ilk girişte kayıt formunu (T.C., IBAN, telefon, kayıt yılı) tamamlamadan başka sayfaya geçemez.
4. **Plan onayı:** onay ay bazında mı (bütün plan tek seferde), gün bazında mı (bugünkü gibi)? Planı girme ve düzeltme dönemi ne zaman (örn. önceki ayın 20–25'i, Ayarlar'dan)?
5. **Yarım gün:** saatler ve saat karşılığı (örn. 09:00–12:30 / 12:30–16:00, 3,5 saat)? Haftalık 1–3 gün sayımında yarım gün 0,5 mi?
6. **Dersli gün:** kilit kalkıp "sarı + not zorunlu" mu olacak? Ders programı yükleme kalsın mı (sarı günü otomatik bulur)?
7. **İzin hakkı:** 10 gün takvim günü mü, planlı çalışma günü mü? Yarım gün izin 0,5 mi? Sağlık raporu haktan düşer mi? "Sınıra yaklaşıyor" eşiği (örn. kalan ≤ 2 gün)?
8. **Devamsızlık sınırı ve ilişik kesme:** sınır kaç gün (parametre)? İlişik kesme sadece karar kaydı + öğrenciyi pasife almak mı?
9. **Kontenjan ve öğrenim türü** kalsın mı?
10. **Excel:** CSV yeterli mi, yoksa gerçek `.xlsx` için NuGet paketi (örn. ClosedXML) eklensin mi?
11. **QR süresi:** varsayılan 30 sn'ye dönsün mü? QR Ekranı sadece çalışma saatlerinde mi açılsın?
12. **T.C. ve IBAN:** kim görür (öneri: öğrencinin kendisi + dekanlık; bölüm başkanı ve danışman görmez), listelerde maskeli mi, veritabanında şifreli mi?
13. **Bildirimler:** danışman → bölüm başkanı → dekanlık bildirimi sistem içi liste mi, e-posta mı, ikisi mi?
14. **Takvim:** sunum veya teslim tarihi ne? Mevcut sürüm bir git etiketiyle (`v1-haftalik`) saklansın mı?

## 6. Önerilen aşama planı

Her aşama çalışır durumda biter, ayrı commit'lerle ilerler. Doküman da "önce gereksinim analizi ve veritabanı tasarımı" diyor.

| Aşama | Kapsam |
|---|---|
| A · Analiz | Bölüm 5'teki kararlar, `CLAUDE.md` ve `docs/PLAN.md` güncellemesi, gereksinim analizi, veritabanı şeması (PK/FK diyagramı). Gerekirse yeni ekran tasarımları |
| B · Roller ve profil | Dört rol, bölüm/danışman veri kapsamı (tek küçük sınıf), personel kullanıcı yönetimi, öğrenci profil alanları, ilk giriş kayıt formu, aktif/pasif ve katılım dönemi, birim ve danışman atama geçmişi |
| C · Aylık plan | Aylık takvim (renk + metin), yarım gün, dersli gün notu, sınav günü dışarıda bırakma, plan dönemi, plan onayı ve değişiklik geçmişi. QR ve devam hesabının vardiyaya uyarlanması |
| D · İzin hakkı ve devam | İzin türleri, izin hakkı parametresi, kullanılan/bekleyen/kalan, formda kalan gün, uyarılar, devam düzeltme (neden + kullanıcı), öğrencinin devam listesi |
| E · Danışman ve görev | Görev atama ve değerlendirme geçmişi, devamsızlık bildirimi zinciri, ilişik kesme karar kaydı |
| F · Rapor ve filtre | 11 rapor, yıl/ay/bölüm/danışman/öğrenci/durum filtreleri, ay sonu döküm (T.C., IBAN…), filtreyle aynı dışa aktarma, yıllık görünüm |
| G · Güvenlik ve teslim | Kişisel veri işlem kaydı, T.C./IBAN maskeleme, yedekleme ve geri yükleme betiği, yetkisiz erişim / izin hesabı / rapor doğruluğu testleri, kullanım kılavuzu |
