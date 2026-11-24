# Kullanım Kılavuzu

Teknoloji Fakültesi İŞKUR Öğrenci Çalışma Takip Otomasyonu. Kılavuzun bölümleri:

1. Kurulum
2. Giriş
3–6. Rol rol kullanım
7. Yedekleme
8. Sık karşılaşılan durumlar

Kuralların nedenleri `docs/GEREKSINIM-ANALIZI.md`'de, tablolar `docs/VERITABANI.md`'dedir.

## 1. Kurulum

**Gerekenler:** .NET 10 SDK, SQL Server LocalDB (ya da SQL Server Express). Ek paket kurulumu gerekmez; NuGet paketleri ilk derlemede iner.

### Geliştirme ortamı

Bütün komutlar proje kökünde (`IskurOtomasyon` klasörü) çalıştırılır.

1. `appsettings.Development.example.json` dosyasını `appsettings.Development.json` adıyla kopyalayın. Bağlantı dizesi LocalDB için hazırdır; şifre alanlarını doldurun (en az 4 karakter).
2. Veritabanını kurun: `dotnet ef database update`.
3. Uygulamayı başlatın: `dotnet run --launch-profile http`. Adres: http://localhost:5166.

İlk açılışta şunlar kendiliğinden eklenir:

- ayarlar, bölümler, birimler ve aktif dönem,
- dönemin içine düşen sabit tarihli resmî tatiller (29 Ekim, 1 Ocak, 23 Nisan, 1 Mayıs, 19 Mayıs, 15 Temmuz, 30 Ağustos); Ramazan ve Kurban bayramının tarihi her yıl değiştiği için onları Ayarlar > Tatil / muafiyet günü ekle ile siz eklersiniz,
- ilk personel hesabı,
- örnek veri (açıksa): 101–120 numaralı 20 öğrenci (hepsinin kayıt formu dolu, şifreleri aynı: `Setup:SamplePassword`), her bölüme bir birim yetkilisi (2001, 2003, 2005, 2007, 2009) ve bir sorumlu personel (2002, 2004, 2006, 2008, 2010).

### Sunum / demo (ağdan, telefonla)

1. `appsettings.Production.example.json` dosyasını `appsettings.Production.json` adıyla kopyalayın.
2. `BURAYA-...` yer tutucularını doldurun: QR anahtarı, personel ve örnek öğrenci şifreleri. İlk personelin e-posta adresi `Setup:StaffEmail`'dir.
3. Sunum günü sabahı kurulumu çalıştırın:

   ```
   powershell -ExecutionPolicy Bypass -File .\kurulum.ps1
   ```

   Betik şunları yapar:
   - çalışan uygulamayı durdurur,
   - veritabanını silip yeniden kurar,
   - `App_Data`'yı temizler,
   - telefonların açacağı adresleri yazar,
   - uygulamayı `http://0.0.0.0:5166` ile başlatır.

   Örnek öğrencinin "bugün" onaylı günü kurulum gününe göre hesaplanır.

   OBİS'li mod için: `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1 -Mod Obis`. İki modun veritabanı ayrıdır; biri kurulunca öteki bozulmaz. OBİS'li modda herkesin şifresi sahte OBİS şifresidir (`Obis:FakePassword`, yoksa örnek öğrenci şifresi).

Şifreler ve QR anahtarı yalnız bu iki ayar dosyasındadır. İki dosya da `.gitignore`'dadır, repoya girmez.

**Testler:** `dotnet test tests/IskurOtomasyon.Tests`. Veritabanı testleri LocalDB'de geçici veritabanı açıp siler.

## 2. Giriş

Sistem iki modda çalışabilir (24 Kasım). **Kayıtlı mod**da şifreler sistemdedir (aşağıdaki maddeler). **OBİS'li mod**da herkes numarası ve **Selçuk OBİS şifresiyle** girer: Şifremi unuttum ve Şifre değiştir yoktur (şifre OBİS'te değişir); Fakülte Yönetimi kişiyi yalnız numarasını yazıp **OBİS'ten getir** ile ekler; öğrenci ilk girişte yalnız IBAN'ını yazar. Gerçek OBİS bağlantısı gelene kadar OBİS'li mod örnek (sahte) OBİS verisiyle çalışır.

