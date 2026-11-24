# Plan

Yeni gereksinimlere (`docs/GEREKSINIMLER.md`) göre yeniden planlandı (20 Ekim 2026). İlk sürümün aşamaları (0–6: iki rol, haftalık gün seçimi) bitti; kodu `v1-haftalik` git etiketinde, anlatımı `PROJE-REHBERI.md`'de.

Sistem küçük adımlarla ilerler. Bir aşamaya başlamadan önce kısa plan yazılır ve onaylanır. Her aşama derlenir, testleri geçer ve çalışır durumda commit'lenir. Her aşamada ayrıca: onaylı şemaya göre migration, `SetupSeeder` / `SampleStudentsSeeder` ve `kurulum.ps1`'in yeni yapıya uyarlanması, testlerin güncellenmesi, `PROJE-REHBERI.md`.

## Aşamalar

**A · Analiz** (bitti)
1. Karar soruları: bitti (aşağıda Kararlar).
2. `CLAUDE.md` ve bu dosyanın yeni kapsama göre güncellenmesi: bitti.
3. Veritabanı şeması: `docs/VERITABANI.md` (21 tablo, ilişki diyagramı, aşamalara göre migration'lar): bitti, onaylandı.

**B · Roller ve profil** (bitti)
1. B1 · Şema: yeni alanlar, `ProgramPeriods`, `AdvisorAssignments`, migration `RolesAndProfile`: bitti.
2. B2 · Personel rolleri: Fakülte Yönetimi'ne Kullanıcılar sayfası (bölüm başkanı ve danışman hesabı), girişte üç personel rolü, role göre yan menü, veri kapsamı sınıfı (`StudentScope`) ile süzülmüş Öğrenciler listesi (bölüm başkanı kendi bölümü, danışman kendi öğrencileri): bitti.
3. B3 · Danışman atama: bölüm başkanı danışman atar ve değiştirir, geçmiş görünür: bitti. Kurulumda örnek bölüm başkanı ve danışman da açılır.
4. B4 · Öğrenci ekleme ve birim: yeni öğrenci birimsiz eklenir (numara, ad, e-posta, bölüm, öğrenim türü, geçici şifre), birim ayrıca atanır. `Students.UnitId` boş bırakılabilir olur (ayrı küçük migration; 12 dosyayı etkiliyor). Birim geçmişi C'de tutulmaya başlar, çünkü birimi kullanan kodun çoğu orada yeniden yazılıyor: bitti.
5. B5 · İlk giriş kayıt formu ve profil: T.C., IBAN, telefon, kayıt yılı (doğrulamalı); profil düzenleme: bitti.
6. B6 · Aktif/pasif ve kişisel veri: katılım dönemini bitirme ve yeniden başlatma, T.C./IBAN maskeleme, görüntüleme ve dışa aktarma kaydı. Bu adımda işlem kaydı yazan, dört controller'da tekrarlanan `Log` metotları da tek yerde toplanır: bitti.

**C · Aylık plan** (bitti)
Gün Seçimi yerine aylık takvim (yeşil/kırmızı/sarı/gri + metin), tam ve yarım gün, dersli günde zorunlu not, sınav dönemi (dönemin vize/final tarihleri), birim geçmişi, plan girme/düzeltme tarihleri, plan bazında gönder–onayla–reddet (gerekçeli), değişiklik geçmişi, kontenjan. QR ve devam hesabının yarım güne uyarlanması; QR varsayılanı 30 sn ve yalnızca çalışma günü ve saatinde. Ana Sayfa, Onaylar ve Genel Bakış'ın yeni plana bağlanması.

1. C1 · Şema: `MonthlyPlans`, `PlanDays`, `UnitAssignments`, dönem vize/final tarihleri, devam kaydının plan gününe bağlanması; plan kuralları (`PlanRules`) ve yeni ayarlar (yarım gün ayrımı, plan girme günleri): bitti.
2. C2 · Geçiş: aylık takvim ekranı, plan onayı (ret gerekçeli), QR vardiyaya göre, Ana Sayfa / Genel Bakış / raporlar / hatırlatmalar plan günlerinden; `WorkDaySelections` kalktı (migration `PlanSwitch`): bitti.
3. C3 · Ayarlar: yarım gün ayrımı, plan girme günleri ve sınav tarihleri Ayarlar'da; QR yalnızca çalışma günü ve saatinde üretilir: bitti.

**D · İzin hakkı ve devam** (bitti)
İzin türleri (izin, mazeret, sağlık raporu), gerekçe + açıklama, süre karşılığı. İzin hakkı ve uyarı eşiği (Ayarlar), formda kullanılan/bekleyen/kalan gün. Devamsızlık sınırı ve uyarılar (Fakülte Yönetimi ekranlarında belirgin). Devam kaydı düzeltme (neden + kullanıcı). Öğrencinin kendi devam listesi.

Kararlar (20 Ekim): izin hakkı ve devamsızlık sınırı katılım dönemi başına (10 gün, 2 gün kala uyarı; 5 gün, 4. günde uyarı); sağlık raporunda belge zorunlu değil.

1. D1 · İzin türleri ve hakkı: sağlık raporu türü, gerekçe + isteğe bağlı açıklama, süre (planlı gün), izin hakkı özeti formda, Onaylar'da hak uyarısı, Ayarlar'da hak ve sınırlar (migration `LeaveAllowance`, `AttendanceCorrections` tablosu dahil): bitti.
2. D2 · Devamsızlık sınırı ve uyarılar: yarım gün 0,5 sayılır, katılım dönemi başına; Genel Bakış ve Öğrenciler'de belirgin uyarı: bitti.
3. D3 · Devam kaydı düzeltme: Fakülte Yönetimi, neden + kullanıcı, geçmiş saklanır: bitti.
4. D4 · Öğrencinin kendi devam listesi: bitti.

**E · Danışman ve görev** (bitti)
Görevler (açıklama, atanma, hedef tarih, Tamamlandı/Tamamlanmadı), tarihli değerlendirme notları, devamsızlık bildirimi zinciri (danışman → bölüm başkanı → dekanlık), ilişik kesme karar kaydı, bölüm başkanının görev ve notları görmesi.

Kararlar (20 Ekim): öğrenci görev durumunu görür, notları görmez; Fakülte Yönetimi görev ve notları salt okunur görür.

1. E1 · Görevler ve notlar: şema (migration `AdvisorTasks`), danışman görev atar, değerlendirir, not ekler; bölüm başkanı ve Fakülte Yönetimi okur: bitti.
2. E2 · Öğrencinin Görevlerim sayfası: bitti.
3. E3 · Devamsızlık bildirimi: danışman → bölüm başkanı → dekanlık, sistem içi liste ve e-posta: bitti.
4. E4 · İlişik kesme karar kaydı (Fakülte Yönetimi, gerekçe zorunlu): bitti.

**F · Raporlar ve filtreler** (bitti: `/Staff/Reports/Lists`, 11 rapor + ay sonu dökümü, filtreler ekranda ve CSV'de aynı)
Dokümandaki 11 rapor (§7), yıl/ay/bölüm/danışman/öğrenci/durum filtreleri ekranda ve CSV'de, ay sonu dökümü, geçmiş ay ve yıllar, yıllık görünüm.

**G · Güvenlik ve teslim** (bitti)

1. G1 · Kişisel veri erişim kaydı kontrolü, yedekleme ve geri yükleme betikleri (`yedekle.ps1`, `geri-yukle.ps1`): bitti.
2. G2 · Testler: hatalı veri, yetkisiz erişim, gün sınırları, izin hesabı, QR geçerliliği, rapor doğruluğu: bitti (150 test).
3. G3 · Belgeler: gereksinim analizi (`docs/GEREKSINIM-ANALIZI.md`), veritabanı şemasının son hâli (`docs/VERITABANI.md`), kullanım kılavuzu (`docs/KULLANIM-KILAVUZU.md`); gereksinim karşılaştırmasında bulunan iki eksik kapatıldı (bölüm başkanı ve danışman devam kayıtlarını okur, öğrenci planlanan/gerçekleşen saatini görür): bitti.

**H · Sunum sonrası istekler** (23 Ekim 2026)

1. H1 · Ödeme listesi: Filtreli raporlar'da, yalnız Fakülte Yönetimi; ad soyad, T.C., IBAN, çalışma saati, ödenecek tutar (saat × Ayarlar'daki saatlik ücret). Ekranda maskeli, CSV'de tam, indirme işlem kaydına yazılır. Ay sonu dökümü olduğu gibi kalır: bitti.
2. H2 · Aylık planlar sayfası (`/Staff/Plans`, yan menüde): seçilen ayda bütün öğrencilerin planı, öğrenci başına bir satır (durum, gün, saat, günler çip olarak); plan girmeyen aktif öğrenci "Plan yok". Üç personel rolünde kendi kapsamıyla, salt okunur: bitti.
3. H3 · Vize hazırlığı: Öğrenciler'e danışman filtresi (vize metni "bölüm ve danışman gibi kriterlere göre öğrenci filtreleme" istiyor): bitti.
4. H4 · Örnek veri 20 öğrenci (kullanıcı isteği): 101–120, hepsinin kayıt formu dolu, şifreleri aynı; geçen ay ve bu ay onaylı planlar, bekleyen/reddedilen plan, plan girmeyen, devamsız ve geç gelen öğrenci (`SampleRoster`, `SampleWorkPlans`): bitti.
5. H5 · Vize teslim klasörü `vizesunum/`: gereksinim analizi ve sistem tasarımı (iş akışları), veritabanı tasarımı (ER, şema betiği, örnek sorgular), durum raporu, final planı, sunum senaryosu, ekran görüntüleri, sunumda dikkat notları: bitti.
6. H6 · Gereksinim karşılaştırması (24 Ekim): belgeler ve kod hocanın iki belgesiyle (`GEREKSINIMLER.md`, `VIZE-ESASLARI.md`) karşılaştırıldı. Eklenenler: profilde danışman (§3), Bölümler sayfası (§2.1), öğrencinin izin talepleri sayfası (§2.1–2.3). Belgeler sadeleşti: eski fark raporu kaldırıldı, veritabanı belgesindeki değişiklik etiketleri çıktı, sunum notları `docs/`'a taşındı: bitti.
7. H7 · Vize öncesi son kontrol (31 Ekim): kalan dört gereksinim farkı kapatıldı. Öğrenci geçmiş ayların planını (Çalışma Planı > Geçmiş) ve devam kayıtlarını ay seçerek görür (§2.4; ay seçici personelin Devam kayıtları sayfasında da, §6.5). Taleplerim'de bütün talepler, başvuru tarihi, kararı veren ve karar tarihi (§5). Filtreli raporlar'a §10 filtreleri: çalışma günü ve saati, devam durumu, izin durumu, izin hakkı ve devamsızlık sınırı, programa başlangıç/ayrılış. Fakülte Yönetimi Aylık planlar'dan planın ileri günlerini değiştirir (§2.1). Ayrıca eski yorumlar düzeltildi, 150 satırı aşan test dosyası bölündü, kullanılmayan dosyalar kaldırıldı. 179 test: bitti.
8. H8 · Plan listesi ve ret düzeltmesi (31 Ekim, kullanıcı isteği):
   - Gün seçiminde dokunarak seçme ve vardiya çubuğu denendi; kullanıcı beğenmediği için açılır listelere geri dönüldü.
   - Aylık planlar'da günler yerine yalnız "Çalışma tablosunu göster" düğmesi var; düğme salt okunur takvim sayfasını açar.
   - Reddedilen plan plan girme günlerinin dışında da düzeltilip yeniden gönderilir.
   - 183 test: bitti.
9. H9 · Prova sırasında istekler (4 Kasım, kullanıcı isteği):
   - Onaylar'da plan satırında "Çalışma tablosunu göster" düğmesi (Aylık planlar'daki sayfa, "Onaylara dön" ile).
   - Ödeme listesine telefon sütunu; ücret saatlikten günlüğe: tam gün (7 saat) 1375 TL, tutar saate göre orantılı (Ayarlar > Günlük ücret).
   - 183 test: bitti.

