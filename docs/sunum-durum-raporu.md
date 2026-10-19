# Sunum Durum Raporu ve Öneri Planı

> **Güncelleme (19 Ekim, rapordan sonra):** Eylem planının 1–5. maddeleri yapıldı: push, `SetupSeeder` (ilk kurulum), `SampleStudentsSeeder` (3 örnek öğrenci), `appsettings.Production.json` (gitignore'da, örnek dosya repoda), `kurulum.ps1` (`ornek-veri-yenile.ps1`'in yerine). Production'da HTTP ile giriş ve QR çalışıyor. Aşağıdaki metin raporun yazıldığı anki durumu anlatır.

Tarih: 19 Ekim 2026. Hedef: hocaya yüz yüze, **sorunsuz ve inandırıcı bir canlı demo**. Uygulama bu bilgisayarda çalışacak, telefondan açılacak, QR telefonla denenecek. Veritabanı sıfırdan kurulabilmeli ve sistem demo veriyle değil, gerçek bir kurulum gibi açılmalı.

Bu rapor yazılırken kodda, veritabanında ve yapılandırmada **hiçbir değişiklik yapılmadı**. Yapılanlar:
- Kod okundu.
- Çalışan uygulamaya yalnızca GET istekleri ve giriş isteği gönderildi.
- 55 birim testi çalıştırıldı.
- Ağ ve güvenlik duvarı ayarlarına salt okunur bakıldı.

Çalıştırıp doğrulayamadığım yerler **(doğrulanmadı)** diye işaretli.

---

## 1. Genel durum

### Teknoloji ve yapı

| Konu | Durum |
|---|---|
| Çatı | ASP.NET Core MVC (Razor), .NET 10 |
| Veri | EF Core 10, Code First, 2 migration (`InitialCreate`, `NotificationPreferences`), 12 tablo |
| Veritabanı | SQL Server LocalDB, `(localdb)\MSSQLLocalDB`, veritabanı adı `IskurOtomasyon` |
| Kimlik | Cookie authentication, iki rol: `Student`, `Staff`. Ayrı bir "yönetici" rolü yok; personel her şeyi yönetir. |
| Paketler | Uygulama: EF Core SqlServer + Design, QRCoder. Test: xUnit (55 test, hepsi geçiyor). |
| Ön yüz | Razor + tek `site.css` + sayfa başına küçük vanilla JS |
| Kod | 19 controller, 32 view, `Data/` (yükleyiciler, seed, mail), `Rules/` (iş kuralları). 150 satırı aşan kod dosyası yok. |
| Git | 38 commit; **7 commit GitHub'a gönderilmedi** |

### Çalıştırma (bugünkü hâli)

```powershell
dotnet run --launch-profile http        # http://localhost:5166, ortam: Development
```

- Ortam `Development` olduğu için `appsettings.Development.json` okunur. Bağlantı dizesi, QR anahtarı ve demo şifreleri buradadır.
- Uygulama açılırken veritabanı boşsa **demo verisi** eklenir: 9 öğrenci, 1 personel, 22 birim, 5 bölüm, 4 dönem, ayarlar.
- Örnek veriyi yenilemek için tek komut: `powershell -ExecutionPolicy Bypass -File .\ornek-veri-yenile.ps1`

### Tamamlanmış özellikler (koddan ve HTTP taramasından)

- **Öğrenci:** Ana Sayfa, Gün Seçimi, QR ile giriş/çıkış, İzin/Mazeret (belge ekleme dahil), Ders Programı (CSV yükleme dahil), Profil (bildirim anahtarları, şifre değiştir).
- **Personel:** Genel Bakış, Öğrenciler (arama/filtre/detay, öğrenci ekle/düzenle), Birimler (kontenjan, yeni birim), Onaylar (gün seçimi ve talepler, geri al, toplu onay, belge görüntüle, tarihi geçmiş gün kontrolü), QR Ekranı, Raporlar (puantaj, CSV, yazdır, arşiv dönemi), Ayarlar (dönem, kurallar, tatiller, bildirimler, işlem kayıtları).
- **Ortak:** giriş/çıkış, Şifremi unuttum (e-posta bağlantısı), Şifre değiştir, deneme sınırı, 404 ve 429 sayfaları.
- **Arka plan:** onay sonucu maili ve her akşam çalışan "yarın çalışma günün var" hatırlatması.

