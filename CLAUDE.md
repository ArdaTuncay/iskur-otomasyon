# İŞKUR Öğrenci Çalışma Takip Otomasyonu

## Proje
Selçuk Üniversitesi Teknoloji Fakültesi'nde İŞKUR programındaki öğrencilerin kaydı, aylık çalışma planı, QR ile devam takibi, izin hakkı, sorumlu personel/görev takibi ve aylık raporları için web uygulaması. Ders projesi (2026–2027 Güz). Tek geliştirici: Arda Tuncay.

- Gereksinimler `docs/GEREKSINIMLER.md`'de (20 Ekim 2026'da geldi, proje buna göre değiştirildi). Vize teslim esasları: `docs/VIZE-ESASLARI.md`.
- İlk sürüm (iki rol, haftalık gün seçimi) `v1-haftalik` git etiketinde durur.
- 19 Kasım toplantısı değişiklikleri `docs/YENILIKLER.md`'de. OBİS/okul API'sine geçmeden önceki son hâl (yerel şifre, geçici şifre, kayıt formu; 1–8. maddeler uygulanmış) `v2-yerel-sifre` etiketinde durur. API işi bozulursa `git checkout v2-yerel-sifre` ile o hâle dönülür.
- **İki giriş modu (24 Kasım, kullanıcı isteği; sunumda ikisi de hazır olmalı):** **Kayıtlı** (`Auth:Mode = Local`; yerel şifre, geçici şifre, kayıt formu; bugünkü sistem) ve **OBİS'li** (`Auth:Mode = Obis`; şifre Selçuk OBİS'te doğrulanır, kişi numarasıyla OBİS'ten getirilip eklenir, ilk girişte yalnız IBAN). Gerçek OBİS API'si henüz yok: OBİS'li mod sahte OBİS'le (`Obis/FakeObisClient.cs`) çalışır; API gelince `HttpObisClient` yazılıp `Obis:Client = Http` yapılır. Her modun kendi veritabanı var (`DefaultConnection` / `ObisConnection`). Kod `Obis/` klasöründe; ayrıntı `PROJE-REHBERI.md`.
- Kaynaklar çelişirse öncelik: bu dosya ve `docs/PLAN.md` > Kararlar → `docs/GEREKSINIMLER.md` → `design/README.md`. `design/README.md`'deki bazı ekran kuralları (haftalık seçim, dersli günün kilitlenmesi) ilk sürüme aittir.

## Teknoloji
- ASP.NET Core MVC (Razor views), güncel LTS .NET sürümü
- Entity Framework Core, Code First + migrations
- SQL Server (geliştirmede LocalDB veya SQL Server Express)
- Kimlik doğrulama: cookie auth. Dört rol, kişi başına tek rol: `Student` (Öğrenci), `Staff` (Fakülte Yönetimi: Dekanlık ve Fakülte Sekreterliği), `DepartmentHead` (Birim Yetkilisi; eski adı Bölüm Başkanı), `Advisor` (Sorumlu Personel; eski adı Danışman). `Staff` adı korunur, çünkü mevcut personel ekranları bu rolün ekranlarıdır. Rol adları 19 Kasım'da yalnız arayüzde değişti; koddaki `DepartmentHead`/`Advisor` adları ve yorumlardaki "bölüm başkanı"/"danışman" bu rolleri anlatır. Birim Yetkilisi yine kendi **bölümünün** öğrencilerini görür (kullanıcı kararı, 23 Kasım).
- Ön yüz: Razor + tek `wwwroot/css/site.css` (tasarım değişkenleri CSS variable olarak) + az miktarda vanilla JS. Ağır JS framework kullanma.
- QR: sunucuda QRCoder (NuGet) ile üretilir; içinde öğrenci sayfasının adresi vardır, öğrenci telefonunun kamerasıyla okutur.
- Dışa aktarma: CSV (Excel açar), ek paket yok.