## Kararlar

20 Ekim 2026'da verildi. Kuralların çalışan hâli `CLAUDE.md` > İş kuralları'nda; burada karar ve nedeni durur.

| Konu | Karar | Neden |
|---|---|---|
| Yeni ekranların tasarımı | Mevcut tasarım dilinde üretilir; her yeni ekranın yerleşimi kodlamadan önce onaylanır | Yeni ekranların tasarım dosyası yok; görünüm bütünlüğü korunur |
| Roller | Kişi başına tek rol: `Student`, `Staff` (Fakülte Yönetimi), `DepartmentHead`, `Advisor`. Bölüm başkanı danışman olarak da atanabilir | Dokümanda Dekanlık ve Fakülte Sekreterliği'nin yetkileri aynı; tek rol alanı en az kod |
| İlk kayıt | Fakülte Yönetimi numara, ad, e-postayla ekler (geçici şifre); öğrenci ilk girişte T.C., IBAN, telefon ve kayıt yılını tamamlar | Programdan onay alan öğrencilerin listesi dekanlıkta; dışarıdan kayıt olmaz |
| Plan onayı | Ay bazında tek onay, gerekçeli ret, düzeltip yeniden gönderme; plan tarihleri Ayarlar'da | Doküman planın onay durumunu istiyor; gün gün onay çok satır demek |
| Yarım gün (23 Kasım'da kalktı) | ~~0,5 gün ve 3,5 saat (09:00–12:30 / 12:30–16:00); haftalık sınırda 0,5 sayılır~~ Aşağıda: yalnız tam gün | Haftalık sınır iş yükünü ölçer |
| İzin hakkı | İzin aralığındaki planlı çalışma günleri düşer; tatil ve plansız gün düşmez; sağlık raporu düşmez, ayrı gösterilir; hak (10) ve uyarı eşiği Ayarlar'da (19 Kasım: izin artık tek tür ve tek gün, aşağıda) | Öğrenci yalnızca çalışacağı günler için izin kullanmış olur |
| T.C. ve IBAN | Tam hâli öğrenci ve Fakülte Yönetimi görür; listelerde maskeli; erişim kaydı; veritabanında düz metin | Doküman erişim kontrolü ve kayıt istiyor; şifreleme anahtar yönetimi ve tekrar kontrolü sorunu getirir |
| Dersli gün | Kilit kalkar: sarı görünür, not zorunlu | Doküman (§4.1, madde 5) boş günü olmayan öğrenciye not yazarak seçme hakkı veriyor |
| Sınav dönemi | Ayarlar'da tanımlanır; o haftalarda en az gün kuralı aranmaz | Doküman §4.1, madde 6 |
| QR | Varsayılan 30 sn (15/30/60 kalır); kod yalnızca çalışma günü ve saatinde üretilir | Doküman §6 |
| Dışa aktarma | CSV, yeni paket yok | Doküman "Excel veya CSV" diyor; CSV Excel'de açılır |
| Kontenjan, öğrenim türü | Kalır | Dokümanla çelişmez, mevcut tasarımda var |
| Bildirimler | Sistem içi liste + mevcut e-posta | Doküman bildirim ekranı istiyor; e-posta altyapısı hazır |
| Devamsızlık sınırı | Ayarlar'da parametre; varsayılan katılım dönemi başına 5 gün, 4. günde uyarı (Aşama D'de verildi) | Doküman sınırları mevzuata göre yetkili birimin kesinleştireceğini söylüyor |
| Ödeme listesi (23 Ekim; 4 Kasım'da telefon eklendi, 5 Kasım'da T.C. çıkarıldı) | Ayrı rapor, beş sütun (ad soyad, telefon, IBAN, çalışma saati, ödenecek tutar); ay sonu dökümü değişmez | Gereksinim §2.1 dökümde en az on alan istiyor; ödeme için bu sütunlar istendi |
| Ödenecek tutar (23 Ekim; 4 Kasım'da değişti) | Ücret günlük: 1375 TL, Ayarlar'da; tutar = gerçekleşen gün × günlük ücret (23 Kasım'a kadar saat ÷ 7 × ücret idi, yarım gün 687,50 TL) | Kullanıcı tam günün 1375 TL olduğunu bildirdi; ücret Ayarlar'da durunca değişiklik kod gerektirmez |
| Bölümler (24 Ekim) | Fakülte Yönetimi ekler ve adını düzeltir; silme yok | Gereksinim §2.1 bölüm kayıtlarını yönetmeyi istiyor; öğrenci ve personel bölüme bağlı olduğu için silme geçmişi bozar |
| İzin talepleri sayfası (24 Ekim) | Öğrenci başına, üç personel rolünde kendi kapsamıyla, salt okunur; belgeyi yalnız Fakülte Yönetimi açar | Gereksinim §2.2 ve §2.3 bölüm başkanı ve danışmanın izin taleplerini görmesini istiyor; karar yine Onaylar'da |
| Takvimde gri (24 Ekim) | Dönem dışı ve geçmiş gün | Gereksinimde gri "henüz belirlenmemiş gün"; uygun ama seçilmemiş gün gereksinimde zaten yeşil |
| Aylık planlar listesi (23 Ekim) | Ayrı sayfa, üç personel rolünde kendi kapsamıyla; salt okunur | Onaylar yalnız bekleyen ve bugün karar verilen planları gösteriyor; gereksinim §2.2 ve §2.3 bölüm başkanı ve danışmanın da çalışma günlerini görmesini istiyor |
| Personelin plan değiştirmesi (31 Ekim) | Yalnız Fakülte Yönetimi; bekleyen ya da onaylı planın yarından sonraki günleri; öğrencinin kuralları geçerli, plan girme tarihleri aranmaz; durum ve karar değişmez; neden zorunlu, işlem kaydında | Gereksinim §2.1 "çalışma günlerini görüntüleme/değiştirebilme". Geçmiş gün ve girişler değişirse devam ve ödeme kayıtları bozulur; onay tarihi değişirse önceki günlerin devamsızlık hesabı değişir |
| §10 filtreleri (31 Ekim) | Filtreli raporlar'da öğrenci listesini daraltan seçimler; çalışma günü ve saati seçilince yalnız o günler sayılır; izin/devamsızlık uyarısı güncel katılım dönemine göre | Gereksinim §10 bu filtreleri istiyor ve "rapor ve dışa aktarma ile birlikte çalışmalı" diyor; ekran ve CSV aynı veriden |
| Öğrencinin geçmiş kayıtları (31 Ekim) | Çalışma Planı'na "Geçmiş" sekmesi (salt okunur takvim), Devam kayıtlarım'a ay seçici; Taleplerim'de bütün talepler | Gereksinim §2.4 "kendisine ait geçmiş ay ve yılların kayıtlarını inceleme" |
| Reddedilen planın düzeltilmesi (31 Ekim) | Plan girme günlerinin dışında da düzeltilip yeniden gönderilir (bu ay ve gelecek ay) | Ret ayın 25'inden sonra gelirse öğrenci bir sonraki döneme kadar bekletilmesin (kullanıcı kararı) |
| Rol adları (19 Kasım, 23 Kasım'da uygulandı) | Bölüm Başkanı → Birim Yetkilisi, Danışman → Sorumlu Personel; yalnız arayüz ve belgeler. Koddaki `DepartmentHead`/`Advisor`, veritabanı ve yetki kapsamı aynı; Birim Yetkilisi yine kendi bölümünü görür | Toplantı kararı; kullanıcı yalnız ad değişikliğini seçti, kapsam değişikliği hocaya sorulacak |
| İzin (19 Kasım, 23 Kasım'da uygulandı) | Tek tür, gerekçesiz, onaysız; öğrenci onaylı planındaki bugünkü ya da sonraki bir güne dokunup alır, hemen haktan 1 gün düşer. Gün gelmeden geri alınır, geri alınan silinmez. Kalan hakkı yetmeyen gün için izin alınamaz. Mazeret, sağlık raporu, belge ve Onaylar'daki izin sekmesi kalktı; `AbsenceRequests` yerine `Leaves` | Toplantı kararı; ayrıntılar kullanıcı kararı. Onay olmadığı için hak aşımı engellenir; eski veri gerçek olmadığı için dönüştürülmedi |
| Ayda en az 1 gün (19 Kasım, 23 Kasım'da uygulandı) | Plan boş gönderilemez; ayın izinsiz kalan son çalışma gününe izin alınamaz (geçmiş gün ancak giriş yapılmışsa sayılır); sınav döneminde de | Sigorta için her ay çalışma gerekir (toplantı); sınav dönemi kullanıcı kararı |
| İzin hakkı süreye göre (19 Kasım, 23 Kasım'da uygulandı) | En son katılım dönemi 4 aydan kısaysa 4 (24 Kasım kullanıcı kararı; önce 6), değilse 10 gün; açık dönemin bitişi akademik dönemin sonu; üç değer Ayarlar'da | Toplantı kararı; geri dönen öğrenciye kalan 140 gün kadar kısa dönem açılır (kullanıcı) |
| 140 gün (19 Kasım, 23 Kasım'da uygulandı) | Gerçekleşen (girişi olan geçmiş gün) + planlı (bugünkü ve ileri, izinli değil) günler, bütün yıllar; aşan plan gönderilemez; 140 sabit (kodda `ProgramDayRules.MaxDays`), Ayarlar'da yalnız gösterilir (23 Kasım) | İŞKUR kuralı (toplantı); elle geçmiş yıl girişi yok, yalnız sistemdeki kayıtlar (kullanıcı kararı); sınır değişmeyeceği için ayar değil, ama personel görsün diye Ayarlar'da salt okunur (kullanıcı kararı) |
| İki giriş modu (24 Kasım) | Kayıtlı (`Auth:Mode = Local`, bugünkü sistem) ve OBİS'li (`Obis`): OBİS şifresiyle giriş, kişi numarasıyla OBİS'ten getirilip eklenir, ilk girişte yalnız IBAN. Gerçek API yokken sahte OBİS (`Obis/FakeObisClient.cs`); her modun kendi veritabanı; OBİS'le konuşan tek arayüz `IObisClient` | Toplantı madde 9; API henüz yok, sunumda iki sistem de hazır olsun (kullanıcı). Arayüz yalnız sahte/gerçek OBİS'i değiştirebilmek için; veritabanları ayrı, çünkü OBİS'li modda eklenen kişinin yerel şifresi yok (kullanıcı kararı) |
| Yalnız tam gün (23 Kasım) | Yarım gün kalktı: her plan günü 09:00–16:00 (7 saat), her gün 1 sayılır (haftalık sınır, 140 gün, izin, devamsızlık). Takvimde gün onay kutusuyla seçilir; Ayarlar'daki yarım gün ayrımı ve raporlardaki çalışma saati filtresi kalktı; ödenecek tutar = gerçekleşen gün × günlük ücret. `PlanDays.Shift` ve `Leaves.Days` sütunları silindi (migration `TamGun`); var olan yarım günler tam gün sayılır | Hocayla toplantıda konuşuldu; gereksinim §4.1 madde 7 (yarım gün seçeneği) kalktı. Kavram kodda kalmasın diye sütunlar da silindi (kullanıcı kararı) |

İlk sürümden değişmeden kalan kararlar: devamsızlık tabloda tutulmaz, hesaplanır; kontenjana bekleyen ve onaylı kayıtlar sayılır; QR değeri imzalı ve zamanlıdır (tablo yok); şifre en az 4 karakter.

## Veritabanı

Şema `docs/VERITABANI.md`'de: 21 tablonun alanları, PK/FK ve benzersizlik kuralları, ilişki diyagramı, dokümanla eşleşme ve hangi migration'ın hangi aşamada geleceği. İlk sürümün 12 tablosu: `PROJE-REHBERI.md` > Tablolar.

## Dikkat edilecekler

- **Kurallar sunucuda da doğrulanır:** haftalık gün sınırı, dersli gün notu, kontenjan, plan tarihleri ve izin hakkı yalnızca ekranda değil sunucuda da kontrol edilir.
- **Yetki iki katmanlı:** rol + veri kapsamı. Her yeni sayfada başka bölümün ya da başka danışmanın öğrencisinin adres değiştirilerek açılamadığı denenir.
- **QR güvenliği:** değer sunucuda üretilir, kısa sürede geçersiz olur; okutmada token, birim, onaylı plan ve aralık kontrol edilir.
- **Geçmiş korunur:** kayıt silinmez, pasife alınır; atamalar, plan değişiklikleri, izin kararları ve düzeltmeler geçmişiyle saklanır.
- **Kişisel veri:** gerçek öğrenci verisi repoya girmez; T.C. ve IBAN maskeli gösterilir, erişimi kayda geçer. KVKK notu Ayarlar'da var.
- **Sistem karar vermez:** izin ve devamsızlık sınırları için uyarı üretir; ilişik kesme kararını yetkili kişi kaydeder.