### Yarım ya da eksik kalanlar

| Konu | Durum |
|---|---|
| Üretim kurulumu | **Yok.** Başlangıç verisi (ayarlar, bölüm, birim, dönem, ilk personel) yalnızca Development'ta ve demo verisiyle birlikte ekleniyor (bkz. bölüm 2). |
| SMS bildirimi | Anahtar pasif (sağlayıcı yok). |
| Yeni dönem / yeni bölüm oluşturma | Ekran yok; dönemler ve bölümler seed'den geliyor. |
| Personel ekleme | Ekran yok; tek personel hesabı seed'den geliyor. |
| Öğrenciyi pasif yapma | Yok (silme de yok). |
| Toplu öğrenci aktarma (CSV) | Yok. |
| Giriş saati penceresi | QR girişi günün her saatinde kabul ediliyor (09:00'dan önce ya da 16:00'dan sonra da). Sadece 09:15'ten sonrası "geç" işaretleniyor. |
| İlk girişte şifre değiştirme zorunluluğu | Yok (geçici şifreyle giren öğrenci şifresini değiştirmek zorunda değil). |

---

## 2. Veritabanı kurulumu

### Boş ya da Production veritabanında ne olur? (koddan çıkarım, çalıştırılmadı)

1. **Production ortamında bağlantı dizesi hiç yok.** `appsettings.json`'da `ConnectionStrings` yok; `appsettings.Development.json` sadece Development'ta okunur. Production'da ilk veritabanı erişimi (giriş dahil) hata verir. `QrSigningKey` de yok; QR Ekranı ve QR okutma hata verir.
2. **Bağlantı olsa bile veritabanı boş açılır**, çünkü seed sadece Development'ta çalışıyor (`Program.cs`). Sonuçları:
   - **Giriş yapılamaz:** hiç kullanıcı yok, ilk personel hesabı oluşturulamaz.
   - **`Settings` tablosu boşsa** `new WorkDayRules(...)` "Settings tablosunda '...' ayarı yok" hatası verir. Bunu kullanan 16 yer var:
     - Öğrenci sayfaları: Ana Sayfa, Gün Seçimi, QR, Ders Programı, Profil.
     - Personel sayfaları: Genel Bakış, Öğrenciler, Birimler, Onaylar, QR Ekranı, Raporlar, Ayarlar.
     - Arka plandaki hatırlatma servisi.
   - **Aktif dönem yoksa** `Terms.FirstAsync(t => t.IsActive)` hata verir: Gün Seçimi, Ders Programı yükleme, Ayarlar kaydetme, tatil ekleme.
   - **Birim yoksa** QR Ekranı `units[0]` satırında çöker.
   - **Bölüm ve birim yoksa** "Yeni öğrenci" formu açılır ama seçilecek bölüm/birim olmaz.

### Sıfırdan kurulumda neler oluşmalı

| Veri | Kaynak önerisi |
|---|---|
| Ayarlar (gün sınırları, saatler, QR süresi, tolerans, bildirim anahtarları) | Koddaki varsayılanlar (bugünkü seed değerleri) |
| Bölümler (5), birimler (22, kontenjanlarıyla) | Koddaki sabit liste (tasarımdaki değerler) |
| Aktif dönem (2026–2027 Güz, 21.09.2026–31.01.2027) | Koddaki varsayılan; Ayarlar'dan değiştirilebilir |
| İlk personel hesabı | Numara, ad ve şifre **yapılandırmadan** (repoya girmeyen dosya ya da ortam değişkeni); kod içinde şifre yok |

**Öneri: gerçek kurulum + az sayıda, açıkça "örnek" olan öğrenci (3 kişi).** Gerekçe: QR okutma, **bugün için onaylı bir çalışma günü** ister. Öğrenci arayüzden sadece **gelecek haftayı** seçebildiği için temiz bir kurulumda aynı gün QR denemenin yolu yok. Bu yüzden öğrencisiz kurulum demoda QR'ı gösteremez. Önerilen ayrım:
- **Kurulum verisi** (her ortamda, veritabanı boşsa): ayarlar, bölümler, birimler, aktif dönem, ilk personel.
- **Örnek öğrenciler** (sadece bir ayar açıksa, ör. `Setup:SampleStudents=true`): 3 öğrenci.
  - Birinin **bugün** onaylı günü olur; QR demosu bununla yapılır.
  - Birinin gelecek hafta bekleyen seçimi olur; Onaylar demosu bununla yapılır.
  - Biri izin talebi göndermiş olur.
  - Tarihler kurulum gününe göre hesaplanır.
