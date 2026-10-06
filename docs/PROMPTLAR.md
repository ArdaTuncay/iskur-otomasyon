# Claude Code'a vereceğin komutlar

Sırayla, birer birer yapıştır. Her birinin sonunda sonucu çalıştırıp kontrol et, sonra bir sonrakine geç.

## Aşama 0 · Kurulum

**1. Önce planı gör (kod yazdırmadan)**
```
CLAUDE.md, docs/PLAN.md ve design/README.md dosyalarını oku. Henüz kod yazma.
Önce bana şunları söyle: projeyi nasıl kuracağını, klasör yapısını ve veritabanı taslağında gördüğün eksik veya sorunlu yerleri.
Ben onaylayınca başlayacağız.
```

**2. İskeleti kur**
```
Onaylıyorum. ASP.NET Core MVC projesini bu klasörde oluştur (güncel LTS sürüm), EF Core ve SQL Server paketlerini ekle, .gitignore hazırla, git repo başlat ve ilk commit'i at.
Henüz özellik yazma. Bittiğinde projeyi çalıştırmak için gereken komutları CLAUDE.md'deki "Komutlar" bölümüne yaz.
```

## Aşama 1 · Temel

**3. Veritabanı**
```
docs/PLAN.md'deki veritabanı taslağına göre EF Core modellerini ve ilk migration'ı oluştur.
Seed verisi ekle: 5 bölüm, 22 birim (design/README.md'deki listeler), 1 dönem (2026–2027 Güz), 1 personel kullanıcısı, 3 örnek öğrenci ve onların örnek dersleri.
Demo şifreleri repoya düz yazma, appsettings.Development.json'a koy ve onu .gitignore'a ekle.
Bitince veritabanını güncelle ve tabloların oluştuğunu doğrula.
```

**4. Giriş sayfası ve düzenler**
```
design/screens/Main.dc.html sayfasını tasarımla birebir aynı yap.
Cookie authentication ve iki rol (Student, Staff) ekle. Öğrenci girişi → öğrenci ana sayfası, personel girişi → personel genel bakış (şimdilik boş sayfalar yeterli).
Tasarım değişkenlerini (design/README.md) wwwroot/css/site.css içine CSS variable olarak koy.
İki ortak düzen yap: öğrenci için alt menülü mobil düzen, personel için yan menülü masaüstü düzen. Menü öğeleri tasarımdaki gibi olsun (Ogrenci-Ana.dc.html alt menüsü, Personel-Dashboard.dc.html yan menüsü).
Bitince çalıştır, tasarımla farkları madde madde yaz, commit at.
```

## Aşama 2 ve sonrası: her sayfa için aynı kalıp

Aşağıdaki kalıpta `[DOSYA]` yerine sayfanın dosyasını yaz (örn. `Ogrenci-Secim.dc.html`) ve altına o sayfaya özel kuralı ekle.

```
design/screens/[DOSYA] sayfasını yap.
- Tasarımla birebir aynı olsun (renk, boşluk, metinler, yerleşim).
- Veriler tasarımdaki örnek değil, veritabanından gelsin.
- design/README.md'deki bu sayfanın davranış kurallarına uy, kuralları sunucuda da doğrula.
Bitince: derle, çalıştır, tasarımdan farkları madde madde listele, commit at.
```

**Örnek: Gün Seçimi**
```
design/screens/Ogrenci-Secim.dc.html sayfasını yap.
- Tasarımla birebir aynı olsun.
- Haftalık takvim, öğrencinin gerçek derslerine göre kilitli günleri hesapla (09:00–16:00 ile çakışan ders = kilitli).
- Birim kontenjanı dolan günü seçilemez yap.
- En az 1, en fazla 3 gün sınırını hem ekranda hem sunucuda uygula.
- Seçimleri gerçek tarih olarak WorkDaySelections tablosuna Pending durumuyla kaydet.
Bitince: derle, çalıştır, tasarımdan farkları madde madde listele, commit at.
```

**Örnek: QR sistemi (iki sayfa birlikte)**
```
design/screens/Personel-QR.dc.html ve design/screens/Ogrenci-QR.dc.html sayfalarını yap.
- Personel ekranında seçilen birim için sunucuda zaman sınırlı bir QR token üret (30 saniye), QRCoder ile QR görseli oluştur, sayfa 30 saniyede bir yenilesin.
- Öğrenci ekranında tarayıcı kamerasıyla QR okut, sunucuya gönder. Sunucu şunları kontrol etsin: token geçerli ve süresi dolmamış mı, öğrencinin o gün için onaylı seçimi var mı, giriş/çıkış sırası doğru mu.
- Ders saatine denk gelen girişi işaretle ve uyarı göster.
- Geç giriş toleransını Settings tablosundan oku.
Bitince: derle, çalıştır, tasarımdan farkları listele, commit at.
```

## İpuçları

- Bir şey beğenmezsen "tasarımda şöyle, şu an şöyle, düzelt" de. Ekran görüntüsü vermek işi hızlandırır.
- Claude Code bir şeyi bozarsa `git log` ve `git checkout` ile önceki commit'e dönebilirsin.
- Her sayfadan sonra sorabilirsin: "Bu sayfayı kod olarak bana anlat." Hoca sorarsa cevap verebilmen için.
- Bir oturum çok uzayıp karışırsa yeni oturum aç. `CLAUDE.md` yeni oturumda yine okunur.
