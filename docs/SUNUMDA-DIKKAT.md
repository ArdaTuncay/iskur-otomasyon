# Sunumda Dikkat

Sunumu yapan için hatırlatma notları; hocaya verilecek belge değildir. Gösterim sırası [vizesunum/5-sunum-senaryosu.md](../vizesunum/5-sunum-senaryosu.md)'de, adım adım prova listesi [PROVA-LISTESI.md](PROVA-LISTESI.md)'de.

**Vize gösterimi: 6 Kasım 2026 Cuma, 09:30'dan itibaren** (kesin saat hoca tarafından duyurulacak). Ayrıca bitirme tezi şablonunda rapor istendi (giriş, kaynak araştırması, yöntem, geliştirilen uygulama, kaynaklar; raporda kod olmayacak).

## 6 Kasım'a özel

- Ayın 6'sı plan girme günlerinin (15–25) dışında: gelecek ay (Aralık) planı için Ayarlar'dan aç (aşağıda "Tarih ve saat koşulları").
- O hafta vize haftası. Kurulum sınav tarihlerini doldurmaz; "sınav haftasında en az gün aranmaz" kuralını göstermek için Ayarlar > Dönem'de vize başlangıcı 2 Kasım, bitişi 6 Kasım girilebilir (aynı zamanda güncelleme gösterimi).
- Kurulum 09:30'dan önce yapılmalı; QR 08:30'da açılır.
- Grup kalabalık (39 kişi); senaryonun kısa sürümü (5–7 dk) senaryo belgesinin sonunda.

## Sunumdan önce (sunum günü sabahı)

1. **Testleri kurulumdan önce çalıştır (isteğe bağlı).** `dotnet test tests/IskurOtomasyon.Tests` komutu 186 testi yaklaşık 20 saniyede çalıştırır. Uygulama çalışırken test çalıştırılırsa derleme, kilitli DLL yüzünden hata verir; bu yüzden önce testler, sonra kurulum.
2. **Kurulumu sunum günü yap:** `powershell -ExecutionPolicy Bypass -File .\kurulum.ps1`
   - Sunum veritabanını (`IskurOtomasyon`) silip 20 örnek öğrenciyle yeniden kurar ve `App_Data`'yı temizler.
   - Uygulamayı Production'da `http://0.0.0.0:5166` ile başlatır; telefon adresini ve şifrelerin bulunduğu ayar anahtarlarını ekrana yazar.
   - Örnek verinin tarihleri kurulum gününe göredir: Elif'in "bugün" çalışma günü, girişler, Kerem'in devamsızlığı, gelecek ayın bekleyen planları.
   - Önceki bir gün kurulursa aradaki günlerde giriş olmadığı için herkese devamsızlık yazar ve Elif'in "bugün"ü kayar.
   - Kurulum günü hafta sonu, tatil ya da dönem dışıysa kurulum uyarı verir.
   - `appsettings.Production.json` gerekir (repoda yok). İçindeki `BURAYA-...` yer tutucuları dolu olmalı.
3. **Şifreler repoda yok.** `appsettings.Production.json` içinde:
   - `Setup:StaffPassword`: 1001'in şifresi,
   - `Setup:SamplePassword`: 101–120 ve 2001–2010'un şifresi (hepsi aynı).
