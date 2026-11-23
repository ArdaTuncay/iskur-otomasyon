# Sunum Provası: Adım Adım Liste

Sunumu yapan için prova listesi; hocaya verilecek belge değildir. Her adımda **Yap** (tıklanacak yerler), **Görmelisin** (doğru sonuç), gerekiyorsa **Veritabanı** (SSMS'te kontrol) ve **Söyle** (sunumda anlatılacak cümle) var. Gösterim sırası [vizesunum/5-sunum-senaryosu.md](../vizesunum/5-sunum-senaryosu.md), hazırlık notları ve hocanın olası soruları [SUNUMDA-DIKKAT.md](SUNUMDA-DIKKAT.md)'de.

**Durum (23 Kasım 2026):** 19 Kasım değişiklikleriyle metinler değişti (rol adları, izin, 140 gün); prova Adım 0'dan baştan yapılacak. Telefon gerektiren Adım 12 hotspot'a bağlıyken yapılacak.

**Başka bir gün devam edilirse:** Önce Adım 1'i (kurulum) yeniden çalıştır. Örnek verinin tarihleri kurulum gününe göredir; ertesi gün Elif'in "bugün"ü kayar ve aradaki gün herkese devamsızlık yazar.

## Hazır bilgiler

- **Şifreler:** `appsettings.Production.json` > `Setup`. `StaffPassword` 1001'in, `SamplePassword` 101–120 ve 2001–2010'un şifresidir.
- **Adres:** bilgisayarda `http://localhost:5166`. Telefonda kurulumun yazdığı `http://IP:5166` (hotspot'ta 172.20.10.8 idi).
- **Hesaplar:**

  | No | Kim | Giriş sekmesi |
  |---|---|---|
  | 1001 | Fakülte Yönetimi (Demo Personel) | Personel |
  | 2001 | Ahmet Demir, Birim Yetkilisi (Bilgisayar Müh.) | Personel |
  | 2002 | Ayşe Şahin, Sorumlu Personel (Bilgisayar Müh.) | Personel |
  | 2003–2010 | Diğer bölümlerin birim yetkilileri (tek: 2003 Mekatronik, 2005 Elektrik-Elektronik, 2007 Makine, 2009 Metalurji) ve sorumlu personeli (çift: 2004, 2006, 2008, 2010) | Personel |
  | 101 | Elif Kaya: bugün çalışma günü var (QR) | Öğrenci |
  | 103 | Zeynep Aydın: bu ay planı yok | Öğrenci |
  | 104 | Ali Yılmaz: geçen ay, bu ay ve gelecek ay planı var; genelde bu ayki ileri bir günü izinli (örnek izin, 104–120'den ayda iki ileri günü olan ilk öğrenci) | Öğrenci |
  | 116 | Kerem Polat: devamsızlık uyarısı | Öğrenci |
  | 118 | Yusuf Aydemir: sorumlu personeli yok | Öğrenci |
  | 121 | Sunumda eklenecek yeni öğrenci | Öğrenci |

- **Uygulama kapanırsa (veriyi silmeden yeniden aç):** proje klasöründeki terminalde
  ```
  $env:ASPNETCORE_ENVIRONMENT = "Production"; dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"
  ```
  Kurulumu (`kurulum.ps1`) yalnız her şeyi sıfırlamak istediğinde çalıştır.

---

## [ ] Adım 0: Testler

- **Yap:** VS Code → Terminal → New Terminal → `dotnet test tests/IskurOtomasyon.Tests`
- **Görmelisin:** "toplam: 196; başarısız: 0; başarılı: 196". Uygulama açıkken çalıştırma (dosya kilitli hatası verir).

## [ ] Adım 1: Kurulum

- **Yap:** `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1`. Telefon kullanılacaksa önce hotspot'a bağlan.
- **Görmelisin:** dört "Kurulum: ..." satırı; "Sunum bilgileri" kutusunda telefon adresi; en sonda `Now listening on: http://0.0.0.0:5166` ve `Hosting environment: Production`. Güvenlik duvarı sorarsa **İzin ver**. Bu terminali kapatma.

## [ ] Adım 2: Personel girişi ve Genel Bakış

- **Yap:** `http://localhost:5166` → **Personel** → 1001 ve şifresi → giriş.
- **Görmelisin:**
  - Sol menüde 12 sayfa: Genel Bakış … Ayarlar.
  - Kartlar: "Bugün çalışacak" en az 1, "Çalışıyor" 0, "Henüz gelmedi" ve "Bekleyen onay" dolu.
  - "Bugünün çalışma listesi"nde Elif Kaya (Öğrenci İşleri); "Uyarılar"da Kerem Polat.
  - Ayarlar'da "Günlük ücret (tam gün, TL)" 1375, "İŞKUR boyunca en fazla gün" 140.
- **Söyle:** "Her kullanıcı tek rolle girer. Fakülte Yönetimi bütün fakülteyi, birim yetkilisi kendi bölümünü, sorumlu personel kendi öğrencilerini görür."

## [ ] Adım 3: Veritabanına bağlanma (SSMS)

- **Yap:**
  1. SQL Server Management Studio'yu aç. Server name: `(localdb)\MSSQLLocalDB`, Authentication: Windows Authentication → Connect.
  2. Sol tarafta Databases altında **IskurOtomasyon** görünür (geliştirme veritabanı `IskurOtomasyon_Dev` ayrıdır, sunumda kullanılmaz).
  3. File → Open → File → `vizesunum\veritabani\ornek-sorgular.sql`.
  4. Hiçbir şey seçmeden **F5** (Execute). Alttaki Results sekmesinde 7 sorgunun sonuçları sırayla alt alta çıkar.
- **Görmelisin:** 1. sonuçta 20 öğrenci, bölümleri, birimleri ve sorumlu personeli.
- **Dikkat:** Tek bir sorguyu seçip çalıştırırsan dosyanın başındaki `DECLARE @Yil`, `@Ay` satırlarını da seç; yoksa "must declare the scalar variable" hatası verir. En kolayı bütün dosyayı F5 ile çalıştırmak.
- **Söyle:** "21 tablo var; birincil ve yabancı anahtarlar tanımlı. Aylık planda öğrenci, yıl ve ay birlikte benzersiz; her ay ayrı satırda, günler gerçek tarihle tutulur." (ER resmi: `vizesunum/diyagramlar/er-iliskiler.png`)

## [ ] Adım 4: Öğrenci listesi ve filtre

- **Yap:** 1001 → **Öğrenciler** → bölüm listesinden **Bilgisayar Mühendisliği**, sorumlu personel listesinden **Ayşe Şahin** → **Ara**. Bir öğrencinin adına tıkla. Sonra bir satırda **Çalışma tablosunu göster** → **Öğrencilere dön**.
- **Görmelisin:** dört öğrenci kalır. Ada tıklayınca detay paneli açılır; T.C. ve IBAN maskeli (`*******1234`). Çalışma tablosu öğrencinin bu ayki takvimini açar; dönünce filtreler duruyor.
- **Söyle:** "Bölüm ve sorumlu personele göre süzüyorum; kişisel veriler listede maskeli, tam hâlini görmek işlem kaydına yazılır."

## [ ] Adım 5: Kayıt ekleme ve veritabanında görme

- **Yap:**
  1. Öğrenciler → **Yeni öğrenci**. Öğrenci numarası `121`, ad soyad `Deniz Acar`, e-posta `ogrenci121@example.com`, bölüm Bilgisayar Mühendisliği, öğrenim türü 1. Öğretim → **Kaydet**.
  2. Ekrandaki **geçici şifreyi** kâğıda yaz (yalnız bir kez gösterilir).
  3. **Öğrenciye git**.
  4. SSMS'te F5 → **6. sonuç**.
- **Görmelisin:** Deniz Acar listede ve detayda; SSMS 6. sonucun ilk satırında 121 ve son işlem kayıtlarında "öğrenci olarak eklendi".
- **Söyle:** "Arayüzden eklediğim kayıt veritabanına yazıldı; ekleme işlem kaydında da görünüyor."

## [ ] Adım 6: Güncelleme

- **Yap:**
  1. Deniz Acar'ın detayında **Birim ata** → bir birim seç → **Kaydet**.
  2. **Bilgileri düzenle** → telefon gir → **Kaydet**.
  3. SSMS'te F5 → **1. sonuç**.
- **Görmelisin:** detayda birim ve telefon; SSMS 1. sonuçta 121'in birimi. Birim yeniden değiştirilirse eski atama bitiş tarihiyle saklanır.
- **Söyle:** "Güncelleme de veritabanında; birim geçmişi silinmez, bitiş tarihiyle kalır."

## [ ] Adım 7: Yeni öğrencinin ilk girişi (kayıt formu)

- **Yap:**
  1. Sol alttan **Çıkış Yap** → **Öğrenci** sekmesi → 121 ve geçici şifre.
  2. Kayıt formunda T.C. olarak `12345678901` gir → **Kaydı tamamla**.
  3. Sonra geçerli değerler: T.C. `12112112168`, IBAN `TR57 0006 1000 0000 0000 0001 21`, cep telefonu `0555 000 01 21`, üniversiteye kayıt yılı `2024` → **Kaydı tamamla**.
- **Görmelisin:** önce "T.C. kimlik numarası geçersiz." uyarısı; doğru değerlerle öğrenci ana sayfası. Form doldurulmadan başka sayfaya geçilemez.
- **Söyle:** "Öğrenci ilk girişte kayıt formunu doldurmadan sisteme giremez; T.C. ve IBAN kontrol hanesiyle doğrulanır."

## [ ] Adım 8: Aylık plan oluşturma ve tekrar görme

- **Yap:**
  1. Çıkış → Öğrenci → **103** (Zeynep) → alt menüde **Günlerim** → **Bu ay**.
  2. 9–13, 16–20 ve 23–27 Kasım haftalarının her birinde 1–3 gün seç (listeden "Tam", "Ö. önce" ya da "Ö. sonra"); birini "Ö. sonra" yap. Sarı (dersli) gün seçersen alttaki açıklama zorunlu.
  3. **Planı Onaya Gönder**. Sayfayı yenile.
  4. Kural denemesi: bir haftada 4 gün seçip göndermeyi dene.
  5. SSMS'te F5 → **7. sonuç** (bekleyen planlar). 4. sorgudaki `'101'`'i `'103'` yapıp yeniden F5 → planın günleri gerçek tarihlerle.
  6. İsteğe bağlı: 104 (Ali) ile giriş → Günlerim → **Geçmiş** → geçen ay → "Bu ayın devam kayıtları".
  7. **İzin:** 101 (Elif) ile giriş → Günlerim → **Bu ay** → yarından sonraki planlı güne dokun → kartta **İzin al** → gün "İzinli" olur, kalan hak düşer. Aynı güne dokun → **İzni geri al**. Alt menüde **İzinler**: ikisi de listede (biri "Geri alındı").
- **Görmelisin:** plan "Onay bekliyor", seçilen günler duruyor; 4 gün seçince sunucu reddeder; SSMS'te Zeynep'in planı ve günleri. İzin onay beklemeden kaydedilir; bugünkü izin geri alınamaz, ileri gününki alınır.
- **Söyle:** "Plan veritabanına kaydedildi ve tekrar açıldığında aynen görünüyor. Her ay ayrı plan; geçmiş aylar da korunuyor."
- **Not:** Plan girme günleri 15–25. Gelecek ayın planını göstermek istersen Ayarlar'da "Plan girme başlangıcı" 1, "bitişi" 28 → **Ayarları kaydet**.

## [ ] Adım 9: Onaylar

- **Yap:**
  1. Çıkış → Personel → 1001 → **Onaylar** → Aylık planlar sekmesi.
  2. Zeynep'in satırında **Çalışma tablosunu göster** → takvim → **Onaylara dön** → **Onayla**.
  3. Başka bir planda gerekçe kutusu boşken **Reddet**'e bas: plan reddedilmez, üstte "Planı reddederken gerekçe yazın." uyarısı çıkar.
  4. **Öğrenciler** → 104 Ali → detay panelinde **İzinler** → örnek izinli gün "İzinli" çipiyle. Onaylar'da izin sekmesi yok: izin onay beklemez.
  5. **Aylık planlar** → bu ay → 104 Ali satırında **Düzenle** → yarından sonraki bir günü kaldır ya da ekle (onay kutusu) → nedeni yaz → **Değişikliği kaydet**.
- **Görmelisin:** onaylanan satırda "Onaylandı" çipi; 104'ün İzinler sayfasında hak, kullanılan ve kalan; düzenleme Ayarlar > İşlem kayıtları'nda. Planı düzenlerken izinli günde seçim kutusu çıkmaz (izinli gün değiştirilemez).
- **Söyle:** "Onay ay bazında; ret gerekçesiz yapılamaz. Fakülte Yönetimi yalnız ileri günleri değiştirebilir ve nedeni kayda geçer."

## [ ] Adım 10: Ay/yıl filtresi ve raporlar

- **Yap:**
  1. **Aylık planlar** → ay: bu ay → **Göster** (20 öğrenci); ay: gelecek ay (bekleyen ve reddedilen planlar); durum: **Plan yok**. Birim: **Öğrenci İşleri** → yalnız o birim. **CSV indir** ve **Excel indir** → her öğrenci tek satır, ayın her iş günü bir sütun; Excel dosyasında sütunlar yazıya göre geniş.
  2. **Filtreli raporlar** → rapor: **Öğrenci bazında aylık çalışma** → yıl ve ay değiştir → **Göster**.
  3. Devam: **Devamsızlığı olan** → yalnız Kerem Polat kalır. Çalışma günü: **Salı** → yalnız Salı günleri sayılır.
- **Söyle:** "Asgari başarı ölçütündeki ay/yıl filtresi; aynı filtre ekrana ve CSV'ye uygulanıyor."

## [ ] Adım 11: Ay sonu dökümü, ödeme listesi ve CSV

- **Yap:**
  1. Filtreli raporlar → **Ay sonu dökümü** → 2026, Ekim → **Göster** → **CSV indir** → dosyayı Excel'de aç.
  2. Rapor: **Ödeme listesi** → 2026, Ekim → **Göster** → **CSV indir** → Excel.
  3. İstersen aynı raporu **Excel indir** ile: sütunlar yazıya göre geniş açılır.
  4. **Ayarlar** → İşlem kayıtları.
- **Görmelisin:**
  - Ekranda T.C. ve IBAN maskeli, Excel'de tam (iki raporda da).
  - Ödeme listesi sütunları: T.C. kimlik no, Ad soyad, Telefon, IBAN, Çalışma saati, Ödenecek tutar. Örnek: 49 saat → 9.625,00 TL; 14 saat → 2.750,00 TL.
  - İşlem kayıtlarında "… CSV olarak indirildi" (Excel ile indirildiyse "… Excel olarak indirildi").
- **Söyle:** "Ücret Ayarlar'da günlük, 1375 TL; tutar gerçekleşen gün × günlük ücret, her gün tam gün. Kişisel veri dışa aktarımı kayda geçiyor."

## [ ] Adım 12: Karekodla devam (telefon, hotspot gerekli; hafta içi 08:30–16:30)

- **Yap:**
  1. Bilgisayarda **`http://IP:5166/Staff/Qr`** adresini aç (localhost ile değil) → birim **Öğrenci İşleri**. Kod 30 sn'de yenilenir; istersen **Tam ekran göster**.
  2. Telefonun varsayılan tarayıcısında (iPhone'da Safari) `http://IP:5166` → Öğrenci → 101 (Elif) ile giriş. Alt menüde **QR** → **Kamerayı Aç** → kamera açılır, ekrandaki kodun fotoğrafını çek (iPhone'da "Fotoğrafı Kullan") → özet kartında **Girişi Onayla**. Olmazsa yedek yol: telefonun kamera uygulamasıyla kodu okut ve açılan bağlantıya dokun.
  3. Bilgisayarda Genel Bakış → "Çalışıyor" 1. Öğrenciler → Elif → **Devam kayıtları**.
  4. Çıkış için 30 sn sonraki yeni kodu okut.
- **Görmelisin:** girişin saati Elif'in devam kayıtlarında; aynı kod ikinci kez kabul edilmez; başka birimin kodu reddedilir.
- **Söyle:** "Kod sunucunun gizli anahtarıyla imzalı ve 30 saniyelik; ekran görüntüsü süre dolunca geçersiz."

## [ ] Adım 13: Birim yetkilisi ve sorumlu personel

- **Yap:**
  1. Çıkış → Personel → **2001** → Öğrenciler: yalnız Bilgisayar Mühendisliği öğrencileri. **Yusuf Aydemir** → **Sorumlu personel ata** → Ayşe Şahin → **Kaydet**.
  2. Çıkış → Personel → **2002** → Öğrenciler: yalnız kendi öğrencileri (Yusuf da eklendi). Bir öğrenci → **Görevler ve notlar** → **Yeni görev** kısmına görevi ve hedef tarihi yaz → **Görevi ekle**. İstersen **Not ekle** ile tarihli bir değerlendirme notu.
- **Görmelisin:** her rol yalnız kendi kapsamını görür; menüler Fakülte Yönetimi'ninkinden kısadır.
- **Söyle:** "Veri kapsamı her sorguda uygulanıyor: birim yetkilisi bölümünü, sorumlu personel kendi öğrencilerini görüyor."

## [ ] Adım 14: Kapanış

- **Yap:** [vizesunum/3-durum-raporu.md](../vizesunum/3-durum-raporu.md) (tamamlanan ve henüz geliştirilmeyen) ve [vizesunum/4-final-gelistirme-plani.md](../vizesunum/4-final-gelistirme-plani.md) belgelerini göster.
- **Söyle:** "Vize maddelerinin hepsi çalışıyor; finalde ödeme kuralının kesinleşmesi, e-posta altyapısı ve kalan iyileştirmeler var."

---

## Sunum sabahı kısa kontrol

1. Hotspot'a bağlan, bilgisayarı şarja tak, uykuyu kapat.
2. Adım 0 (testler), sonra Adım 1 (kurulum). Kurulum 09:30'dan önce bitmeli.
3. Telefondan kurulumun yazdığı adresi aç ve 101 ile giriş yapmayı dene.
4. SSMS'i aç, `ornek-sorgular.sql` açık dursun.
5. Tarayıcıda sekmeler: uygulama (1001 ile giriş yapılmış), ER resmi, durum raporu, final planı.
6. Bir şey çalışmazsa yedek: `vizesunum/ekranlar/` ve `vizesunum/diyagramlar/` içindeki PNG'ler.
