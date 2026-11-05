# 1. Gereksinim Analizi ve Sistem Tasarımı

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu · Selçuk Üniversitesi Teknoloji Fakültesi · 2026–2027 Güz · Arda Tuncay

Bu belge vize teslim esaslarının 1. maddesini karşılar. Gereksinimin her maddesinin sistemde nasıl karşılandığı ayrıntılı olarak [docs/GEREKSINIM-ANALIZI.md](../docs/GEREKSINIM-ANALIZI.md)'de anlatılır.

## 1.1 Sistemin amacı

Teknoloji Fakültesi'nde İŞKUR programına katılan öğrencilerin süreçlerini tek bir web uygulamasında yönetmek. Kapsanan süreçler: kayıt, aylık çalışma planı, karekodla devam, izin hakkı, danışman ve görev takibi, aylık döküm ve raporlar.

Sistem yalnızca bilgi girişi yapılan bir uygulama değildir:
- Bütün veriler ilişkisel bir veritabanında tutulur. Geçmiş aylar ve yıllar kaybolmaz.
- Her kullanıcı yalnızca yetkisi olan öğrencilerin verisini görür.
- Kuralları sistem denetler: haftalık gün sınırı, resmî tatil, birim kontenjanı, izin hakkı, devamsızlık sınırı. İdari kararları ise (onay, ret, ilişik kesme) yetkili kişi verir; sistem yalnızca uyarır.
- Raporlar yıl, ay, bölüm, danışman, öğrenci ve program durumuna göre süzülür ve CSV (Excel) olarak alınır.

## 1.2 Kapsam

**Kapsamdaki süreçler**

| Süreç | Sistemde karşılığı |
|---|---|
| Öğrenci kaydı ve profil | Fakülte Yönetimi öğrenciyi ekler. Öğrenci ilk girişte kayıt formunu doldurur. Birim ve danışman sonradan atanır. Katılım dönemleri ve aktif/pasif durum tutulur. |
| Aylık çalışma planı | Takvimden gün seçimi (tam gün, öğleden önce, öğleden sonra). Kural kontrolleri yapılır. Plan ay bazında onaylanır ya da gerekçeyle reddedilir. |
| Danışman ataması ve görevler | Bölüm başkanı danışman atar. Danışman görev verir, değerlendirir ve tarihli not yazar. |
| İzin ve devamsızlık | İzin, mazeret ve sağlık raporu talebi verilir; izin hakkı hesaplanır. Devamsızlık hesaplanır, sınıra yaklaşınca uyarı çıkar. Devamsızlık bildirimi danışmandan bölüm başkanına, oradan dekanlığa gider. |
| Devam takibi | Birimdeki ekranda 30 saniyede yenilenen QR gösterilir; öğrenci telefonuyla okutarak giriş ve çıkış yapar. Yetkili düzeltme yapabilir. |
| Raporlama | 13 filtreli rapor vardır: 11 gereksinim raporu, ay sonu dökümü ve ödeme listesi. Ayrıca aylık özet, ekranda tablo ve aynı filtreyle CSV alınabilir. |
| Güvenlik ve denetim | Şifreler hash'li saklanır. Erişim rol ve veri kapsamıyla sınırlıdır. T.C. ve IBAN maskelenir. İşlemler kayda geçer, yedekleme betikleri vardır. |

**Kapsam dışı:** ödemenin bankaya aktarılması (sistem yalnızca ödeme listesini verir), SMS bildirimi, ayrı bir mobil uygulama (öğrenci telefon tarayıcısından kullanır), İŞKUR'un kendi sistemleriyle bağlantı.

**Teknoloji:**
- ASP.NET Core MVC (.NET 10) ve Razor görünümleri,
- Entity Framework Core (Code First ve migration),
- SQL Server,
- cookie ile oturum,
- sunucuda QRCoder ile QR üretimi,
- CSV dışa aktarma.

## 1.3 Kullanıcı rolleri

Teslim esaslarındaki beş kullanıcı türü sistemde dört rolle karşılanır. Kişi başına tek rol vardır.

| Kullanıcı türü | Sistemdeki rol | Gördüğü öğrenciler |
|---|---|---|
| Öğrenci | Öğrenci | Yalnız kendisi |
| Danışman öğretim elemanı | Danışman | Güncel olarak kendisine atanmış öğrenciler |
| Bölüm başkanı | Bölüm Başkanı | Kendi bölümünün öğrencileri |
| Fakülte sekreterliği | Fakülte Yönetimi | Bütün öğrenciler |
| Dekanlık | Fakülte Yönetimi | Bütün öğrenciler |