- Giriş sayfasında **Öğrenci** ya da **Personel** seçilir. Fakülte Yönetimi, birim yetkilisi ve sorumlu personel "Personel" ile girer; rol hesaptan anlaşılır.
- Öğrenci, öğrenci numarası ve geçici şifresiyle ilk kez girdiğinde **kayıt formunu** doldurmadan başka sayfaya geçemez.
- **Şifremi unuttum:** e-postaya 30 dakika geçerli, tek kullanımlık bir bağlantı gider. SMTP ayarlı değilse mail `App_Data/mails` klasörüne `.eml` olarak yazılır.
- Şifre değiştirme: öğrenci Profil'den, personel yan menünün altından değiştirir.

## 3. Öğrenci

Alt menü sekmeleri: Ana Sayfa, Günlerim (Çalışma Planı), QR, İzinler, Profil.

1. **Kayıt formu (ilk giriş):** T.C. kimlik no, IBAN, cep telefonu, e-posta, üniversiteye kayıt yılı. T.C. ve IBAN'ın kontrol haneleri denetlenir.
2. **Ders programı** (Profil > Ders programım): ders programını CSV ile yükleyin. Çalışma saatiyle çakışan günler takvimde sarı görünür.
3. **Çalışma planı** (Günlerim):
   - "Bu ay", "Gelecek ay" ve "Geçmiş" arasında geçilir. Gelecek ayın planı her ayın 15'i–25'i arasında girilir ve düzeltilir.
   - "Geçmiş" sekmesi önceki ayların planlarını (geçmiş yıllar dahil) listeler; bir aya dokununca o ayın takvimi değiştirilemez biçimde açılır.
   - Çalışacağınız günün kutusunu işaretleyin (her gün tam gün, 09:00–16:00). Haftada en az 1, en fazla 3 gün.
   - Kırmızı günler (tatil, kontenjanı dolu) seçilemez. Sarı (dersli) bir gün seçtiyseniz nedenini açıklama alanına yazın.
   - İŞKUR boyunca en fazla 140 gün çalışılır (sabit İŞKUR kuralı); kartta kalan gün yazar (gerçekleşen ve planlı günler, önceki yıllar dahil). Sınırı aşan plan gönderilemez.
   - "Planı Onaya Gönder" ile plan onaya gider. Reddedilirse gerekçe sayfada görünür; planı düzeltip yeniden gönderin. Reddedilen plan plan girme günlerinin dışında da düzeltilebilir.
4. **QR ile giriş/çıkış:** alt menüde **QR** → **Kamerayı Aç**'a basın, birimdeki ekranda gösterilen kodun fotoğrafını çekin ve açılan özette işlemi onaylayın (telefonun kendi kamera uygulamasıyla okutmak da olur). İlk okutma giriş, sonraki çıkıştır; kod 30 saniyede bir yenilenir. Yalnız onaylı plan gününüzde ve çalışma saatlerinde çalışır.
5. **İzin:**
   - Günlerim'de onaylı planınızın bugünkü ya da sonraki bir çalışma gününe dokunun; takvimin altında o günün kartı açılır → **İzin al**. İzin onay beklemez, hemen hakkınızdan 1 gün düşer.
   - İzinli gün takvimde gri ve kesik çerçeveli "İzinli" yazar. Gün gelmeden aynı güne dokunup **İzni geri al** diyebilirsiniz.
   - Kalan hakkınız yetmiyorsa, gün geçmişse, o gün giriş yaptıysanız ya da ayın izinsiz kalan son çalışma günüyse (sigorta için ayda en az 1 gün çalışılır) izin alınamaz; kart nedenini yazar.
   - **İzinler** sekmesi: izin hakkı (hak, kullanılan, kalan) ve bütün izinleriniz, geri alınanlar dahil.
