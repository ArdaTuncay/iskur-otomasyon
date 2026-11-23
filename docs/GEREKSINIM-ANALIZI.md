# Gereksinim Analizi

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · Selçuk Üniversitesi Teknoloji Fakültesi · 2026–2027 Güz · Arda Tuncay

Bu belge, `docs/GEREKSINIMLER.md`'deki isteklerin sistemde nasıl karşılandığını anlatır. Her bölümde süreç, uygulanan kurallar, ilgili ekran ve tablo yer alır. Veritabanının ayrıntısı `docs/VERITABANI.md`'de, kullanım adımları `docs/KULLANIM-KILAVUZU.md`'dedir. Gereksinimde açık bırakılan noktalarda verilen kararlar bölüm 9'dadır.

## 1. Sistemin kapsamı

Web uygulaması (ASP.NET Core MVC, SQL Server, EF Core Code First). Kapsadığı süreçler:

- öğrenci kaydı ve profil,
- aylık çalışma planı ve onayı,
- dinamik QR ile devam,
- izin hakkı ve devamsızlık,
- sorumlu personel atama, görev ve değerlendirme,
- devamsızlık bildirimi,
- ilişik kesme karar kaydı,
- filtreli raporlar ve CSV dışa aktarma.

Sistem kuralları hesaplar ve uyarı üretir; idari kararları (onay, ret, ilişik kesme) yetkili kullanıcı verir (gereksinim §5.1, "Önemli" notu).

## 2. Roller ve yetkiler (§2, §11)

Kişi başına tek rol vardır. Rol ve bölüm her istekte veritabanından okunur; giriş yapan kullanıcı her zaman cookie'den bulunur, formdan ya da adresten değil.

| Rol | Gördüğü öğrenciler | Yapabildikleri |
|---|---|---|
| Fakülte Yönetimi (Dekanlık, Fakülte Sekreterliği) | Hepsi | Öğrenci ekler ve düzenler, birim atar. Aylık planları onaylar ya da reddeder (izin onay beklemez, 19 Kasım); planın ileri günlerini değiştirir. Devam kaydını düzeltir. Ayarları yönetir; personel hesaplarını açar, bölüm ekler ve bölüm adını düzeltir. İlişik kesme kararını kaydeder. Bütün raporları ve ay sonu dökümünü alır. Görev ve notları okur. |
| Birim Yetkilisi | Yalnız kendi bölümü | Sorumlu personel atar ve değiştirir. Devamsızlık bildirimini dekanlığa iletir ya da kapatır. Raporları alır. Görev, not, devam kayıtlarını ve izinleri okur. Kendisi sorumlu personelse sorumlu personel yetkileri de vardır. |
| Sorumlu personel | Yalnız güncel olarak kendisine atanmış öğrenciler | Görev atar ve değerlendirir, tarihli not yazar, devamsızlık bildirir. Raporları alır; devam kayıtlarını ve izinleri okur. |
| Öğrenci | Yalnız kendisi | Kayıt formunu doldurur, profilini düzenler. Aylık plan girer, QR ile giriş/çıkış yapar, takviminden izin alır. Kendi devam kayıtlarını, görevlerini ve geçmiş ayların planlarını görür. |

Uygulama:

- **Rol:** her controller `[Authorize(Roles = …)]` ile korunur.
- **Veri kapsamı:** personelin öğrenci sorguları tek bir sınıftan başlar (`StudentScope`). Kapsam dışı öğrenci adresle açılmak istenirse 404 döner.
- **Testler:** `AuthorizationTests` her controller'da rol kısıtını ve form gönderen her action'da antiforgery'yi denetler; `StudentScopeTests` veri kapsamını dener.

## 3. Öğrenci kayıt ve profil (§3)

- **Kaydı başlatma:** Fakülte Yönetimi öğrenciyi numara, ad, e-posta, bölüm ve öğrenim türüyle ekler. Geçici şifre ekranda bir kez gösterilir, veritabanında hash'lidir. Bölümü Fakülte Yönetimi seçer, çünkü birim yetkilisinin hangi öğrencileri göreceğini bölüm belirler.
- **İlk giriş:** öğrenci kayıt formunu (T.C., IBAN, telefon, e-posta, kayıt yılı) doldurmadan başka sayfaya geçemez. Bu, global bir filtreyle (`RegistrationRequiredFilter`) sağlanır.
  - Kontroller: T.C. kimlik no algoritması, TR IBAN doğrulaması, telefon biçimi.
  - Benzersizlik: T.C. ve öğrenci numarası tekildir; mükerrer kayıt engellenir.