- **Dekanlık ve fakülte sekreterliği neden tek rol:** gereksinim belgesinde (§2.1) iki birimin yetkileri aynıdır. İki birim için ayrı ayrı hesaplar açılır (Kullanıcılar ekranı); hesaplar aynı rolü taşır.
- **Bölüm başkanı danışman olarak da atanabilir.** O zaman o öğrenci için danışman işlemlerini de yapar.
- **Yetki iki katmanlıdır.** Her sayfa rolle korunur. Rolün içinde de veri kapsamı uygulanır: bölüm başkanı başka bölümün, danışman başka danışmanın öğrencisini adresi değiştirerek bile açamaz. Kapsam tek bir sınıfta (`StudentScope`) tanımlıdır.
- **Kişisel veri:** T.C. kimlik no ve IBAN'ın tam hâlini yalnız öğrencinin kendisi ve Fakülte Yönetimi görür; listelerde maskelidir (`*******0162`). Tam hâlin görüntülenmesi, değiştirilmesi ve dışa aktarılması işlem kaydına yazılır.

## 1.4 Rollerin yapabildiği işlemler

**Öğrenci**
- İlk girişte kayıt formunu doldurur: T.C., IBAN, telefon, e-posta, üniversiteye kayıt yılı. Form doldurulmadan başka sayfaya geçilemez.
- Profilini görür. Telefon, e-posta ve IBAN'ı değiştirir, şifresini değiştirir.
- Ders programını CSV ile yükler. Dersi çalışma saatine denk gelen günler takvimde sarı görünür.
- Aylık çalışma planını takvimden girer ve onaya gönderir; reddedilirse gerekçeyi görüp düzeltir. Geçmiş ayların planlarını (geçmiş yıllar dahil) ayrı sekmede görür.
- Birimdeki QR'ı okutarak giriş ve çıkış yapar.
- İzin, mazeret ya da sağlık raporu talebi gönderir. Kullanılan, bekleyen ve kalan izin hakkını formda görür; taleplerinin durumunu, kararı vereni ve karar tarihini izler.
- Devam kayıtlarını (ay seçerek, geçmiş aylar dahil), planlanan ve gerçekleşen saatini, danışmanın verdiği görevleri görür.

**Danışman öğretim elemanı**
- Kendisine atanmış öğrencilerin çalışma günlerini, saatlerini, devam durumunu, izin hakkını ve izin taleplerini görür.
- Görev atar (başlık, açıklama, atanma ve hedef tarih). Görevi Tamamlandı ya da Tamamlanmadı olarak işaretler, tarihli değerlendirme notu yazar; eski değerlendirmeler silinmez.
- Öğrencinin gelmediği günleri bölüm başkanına bildirir.
- Öğrencilerinin aylık planlarını ve raporlarını görür.

**Bölüm başkanı**
- Bölümündeki bütün öğrencileri görür.
- Danışman atar ve değiştirir; önceki atamalar geçmişte kalır.
- Danışmanlardan gelen devamsızlık bildirimini dekanlığa iletir ya da sonuç notuyla kapatır.
- Görev, not, devam kayıtlarını ve izin taleplerini okur. Bölümünün aylık planlarını ve raporlarını alır.

**Fakülte Yönetimi (Dekanlık, Fakülte Sekreterliği)**
- Öğrenciyi ekler; geçici şifre ekranda bir kez gösterilir. Öğrenci bilgilerini düzenler ve birim atar.
- Öğrenciyi programdan çıkarır ya da yeniden başlatır. İlişik kesme kararını gerekçesiyle kaydeder.
- Bölüm başkanı, danışman ve Fakülte Yönetimi hesaplarını açar.
- Birimleri ve günlük kontenjanlarını yönetir; bölüm ekler ve bölüm adını düzeltir.
- Aylık planları ve izin taleplerini onaylar ya da gerekçeyle reddeder. Gerekirse planın ileri günlerini nedenini yazarak değiştirir.
- Birimdeki QR ekranını açar ve devam kaydını nedenini yazarak düzeltir.
- Bütün öğrencilerin aylık planlarını, raporları, ay sonu dökümünü ve ödeme listesini alır.
- Ayarları yönetir:
  - dönem ve sınav tarihleri,
  - haftalık gün sınırları ve çalışma saatleri,
  - plan girme günleri,
  - izin hakkı ve devamsızlık sınırı,
  - günlük ücret,
  - tatiller ve bildirimler.