## En önemli kural: tasarım birebir, yeni ekranlar aynı dilde
- Mevcut ekranlar `design/screens/` altında. Bir sayfayı yapmadan önce ilgili `.dc.html` dosyasını oku, ayrıca `design/README.md`'deki kurallara uy (çelişkide yukarıdaki öncelik geçerli).
- Renk, boşluk, yazı tipi, köşe yuvarlaklığı, metinler ve etiketler (Türkçe) tasarımdaki gibi olacak.
- `.dc.html` dosyaları özel bir biçim (`<x-dc>`, `<sc-if>`, `<sc-for>`, `{{ }}` delikleri). Çalıştırılmazlar, referanstır: stilleri ve yerleşimi al, Razor'a çevir. `{{ }}` yerleri veritabanından gelecek veridir.
- Tasarımdaki örnek veriler (isimler, sayılar) uydurmadır, gerçek veri değil.
- Tasarımı olmayan yeni ekranlar (kayıt formu, aylık plan takvimi, birim yetkilisi ve sorumlu personel ekranları, görevler, izin hakkı vb.) mevcut tasarım dilinde yapılır: aynı CSS değişkenleri, bileşenler (kart, çip, segment, stepper, toggle, tablo), düzenler ve metin üslubu. Kodlamadan önce yerleşimini kısaca yaz, onay al.
- Gereksinim yüzünden değişen mevcut ekranlarda (ör. Gün Seçimi → aylık takvim) önce neyin değişeceğini yaz, onay al; değişmeyen kısımlar tasarıma birebir kalır.
- Gereksinimlerde ve tasarımda olmayan bir şey eklemeden önce bana sor.
- `Kapak.dc.html` ve `Ogrenci-Panel.dc.html` uygulamaya dahil değil (teslim için hazırlanmış kapak ve birleşik prototip).

## Çalışma şekli
- Aşamalar `docs/PLAN.md`'de. Bir seferde bir sayfa veya özellik. İş bitince derle, çalıştır, tasarımla (yeni ekranda onaylanan yerleşimle) karşılaştır ve farkları madde madde yaz.
- Her özellikten sonra git commit (kısa, Türkçe mesaj).
- Şema değişikliği her zaman yeni migration ile. Elle SQL ile şema değiştirme.
- Şifreler hash'li (ASP.NET Core `PasswordHasher`). Gerçek öğrenci verisi repoya konmaz. Seed yalnızca örnek veri içerir. Demo şifreleri `appsettings.Development.json` veya user-secrets'ta tut, repoya düz yazma.
- Sınıf, özellik ve değişken adları İngilizce, arayüz metinleri Türkçe.
- Kod kısa ve okunur olsun. Hoca kodu soracak, anlatabilmem gerekiyor. Büyük bir karar aldığında nedenini bir cümleyle yaz.

## Sadelik kuralları
Bu proje sunulacak, her parçasını ben anlatabilmeliyim.
- Ekstra katman yok: repository, generic servis, gereksiz soyutlama kullanma. Controller → DbContext → View yeterli. Bir iş kuralı birden fazla yerde kullanılıyorsa tek bir küçük sınıfa koy (örn. `WorkDayRules`).
- Yeni NuGet paketi eklemeden önce sor.
- Bir dosya tek iş yapsın ve kod dosyaları 150 satırı geçmesin (`wwwroot/css/site.css` hariç). Geçecekse nedenini söyle.
- Akıllı kısayol yerine okunur kod yaz (karmaşık LINQ zinciri yerine adım adım).
- Her controller ve sınıfın başına 1-2 satır Türkçe yorum yaz: ne işe yarar.
- Sadece gereksinimlerdeki ve tasarımdaki özellikleri yap. Ekstra özellik, ayar veya soyutlama ekleme.
- Her adımdan sonra `PROJE-REHBERI.md` dosyasını güncelle.