- **Birim ve sorumlu personel:** birimi Fakülte Yönetimi, sorumlu personeli birim yetkilisi sonradan atar. İkisi de başlangıç–bitiş tarihli geçmişle saklanır (`UnitAssignments`, `AdvisorAssignments`) ve profilde görünür.
- **Profil düzenleme:** öğrenci telefon, e-posta ve IBAN'ı kendisi değiştirir. T.C., ad, numara, bölüm ve kayıt yılı yalnız Fakülte Yönetimi'ndedir.
- **Aktif/pasif:** programa katılım dönemleri (`ProgramPeriods`) başlangıç, bitiş, bitiş türü (Tamamladı / Ayrıldı / İlişik kesildi) ve gerekçeyle tutulur. Öğrenci silinmez, dönemi kapatılarak pasife alınır. Yeniden katılım yeni bir dönem açar, eski dönemler kalır.
- **Pasif öğrenci:** giriş yapıp geçmişini görür; plan giremez, QR okutamaz, izin alamaz.

## 4. Aylık çalışma planı (§4)

- **Ayrı plan:** her ay için ayrı plan vardır (öğrenci + yıl + ay tekil). Günler gerçek tarih olarak saklanır, önceki aylar üzerine yazılmaz.
- **Plan girme dönemi:** sonraki ayın planı her ayın 15'i–25'i arasında girilir ve düzeltilir (Ayarlar). Ay ortasında katılan öğrenci içinde bulunulan ayın kalan günlerini planlayabilir.
- **Takvim:** renkler ve yanlarında metin gösterilir.
  - Yeşil: uygun ya da seçili gün.
  - Kırmızı: resmî tatil, muafiyet ya da birim kontenjanı dolu.
  - Sarı: dersi olan, not gerektiren gün.
  - Gri: geçmiş ya da dönem dışı gün.