6. **Profil:** bilgileriniz, birim ve sorumlu personeliniz. "Bilgilerimi düzenle" ile telefon, e-posta ve IBAN'ı değiştirebilirsiniz. Ayrıca:
   - **Görevlerim:** sorumlu personelinizin verdiği görevler ve durumu.
   - **Devam kayıtlarım:** planlanan ve gerçekleşen gün/saat, devamsızlık ve uyarı, gün gün giriş/çıkış. Üstteki seçiciden bir ay seçilirse o ayın kayıtları görünür (geçmiş yıllar dahil).

## 4. Fakülte Yönetimi (Dekanlık, Fakülte Sekreterliği)

Yan menü: Genel Bakış, Öğrenciler, Kullanıcılar, Birimler, Bölümler, Onaylar, Aylık planlar, Bildirimler, QR Ekranı, Raporlar, Filtreli raporlar, Ayarlar.

1. **Genel Bakış:**
   - bugün çalışacaklar, gelenler, henüz gelmeyenler,
   - bekleyen onaylar,
   - **Uyarılar:** devamsızlık sınırına ya da izin hakkına yaklaşan/aşan öğrenciler.
2. **Öğrenciler:**
   - "Yeni öğrenci" ile numara, ad, e-posta, bölüm ve öğrenim türü girilir. Geçici şifre **bir kez** gösterilir; öğrenciye iletin.
   - Arama ve filtrelerle öğrenci bulunur. Ada tıklayınca detay paneli açılır.
   - **Toplu birim atama:** başlıktaki **Seç** → öğrencileri işaretleyin (ya da "Tümünü seç") → birimi seçin → **Birim ata**. Zaten o birimde olanlar atlanır; geçmiş saklanır. **Vazgeç** ile listeye dönülür.
   - Detay panelindeki bağlantılar:
     - **Birim ata / değiştir:** geçmiş saklanır.
     - **Bilgileri düzenle.**
     - **Kişisel bilgileri göster:** T.C./IBAN'ın tam hâli; açılması işlem kaydına yazılır.
     - **Devam kayıtları:** gün gün giriş/çıkış; üstten ay seçilebilir. "Düzelt" ile saat ve neden girilir.
     - **İzinler:** izin hakkı özeti ve öğrencinin bütün izinleri (salt okunur; izin onay beklemez).
     - **Görevler ve notlar:** salt okunur.
     - **Programdan çıkar / yeniden başlat:** bitiş türü Tamamladı, Ayrıldı ya da İlişik kesildi. İlişik kesmede karar gerekçesi zorunludur.
3. **Kullanıcılar:** birim yetkilisi ve sorumlu personel hesabı açılır. Her bölümün tek birim yetkilisi olur.
4. **Birimler:** birim ekleme ve günlük kontenjan. Kontenjan dolan gün planda seçilemez.
5. **Bölümler:** "Yeni bölüm ekle" ve "Düzenle" ile bölüm eklenir ve adı düzeltilir. Bölüm silinmez; birim yetkilisi Kullanıcılar'dan atanır.
6. **Onaylar:**
   - "Aylık planlar" sekmesinde plan onaylanır ya da reddedilir; **ret gerekçesi zorunlu**.
   - Bugün verilen kararlar "Geri al" ile geri alınabilir.
7. **Aylık planlar:** seçilen ayda bütün öğrencilerin planı, öğrenci başına bir satır: durum, gün ve saat ve "Çalışma tablosunu göster" düğmesi.
   - **Çalışma tablosunu göster:** öğrencinin o ayki takvimini açar: çalışma günleri yeşil ve "Çalışma" yazılı, diğer günler gri. Takvim salt okunurdur; üstünde planlanan gün ve saat, gönderim ve son değişiklik tarihi, karar veren ve tarihi, varsa ret gerekçesi ve öğrencinin açıklaması yazar.
   - Ay, yıl, bölüm, plan durumu ve öğrenci ile süzülür. "Plan yok" o ay plan girmemiş aktif öğrencileri gösterir.
   - Çalışma tablosundaki "Haftalık düzen" satırında çalışılan hafta günleri ve dersli gün sayısı yazılır. Onay ve ret Onaylar'dadır.
   - **Düzenle:** bekleyen ya da onaylı planın yalnız yarından sonraki günlerini değiştirir. Öğrencinin takvimi açılır; haftalık sınır, tatil ve kontenjan kuralları geçerlidir, plan girme tarihleri aranmaz. "Değişiklik nedeni" zorunludur; değişen günler ve neden öğrencinin işlem kaydına yazılır. Planın durumu değişmez.