- Bugünkü 9 kişilik demo verisi ve geçmiş dönem kayıtları kaldırılır ya da yalnızca geliştirme için bırakılır.

### Önerilen mekanizma (somut)

1. **Ayrı bir kurulum sınıfı:** `Data/SetupSeeder.cs`. Uygulama açılırken **her ortamda** çalışır. `Settings` tablosu boşsa yukarıdaki kurulum verisini ekler; doluysa hiçbir şey yapmaz (tekrar çalışınca çiftlemez).
2. **İlk personel bilgisi yapılandırmadan okunur:** `Setup:StaffLoginNo`, `Setup:StaffName`, `Setup:StaffPassword`. Şifre yoksa hesap oluşturulmaz ve log'a uyarı yazılır. Şifre en az 8 karakter olmalı (Şifre değiştir ile aynı kural).
3. **Ortam:** demo, gerçek kurulum gibi `Production` ortamında çalışır. Böylece hata olursa geliştirici hata sayfası (kod ve yığın izi) yerine kullanıcı dostu hata sayfası görünür. Production ayarları, `.gitignore`'a eklenecek bir `appsettings.Production.json` dosyasında ya da ortam değişkenlerinde durur.
   - **Not:** user-secrets sadece Development'ta okunur.
4. **Migration'lar şu komutlarla uygulanır** (otomatik `Migrate()` yerine açık komut; ne olduğu görünür):

```powershell
dotnet tool restore                                   # dotnet-ef yerel aracı
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet ef database drop --force                       # sadece sıfırdan kurarken
dotnet ef database update
dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"
```

5. **Tek komutluk betik:** mevcut `ornek-veri-yenile.ps1` bu akışa uyarlanır, adı `kurulum.ps1` olabilir.

---

## 3. Telefondan erişim

### Bugünkü durum (salt okunur kontrol)