## Yetki ve kişisel veri
- Her sayfa rolle (`[Authorize(Roles = ...)]`) **ve** veri kapsamıyla korunur: birim yetkilisi yalnızca kendi bölümünün, sorumlu personel yalnızca kendisine atanmış öğrencilerin, öğrenci yalnızca kendi verisini görür. Kapsam filtresi tek küçük sınıftadır (örn. `StudentScope`); öğrenci verisi okuyan her sorgu oradan geçer.
- Giriş yapan kullanıcı her zaman cookie'den bulunur, formdan ya da adresten değil.
- T.C. kimlik no ve IBAN'ın tam hâlini yalnızca öğrencinin kendisi ve `Staff` görür; listelerde maskelidir (`*******1234`). Görüntüleme, değiştirme ve dışa aktarma `AuditLogs`'a yazılır. Veritabanında düz metin durur.
- Geçmiş korunur: ayrılan öğrenci silinmez, pasife alınır; birim/sorumlu personel atamaları, plan değişiklikleri, kararlar ve düzeltmeler geçmişiyle saklanır.

## İş kuralları (özet; kararların nedenleri `docs/PLAN.md` > Kararlar'da)
**Kayıt ve atama**
- Kayıtlı mod: Fakülte Yönetimi öğrenciyi temel bilgileriyle (numara, ad, e-posta, bölüm, öğrenim türü) ekler; geçici şifre ekranda bir kez gösterilir. Bölümü Fakülte Yönetimi seçer, çünkü birim yetkilisinin hangi öğrencileri göreceğini bu belirler.
- OBİS'li mod: yalnız öğrenci numarası / sicil numarası yazılır, bilgiler OBİS'ten gelir (IBAN hariç); bölüm OBİS'teki bölümle eşleşirse seçili gelir. Geçici şifre, Şifre değiştir ve Şifremi unuttum yok. Girişte ad, e-posta ve bölüm OBİS'ten tazelenir; OBİS'te olup sistemde kaydı olmayan giremez.
- Öğrenci ilk girişte kayıt formunu (Kayıtlı: T.C., IBAN, telefon, kayıt yılı; OBİS'li: yalnız IBAN) doldurmadan başka sayfaya geçemez.
- Birimi Fakülte Yönetimi, sorumlu personeli birim yetkilisi sonradan atar. Birim yetkilisi sorumlu personel olarak da atanabilir.
- Öğrencinin programa katılım dönemleri (başlangıç, bitiş) ve aktif/pasif durumu tutulur.

**Aylık plan**
- Her ay ayrı plan; plan girme ve düzeltme tarihleri Ayarlar'dan.
- Haftada en az 1, en fazla 3 gün (sınırlar Ayarlar'dan). Sınav döneminde (Ayarlar'da tanımlı) haftalık en az gün kuralı aranmaz; ayda en az 1 gün (sigorta, 19 Kasım) her zaman aranır.
- Her gün tam gün: 09:00–16:00 (7 saat; saatler Ayarlar'dan). Yarım gün yok (toplantı kararı, 23 Kasım; gereksinim §4.1 madde 7 kalktı). Takvimde gün onay kutusuyla seçilir.
- Resmî tatil seçilemez. Birimin günlük kontenjanı dolan gün seçilemez (gönderilmiş ve onaylı planlar sayılır).
- İŞKUR boyunca en fazla 140 iş günü (19 Kasım; sabit, Ayarlar'da yalnız gösterilir): önceki yıllar dahil sistemdeki planlar sayılır (elle giriş yok); geçmiş gün girişi varsa, bugünkü ve ileri gün (bekleyen ya da onaylı plan) izinli değilse sayılır. Sınırı aşan plan gönderilemez, personel de aşacak şekilde düzenleyemez. Kalan gün öğrencinin Çalışma Planı'nda ve personelin öğrenci detayında görünür.
- Dersi çalışma saatiyle çakışan gün kilitli değildir: sarı görünür, öğrenci not yazmadan seçemez. Dersler öğrencinin yüklediği ders programından gelir.
- Takvim renkleri: yeşil uygun/seçili, kırmızı tatil/uygun değil, sarı dersli/not gerekli, gri dönem dışı ya da geçmiş (bu plan için belirlenmeyen gün). Rengin yanında metin ya da simge de olur.
- Onay ay bazındadır: Fakülte Yönetimi planın tamamını onaylar ya da gerekçeyle reddeder, öğrenci düzeltip yeniden gönderir. Reddedilen plan plan girme tarihlerinin dışında da düzeltilip gönderilebilir. Planın durumu ve değişiklik tarihleri saklanır.
- Tarihler hafta/gün olarak değil, **gerçek tarih** olarak saklanır.
- Personel, öğrencilerin aylık planlarını Aylık planlar listesinde görür (kendi kapsamında); satırda yalnız "Çalışma tablosunu göster" düğmesi vardır, günler bu düğmeyle açılan takvimdedir. Fakülte Yönetimi bekleyen ya da onaylı planın yalnız yarından sonraki günlerini değiştirir: aynı kurallar, plan girme tarihleri aranmaz, durum ve karar değişmez, neden zorunlu ve işlem kaydına yazılır.
- Öğrenci geçmiş ayların planını (Çalışma Planı > Geçmiş) ve devam kayıtlarını ay seçerek görür; izinleri geçmiş yıllar dahil, alındığı (ve geri alındıysa geri alındığı) tarihle listelenir.

**Devam (QR)**
- Birimdeki ekranda 30 sn'de yenilenen QR (Ayarlar'dan 15/30/60); kod yalnızca çalışma günü ve saatinde üretilir.
- Sunucu öğrenciyi, tarihi, saati, onaylı planı ve kodun süresini kontrol eder. Aynı gün tek giriş, tek çıkış.
- Yetkilinin yaptığı düzeltme, nedeni ve düzelten kullanıcıyla saklanır.

**İzin ve devamsızlık**
- Tek tür: İzin (19 Kasım; mazeret ve sağlık raporu kalktı). Gerekçe ve onay yok. Öğrenci Çalışma Planı'nda onaylı planının bugünkü ya da sonraki bir gününe dokunup "İzin al" der; izin hemen haktan 1 gün düşer. Gün gelmeden "İzni geri al" yapılabilir; geri alınan izin silinmez, haktan düşmez. Kalan hakkı yetmeyen gün için izin alınamaz. Sigorta için ayda en az 1 gün çalışılır: ayın izinsiz kalan son çalışma günü için izin alınamaz (geçmiş gün ancak giriş yapılmışsa çalışılmış sayılır). İzinli gün personel planı düzenlerken değiştirilemez.
- İzin hakkı katılım dönemi başına ve dönemin uzunluğuna göre (19 Kasım): dönem 4 aydan kısaysa 4 (24 Kasım; önce 6), 4 ay ya da daha uzunsa 10 gün (üç değer de Ayarlar'da). Uzunluk katılım döneminin başlangıç–bitişinden; açık dönemde bitiş, başladığı akademik dönemin sonudur. Geçen yıl çalışıp yeniden gelen öğrenciye 140 günden kalan kadar kısa bir dönem açılırsa hak 4 gün olur.
- Devamsızlık tabloda tutulmaz, hesaplanır: onaylı planlı gün, giriş yok, tatil ya da onaylı izin değil.
- İzin hakkına ya da devamsızlık sınırına yaklaşan/aşan öğrenci uyarıyla gösterilir (eşikler Ayarlar'da). Sistem yalnızca uyarır; ilişik kesme kararını Fakülte Yönetimi verir ve kaydeder.

**Sorumlu personel ve görev**
- Sorumlu personel görev atar (açıklama, atanma ve hedef tarih), Tamamlandı/Tamamlanmadı işaretler, tarihli not ekler; eski değerlendirmeler silinmez.
- Devamsızlık bildirimi: sorumlu personel → birim yetkilisi → gerekirse dekanlık. Sistem içi listede görünür, ayrıca e-posta gider.

**Raporlar**
- Filtreler (yıl, ay, bölüm, sorumlu personel, öğrenci, durum) ekrana ve CSV'ye aynı uygulanır.
- Ay sonu dökümü: T.C., ad soyad, IBAN, bölüm, birim, ay/yıl, planlanan gün, gerçekleşen gün, toplam saat, izinli gün.
- Ödeme listesi (yalnız Fakülte Yönetimi): T.C., ad soyad, telefon, IBAN, çalışma saati, ödenecek tutar (T.C. 19 Kasım'da geri geldi; ekranda maskeli, CSV/Excel'de tam). Ücret Ayarlar'da günlük (varsayılan 1375 TL); tutar = gerçekleşen gün × günlük ücret.

## Komutlar
Proje kökünde çalıştır (proje adı `IskurOtomasyon`, .NET 10).

- Derle: `dotnet build`
- Çalıştır: `dotnet run --launch-profile http` → http://localhost:5166
- Veritabanları (LocalDB): Kayıtlı mod: `IskurOtomasyon_Dev` geliştirme (eski örnek veri), `IskurOtomasyon_Deneme` elle deneme/test notları (onaylı planlar burada), `IskurOtomasyon` Production/sunum. OBİS'li mod: `IskurOtomasyon_Obis_Deneme` (Development'ta `ObisConnection`), `IskurOtomasyon_Obis` Production/sunum.
- **"Kayıtlı başlat"** (ya da yalnız "sistemi başlat"): `$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=IskurOtomasyon_Deneme;Trusted_Connection=True;TrustServerCertificate=True'; dotnet run --launch-profile http`
- **"OBİS'li başlat"**: `$env:Auth__Mode = 'Obis'; dotnet run --launch-profile http` (veritabanı `IskurOtomasyon_Obis_Deneme`; yoksa önce `$env:Auth__Mode = 'Obis'; dotnet ef database update`). Sahte OBİS şifresi herkes için `Obis:FakePassword`, yoksa `Setup:SamplePassword`. OBİS'ten eklenebilecek uydurma kişiler: öğrenci 121–125, personel 3001–3002.
- Yerel ayar: `appsettings.Development.example.json` dosyasını `appsettings.Development.json` olarak kopyala (bağlantı dizesi LocalDB için hazır, dosya .gitignore'da).
- Production (demo/sunum) ayarı: `appsettings.Production.example.json` → `appsettings.Production.json` (gitignore'da); `BURAYA-...` yer tutucularını doldur (QR anahtarı, personel ve örnek öğrenci şifreleri en az 4 karakter). Production'da ağa açık çalıştırma: `$env:ASPNETCORE_ENVIRONMENT = "Production"; dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"`
- Migration ekle: `dotnet ef migrations add <Ad>` (dotnet-ef projeye yerel araç olarak ekli: `dotnet-tools.json`)
- Veritabanını güncelle: `dotnet ef database update`
- Sıfırdan kurulum (sunum günü sabahı; örnek öğrencinin "bugün" onaylı günü kurulum gününe göre hesaplanır): `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1 [-Mod Kayitli|Obis]` (varsayılan Kayitli; uygulamayı durdurur, veritabanını Production ayarlarıyla silip kurar, App_Data'yı temizler, telefon adreslerini yazar, uygulamayı Production'da `http://0.0.0.0:5166` ile başlatır). Kurulum verisi açılışta `SetupSeeder` / `SampleStudentsSeeder` ile eklenir.
- Yedek: `powershell -ExecutionPolicy Bypass -File .\yedekle.ps1 [-Ortam Development] [-Mod Obis]` → `yedekler\<veritabanı>-<tarih>.bak` (gitignore'da, App_Data dışında). Geri yükleme: `.\geri-yukle.ps1 -Yedek <dosya> [-Ortam Development] [-Mod Obis] [-Hedef YeniAd]` (hedef verilmezse asıl veritabanının üzerine yazar, EVET onayı ister).
- Test: `dotnet test tests/IskurOtomasyon.Tests` (xUnit; kural testleri veritabanı istemez, kurulum ve veri kapsamı testleri LocalDB'de geçici veritabanı açıp siler)

## Planlar
- Gereksinimler: `docs/GEREKSINIMLER.md`; vize teslim esasları: `docs/VIZE-ESASLARI.md`
- Aşamalar, kararlar ve veritabanı: `docs/PLAN.md`, şema: `docs/VERITABANI.md`
- Teslim belgeleri: gereksinim analizi `docs/GEREKSINIM-ANALIZI.md`, kullanım kılavuzu `docs/KULLANIM-KILAVUZU.md`
- Vize teslim klasörü: `vizesunum/` (vize maddelerine göre belgeler, iş akışı ve ER diyagramları, ekran görüntüleri, şema betiği, sunum senaryosu); sunumu yapanın hazırlık notları `docs/SUNUMDA-DIKKAT.md`