8. **Bildirimler:** birim yetkililerinin dekanlığa ilettiği devamsızlık bildirimleri. Sonuç notuyla "Kapat".
9. **QR Ekranı:** birimi seçip ekranı birimde gösterin; "Tam ekran göster" ile ekranı kaplar. Çalışma saati dışında "Kod kapalı" yazar.
10. **Raporlar:** bu ayın özeti, puantaj ve doluluk. "CSV indir" CSV, "Excel olarak indir" Excel dosyası (.xlsx) verir, "PDF olarak indir" yazdırma penceresini açar. Filtreli raporlar ve Aylık planlar'da da "CSV indir"in yanında "Excel indir" vardır.
11. **Filtreli raporlar:** rapor ve filtreleri seçip "Göster" ya da "CSV indir".
    - Filtreler: yıl, ay, bölüm, sorumlu personel, öğrenci, program durumu (aktif, pasif, programa bu aralıkta başlayan ya da ayrılan), çalışma günü, devam durumu, izin durumu, izin hakkı ve devamsızlık sınırına yaklaşanlar. Çalışma günü seçilirse yalnız o günler sayılır.
    - Ay sonu dökümü burada alınır: ekranda T.C./IBAN maskeli, CSV'de tam.
    - Ödeme listesi de buradadır: ad soyad, telefon, IBAN, çalışma saati ve ödenecek tutar. Tutar = gerçekleşen gün × Ayarlar'daki günlük ücret (1375 TL); gerçekleşen günü olmayan öğrenci listede yer almaz.
    - Bu iki raporun indirilmesi işlem kaydına yazılır.
12. **Ayarlar:**
    - aktif dönem ve tarihleri, vize/final tarihleri,
    - haftalık gün sınırları, çalışma saatleri, plan girme günleri, günlük ücret (ödeme listesi için, varsayılan 1375 TL), İŞKUR boyunca en fazla gün (140; yalnız gösterilir, değiştirilemez),
    - QR yenileme süresi, geç giriş toleransı,
    - izin hakkı (uzun dönem 10 gün, kısa dönem 4 gün, sınır 4 ay: katılım dönemi bu süreden kısaysa kısa dönem hakkı geçerli) ve devamsızlık sınırı (uyarı eşikleriyle),
    - tatil ve muafiyet günleri, bildirim anahtarları.

    Altta son işlem kayıtları listelenir.

## 5. Birim Yetkilisi

Yan menü: Öğrenciler, Aylık planlar, Bildirimler, Filtreli raporlar. Yalnız kendi bölümünüzün öğrencilerini görürsünüz.

