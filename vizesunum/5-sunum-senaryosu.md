# 5. Sunum Senaryosu

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · 2026–2027 Güz · Arda Tuncay

Yaklaşık 15–20 dakikalık gösterim. Her adımda hangi vize maddesinin karşılandığı yazılıdır. Uygulama sunum sabahı `kurulum.ps1` ile örnek veriyle kurulmuş olur. Hazırlık notları: [docs/SUNUMDA-DIKKAT.md](../docs/SUNUMDA-DIKKAT.md).

**Hesaplar**

| Numara | Kim | Sekme |
|---|---|---|
| 1001 | Fakülte Yönetimi | Personel |
| 2001 | Ahmet Demir, Bölüm Başkanı (Bilgisayar Mühendisliği) | Personel |
| 2002 | Ayşe Şahin, Danışman (Bilgisayar Mühendisliği) | Personel |
| 2003–2010 | Diğer dört bölümün başkanları (tek numara) ve danışmanları (çift numara) | Personel |
| 101 | Elif Kaya: bugün çalışma günü var (QR gösterimi) | Öğrenci |
| 103 | Zeynep Aydın: bu ay planı yok (plan oluşturma gösterimi) | Öğrenci |
| 121 | Sunumda eklenecek yeni öğrenci (kayıt formu gösterimi) | Öğrenci |

**Veritabanı için:** SQL Server Management Studio'da sunucu `(localdb)\MSSQLLocalDB`, Windows kimlik doğrulaması, veritabanı `IskurOtomasyon`; [veritabani/ornek-sorgular.sql](veritabani/ornek-sorgular.sql) açık durur.

## Akış

**1. Amaç, kapsam ve roller (1 dk)**
- Göster: [1-gereksinim-analizi-ve-sistem-tasarimi.md](1-gereksinim-analizi-ve-sistem-tasarimi.md) 1.1–1.4. Dekanlık ve fakülte sekreterliği aynı yetkilere sahip olduğu için tek rol (Fakülte Yönetimi) altında, ayrı hesaplarla çalışır.
- Karşılanan madde: 1.

**2. Veritabanı şeması ve ilişkiler (2 dk)**
- Göster: [diyagramlar/er-iliskiler.png](diyagramlar/er-iliskiler.png).
  - Öğrenci, bölüm, kullanıcı, danışman ataması ve aylık plan tabloları.
  - Birincil ve yabancı anahtarlar.
  - `MonthlyPlans (StudentId, Year, Month)` benzersizliği: farklı ay ve yıllar ayrı satırdır.
- Karşılanan madde: 2 ve sunumda istenen "şemayı açıklama".

**3. Giriş ve rol bazlı erişim (1 dk)**
- Göster: Personel sekmesi → 1001 ile giriş → Genel Bakış.
  - Bugün çalışacaklar ve bekleyen onaylar.
  - "Uyarılar"da Kerem Polat: devamsızlığa yaklaştı.
- Karşılanan madde: 3, giriş ve rol yapısı.

**4. Öğrenci listesi ve filtreler (1 dk)**
- Göster: Öğrenciler → Bölüm: Bilgisayar Mühendisliği → Danışman: Ayşe Şahin → Ara. Dört öğrenci kalır. Ada tıklayınca detay paneli açılır; T.C. ve IBAN maskelidir.
- Karşılanan madde: 3, yetkili ekranında liste ve bölüm/danışman filtresi.

**5. Kayıt ekleme ve veritabanında görme (2 dk)**
- Göster:
  1. Öğrenciler → **Yeni öğrenci** → numara 121, ad, e-posta, bölüm Bilgisayar, 1. Öğretim → Kaydet.
  2. Geçici şifre bir kez gösterilir; not alınır.
  3. **Öğrenciye git** ile listede ve detayda görünür.
  4. SSMS'te 6. sorgu: yeni satır `Users` ve `Students`'ta, işlem kaydı `AuditLogs`'ta.
- Karşılanan madde: asgari başarı ölçütünde ekleme ve görüntüleme; arayüzden veritabanına giden işlem.

**6. Güncelleme (1 dk)**
- Göster:
  1. Aynı öğrencinin detayında **Birim ata** → bir birim seç → Kaydet. Birimi olan öğrencide bağlantının adı **Birimi değiştir**'dir.
  2. **Bilgileri düzenle** → telefon → Kaydet.
  3. SSMS'te 1. sorgu: birim görünür. Birim yeniden değiştirilirse eski atama bitiş tarihiyle `UnitAssignments`'ta kalır.
- Karşılanan madde: asgari başarı ölçütünde güncelleme.

**7. İlk giriş kayıt formu (1 dk)**
- Göster:
  1. Çıkış → Öğrenci sekmesi → 121 ve geçici şifre ile giriş. Kayıt formu açılır; başka sayfaya geçilemez.
  2. Önce geçersiz bir T.C. (12345678901) gir; "T.C. kimlik numarası geçersiz." uyarısını göster.
  3. Sonra geçerli örnek değerlerle ([docs/SUNUMDA-DIKKAT.md](../docs/SUNUMDA-DIKKAT.md) > Gösterim için hazır değerler) tamamla.
- Karşılanan madde: öğrenci kaydı iş akışı, doğrulama.