4. **Bilgisayar ve ağ:**
   - Uyku ve ekran koruyucuyu kapat, şarja tak.
   - Telefon ile bilgisayar aynı ağda olmalı (gerekirse telefonun hotspot'u).
   - Telefondan kurulumun yazdığı `http://IP:5166` adresi açılır.
5. **Veritabanı aracını hazırla:**
   - SQL Server Management Studio 22 → Sunucu `(localdb)\MSSQLLocalDB` → Windows Authentication → `IskurOtomasyon`.
   - File → Open → `vizesunum/veritabani/ornek-sorgular.sql`.
   - Yedek araç: VS Code'daki SQL Server (mssql) eklentisi; ikisi de bu bilgisayarda kurulu.
6. **Yedek görseller:** bir şey çalışmazsa `vizesunum/ekranlar` ve `vizesunum/diyagramlar` içindeki PNG'ler gösterilir. `er-diyagrami.html` ve `is-akislari.html` internet ister, PNG'ler istemez.

## Tarih ve saat koşulları

- **Plan girme günleri:** gelecek ayın planı yalnız ayın **15–25**'i arasında girilir ve düzeltilir. Sunum bu aralığın dışındaysa:
  1. Ayarlar → "Plan girme başlangıcı" 1, "Plan girme bitişi" 28 → **Ayarları kaydet**.
  2. Bu adım aynı zamanda güncelleme gösterimidir ve işlem kaydına yazılır.
- **Bu ayın planı:**
  - Yalnız planı olmayan (103 Zeynep, 107 Fatma, 114 Oğuzhan) ya da planı reddedilen öğrenci girebilir.
  - Yalnız yarından sonraki günler seçilebilir.
  - Ayın son iş günündeysen bu ay için gün kalmaz: gelecek ayı kullan (gerekirse plan girme günlerini aç).
- **110 Can Aslan'ın reddedilen planı** gelecek aya aittir. Reddedilen plan plan girme günlerinin dışında da düzeltilip yeniden gönderilir; bunun için ayar açmaya gerek yok.
- **QR:**
  - Kod yalnız hafta içi, tatil olmayan bir günde **08:30–16:30** arasında üretilir; dışında QR Ekranı "Kod kapalı" der. Bu da bir kuraldır, gösterilebilir.
  - Elif için QR Ekranı'nda birim **Öğrenci İşleri** seçilmeli; başka birimin kodu reddedilir.
  - İlk okutma giriştir. Çıkış için bir sonraki kodu (30 sn sonra) okut; aynı kod ikinci kez kabul edilmez.
- **16:30'dan sonra** Genel Bakış bugünün öğrencilerini "Bekleniyor" gösterir; bu normal.

## Gösterim için hazır değerler

- **Kayıt formu gösterimi:** 20 örnek öğrencinin hepsi kayıtlı. Kayıt formunu görmek için sunumda yeni öğrenci eklenir:
  - Numara 121, ad örneğin "Deniz Acar", e-posta `ogrenci121@example.com`, bölüm Bilgisayar Mühendisliği.
  - Geçici şifre bir kez gösterilir; not al.
  - Kayıt formu için geçerli uydurma değerler (kontrol haneleri doğru, gerçek kişiye ait değil):

    | Alan | Değer |
    |---|---|
    | T.C. kimlik no | 12112112168 |
    | IBAN | TR57 0006 1000 0000 0000 0001 21 |
    | Cep telefonu | 0555 000 01 21 |
    | Kayıt yılı | 2024 |

  - Hata göstermek için geçersiz T.C.: `12345678901`.
  - Yeni öğrencinin plan girebilmesi için önce birim atanmalı (Öğrenciler → Birim ata).
- **Sorumlu personel atama:** 2001 ile giriş → 118 Yusuf Aydemir (sorumlu personeli olmayan) → Sorumlu personel ata → Ayşe Şahin.
- **Devamsızlık uyarısı:** 116 Kerem Polat (Genel Bakış → Uyarılar; Öğrenciler'de sarı çip).
- **Aynı öğrencinin farklı ayları:** 104 Ali Yılmaz'ın geçen ay ve bu ay onaylı planı, gelecek ay bekleyen planı var (`ornek-sorgular.sql`, 3. sorgu).
- **Bekleyen onaylar:**
  - Aylık planlar: 102 Mert (dersli gün açıklamalı), 104, 109, 112, 117.
  - İzin onay beklemez (19 Kasım): öğrenci Günlerim'de onaylı güne dokunup "İzin al" der. Örnek izinli gün: genelde 104 Ali (İzinler sayfası).
- **Geçmiş aylar (öğrenci):** 104–120'nin geçen ay planı onaylı. Örneğin 104 Ali ile giriş → Günlerim → **Geçmiş** → geçen ay → "Bu ayın devam kayıtları".
- **Planı düzenle (Fakülte Yönetimi):** Aylık planlar → bu ay → 104 Ali → **Düzenle** → yarından sonraki bir günün vardiyasını değiştir → neden yaz → **Değişikliği kaydet**. Haftaya 4. gün eklenirse sunucu reddeder (kural gösterimi). Değişiklik Ayarlar > İşlem kayıtları'nda görünür.
- **§10 filtreleri:** Filtreli raporlar → Devam: "Devamsızlığı olan" ya da Sınırlar: "Devamsızlık sınırına yaklaşan/aşan" → 116 Kerem. Çalışma günü "Salı" seçilince yalnız Salı günleri sayılır.

## Hocanın sorabileceği sorular

- **Fakülte Yönetimi öğrencinin planını değiştirebiliyor mu?**
  - Evet (gereksinim §2.1): Aylık planlar → Düzenle. Yalnız yarından sonraki günler; geçmiş günlere girişler ve ödeme bağlı olduğu için değişmez.
  - Plan onaylıysa onaylı kalır, onay tarihi değişmez (değişseydi önceki günlerin devamsızlık hesabı değişirdi). Neden zorunlu, işlem kaydına yazılır.
- **Öğrenci geçmiş yıllarını görebiliyor mu?**
  - Çalışma Planı → Geçmiş (bütün önceki aylar), Devam kayıtlarım'da ay seçici, İzinler'de bütün izinler (geri alınanlar dahil).
- **§10'daki filtreler nerede?**
  - Filtreli raporlar'da: yıl, ay, bölüm, sorumlu personel, öğrenci, program durumu (başlangıç/bitiş dahil), çalışma günü ve saati, devam, izin, görev durumu, izin hakkı ve devamsızlık sınırı. Ekran ve CSV aynı filtreyi kullanır.
- **Dekanlık ve fakülte sekreterliği neden ayrı rol değil?**
  - Gereksinim §2.1'de yetkileri aynı; tek rol aynı sonucu daha az kodla verir.
  - Ayrı kişiler için ayrı hesap Kullanıcılar ekranından açılır.
- **Farklı yıllar nasıl ayrılıyor?**
  - `MonthlyPlans`'ta yıl ve ay alanı var; (öğrenci, yıl, ay) benzersiz. Günler gerçek tarih.
  - Örnek veride geçmiş yıl kaydı yok: eski demo verisi 19 Ekim'de sadeleştirildi.
  - Filtreli raporlar'da yıl seçilir; Ayarlar'daki "Geçmiş dönemler" eski dönemi raporlarla açar.
- **Devamsızlık neden tabloda tutulmuyor?**
  - Saklanırsa izin onayı ya da devam düzeltmesinden sonra tutarsız kalır.
  - Her seferinde kuralla hesaplanır: onaylı planlı gün, giriş yok, tatil ya da onaylı izin değil.
- **QR neden kopyalanamıyor?**
  - Değer sunucunun gizli anahtarıyla imzalı ve 30 saniyelik pencereye bağlı; süre dolunca reddedilir.
  - Aynı aralıkta tek giriş ve tek çıkış yapılabilir.
- **Ödeme tutarı nasıl hesaplanıyor?**
  - Günlük ücret: tam gün (7 saat) 1375 TL, Ayarlar'dan değişir. Tutar saate göre orantılı: gerçekleşen saat ÷ 7 × 1375 (yarım gün 687,50 TL).
  - Kural netleşince yalnız tek bir yöntem değişir (`WorkReports.Payment`).
- **T.C. ve IBAN neden şifrelenmiyor?**
  - Erişim sınırlı ve her görüntüleme kayıtlı; listelerde maskeli.
  - Şifreleme anahtar yönetimi ve mükerrer T.C. kontrolü sorununu getirir (`docs/PLAN.md` > Kararlar).
- **Şifreler nasıl saklanıyor?**
  - ASP.NET Core `PasswordHasher` ile hash'li.
  - Geçici şifre ekranda yalnız bir kez gösterilir.

## Sunumdan sonra

- `kurulum.ps1` yeniden çalıştırılmadıkça sunumda girilen veriler (121, Zeynep'in planı, atamalar) sunum veritabanında kalır.
- Geliştirme veritabanı (`IskurOtomasyon_Dev`) kurulumdan etkilenmez. O da 23 Ekim'de 20 öğrenciyle sıfırdan kuruldu; eski hâlinin yedeği `yedekler\IskurOtomasyon_Dev-2026-10-23-2007.bak`'ta (repoda değil).