- **Kurallar** (sunucuda `PlanRules.Validate` ile; ekrandaki kontrol yalnızca kolaylıktır):
  1. Haftada en az 1, en fazla 3 gün (Ayarlar). Yarım gün 0,5 sayılır.
  2. Resmî tatil ve muafiyet günü seçilemez. Birimin günlük kontenjanı dolan gün de seçilemez; gönderilmiş ve onaylı planlar kontenjan tutar, kontrol birim satırı kilitlenerek yapılır.
  3. Dersi çalışma saatiyle çakışan gün kilitli değildir: sarı görünür ve öğrenci açıklama yazmadan seçemez (§4.1 madde 3–5). Dersler öğrencinin yüklediği ders programından (CSV) gelir.
  4. Vize ve final haftalarında (Ayarlar > Dönem) en az gün kuralı aranmaz (madde 6).
  5. Yarım gün seçeneği vardır (madde 7): tam gün 09:00–16:00 (7 saat), öğleden önce 09:00–12:30, öğleden sonra 12:30–16:00 (3,5 saat). Saatler Ayarlar'dan değişir.
  6. Ayın başında ve sonunda bölünen haftalarda en az gün aranmaz; en fazla günde komşu ayın planı da sayılır.
  7. Ayda en az 1 gün seçilir; sınav döneminde de (sigorta, 19 Kasım).
  8. İŞKUR boyunca en fazla 140 iş günü (19 Kasım; sabit, Ayarlar'da yalnız gösterilir): önceki yıllar dahil gerçekleşen ve planlı günler sayılır (yarım gün 0,5, izinli ileri gün sayılmaz); aşan plan gönderilemez. Kalan gün öğrenciye ve personele gösterilir.
- **Onay:** Fakülte Yönetimi planın tamamını onaylar ya da gerekçeyle reddeder. Öğrenci gerekçeyi görür, planı düzeltip yeniden gönderir; reddedilen plan plan girme döneminin dışında da düzeltilebilir. Durum, oluşturma/değişiklik tarihleri, karar veren ve karar tarihi saklanır. Kararlar işlem kaydına da yazılır ve öğrenciye e-posta gider.
- **Aylık planlar listesi** (sunumdan sonra istendi): seçilen ayda bütün öğrencilerin planı, öğrenci başına bir satır (durum, gün, saat, günler). Fakülte Yönetimi hepsini, birim yetkilisi kendi bölümünü, sorumlu personel kendi öğrencilerini görür (§2.2, §2.3); birim yetkilisi ve sorumlu personel için salt okunurdur. "Çalışma tablosunu göster" öğrencinin takvimini, onay durumunu, karar veren ve tarihini, gönderim ve son değişiklik tarihini gösterir (§4).
- **Fakülte Yönetimi'nin plan değiştirmesi (§2.1 "çalışma günlerini görüntüleme/değiştirebilme"):** Aylık planlar'daki "Düzenle" ile bekleyen ya da onaylı planın yalnız yarından sonraki günleri değişir. Geçmiş günler ve girişleri olduğu gibi kalır, haftalık sınırda sayılır. Öğrencinin kuralları (haftalık sınır, tatil, kontenjan) geçerlidir, plan girme tarihleri aranmaz. Planın durumu ve kararı değişmez; değişiklik nedeni zorunludur ve değişen günlerle birlikte öğrencinin işlem kaydına yazılır.
- **Öğrencinin geçmiş planları (§2.4, §4 madde 8):** Çalışma Planı'ndaki "Geçmiş" sekmesi bu aydan önceki bütün planları (geçmiş yıllar dahil) listeler; seçilen ayın takvimi salt okunur açılır.

## 5. İzin ve devamsızlık (§5)

- **İzin alma (19 Kasım toplantısı; önceki talep formunun yerine):**
  - Tek tür: İzin (mazeret ve sağlık raporu kalktı). Gerekçe, açıklama, belge ve onay yok.
  - Öğrenci Çalışma Planı'nda onaylı planının bugünkü ya da sonraki bir çalışma gününe dokunur, açılan kartta "İzin al" der. İzin hemen kaydedilir ve haktan düşer: tam gün 1, yarım gün 0,5 (plan gününden).
  - Alınamaz: geçmiş gün, aynı güne ikinci izin, tatil, giriş yapılmış gün, kalan hakkı yetmeyen gün, ayın izinsiz kalan son çalışma günü (sigorta için ayda en az 1 gün; sınav döneminde de).
  - Gün gelmeden "İzni geri al" yapılabilir; geri alınan izin silinmez, haktan düşmez.
  - Öğrencinin İzinler sayfası geçmiş yıllar dahil bütün izinleri gösterir: tarih, gün, alındığı ve geri alındığı tarih.
- **İzin hakkı (§5.1):** katılım dönemi başına; dönem 4 aydan kısaysa 6, 4 ay ya da daha uzunsa 10 gün (19 Kasım). Üç değer de Ayarlar'dadır. Açık dönemin bitişi akademik dönemin sonudur.
  - Ayrı ayrı gösterilir: hak, kullanılan, kalan.
  - Kalan hak uyarı eşiğine (2 gün) inince öğrenciye, Genel Bakış'a ve Öğrenciler listesine belirgin uyarı düşer. Kalan hakkı yetmeyen gün için izin alınamaz.
- **Görüntüleme (§2.1–2.3):** öğrencinin izin hakkı özeti ve bütün izinleri (geri alınanlar dahil) Öğrenciler > İzinler sayfasındadır. Üç personel rolü kendi kapsamıyla açar; sayfa salt okunurdur.
- **Devamsızlık:** tabloda tutulmaz, hesaplanır. Devamsız gün şu koşulların hepsini taşıyan gündür:
  - onaylı planın bugünden önceki bir günüdür,
  - o gün giriş yoktur,
  - tatil değildir,
  - öğrenci o gün izinli değildir,
  - plan onayından sonradır.

  Yarım gün 0,5 sayılır. Sınır (5 gün) ve uyarı eşiği (4 gün) Ayarlar'dadır ve katılım dönemi başına uygulanır.
- **İlişik kesme:** sistem yalnızca listeler ve uyarır; karar öğrencinin Katılım durumu sayfasından Fakülte Yönetimi'nce kaydedilir. Karar gerekçesi zorunludur ve işlem kaydına yazılır.

## 6. Dinamik karekod ile devam (§6)

1. Birimdeki ekranda (Fakülte Yönetimi) seçilen birim için imzalı ve süreli bir kod QR olarak gösterilir. Kod 30 saniyede bir yenilenir (Ayarlar'dan 15/30/60). Kod yalnızca hafta içi, tatil olmayan günlerde ve çalışma saatlerinde (başta ve sonda 30 dk payla 08:30–16:30) üretilir.
2. Öğrenci kendi hesabıyla giriş yapmışken telefon kamerasıyla okutur. QR'ın içinde öğrenci sayfasının adresi vardır.
3. Sunucu şunları kontrol eder:
   - kodun imzası (HMAC) ve süresi (şimdiki ya da bir önceki pencere),
   - öğrencinin o gün o birimde onaylı plan günü olup olmadığı,
   - öğrencinin aktif olup olmadığı,
   - aynı aralıkta (gün ya da yarım gün) daha önce giriş ya da çıkış yapılıp yapılmadığı.
4. İlk okutma girişi yazar. Geç giriş (vardiya başlangıcı + tolerans) ve ders saatine denk gelen giriş işaretlenir.
5. Sonraki pencerede okutma çıkışı yazar ve vardiyanın saatini kaydeder. Aynı koddan ikinci okutma reddedilir; ekran görüntüsü süre dolunca işe yaramaz.
6. Görüntüleme:
   - günlük: Genel Bakış,
   - öğrenci bazında: Devam kayıtları (katılım dönemi ya da seçilen ay, geçmiş yıllar dahil),
   - aylık ve yıllık: Filtreli raporlar,
   - öğrencinin kendisi: Devam kayıtlarım (aynı ay seçiciyle).
7. Düzeltme: Fakülte Yönetimi giriş/çıkışı nedenle düzeltir. Eski ve yeni değerler, neden ve düzelten kullanıcı `AttendanceCorrections`'ta saklanır ve silinmez.
8. Devam kaydı plan gününe bağlıdır (her plan gününe en fazla bir kayıt). Böylece planlanan ile gerçekleşen karşılaştırılır.

## 7. Raporlar ve filtreler (§7, §10)

- **Filtreli raporlar sayfası:**
  - Filtreler: yıl, ay, bölüm, sorumlu personel, öğrenci, program durumu (aktif/pasif, programa aralıkta başlayan ya da aralıkta ayrılan); görev raporunda ayrıca görev durumu.
  - §10'un diğer filtreleri: çalışma günü (Pazartesi–Cuma), çalışma saati (tam gün, öğleden önce, öğleden sonra), devam durumu (devamsızlığı olan / olmayan / geç girişi olan), izin durumu (bekleyen / onaylı / reddedilen talebi olan), izin hakkı ve devamsızlık sınırı (yaklaşan ya da aşan). Çalışma günü ya da saati seçilince yalnız o günler sayılır.
  - Filtreler ekrana ve CSV'ye aynı uygulanır.
  - Her rol kendi kapsamını görür.
- **Raporlar:**
  - öğrenci, bölüm ve fakülte bazında aylık çalışma,
  - öğrenci bazında yıllık çalışma,
  - planlanan–gerçekleşen günler,
  - toplam çalışma saati,
  - izin ve devamsızlık,
  - sorumlu personel bazında öğrenci ve görev,
  - aktif ve pasif öğrenciler (program başlangıç/bitiş),
  - izin hakkı sınırına yaklaşanlar,
  - ilişik kesme değerlendirmesi gerekenler.
- **Ay sonu dökümü** (yalnız Fakülte Yönetimi): T.C., ad soyad, IBAN, bölüm, birim, ay/yıl, planlanan gün, gerçekleşen gün, toplam saat, izinli gün. Ekranda T.C. ve IBAN maskelidir; CSV'de tam yazılır ve indirme işlem kaydına girer.
- **Ödeme listesi** (yalnız Fakülte Yönetimi; sunumdan sonra istendi): T.C. kimlik no, ad soyad, telefon, IBAN, çalışma saati ve ödenecek tutar (T.C. 5 Kasım'da çıkarılmış, 19 Kasım'da geri gelmiştir). Tutar = gerçekleşen çalışma saati ÷ 7 × Ayarlar'daki günlük ücret (tam gün 7 saat, varsayılan 1375 TL; yarım gün 687,50 TL). IBAN maskeleme ve işlem kaydı ay sonu dökümündeki gibidir.
- **Aylık özet:** tasarımdaki Raporlar sayfası (bu ayın sayıları, puantaj, doluluk) ayrıca durur.
- **CSV biçimi:** noktalı virgül ayırıcı, UTF-8 BOM, formül enjeksiyonuna karşı kaçış. Excel doğrudan açar.

## 8. Görev ve sorumlu personel değerlendirmesi (§8)

- **Görev:** sorumlu personel öğrenciye başlık, açıklama ve hedef tarihle görev atar; atanma tarihi kaydedilir.
- **Değerlendirme:** her görev Tamamlandı ya da Tamamlanmadı olarak işaretlenir, isteğe bağlı not eklenir. Her değerlendirme yeni bir satırdır (`TaskUpdates`); eski değerlendirmeler silinmez, tarihleriyle görünür.
- **Genel not:** sorumlu personel göreve bağlı olmayan tarihli notlar da yazar (`StudentNotes`).
- **Kim görür:** birim yetkilisi (kendi bölümü) ve Fakülte Yönetimi görev ve notları okur. Öğrenci görevlerini ve durumunu görür, notları görmez.
- **Devamsızlık bildirimi:**
  1. Sorumlu personel tarih aralığı ve açıklamayla bildirir; birim yetkilisine e-posta gider.
  2. Birim yetkilisi inceler: dekanlığa iletir (Fakülte Yönetimi'ne e-posta gider) ya da sonuç notuyla kapatır.
  3. Fakülte Yönetimi kendisine iletilen bildirimi kapatır.

  Bildirimler sayfası sistem içi listedir; yol ve notlar saklanır.

## 9. Gereksinimde açık bırakılan noktalarda verilen kararlar

| Konu | Karar |
|---|---|
| Roller | Kişi başına tek rol: Öğrenci, Fakülte Yönetimi, Birim Yetkilisi, Sorumlu personel. Birim yetkilisi sorumlu personel da olabilir |
| Plan onayı | Ay bazında tek onay; ret gerekçesi zorunlu |
| Yarım gün | 0,5 gün ve 3,5 saat; kontenjanda 1 yer tutar |
| Dersli gün | Kilitli değil; sarı görünür, not zorunlu |
| Takvim renkleri | Gereksinimdeki dört renk kullanılır. Gri, bu plan için durumu belirlenmeyen gündür: dönem dışı ve geçmiş günler. Uygun ama seçilmemiş gün gereksinimdeki gibi yeşildir ("Uygun"), seçilen gün yeşil ve vardiyasıyla görünür |
| İzin hakkı | Katılım dönemi başına; dönem 4 aydan kısaysa 6, değilse 10 gün; tek tür izin, onaysız, haktan hemen düşer (19 Kasım) |
| Devamsızlık sınırı | Katılım dönemi başına 5 gün; uyarı 4. günde |
| Kişisel veri | T.C. ve IBAN'ın tam hâlini yalnız öğrencinin kendisi ve Fakülte Yönetimi görür; listelerde maskeli. Veritabanında düz metin, erişim kayıtlı |
| Bildirim | Sistem içi liste ve e-posta; SMS yok |
| Dışa aktarma | CSV (Excel açar), ek paket yok |

## 10. Güvenlik ve kişisel veri (§11)

- **Şifreler:** ASP.NET Core `PasswordHasher` ile hash'li saklanır. "Şifremi unuttum" bağlantısı süreli ve tek kullanımlıktır.
- **Erişim:** rol tabanlı erişim ve veri kapsamı (bölüm 2). Öğrenci başka öğrencinin verisini göremez.
- **Kişisel veri kaydı:** T.C./IBAN'ın tam hâlinin görüntülenmesi, değiştirilmesi ve dışa aktarılması öğrenciye bağlı işlem kaydına (`AuditLogs`) yazılır.
- **Geçmişin korunması:** silme yerine pasife alma; zincirleme silme kapalıdır (`Restrict`).
- **Formlar:** her form antiforgery ister. Yüklenen belgeler `wwwroot` dışında, rastgele adla saklanır.
- **Yedekleme:** `yedekle.ps1` ve `geri-yukle.ps1` (bkz. Kullanım Kılavuzu).
- **Gerçek veri:** repoya gerçek öğrenci verisi konmaz. Örnek veri uydurmadır; demo şifreleri yalnız yerel ayar dosyalarındadır.

## 11. Testler (§12, madde 9)

186 otomatik test vardır (`tests/IskurOtomasyon.Tests`, xUnit):

- hatalı veri (kayıt, öğrenci, personel, bölüm, talep, ayar, görev ve bildirim formları),
- yetkisiz erişim (rol, antiforgery, veri kapsamı),
- çalışma günü sınırları ve aylık plan kuralları (personel düzenlemesinde geçmiş günlerin haftalık sınırda sayılması dahil),
- izin hakkı ve devamsızlık hesabı,
- QR geçerliliği (pencere, süre, bozuk ya da başka anahtarla üretilmiş kod, çalışma saati penceresi),
- rapor doğruluğu (örnek veride planlanan/gerçekleşen gün ve saat, §10 filtreleri dahil bütün filtreler, ay sonu dökümünde maskeleme, ödeme listesi, Aylık planlar listesi),
- örnek verinin (20 öğrenci) kurallara uyması: hafta içi, tatil değil, haftada en fazla 3 gün, kontenjan.

Veritabanı testleri LocalDB'de geçici bir veritabanını gerçek migration'larla kurup siler. Her özellik ayrıca yerelde uçtan uca betiklerle denendi.

## 12. Gereksinim dışı eklemeler

Gereksinimde istenmeyen ama sistemi kullanışlı kılan özellikler. Hiçbiri gereksinimle çelişmez; bir kısmı ilk tasarımdan, bir kısmı kullanıcı isteğinden gelir.

- **Ödeme listesi:** ad soyad, telefon, IBAN, çalışma saati ve ödenecek tutar (saat ÷ 7 × Ayarlar'daki günlük ücret).
- **Aylık planlar sayfası:** seçilen ayda bütün öğrencilerin plan günleri tek tabloda; plan girmeyen öğrenci "Plan yok".
- **Birim kontenjanı:** her birimin günlük kontenjanı; dolan gün takvimde seçilemez.
- **Öğrenim türü** (1. / 2. öğretim) ve öğrencinin **ders programı:** program CSV ile yüklenir, dersli gün takvimde kendiliğinden sarı olur (gereksinim öğrenci beyanını yeterli sayıyor).
- **Doğrulama:** T.C. kimlik no ve IBAN kontrol haneleriyle denetlenir.
- **Hesap işlemleri:** "Şifremi unuttum" (30 dakika geçerli, tek kullanımlık bağlantı), şifre değiştirme, giriş deneme sınırı.
- **E-posta:** onay sonucu bildirimi ve bir gün önceden çalışma günü hatırlatması.
- **Aylık özet raporu:** bu ayın sayıları, puantaj, haftalık doluluk ve en kalabalık birimler; yazdırarak PDF.
- **Devam işaretleri:** geç giriş ve ders saatine denk gelen giriş.
- **Onaylar'da "Geri al":** bugün verilen karar geri alınabilir.
- **Tek komutla kurulum** (`kurulum.ps1`): sunum veritabanını örnek veriyle kurar, telefonun açacağı adresi yazar.

## 13. Bilinen sınırlar

- Fakülte Yönetimi plandaki geçmiş günleri değiştirmez (girişler ve ödeme bunlara bağlıdır); devamı yanlış olan geçmiş gün devam düzeltmesiyle düzeltilir. Reddedilen planı öğrenci düzeltir.
- Düzeltmede çıkış girilince QR'daki gibi vardiyanın saati yazılır (erken ayrılmada da 7 saat).