**8. Aylık çalışma planı oluşturma ve tekrar görüntüleme (2 dk)**
- Göster:
  1. Çıkış → 103 Zeynep → Günlerim (Çalışma Planı). Plan girme günleri içindeyse "Gelecek ay", değilse "Bu ay" (kalan günler).
  2. Haftada 1–3 gün seç; birini öğleden sonra yap → **Planı Onaya Gönder**.
  3. Sayfa yeniden açılınca plan "Onay bekliyor" ve seçilen günlerle görünür.
  4. SSMS'te 7. sorgunun ikinci kısmı (bekleyen planlar): plan `MonthlyPlans`'ta. 4. sorguda numarayı `103` yaparak günleri de göster.
  5. Kural göstermek için haftada 4 gün seçmeyi dene; sunucu reddeder.
  6. **Geçmiş** sekmesi: öğrencinin önceki aylardaki planları (104 Ali ile giriş yapılırsa geçen ayın onaylı planı ve o ayın devam kayıtları).
- Karşılanan madde: 3, plan oluşturma, kaydetme ve tekrar görüntüleme; aynı öğrencinin farklı aylarının ayrı tutulması.

**9. Onay (1 dk)**
- Göster:
  1. 1001 → Onaylar → Zeynep'in planı → **Onayla**.
  2. Mert'in planında dersli gün ve öğrencinin açıklaması görünür. Reddederken gerekçe zorunludur.
  3. İzin / Mazeret sekmesinde Zeynep'in izin talebi görünür; hakkı aşan talepte satırda sarı uyarı çıkar, kararı yine personel verir. Onaylanınca Zeynep'in Taleplerim listesinde kararı veren ve tarih görünür.
  4. Aylık planlar → bu ay → 104 Ali → **Düzenle**: yarından sonraki bir günü değiştir, nedeni yaz → **Değişikliği kaydet**. Geçmiş günler değişmez; aynı haftalık sınır geçerlidir.
- Karşılanan madde: plan ve izin iş akışı; kayıt güncelleme.

**10. Ay/yıl filtresi (1 dk)**
- Göster:
  1. Aylık planlar → bu ay: 20 öğrenci, durumları ve günleri.
  2. Ay: gelecek ay → bekleyen ve reddedilen planlar.
  3. Durum: Plan yok → plan girmeyen öğrenciler.
  4. Filtreli raporlar → "Öğrenci bazında aylık çalışma" → yıl ve ay değiştir. Devam: "Devamsızlığı olan" seçilince Kerem Polat kalır; Çalışma günü "Salı" seçilince yalnız Salı günleri sayılır.
- Karşılanan madde: asgari başarı ölçütünde ay/yıl filtresi.

**11. Ay sonu dökümü ve dışa aktarma (1 dk)**
- Göster: Filtreli raporlar → **Ay sonu dökümü** (ekranda T.C./IBAN maskeli) → **CSV indir** → Excel'de aç (tam hâli). Aynısı **Ödeme listesi** için: ad soyad, telefon, IBAN, çalışma saati, ödenecek tutar (T.C. yok).
- Karşılanan madde: aylık son döküm ve dışa aktarma.

**12. Dinamik karekodla devam (2 dk, yalnız hafta içi 08:30–16:30)**
- Göster:
  1. QR Ekranı → birim **Öğrenci İşleri**; kod 30 sn'de yenilenir.
  2. Telefonla 101 Elif olarak giriş yap, kamerayla kodu okut → giriş kaydı.
  3. Genel Bakış'ta "Çalışıyor 1".
  4. Öğrenciler → Elif → Devam kayıtları.
  5. Kodun ekran görüntüsü 30 sn sonra geçersizdir.
- Karşılanan madde: devam tasarımı ve iş akışı.

**13. Bölüm başkanı ve danışman (1 dk)**
- Göster:
  1. 2001 ile giriş: yalnız Bilgisayar Mühendisliği öğrencileri görünür. Yusuf Aydemir → **Danışman ata** → Ayşe Şahin.
  2. 2002 ile giriş: yalnız kendi öğrencileri görünür (Yusuf da eklendi). Bir öğrenciye **Görevler ve notlar** → yeni görev.
- Karşılanan madde: rol bazlı veri kapsamı, danışman ataması, görev modülü.

**14. Kapanış (1 dk)**
- Göster: [3-durum-raporu.md](3-durum-raporu.md) (tamamlanan ve henüz geliştirilmeyen) ve [4-final-gelistirme-plani.md](4-final-gelistirme-plani.md).
- Karşılanan madde: 4, durum raporu ve final planı.

## Kısa sürüm (5–7 dk)

Süre kısıtlıysa vize belgesindeki asgari başarı ölçütünü (ekleme, görüntüleme, güncelleme, ay/yıl filtresi) ve şemayı gösteren adımlar:

1. ER diyagramı ve `MonthlyPlans (StudentId, Year, Month)` benzersizliği (adım 2, 1 dk).
2. 1001 ile giriş → Öğrenciler → bölüm ve danışman filtresi (adım 4, 30 sn).
3. **Yeni öğrenci** 121 → listede görünür → SSMS 6. sorgu (adım 5, 1,5 dk).
4. **Birim ata** ve **Bilgileri düzenle** (adım 6, 1 dk).
5. 103 Zeynep → plan gönder → sayfada tekrar görünür → 1001 Onaylar → **Onayla** (adım 8–9, 1,5 dk).
6. Aylık planlar → ay ve yıl değiştir; Filtreli raporlar → ay sonu dökümü ve CSV (adım 10–11, 1 dk).
7. Kapanış: durum raporu ve final planı (adım 14, 30 sn).