1. **Öğrenciler:** detay panelinde çalışma günleri, saat, devamsızlık ve izin hakkı görünür. "Sorumlu personel ata" ya da "Sorumlu personeli değiştir" ile sorumlu personel atanır; sorumlu personel geçmişi saklanır. "Devam kayıtları", "İzinler" ve "Görevler ve notlar" salt okunurdur.
2. **Aylık planlar:** bölümünüzdeki öğrencilerin seçilen aydaki plan günleri ve durumları (salt okunur).
3. **Bildirimler:** sorumlu personelden gelen devamsızlık bildirimleri. "Dekanlığa ilet" (not isteğe bağlı; Fakülte Yönetimi'ne e-posta gider) ya da sonuç notuyla "Kapat".
4. **Filtreli raporlar:** örneğin "Öğrenci bazında yıllık çalışma" ile bölümünüzün yıllık saatlerini karşılaştırın.
5. Kendinize bir öğrencinin sorumlu personeli olarak atadıysanız o öğrenci için sorumlu personel işlemleri de açılır.

## 6. Sorumlu Personel

Yan menü: Öğrenciler, Aylık planlar, Bildirimler, Filtreli raporlar. Yalnız güncel olarak size atanmış öğrencileri görürsünüz; Aylık planlar'da onların seçilen aydaki plan günleri durur.

1. **Görevler ve notlar** (detay paneli):
   - "Yeni görev": başlık, isteğe bağlı açıklama ve hedef tarih.
   - Her görevin altında durum (Tamamlandı / Tamamlanmadı) ve değerlendirme notu yazılır. Her değerlendirme tarihiyle saklanır, silinmez.
   - "Değerlendirme notları": öğrenci hakkında tarihli not. Öğrenci notları görmez.
2. **Devamsızlık bildir** (detay paneli): tarih aralığı ve açıklama. Bildirim birim yetkilisine düşer; durumunu Bildirimler'den izlersiniz.
3. **Devam kayıtları ve İzinler** (detay paneli): öğrencinin gün gün giriş/çıkışı, izin hakkı ve izinleri (salt okunur).
4. **Filtreli raporlar:** "Sorumlu personel bazında öğrenci ve görev" raporunda Görev durumu = Tamamlanmayan seçerek açık görevleri listeleyin.

## 7. Yedekleme ve geri yükleme

- **Yedek almak:**

  ```
  powershell -ExecutionPolicy Bypass -File .\yedekle.ps1 [-Ortam Development]
  ```

  Yedek `yedekler\<veritabanı>-<yıl-ay-gün-saat>.bak` olarak yazılır.

- **Geri yüklemek:**

  ```
  powershell -ExecutionPolicy Bypass -File .\geri-yukle.ps1 -Yedek .\yedekler\<dosya>.bak [-Ortam Development]
  ```

  Bu komut asıl veritabanının **üzerine yazar**: "EVET" onayı ister ve uygulamayı durdurur. Önce denemek için `-Hedef IskurOtomasyon_Kopya` ekleyin; yedek ayrı bir veritabanı olarak açılır.

- Yedekler gerçek kişi verisi içerir. `yedekler\` klasörü repoya girmez; güvenli bir yerde saklayın. `kurulum.ps1` App_Data'yı temizler ama yedeklere dokunmaz.

## 8. Sık karşılaşılan durumlar

| Durum | Neden / Çözüm |
|---|---|
| Öğrenci plan sayfasında "Birim atanmadı" görüyor | Fakülte Yönetimi önce birim atamalı (Öğrenciler > Birim ata). |
| Gelecek ayın planı düzenlenemiyor | Plan girme dönemi dışında (varsayılan 15–25). Ayarlar'dan değişir. Plan reddedildiyse dönem dışında da düzeltilebilir. |
| QR "Kod süresi doldu" diyor | Ekrandaki güncel kodu okutun; kod 30 sn'de yenilenir, bir önceki kod kısa süre daha geçerlidir. |
| QR "Bugün için onaylı bir çalışma günün yok" diyor | Öğrencinin o gün o birimde onaylı plan günü yok; plan onayını kontrol edin. |
| Öğrenci geldi ama okutamadı | Fakülte Yönetimi: Öğrenciler > Devam kayıtları > Düzelt (neden zorunlu). |
| QR Ekranı "Kod kapalı" | Hafta sonu, tatil ya da çalışma saati dışı (08:30–16:30). |
| E-posta gitmiyor | Ayarlar > Bildirimler'de e-posta açık mı, kullanıcının adresi var mı bakın. SMTP yoksa mailler `App_Data/mails`'tedir. |
| Pasif öğrenci plan giremiyor | Beklenen davranış; Katılım durumu > Programa yeniden başlat. Geçmiş planlarını "Geçmiş planlarım" bağlantısından görür. |
| Aylık planlar'da "Düzenle" yok | Plan reddedilmiş (öğrenci düzeltir), plan yok ya da ayın kalan günü yok. Birim yetkilisi ve sorumlu personel planı değiştiremez. |
