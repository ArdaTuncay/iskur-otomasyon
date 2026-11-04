# 3. Durum Raporu

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · 2026–2027 Güz · Arda Tuncay

## 3.1 Özet

Vizeye kadar istenen bütün maddeler tamamlandı. Tabloda yalnızca "tasarımı yapılmalı" ya da "ekran taslağı / veri modeli" istenen modüller de çalışır durumdadır:
- izin hakkı,
- dinamik karekodla devam,
- danışman görev ve değerlendirme,
- ay sonu dökümü,
- denetim kayıtları.

Uygulama 20 örnek öğrenci, bir bölüm başkanı ve bir danışmanla kurulur. Verinin arayüzden eklenip veritabanına yazıldığı ve tekrar görüntülendiği adım adım [5-sunum-senaryosu.md](5-sunum-senaryosu.md)'de gösterilir. Henüz geliştirilmeyenler 3.5'te, final planı [4-final-gelistirme-plani.md](4-final-gelistirme-plani.md)'dedir.

## 3.2 Temel uygulama maddeleri (vize §3)

| Vize maddesi | Durum | Nerede |
|---|---|---|
| Kullanıcı giriş ekranı ve temel rol bazlı erişim | Tamamlandı. Öğrenci ve personel sekmesi var; dört rol, her sayfa rol ve veri kapsamıyla korunur. | Giriş ([01](ekranlar/01-giris.png)); rolüne göre menü ([02](ekranlar/02-genel-bakis.png), [20](ekranlar/20-bolum-baskani-ogrenciler.png), [22](ekranlar/22-danisman-ogrenciler.png)) |
| Öğrenci profil ekranı | Tamamlandı. Profil bilgileri, birim ve danışman görünür; telefon, e-posta, IBAN ve şifre değiştirilir. | Profil ([37](ekranlar/37-profil.png)) |
| Öğrenci kayıtlarının veritabanında tutulması | Tamamlandı. Fakülte Yönetimi ekler; öğrenci ilk girişte kayıt formunu doldurur. Kayıtlar `Users`, `Students`, `ProgramPeriods` tablolarına yazılır. | Yeni öğrenci ([05](ekranlar/05-ogrenci-ekle-formu.png), [25](ekranlar/25-ogrenci-eklendi.png)), kayıt formu ([39](ekranlar/39-ilk-giris-kayit-formu.png)) |
| Öğrencinin aylık çalışma planı oluşturabilmesi | Tamamlandı. Aylık takvim: tam ve yarım gün, dersli günde açıklama, kurallar sunucuda da denetlenir. | Çalışma Planı ([32](ekranlar/32-calisma-plani-gelecek-ay.png)) |
| Planın veritabanına kaydedilmesi ve tekrar görüntülenmesi | Tamamlandı. Plan `MonthlyPlans` ve `PlanDays`'e yazılır. Öğrenci sayfayı yeniden açınca, geçmiş ayları Geçmiş sekmesinde; personel Onaylar ve Aylık planlar'da görür. | [31](ekranlar/31-calisma-plani-bu-ay.png), [40](ekranlar/40-calisma-plani-gecmis.png), [08](ekranlar/08-onaylar-aylik-planlar.png), [10](ekranlar/10-aylik-planlar-bu-ay.png) |
| Öğrenci listesinin yetkili kullanıcı ekranında görüntülenmesi | Tamamlandı. Her rol yalnız kendi kapsamındaki öğrencileri görür. | Öğrenciler ([03](ekranlar/03-ogrenciler.png)) |
| Bölüm ve danışman gibi kriterlere göre öğrenci filtreleme | Tamamlandı. Öğrenciler'de bölüm, danışman, birim, öğrenim türü ve durum filtresi; Filtreli raporlar'da yıl, ay, bölüm, danışman, öğrenci, program durumu, çalışma günü ve saati, devam, izin ve izin/devamsızlık sınırı. | [04](ekranlar/04-ogrenciler-danisman-filtresi.png), [14](ekranlar/14-filtreli-rapor-ogrenci-aylik.png) |
| Kayıt ekleme, görüntüleme ve güncelleme | Tamamlandı. Öğrenci, kullanıcı, birim ve bölüm eklenir ve düzenlenir; plan gönderilir ve düzeltilir, Fakülte Yönetimi planın ileri günlerini değiştirir; ayarlar ve profil güncellenir. | [05](ekranlar/05-ogrenci-ekle-formu.png), [06](ekranlar/06-kullanicilar.png), [07](ekranlar/07-birimler.png), [26](ekranlar/26-bolumler.png), [28](ekranlar/28-plani-duzenle.png), [19](ekranlar/19-ayarlar.png) |

## 3.3 Vize özellik tablosuna göre durum