| Kontrol | Sonuç |
|---|---|
| Uygulamanın dinlediği adres | Sadece `127.0.0.1` ve `::1` (http profili). **Telefon bu hâliyle bağlanamaz.** |
| Güvenlik duvarı | "Iskur Otomasyon 5166" gelen kuralı var, açık, Private + Public |
| Wi-Fi IP | `10.38.243.34`, ağ profili **Public** (kural Public'i de kapsıyor) |
| Diğer adaptör | `Ethernet 2` → `192.168.56.1`. Büyük olasılıkla sanal makine adaptörü; **bu IP kullanılmamalı**. |
| Araçlar | ngrok kurulu; cloudflared kurulu değil; geliştirme sertifikası var (sadece `localhost` için) |

### HTTPS gerekiyor mu?

**Bu uygulamada gerekmiyor.** Kodda tarayıcı kamerası (`getUserMedia`) hiç kullanılmıyor. Öğrenci, telefonun **kendi kamera uygulamasıyla** QR'ı okutuyor. QR'ın içinde `http://<adres>/Student/Qr?t=...` bağlantısı var ve kamera uygulaması bu bağlantıyı tarayıcıda açıyor. Tarayıcının HTTPS şartı yalnızca sayfanın kendisi kameraya erişmek isterse geçerli. Bu yöntem 12 Ekim'de iPhone + hotspot ile denendi ve çalıştı (`DURUM-RAPORU.md`).

### Seçeneklerin karşılaştırması

| Yöntem | Artısı | Eksisi | Değerlendirme |
|---|---|---|---|
| **HTTP + telefonun hotspot'u** | Kurulum yok, internet gerekmez, 12 Ekim'de denendi | Bilgisayar telefonun ağına bağlanmalı | **Önerilen** |
| HTTP + okul Wi-Fi'ı | Kolay | Kampüs ağları çoğu zaman cihazların birbirini görmesini engeller (istemci yalıtımı) | Riskli **(doğrulanmadı)** |
| Geliştirme sertifikası (HTTPS) | Yerel kalır | Sertifika sadece `localhost` için; telefonda güvenilmeyen sertifika uyarısı çıkar; IP için sertifika üretip telefona yüklemek gerekir | Bu senaryo için gereksiz ve zahmetli |
| ngrok | Kurulu, gerçek HTTPS, ağdan bağımsız | İnternet ve hesap (authtoken) ister; ücretsiz sürüm ilk açılışta uyarı sayfası gösterir. Uygulama bağlantıyı `http` sanır (forwarded header desteği yok), QR'daki bağlantı yanlış biçimde oluşabilir. Bütün istekler `127.0.0.1`'den geldiği için **deneme sınırı (dakikada 10 giriş) herkese ortak** olur. | Yedek plan, kod değişikliği gerekir **(doğrulanmadı)** |
| Cloudflare Tunnel | Gerçek HTTPS, hesapsız hızlı tünel | Kurulu değil; ngrok ile aynı header ve deneme sınırı sorunları | Yedek plan **(doğrulanmadı)** |

### Önerilen yöntem: HTTP + telefon hotspot'u, adım adım

1. Telefonda kişisel erişim noktasını (hotspot) aç. Bilgisayarı bu ağa bağla.
2. Bilgisayarın yeni IP'sini bul: `ipconfig` komutunu çalıştır ve **Wi-Fi** adaptörünün IPv4 adresine bak. `192.168.56.1` değil.
3. Uygulamayı ağa açık başlat (proje kökünde):
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"   # kurulum mekanizması gelince "Production"
   dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"
   ```
4. Güvenlik duvarı kuralı zaten var. Yoksa yönetici PowerShell'de **sen** çalıştır:
   `New-NetFirewallRule -DisplayName "Iskur Otomasyon 5166" -Direction Inbound -Protocol TCP -LocalPort 5166 -Action Allow -Profile Private,Public`
5. **Bilgisayarda QR Ekranı'nı IP ile aç:** `http://<IP>:5166/Staff/Qr`. QR'daki bağlantı, sayfanın açıldığı adresten üretiliyor; `localhost` ile açılırsa telefon bağlanamaz.
6. Telefonda önce `http://<IP>:5166` adresini aç ve öğrenci olarak **önceden giriş yap** (gerekçesi bölüm 4'te).

Bu yöntem çalışmazsa yedek plan ngrok olur: `ngrok config add-authtoken <TOKEN>`, ardından `ngrok http 5166`. Ancak QR bağlantısının doğru oluşması için önce koda forwarded header desteği eklenmeli. Sunum öncesinde denenmeden güvenilmemeli **(doğrulanmadı)**.

---

## 4. QR akışı

### Baştan sona akış

1. **Personel** bilgisayarda QR Ekranı'nı açar ve birimi seçer (`StaffQrController`).
2. Sunucu bir **token** üretir (`Rules/QrToken.cs`):
   - Biçim: `birimNo.pencereNo.imza`.
   - Pencere: zaman, `QrRefreshSeconds` (varsayılan 30 sn) uzunluğunda dilimlere bölünür.
   - İmza: HMAC-SHA256. Anahtar `QrSigningKey`, `appsettings.Development.json`'da duruyor. Anahtarı bilmeyen geçerli kod üretemez.
   - Token veritabanında saklanmaz.
3. QR'ın içeriği `http://<sayfanın açıldığı adres>/Student/Qr?t=<token>` olur. Kod SVG olarak çizilir (QRCoder). `qr.js` geri sayar, süre bitince sayfanın QR bölümünü sunucudan yeniden alır.
4. **Öğrenci** telefon kamerasıyla okutur, bağlantı tarayıcıda açılır. Giriş yapılmamışsa önce giriş sayfası gelir, sonra aynı bağlantıya dönülür.
5. `QrScanEvaluator` sırasıyla şunları kontrol eder:
   - İmza ve süre.
   - Bugün için **onaylı** seçim.
   - Doğru birim.
   - Giriş/çıkış sırası.
6. Sayfa bir özet kartı gösterir. Kayıt **"Onayla"** düğmesiyle (POST) yapılır ve token **orada yeniden doğrulanır**.
7. Yön otomatiktir: kayıt yoksa giriş, açık kayıt varsa çıkış. Çıkış, girişte kullanılan pencereden **farklı** bir kodla yapılmalı.

**Geçerlilik:** şimdiki ve bir önceki pencere kabul edilir. Okutulan kod, ekranda belirdiği andan itibaren **30–60 saniye** geçerlidir; "Onayla"ya da bu süre içinde basılmalıdır. Saat **sunucunun** saatidir; telefonun saati önemli değildir.

### Telefonla denerken çıkabilecek sorunlar

| Durum | Ne olur | Kaynak | Önlem |
|---|---|---|---|
| Telefonda giriş yapılmamış | Giriş + yönlendirme sırasında kodun süresi dolabilir: "Kod süresi doldu, kodu yeniden okutun." | Token POST'ta yeniden doğrulanıyor | Telefonda önceden giriş yap |
| "Onayla"ya geç basmak | Aynı hata | 30–60 sn pencere | Demoda Ayarlar'dan QR süresini **60 sn** yap |
| Girişten hemen sonra çıkış denemek | "Girişi bu kodla yaptın. Çıkış için kodun yenilenmesini bekle" | Aynı pencere engeli (bilerek) | Bunu demoda özellik olarak anlat |
| Bugün onaylı günü olmayan öğrenci | "Bugün için onaylı bir çalışma günün yok." | Kural | Bugün onaylı günü olan örnek öğrenciyle göster (bölüm 2) |
| QR Ekranı `localhost` ile açılmış | Telefon bağlantıyı açamaz | Bağlantı istek adresinden üretiliyor | QR Ekranı'nı IP ile aç |
| Öğleden sonra demo | Giriş "Geç giriş" olarak işaretlenir | 09:00 + 15 dk tolerans | Normal davranış, anlat |
| Aynı anda çift okutma ya da çift tıklama | İkinci istek "Bu işlem zaten kaydedilmiş" der | (öğrenci, gün) tekil index | Sorun değil |
| Çok sayıda öğrencinin aynı anda okutması | Her okutma birkaç küçük sorgu yapar; LocalDB'de ara sıra "Boru sonlandı" hatası görülmüştü | — | Demo ölçeğinde sorun beklenmez **(yük testi yapılmadı, doğrulanmadı)** |
| Kamera izni / HTTPS | Uygulama tarayıcı kamerası kullanmıyor | — | Sorun değil |
| Personel oturumu düşerse QR yenilemesi | `qr.js` gelen sayfada QR bölümünü bulamazsa ekranı bozabilir | Kod okuması | Düşük risk; cookie 14 gün geçerli |
| Development dışında çalıştırma | QR Ekranı'nın altındaki "deneme bağlantısı" gizlenir | `ScanLink` sadece Development | Telefonla okutulacağı için gerekmez |

---

## 5. Ekran ve buton envanteri

Uygulamada iki rol var: **Öğrenci** ve **Personel**. Ayrı bir "yönetici" yok; personel her şeyi yönetir.

Bugün bütün sayfalar GET ile tarandı ve hepsi 200 döndü. Girişsiz ya da yanlış rolde istek giriş sayfasına yönlendiriliyor, olmayan adres 404 veriyor.

### Herkes (girişsiz)

| Sayfa | Butonlar / formlar | Durum |
|---|---|---|
| Giriş `/Account/Login` | Öğrenci/Personel sekmesi, numara, şifre, "Giriş Yap", "Şifremi unuttum" | Çalışıyor |
| Şifremi unuttum | Hesap türü, numara, "Bağlantı gönder" (aynı mesaj, mail klasöre) | Çalışıyor (13 Ekim betikle doğrulandı) |
| Yeni şifre (mail bağlantısı) | Yeni şifre ×2, "Şifreyi değiştir"; geçersiz bağlantıda "Yeni bağlantı iste" | Çalışıyor (13 Ekim betikle doğrulandı) |

### Öğrenci (telefon düzeni, alt menü)

| Sayfa | Butonlar / formlar | Durum |
|---|---|---|
| Ana Sayfa | Bugünün durumu, bu hafta, son hareketler, bu ay saat (bilgi) | Çalışıyor; **eski veride boş/yanlış görünür** |
| Günlerim (Gün Seçimi) | Gün kutuları (gelecek hafta), "Seçimi Onaya Gönder", "Ders programımı gör" | Çalışıyor |
| QR | Okutulunca özet + "Girişi/Çıkışı Onayla" | Çalışıyor (12 Ekim telefonla denendi) |
| Talepler (İzin / Mazeret) | İzin/Mazeret sekmesi, tarihler, açıklama, "Belge ekle", "Talebi Gönder", Taleplerim | Çalışıyor |
| Ders Programım | "Ders programını yükle" (CSV), "Çalışma günlerini seç" | Çalışıyor |
| Profil | Ders programım, İzin/mazeret taleplerim, **Şifre değiştir**, bildirim anahtarları, "Çıkış Yap" | Çalışıyor |
| Şifre değiştir | Mevcut şifre, yeni ×2, "Şifreyi değiştir" | Çalışıyor (13 Ekim betikle). Öğrenci düzeninde **sadece HTTP 200 kontrol edildi, görsele bakılmadı**. |

### Personel (yan menü)

| Sayfa | Butonlar / formlar | Durum |
|---|---|---|
| Genel Bakış | Günün sayıları, çalışma listesi, bekleyen onaylar | Çalışıyor; **eski veride yanlış sayılar** |
| Öğrenciler | Arama, 3 filtre, "Ara", ada tıklayınca detay, **"Yeni öğrenci"**, **"Bilgileri düzenle"** | Çalışıyor |
| Yeni öğrenci / Öğrenciyi düzenle | Ad, numara, e-posta, bölüm, öğrenim türü, birim, "Vazgeç", "Öğrenciyi ekle"/"Değişiklikleri kaydet" | Çalışıyor; **bugün görsel olarak kontrol edildi, düzgün** |
| "Öğrenci eklendi" | Numara, geçici şifre (bir kez), "Yeni öğrenci ekle", "Öğrenciye git" | İşlev 13 Ekim'de betikle doğrulandı. Sayfa ancak kayıt (POST) ile açıldığı için **bu adımda görsel doğrulanmadı**. |
| Birimler | − / +, "Değişiklikleri kaydet", "Yeni birim ekle" → "Birimi ekle"/"Vazgeç", "Kuralları ayarlardan değiştir" | Çalışıyor |
| Onaylar | Gün seçimleri / İzin-Mazeret sekmeleri, "Onayla", "Reddet", "Geri al", "Tümünü onayla", "Belgeyi görüntüle" | Çalışıyor |
| QR Ekranı | Birim seçici, geri sayım, "Tam ekran göster", son okutmalar | Çalışıyor |
| Raporlar | "Excel olarak indir" (CSV), "PDF olarak indir" (yazdır), puantaj, doluluk, birim grafiği | Çalışıyor |
| Ayarlar | Aktif dönem, tarihler, gün sınırları, saatler, QR süresi, tolerans, "Ayarları kaydet", tatil ekle/sil, bildirim anahtarları (SMS pasif), işlem kayıtları, arşiv "Kayıtları görüntüle" | Çalışıyor |
| Şifre değiştir (yan menünün altında) | Öğrenciyle aynı form | Çalışıyor; **bugün görsel kontrol edildi** |

### Önerilen demo akışı (yaklaşık 15 dakika)

Hazırlık: kurulum yapılmış olacak; bilgisayar ve telefon aynı hotspot'ta olacak; telefonda örnek öğrenciyle önceden giriş yapılmış olacak; QR süresi 60 sn.

1. **Bilgisayar, giriş sayfası:** Öğrenci/Personel sekmesi, "Şifremi unuttum"u kısaca göster. **Personel** ile gir.
2. **Genel Bakış:** günün sayıları, bekleyen onaylar.
3. **Öğrenciler:** arama, filtre, detay paneli, ders yoğunluğu. **"Yeni öğrenci"** ile bir öğrenci ekle ve **geçici şifreyi** göster.
4. **Birimler:** bir kontenjanı +/− ile değiştir ve kaydet; "Yeni birim ekle".
5. **Ayarlar:** çalışma kuralları, QR süresi, tatil ekle; işlem kayıtlarında az önceki değişiklikler görünür.
6. **Telefon (öğrenci):** Ana Sayfa → Günlerim (kilitli "Yoğun gün"ler, seçimi gönder) → Talepler (izin + belge ekle) → Ders Programım → Profil.
7. **Bilgisayar, Onaylar:** az önceki seçimi onayla; izin talebinde "Belgeyi görüntüle"; onay maili oluştu (`App_Data/mails` içindeki `.eml` dosyasını aç).
8. **QR:** bilgisayarda QR Ekranı'nı IP ile aç, "Tam ekran". Telefonla okut → "Girişi Onayla" → bilgisayarda "Son okutmalar"da görünür. Kod yenilenince tekrar okut → çıkış.
9. **Raporlar:** puantaj, "Excel olarak indir", "PDF olarak indir"; Ayarlar'dan arşiv dönemi.
10. **Kapanış:** telefonda Şifre değiştir; bilgisayarda yanlış adres → 404 sayfası.

---

## 6. Ayarlar ve e-posta

| Bilgi | Nerede | Repoda açıkta mı? |
|---|---|---|
| Bağlantı dizesi | `appsettings.Development.json` (`ConnectionStrings:DefaultConnection`, LocalDB, Windows kimliği; şifre içermiyor) | Hayır. Dosya `.gitignore`'da, git geçmişinde hiç yok (kontrol edildi). |
| QR imza anahtarı | `appsettings.Development.json` (`QrSigningKey`, 44 karakter) | Hayır. Örnek dosyada yer tutucu var. |
| Demo şifreleri | `appsettings.Development.json` (`DemoPasswords`) | Hayır. Ancak **iki şifre de 4 karakter**; yeni şifre kuralı (en az 8) ile tutarsız ve zayıf. |
| SMTP | `appsettings.json` > `Mail` (`SmtpHost` boş). Kullanıcı adı ve şifre için user-secrets öngörülmüş, şu an tanımlı değil. | Gizli bilgi yok |
| Data Protection anahtarları (şifre yenileme bağlantısı, cookie) | Windows kullanıcı profilinde (ASP.NET Core varsayılanı) | Repoda değil |

**E-posta önerisi:** demo için **klasöre yazmak yeterli ve daha güvenli**. Mail `App_Data/mails/*.eml` olarak oluşur, çift tıklayınca posta programında açılır; internet ve hesap gerekmez. Gerçek SMTP'ye (ör. Gmail uygulama şifresi) geçmenin riskleri:
- Sunum ortamında internet gerekir.
- Mailler spam'e düşebilir.
- Hesap bilgisi yönetmek gerekir.

Bu yüzden şimdilik önermiyorum. Kod hazır: `Mail:SmtpHost` doldurulunca gerçek SMTP kullanılır **(gerçek SMTP ile gönderim doğrulanmadı)**.

---

## 7. Riskler ve eksikler

### Sunum için gerekli (öncelik sırasıyla)

1. **Eski örnek veri (yüksek).** Veri 13 Ekim'de kuruldu. Bugün Elif Kaya'da 2 **sahte devamsızlık** görünüyor (seed günü ve sonrasındaki onaylı günlere giriş kaydı yok). "Bu hafta" alanları boş, Genel Bakış sayıları yanlış. Sunum günü yeniden kurulmalı.
2. **Gerçek kurulum mekanizması yok (yüksek).** Hedefine ("demo veriyle değil, gerçek kurulum gibi") şu an ulaşılamıyor; Production'da uygulama hiç açılmaz (bölüm 2).
3. **Telefondan erişim (yüksek).** Uygulama şu an sadece localhost'u dinliyor. Okul Wi-Fi'ında cihazlar birbirini görmeyebilir **(doğrulanmadı)**; hotspot ile prova şart.
4. **QR'ın süre penceresi (orta).** Telefonda giriş yapılmamışsa ya da "Onayla"ya geç basılırsa "Kod süresi doldu" hatası. Önceden giriş yapmak ve QR süresini 60 sn yapmak bunu çözer.
5. **QR için bugün onaylı gün gerekli (orta).** Temiz kurulumda bu yok; örnek öğrenci şart (bölüm 2).
6. **Development'ta hata olursa geliştirici hata sayfası (orta).** Hocaya kod ve yığın izi görünür. Production ortamında çalıştırmak bunu çözer.
7. **Zayıf demo şifreleri (orta).** 4 karakter ve hocanın önünde yazılacak. Kurulumda en az 8 karakterlik şifre kullanılmalı.
8. **Deneme sınırı (düşük-orta).** Aynı IP'den dakikada 10 giriş. Demoda hesaplar arasında hızlı geçişte takılınabilir; tünel kullanılırsa herkes ortak sayılır. Uygulamayı yeniden başlatmak sayacı sıfırlar.
9. **Push edilmemiş 7 commit (düşük, ama kayıp riski).** Bilgisayara bir şey olursa son iş kaybolur.
10. **LocalDB arada "Boru sonlandı" hatası (düşük).** Geçicidir; tekrar denemek çözer.

### Sonra yapılabilir (demo için gerekmez)

- Toplu öğrenci aktarma (CSV), personel ekleme ekranı, öğrenciyi pasif yapma. Demo tek personel ve birkaç öğrenciyle yapılabilir; sunumda "gelecek çalışmalar" olarak anlatılabilir.
- Yeni dönem ve bölüm oluşturma ekranları.
- İlk girişte şifre değiştirmeyi zorunlu tutma.
- QR girişine saat penceresi (ör. 08:30–16:00 dışında giriş yapılamaması). İş kuralı kararı gerektirir.
- Gerçek SMTP, SMS, internete yayın (HTTPS yönlendirmesi, forwarded header desteği, veritabanı yedeği), KVKK aydınlatma metni.

---

## 8. Öncelikli eylem planı (sunuma kadar)

| # | İş | Zorluk | Komut / not |
|---|---|---|---|
| 1 | Bekleyen 7 commit'i GitHub'a gönder | Kolay | `git push origin main` |
| 2 | Kurulum mekanizması: `SetupSeeder` (ayarlar, bölümler, birimler, aktif dönem, ilk personel yapılandırmadan), her ortamda ve sadece boş veritabanında çalışır | Orta | Kod değişikliği; migration gerekmez |
| 3 | Örnek öğrenciler (3 kişi, `Setup:SampleStudents` açıksa): biri **bugün** onaylı, biri gelecek hafta bekleyen, biri izin talebi | Orta | 2 ile birlikte |
| 4 | Production yapılandırması: `appsettings.Production.json` (gitignore'da) ve örnek dosyası; bağlantı dizesi, QR anahtarı, ilk personel bilgisi; 8+ karakter şifre | Kolay | `copy appsettings.Production.example.json appsettings.Production.json` |
| 5 | Kurulum betiği: `kurulum.ps1` (durdur, sil, kur, `App_Data` temizle, Production'da ağa açık başlat) | Kolay | `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1` |
| 6 | Telefon profili: `launchSettings.json`'a ağa açık bir profil ekle (`http://0.0.0.0:5166`) | Kolay | `dotnet run --launch-profile telefon` |
| 7 | Hotspot ile tam prova: bölüm 5'teki demo akışı baştan sona, gerçek telefonla | Kolay | 3. bölümdeki adımlar |
| 8 | Demo ayarları: Ayarlar'dan QR süresi 60 sn; telefonda önceden öğrenci girişi | Kolay | Kod değişikliği yok |
| 9 | Sunum sabahı veritabanını sıfırdan kur (eski veri riski) | Kolay | 5'teki betik (bugün için: `.\ornek-veri-yenile.ps1`) |
| 10 | (İsteğe bağlı) ngrok yedek planı: forwarded header desteği + deneme sınırında tünel notu | Orta | Önce denenmeli **(doğrulanmadı)** |
| 11 | (İsteğe bağlı) QR girişine saat penceresi | Orta | İş kuralı kararı gerekir |

Önerdiğim sıra: **1 → 2–5 (tek iş olarak) → 6 → 7–8 → sunum sabahı 9.** 10 ve 11, provada sorun çıkarsa ya da sen istersen yapılır.

---

**Soru:** Hangi adımdan başlayayım? Önerim, **1. adım (push)** ve ardından **2–5. adımlar (gerçek kurulum mekanizması + 3 örnek öğrenci + Production ayarı + kurulum betiği)**. Onaylarsan bu sırayla başlarım. Başka bir sıra ya da sadece belirli maddeler istersen numaralarını yazman yeterli.