## 1.5 İş akışları

Şemalarda baklava kararı, silindir veritabanına yazılan kaydı gösterir. Kaynakları [diyagramlar/is-akislari.html](diyagramlar/is-akislari.html) dosyasındadır; tarayıcıda açılınca çizilir.

### 1. Öğrenci kaydı ve birim ataması
Fakülte Yönetimi öğrenciyi numara, ad, e-posta, bölüm ve öğrenim türüyle ekler. Bölümü Fakülte Yönetimi seçer, çünkü bölüm başkanının hangi öğrencileri göreceğini bölüm belirler. Öğrenci ilk girişte kayıt formunu doldurur. T.C. ve IBAN'ın kontrol haneleri doğrulanır, T.C. tekildir. Birim ataması tarihli geçmiş olarak tutulur.

![Öğrenci kaydı iş akışı](diyagramlar/akis-1.png)

### 2. Aylık çalışma planı
Her ay için ayrı plan vardır. Gelecek ayın planı Ayarlar'daki plan girme günlerinde girilir (varsayılan her ayın 15–25'i).

Takvim renkleri:
- yeşil: uygun ya da seçili gün,
- kırmızı: tatil ya da kontenjanı dolu gün,
- sarı: dersli gün; seçilirse açıklama zorunludur,
- gri: dönem dışı ya da geçmiş gün.

Haftada 1–3 gün kuralı sunucuda da denetlenir; yarım gün 0,5 sayılır, sınav haftalarında en az gün aranmaz. Onay ay bazındadır. Reddedilen plan gerekçesiyle öğrenciye döner; öğrenci plan girme günlerini beklemeden düzeltip yeniden gönderir. Fakülte Yönetimi gerekirse planın yalnız ileri günlerini aynı kurallarla değiştirir; değişiklik nedeniyle kayda geçer.

![Aylık çalışma planı iş akışı](diyagramlar/akis-2.png)

### 3. Danışman ataması
Danışmanı bölüm başkanı atar. Danışman öğrencinin bölümünden olmalı, rolü de Danışman ya da Bölüm Başkanı olmalıdır. Değişiklikte eski atamaya bitiş tarihi yazılır, yeni satır açılır; geçmiş silinmez.

![Danışman ataması iş akışı](diyagramlar/akis-3.png)