| Özellik | Vizeye kadar istenen | Durum |
|---|---|---|
| Veritabanı ve ilişkiler | Tamamlanmalı | **Tamamlandı.** 21 tablo, 35 yabancı anahtar, 14 benzersiz indeks, ER diyagramı, 8 migration ([2-veritabani-tasarimi.md](2-veritabani-tasarimi.md)) |
| Öğrenci profili ve çalışma planı | Temel sürüm çalışmalı | **Tam sürüm çalışıyor.** Kayıt formu, profil, aylık takvim, onay ve gerekçeli ret, düzeltip yeniden gönderme, plan girme günleri, geçmiş aylar, Fakülte Yönetimi düzenlemesi |
| Rol bazlı yetkilendirme | Temel sürüm | **Tam sürüm çalışıyor.** Dört rol ve veri kapsamı; her sayfanın rol kısıtı otomatik testle denetlenir |
| Ay/yıl ve bölüm filtreleri | Temel filtreler çalışmalı | **Çalışıyor.** Filtreli raporlar (yıl, ay, bölüm, danışman, öğrenci, program durumu ve gereksinim §10'un diğer filtreleri), Aylık planlar (ay, yıl, bölüm, plan durumu), Öğrenciler (bölüm, danışman, birim, öğrenim türü, durum), Devam kayıtları (ay) |
| İzin talebi ve izin hakkı hesabı | Tasarımı yapılmalı | **Çalışıyor.** İzin, mazeret ve sağlık raporu; süre planlı günlerden hesaplanır; formda kalan hak görünür; onay ve uyarı |
| Dinamik karekodla devam | Tasarımı ve iş akışı belirlenmeli | **Çalışıyor.** 30 sn'de yenilenen imzalı kod, giriş ve çıkış, geç giriş, yetkili düzeltmesi, devamsızlık hesabı ve uyarısı |
| Danışman görev ve değerlendirme modülü | Ekran taslağı / veri modeli | **Çalışıyor.** Görev, Tamamlandı/Tamamlanmadı, tarihli değerlendirme ve not, devamsızlık bildirimi zinciri |
| Aylık son döküm ve dışa aktarma | Örnek rapor taslağı | **Çalışıyor.** Ay sonu dökümü, ödeme listesi ve 11 gereksinim raporu; ekranda tablo, aynı filtreyle CSV |
| Denetim kayıtları, yedekleme ve güvenlik | Temel tasarım | **Çalışıyor.** İşlem kayıtları; T.C./IBAN maskeleme ve erişim kaydı; hash'li şifre; form koruması (antiforgery); giriş deneme sınırı; yedekleme ve geri yükleme betikleri |

## 3.4 Tamamlanan özellikler

- **Kayıt ve profil:**
  - Öğrenci ekleme (geçici şifre); ilk giriş kayıt formu (T.C. ve IBAN kontrol hanesi, tekil T.C.).
  - Profil düzenleme, şifre değiştirme, "Şifremi unuttum" (süreli, tek kullanımlık bağlantı).
  - Birim ve danışman atama (tarihli geçmiş).
  - Personel hesapları, birimler ve bölümler (ekleme ve düzenleme).
  - Katılım dönemi, aktif/pasif durum ve ilişik kesme kararı.
- **Aylık plan:**
  - Takvim renkleri ve metinleri; tam gün, öğleden önce, öğleden sonra.
  - Kurallar: haftada 1–3 gün (yarım gün 0,5), resmî tatil, birim kontenjanı, dersli günde zorunlu açıklama, sınav haftasında en az gün aranmaz.
  - Plan girme günleri; ay bazında onay ve gerekçeli ret.
  - Bütün öğrencilerin aylık plan listesi; Fakülte Yönetimi planın ileri günlerini nedenini yazarak değiştirir.
  - Öğrencinin geçmiş ayların planları (geçmiş yıllar dahil).
- **Devam:**
  - QR ekranı (30 sn, yalnız çalışma günü ve saatinde).
  - Telefonla giriş ve çıkış; aynı aralıkta tek giriş ve tek çıkış; geç giriş ve ders saatine denk gelme işareti.
  - Yetkili düzeltmesi (neden ve düzelten kullanıcı); öğrencinin kendi devam listesi; ikisinde de ay seçici.
- **İzin ve devamsızlık:**
  - Üç talep türü, katılım dönemi başına izin hakkı, sağlık raporu ayrı; öğrenci kararı vereni ve tarihini görür.
  - Öğrencinin izin talepleri sayfası: izin hakkı ve bütün talepler, üç personel rolünde kendi kapsamıyla.
  - Devamsızlık hesabı; sınıra yaklaşan ve aşan öğrenci için uyarı.
- **Danışman ve görev:**
  - Görevler, değerlendirmeler ve notlar (silinmez).
  - Devamsızlık bildirimi: danışman → bölüm başkanı → dekanlık; sistem içi liste ve e-posta.
- **Raporlar:**
  - 11 gereksinim raporu, ay sonu dökümü ve ödeme listesi (saat ÷ 7 × günlük ücret).
  - Gereksinim §10'un bütün filtreleri: yıl, ay, bölüm, öğrenci, danışman, program başlangıç/bitiş, aktif/pasif, çalışma günü ve saati, devam, izin, görev durumu, izin hakkı ve devamsızlık sınırı.
  - Aylık özet, puantaj ve doluluk; CSV ve yazdırma (PDF).
- **Güvenlik ve işletim:**
  - Rol ve veri kapsamı; kişisel veri maskeleme ve erişim kaydı.
  - İşlem kayıtları; yedekleme ve geri yükleme betikleri.
  - Tek komutla sunum kurulumu (`kurulum.ps1`).

## 3.5 Henüz geliştirilmeyen ya da sınırlı kalanlar

| Konu | Şu anki durum | Final planındaki karşılığı |
|---|---|---|
| Uygulama içinden kamerayla QR okutma | Kod telefonun kendi kamera uygulamasıyla okutulur. Tarayıcı kamerayı yalnız HTTPS'te açar. | HTTPS ile yayın + kamera düğmesi |
| İnternette yayın | Yerel ağda çalışır (`http://bilgisayarın-IP'si:5166`) | Sunucuya kurulum, HTTPS |
| Yeni dönem oluşturma | Dönem kurulumdan gelir; tarihleri Ayarlar'dan değişir | Ayarlar'a "Yeni dönem" |
| Ödeme tutarı | Günlük ücret 1375 TL (tam gün, 7 saat; Ayarlar'da), tutar gerçekleşen saate göre orantılı | İzinli günün ödenip ödenmeyeceği İŞKUR esasına göre |
| E-posta | Bildirimler hazır. SMTP tanımlı değilse postalar `App_Data/mails` klasörüne yazılır. | Gerçek SMTP hesabı |
| SMS | Yok (Ayarlar'da pasif anahtar) | İsteğe bağlı |
| Dini bayramlar | Ayarlar'dan elle eklenir (sabit tarihli tatiller otomatik) | Yıllık hazır liste |
| Excel dosyası | CSV verilir (Excel açar; Türkçe karakterler korunur) | Gerekirse .xlsx |
| Devam düzeltmesinde saat | Vardiyanın saati yazılır (erken çıkışta da tam gün 7 saat) | Gerekirse gerçek süre |

## 3.6 Asgari başarı ölçütü

Ölçüt: test verisi eklemek, arayüzden görüntülemek, en az bir kaydı güncellemek ve ay/yıl gibi bir kritere göre filtrelemek.

| Adım | Arayüzde | Veritabanında |
|---|---|---|
| Ekleme | Fakülte Yönetimi → Öğrenciler → **Yeni öğrenci**; geçici şifre ekranda bir kez gösterilir. Öğrenci olarak **Çalışma Planı** → günleri seç → **Planı Onaya Gönder**. | `Users`, `Students`, `ProgramPeriods`, `AuditLogs`; plan için `MonthlyPlans` ve `PlanDays` |
| Görüntüleme | Öğrenciler listesi ve detay paneli; Onaylar; Aylık planlar; öğrencinin Çalışma Planı | [ornek-sorgular.sql](veritabani/ornek-sorgular.sql) 1. ve 6. sorgu |
| Güncelleme | **Bilgileri düzenle** (e-posta, telefon), **Birimi değiştir**, plan onayı ya da ret; öğrenci Profil → Bilgilerimi düzenle | İlgili satır güncellenir; birim değişikliğinde eski atama bitiş tarihiyle kalır; işlem kaydı yazılır |
| Ay/yıl filtresi | **Aylık planlar**'da ay ve yıl; **Filtreli raporlar**'da yıl ve ay (bütün yıl da seçilebilir) | 3. ve 5. sorgu (`Year`, `Month`) |

## 3.7 Testler

`tests/IskurOtomasyon.Tests` içinde 183 otomatik test (xUnit) vardır. Kapsadıkları:
- hatalı veri: kayıt, öğrenci, personel, bölüm, talep, ayar, görev ve bildirim formları,
- yetkisiz erişim: her sayfanın rol kısıtı, form koruması, veri kapsamı,
- haftalık gün sınırları ve aylık plan kuralları,
- izin hakkı ve devamsızlık hesabı,
- QR kodunun geçerliliği,
- rapor doğruluğu: ay sonu dökümü, ödeme listesi, Aylık planlar,
- örnek verinin kurallara uyması.

Veritabanı testleri geçici bir veritabanını gerçek migration'larla kurup siler. Çalıştırma: `dotnet test tests/IskurOtomasyon.Tests`.