### 4. İzin talebi ve izin hakkı
İzin hakkı katılım dönemi başına 10 gündür (Ayarlar'dan değişir). Hakkından talep aralığındaki planlı çalışma günleri düşer; tatil ve plansız gün düşmez. Sağlık raporu haktan düşmez, ayrı gösterilir. Hakkı aşan talepte onay ekranında uyarı çıkar; kararı Fakülte Yönetimi verir.

![İzin iş akışı](diyagramlar/akis-4.png)

### 5. Dinamik karekodla devam takibi
QR'ın içinde imzalı ve süreli bir değer vardır. Kod yalnız çalışma günü ve saatinde üretilir ve süre dolunca geçersizdir.

Okutmada sunucu şunları denetler:
- öğrenciyi, birimi ve kodun süresini,
- bugünün onaylı plan gününü,
- aynı aralıkta (gün ya da yarım gün) önceden giriş ya da çıkış yapılıp yapılmadığını.

Devamsızlık tabloda tutulmaz. Onaylı planlı gün, giriş yok, tatil ya da onaylı izin değil koşullarıyla hesaplanır.

![Devam takibi iş akışı](diyagramlar/akis-5.png)

### 6. Raporlama
Rapor ekranında ve CSV'de aynı filtreler aynı biçimde uygulanır. Ay sonu dökümü (T.C. ve IBAN) ve ödeme listesi (IBAN) kişisel veri içerdiği için yalnız Fakülte Yönetimi'ndedir: ekranda maskeli, CSV'de tamdır ve her indirme işlem kaydına yazılır.

![Raporlama iş akışı](diyagramlar/akis-6.png)

## 1.6 Temel ekranlar

İlk ekran taslakları projenin [design/screens/](../design/screens/) klasöründedir (öğrenci ve personel tarafı, 14 ekran). Taslağı olmayan yeni ekranlar aynı tasarım diliyle yapıldı: aynı renkler, kart, çip, tablo ve filtre çubuğu. Bunlar:
- kayıt formu ve aylık takvim,
- Kullanıcılar, Aylık planlar, Bildirimler,
- görevler ve Filtreli raporlar.

Aşağıdaki görüntüler çalışan uygulamadan örnek veriyle alındı ([ekranlar/](ekranlar/)). Öğrenci ekranları telefona göre tasarlandığı için telefon boyutundadır.

**Ortak ve öğrenci ekranları**

| Ekran | Ne yapılır | Görüntü |
|---|---|---|
| Giriş | Öğrenci ya da personel sekmesi, numara ve şifre; "Şifremi unuttum" | [01-giris](ekranlar/01-giris.png) |
| İlk giriş kayıt formu | T.C., IBAN, telefon, e-posta, kayıt yılı; doldurulmadan başka sayfaya geçilmez | [39-ilk-giris-kayit-formu](ekranlar/39-ilk-giris-kayit-formu.png) |
| Ana Sayfa | Bugünün durumu, QR ile giriş, haftanın günleri, bu ay çalışılan saat, son hareketler | [30-ogrenci-ana-sayfa](ekranlar/30-ogrenci-ana-sayfa.png) |
| Çalışma Planı | Aylık takvim: bu ayın onaylı planı ve gelecek ayın planını girme (reddedilen plan her zaman düzeltilir); Geçmiş sekmesinde önceki aylar | [31](ekranlar/31-calisma-plani-bu-ay.png), [32](ekranlar/32-calisma-plani-gelecek-ay.png), [40 geçmiş](ekranlar/40-calisma-plani-gecmis.png) |
| QR ile giriş/çıkış | Okutma yönergesi, çalışma saati, son hareketler; kod okutulunca açılan sayfada işlem onaylanır | [33-qr-okutma](ekranlar/33-qr-okutma.png) |
| İzin / Mazeret | Talep formu, izin hakkı özeti; taleplerim (başvuru tarihi, kararı veren ve tarihi) | [34-izin-mazeret](ekranlar/34-izin-mazeret.png) |
| Devam kayıtlarım | Ay seçici; gün gün giriş/çıkış, planlanan ve gerçekleşen saat | [35-devam-kayitlarim](ekranlar/35-devam-kayitlarim.png) |
| Görevlerim | Danışmanın verdiği görevler ve durumları | [36-gorevlerim](ekranlar/36-gorevlerim.png) |
| Profil | Bilgiler, birim, danışman; bilgileri ve şifreyi değiştirme | [37-profil](ekranlar/37-profil.png) |
| Ders Programı | CSV ile ders programı yükleme | [38-ders-programi](ekranlar/38-ders-programi.png) |

**Fakülte Yönetimi ekranları**

| Ekran | Ne yapılır | Görüntü |
|---|---|---|
| Genel Bakış | Bugün çalışacaklar, gelenler, bekleyen onaylar, devamsızlık ve izin uyarıları | [02-genel-bakis](ekranlar/02-genel-bakis.png) |
| Öğrenciler | Arama; birim, bölüm, danışman, öğrenim türü ve durum filtreleri; seçili öğrencinin detayı | [03](ekranlar/03-ogrenciler.png), [04 danışman filtresi](ekranlar/04-ogrenciler-danisman-filtresi.png) |
| Öğrenci ekle / düzenle | Numara, ad, e-posta, bölüm, öğrenim türü; geçici şifre bir kez gösterilir | [05](ekranlar/05-ogrenci-ekle-formu.png), [25](ekranlar/25-ogrenci-eklendi.png) |
| Kullanıcılar | Bölüm başkanı, danışman ve Fakülte Yönetimi hesapları | [06-kullanicilar](ekranlar/06-kullanicilar.png) |
| Birimler | Birimler ve günlük kontenjan | [07-birimler](ekranlar/07-birimler.png) |
| Bölümler | Bölümler, bölüm başkanları ve aktif öğrenci sayısı; yeni bölüm ve ad düzeltme | [26-bolumler](ekranlar/26-bolumler.png) |
| Onaylar | Aylık planlar ve izin/mazeret talepleri: onayla, gerekçeyle reddet, bugünün kararını geri al | [08](ekranlar/08-onaylar-aylik-planlar.png), [09](ekranlar/09-onaylar-izin-mazeret.png) |
| Aylık planlar | Seçilen ayda bütün öğrencilerin planları: durum, gün ve saat; "Çalışma tablosunu göster" ile öğrencinin takvimi; ay/yıl, bölüm, durum filtreleri; "Düzenle" | [10](ekranlar/10-aylik-planlar-bu-ay.png), [11](ekranlar/11-aylik-planlar-gelecek-ay.png), [29](ekranlar/29-calisma-tablosu.png) |
| Planı düzenle | Öğrencinin takvimi; yalnız ileri günler, aynı kurallar, değişiklik nedeni | [28](ekranlar/28-plani-duzenle.png) |
| QR Ekranı | Birimde gösterilen, 30 sn'de yenilenen kod; çalışma saati dışında kapalı | [12](ekranlar/12-qr-ekrani.png), [12 saat dışı](ekranlar/12-qr-ekrani-saat-disi.png) |
| Raporlar | Bu ayın özeti, puantaj, doluluk; Excel (CSV) ve PDF (yazdır) | [13-raporlar](ekranlar/13-raporlar.png) |
| Filtreli raporlar | 13 rapor; yıl, ay, bölüm, danışman, öğrenci, program durumu, çalışma günü ve saati, devam, izin, izin/devamsızlık sınırı; CSV | [14](ekranlar/14-filtreli-rapor-ogrenci-aylik.png), [15 ay sonu dökümü](ekranlar/15-ay-sonu-dokumu.png), [16 ödeme listesi](ekranlar/16-odeme-listesi.png) |
| Devam kayıtları | Öğrencinin gün gün girişleri (ay seçerek); nedeniyle düzeltme | [17-devam-kayitlari](ekranlar/17-devam-kayitlari.png) |
| Bildirimler | Dekanlığa iletilen devamsızlık bildirimleri | [18-bildirimler](ekranlar/18-bildirimler.png) |
| Ayarlar | Dönem, çalışma kuralları, izin ve devamsızlık sınırları, tatiller, bildirimler, işlem kayıtları | [19-ayarlar](ekranlar/19-ayarlar.png) |

**Bölüm başkanı ve danışman ekranları**

| Ekran | Ne yapılır | Görüntü |
|---|---|---|
| Öğrenciler (bölüm başkanı) | Yalnız kendi bölümü; menüde Öğrenciler, Aylık planlar, Bildirimler, Filtreli raporlar | [20](ekranlar/20-bolum-baskani-ogrenciler.png) |
| Danışman ata | Bölümün danışmanlarından seçim; önceki atama geçmişte kalır | [21](ekranlar/21-bolum-baskani-danisman-ata.png) |
| İzin talepleri | Öğrencinin izin hakkı özeti ve bütün talepleri; üç personel rolü, salt okunur | [27](ekranlar/27-izin-talepleri.png) |
| Öğrenciler (danışman) | Yalnız güncel olarak atanmış öğrenciler | [22](ekranlar/22-danisman-ogrenciler.png) |
| Görevler ve notlar | Görev ver, değerlendir, tarihli not | [23](ekranlar/23-danisman-gorevler-ve-notlar.png) |
| Devamsızlık bildirimi | Tarih aralığı ve açıklamayla bölüm başkanına bildirim | [24](ekranlar/24-danisman-devamsizlik-bildirimi.png) |

## 1.7 Vize sonrasında geliştirilecek özellikler

Vize tablosundaki özelliklerin hepsi çalışır durumdadır (bkz. [3-durum-raporu.md](3-durum-raporu.md)). Vize sonrasında yapılacaklar:

1. Uygulamayı HTTPS ile bir sunucuda yayına almak ve QR'ın uygulama içinden kamerayla okutulmasını sağlamak. Tarayıcı kamerayı yalnız HTTPS'te açar; şu an kod telefonun kendi kamera uygulamasıyla okutuluyor.
2. Yeni dönem oluşturma ekranı. Şu an dönemler kurulumdan geliyor; Ayarlar'da tarihleri değiştirilebiliyor.
3. Ödeme tutarı kuralının İŞKUR esaslarına göre kesinleştirilmesi: izinli gün ödenir mi. Şu an ücret günlük (tam gün 7 saat 1375 TL, Ayarlar'da); tutar gerçekleşen saate göre orantılı hesaplanıyor.
4. Gerçek e-posta sunucusu (SMTP) ile bildirimlerin gönderilmesi; isteğe bağlı SMS.
5. Dini bayramların her yıl için hazır listeden eklenmesi. Şu an Ayarlar'dan elle ekleniyor.

Ayrıntılar ve takvim: [4-final-gelistirme-plani.md](4-final-gelistirme-plani.md).
