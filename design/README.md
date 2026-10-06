# Tasarım Rehberi

Bu klasördeki dosyalar uygulamanın tasarımıdır. Kaynak dosyalar `screens/` altında. Yanlarına `screenshots/` klasörüne ekran görüntüleri konursa Claude Code ikisini karşılaştırarak daha doğru çalışır.

`.dc.html` dosyaları özel biçimdedir ve doğrudan çalıştırılamaz. İçinde `<x-dc>`, `<sc-if>` (koşul), `<sc-for>` (döngü) ve `{{ ... }}` (veri yeri) vardır. Referans olarak oku: stiller satır içi (inline) yazılmıştır, yerleşim ve metinler buradan alınır. Dosyalardaki `./support.js` başvurusu bu paketin dışında kalan tasarım aracına aittir, uygulamada kullanılmaz.

## Ekranlar

| Dosya | Sayfa | Rol | Not |
|---|---|---|---|
| `Main.dc.html` | Giriş | Herkes | Üstte Öğrenci / Personel sekmesi, numara + şifre, "Şifremi unuttum" |
| `Ogrenci-Ana.dc.html` | Ana Sayfa | Öğrenci | Bugünün durumu, haftalık günler, aylık saat, son hareketler |
| `Ogrenci-Secim.dc.html` | Gün Seçimi | Öğrenci | Haftalık seçim, kurallar aşağıda |
| `Ogrenci-QR.dc.html` | QR Giriş / Çıkış | Öğrenci | Kamera ile QR okutma |
| `Ogrenci-Talep.dc.html` | İzin / Mazeret | Öğrenci | Talep formu + taleplerim listesi |
| `Ogrenci-Program.dc.html` | Ders Programı | Öğrenci | Gün gün dersler, program yükleme |
| `Ogrenci-Profil.dc.html` | Profil | Öğrenci | Bilgiler, bildirim ayarları, çıkış |
| `Personel-Dashboard.dc.html` | Genel Bakış | Personel | Bugünün sayıları ve listesi |
| `Personel-Ogrenciler.dc.html` | Öğrenciler | Personel | Arama, filtre, seçilen öğrencinin detayı |
| `Personel-Birimler.dc.html` | Birimler ve Kontenjan | Personel | Birim başına günlük kontenjan |
| `Personel-Onay.dc.html` | Onaylar | Personel | Gün seçimleri + izin/mazeret |
| `Personel-QR.dc.html` | QR Ekranı | Personel | Birim seçilir, yenilenen QR gösterilir |
| `Personel-Rapor.dc.html` | Raporlar | Personel | Puantaj, doluluk, birim grafikleri, indirme |
| `Personel-Ayarlar.dc.html` | Ayarlar | Personel | Dönem, kurallar, tatiller, bildirimler, işlem kayıtları |
| `Kapak.dc.html` | Kapak | — | Teslim kapağı, uygulamaya dahil değil |
| `Ogrenci-Panel.dc.html` | Birleşik öğrenci prototipi | — | Sadece gösterim, uygulamaya dahil değil |
| `canvas.json` | Yerleşim indeksi | — | Önemsiz, uygulamada kullanılmaz |

Öğrenci ekranları mobil için tasarlandı (390 px genişlik, altta 5 sekmeli menü: Ana Sayfa, Günlerim, QR, Talepler, Profil). Ders Programı, Profil'den açılır ve Profil sekmesi aktif görünür. Personel ekranları masaüstü için tasarlandı: solda koyu lacivert menü (232–260 px), sağda içerik, menü sırası: Genel Bakış, Öğrenciler, Birimler, Onaylar, QR Ekranı, Raporlar, Ayarlar. Dar ekranda menü içeriğin üstüne yığılır.

## Tasarım değişkenleri

Bunları `site.css` içinde CSS variable olarak tanımla ve her yerde onları kullan.

**Yazı tipi:** IBM Plex Sans (Google Fonts), ağırlıklar 400, 500, 600, 700. Yedek: `system-ui, sans-serif`.

**Renkler**
| Amaç | Değer |
|---|---|
| Ana renk (düğme, vurgu, aktif menü) | `#0B6E65` |
| Koyu lacivert (personel menüsü, koyu kartlar) | `#12303F` |
| Sayfa zemini | `#F3F5F2` |
| Kart zemini | `#FFFFFF`, kenar `#DDE2DD` |
| Ayırıcı çizgi | `#EAEDE8` |
| Ana metin | `#15212B` |
| İkincil metin | `#56626D` |
| Girdi/kontrol kenarı | `#8B968E` |
| Sönük zemin (devre dışı, nötr çip) | `#EEF1EC` |
| Başarı (çip zemin / metin) | `#DCEFEA` / `#0B5E56` |
| Uyarı (çip zemin / metin) | `#FCEBD0` / `#7A4106` |
| Hata (çip zemin / metin) | `#FDE8E5` / `#9B2518` |
| Koyu zeminde vurgu | `#7FD6C9`, ikincil metin `#C9D8DD` / `#B9CBD1` |

**Boyutlar:** Kart köşesi 14–18 px, düğme ve girdi köşesi 10–12 px, çip tam yuvarlak (999 px). En küçük dokunma alanı 44 px yüksekliğinde. Girdi yüksekliği 48 px. Başlıklar 26–30 px / ağırlık 600.

## Ortak bileşenler

- **Çip (durum etiketi):** küçük, yuvarlak, ağırlık 600, 12 px. Durum → renk eşlemesi: Çalışıyor/Onaylandı/Seçilebilir = başarı, Bekliyor/Bekleniyor/Yoğun gün = uyarı, Reddedildi/Mazeret bildirdi = hata, Seçildi = ana renk zemin + beyaz metin.
- **Segment düğmesi:** iki seçenekli, seçili olan ana renk zeminli. Giriş (rol), QR (giriş/çıkış), Talep (izin/mazeret) ekranlarında kullanılır.
- **Artır/azalt (stepper):** `−` ve `+` düğmeleri, ortada sayı. Sınıra gelince düğme soluk ve devre dışı. Birimler ve Ayarlar'da.
- **Aç/kapa anahtarı (toggle):** Profil ve Ayarlar'daki bildirimler.
- **Alt menü (öğrenci):** 5 sekme, aktif olan ana renk ve kalın.
- **Yan menü (personel):** aktif sayfa hafif açık zeminli.

## Ekran davranışları ve kurallar

**Giriş:** Öğrenci için "Öğrenci numarası", personel için "Sicil numarası" etiketi. Başarılı girişte rolüne göre Öğrenci Ana Sayfa veya Personel Genel Bakış açılır.

**Gün Seçimi (Öğrenci):**
- Haftalık takvim; her gün bir kart: gün adı, tarih, o günün dersleri, durum çipi.
- En az 1, en fazla 3 gün. Üstte ilerleme çubuğu (3 parça), 3 seçilince diğer günler "Limit doldu" olur.
- Çalışma saati sabit 09:00–16:00, kartta "Çalışma saati: 09:00–16:00" yazar. Saat önerisi yoktur.
- Dersi 09:00–16:00 ile çakışan gün kilitli: "Yoğun gün" çipi, "Ders yoğunluğu nedeniyle seçilemez" notu, kilit simgesi, seçilemez.
- Birimin günlük kontenjanı dolmuşsa o gün de seçilemez.
- "Seçimi Onaya Gönder" personele gönderir, "Seçiminiz personele gönderildi. Onay bekleniyor." mesajı çıkar.
- Seçimler **gerçek tarih** olarak kaydedilir (haftanın günü olarak değil). Hoca ileride aylık seçim isteyebilir.

**QR Giriş / Çıkış (Öğrenci):** Giriş Yap / Çıkış Yap seçilir, kamera çerçevesi açılır, okutunca "Giriş kaydedildi" / "Çıkış kaydedildi" ve saat gösterilir. Ders saatine denk gelen girişlerde uyarı gösterilir ve kayıt işaretlenir. Tasarımdaki "Kodu okut (demo)" düğmesi yalnızca prototip içindir, gerçek uygulamada kamera okuması olacak.

**QR Ekranı (Personel):** Birim seçilir. Ekranda o birime ait QR gösterilir ve her **30 saniyede** yenilenir (süre Ayarlar'dan değişir). QR'ın içindeki değer sunucuda üretilir ve süresi dolunca geçersiz olur, ekran görüntüsüyle başkası adına giriş yapılamaz. Yanda son okutmalar listelenir (Giriş / Geç giriş çipi).

**İzin / Mazeret (Öğrenci):** İzin = önceden planlanan, başlangıç + bitiş tarihi. Mazeret = beklenmedik, tek tarih. Açıklama zorunlu, belge ekleme isteğe bağlı. Altında "Taleplerim" listesi (Onaylandı / Bekliyor / Reddedildi).

**Ders Programı (Öğrenci):** Gün gün dersler (saat aralığı + ders adı). Çalışma saatiyle çakışan günler "Yoğun gün", çakışmayanlar "Seçilebilir". Excel/PDF yükleme düğmesi var (ilk aşamada elle girişle başlanabilir).

**Genel Bakış (Personel):** Üstte 4 sayı: Bugün çalışacak, Çalışıyor, Henüz gelmedi, Bekleyen onay. Altta bugünün çalışma listesi (öğrenci, bölüm, birim, giriş saati, durum) ve bekleyen onaylar özeti.

**Öğrenciler (Personel):** Arama (ad/numara), filtreler: Birim, Bölüm, Öğrenim türü. Tabloda öğrenci, bölüm, birim, çalışma günleri, durum. Bir öğrenciye tıklayınca sağ panelde detay: numara, bölüm, öğrenim türü, birim, çalışma günleri, bu ay çalışılan saat, devamsızlık, haftalık ders yoğunluğu şeridi.

**Birimler (Personel):** Birim listesi: ad, öğrenci sayısı, günlük kontenjan (artır/azalt, 1–30). "Değişiklikleri kaydet" ile kaydedilir. Üstte: birim sayısı, çalışan öğrenci, toplam günlük kontenjan.

**Onaylar (Personel):** İki sekme: Gün seçimleri / İzin-Mazeret. Her kayıtta Onayla ve Reddet. Karardan sonra durum çipi ve "Geri al" çıkar. "Bu sekmedekilerin tümünü onayla" toplu işlem. Gün seçimi satırında ders çakışması ve birim kontenjanı bilgisi gösterilir.

**Raporlar (Personel):** Dönem/ay seçimi, toplam çalışma saati, çalışan öğrenci, geç giriş, devamsızlık sayıları, aylık puantaj tablosu, gün bazlı doluluk grafiği (kontenjan çizgisiyle), en çok öğrenci çalışan birimler. Excel ve PDF indirme.

**Ayarlar (Personel):** Dönem (aktif dönem, tarihler, geçmiş dönemler arşivi), çalışma kuralları (haftalık en az/en çok gün, çalışma saatleri, QR yenileme süresi, geç giriş toleransı), tatil ve muafiyet günleri (bu günlerde seçim yapılamaz ve devamsızlık yazılmaz), bildirimler (e-posta, SMS, hatırlatma), işlem kayıtları (kim neyi ne zaman değiştirdi) ve KVKK notu.

## Sabit veriler

**Bölümler:** Bilgisayar Mühendisliği, Mekatronik Mühendisliği, Elektrik-Elektronik Mühendisliği, Makine Mühendisliği, Metalurji ve Malzeme Mühendisliği.

**Öğrenim türleri:** 1. Öğretim, 2. Öğretim.

**Çalışma birimleri (22):** Elektrik Elektronik Müh., Mekatronik Müh., Malzeme Müh., Bilgisayar Müh., Makina Müh., Bilgi İşlem, Dekanlık, Öğrenci İşleri, TÜBİTAK, İŞKUR, Teknisyen, Tahakkuk, Taşınır, Evrak Kayıt, Personel, Dijital Veri Merkezi, Eğitim Komisyonu, İş Sağlığı Güvenliği, Sağlık Kültür, ARDEK, İLTEK, Sosyal Medya ve Siber Güvenlik.

Birim başına günlük kontenjanlar tasarımda örnek amaçlı verilmiştir (Birimler ekranındaki rakamlar). Gerçek kontenjanlar sonradan girilecek.

## Mevcut sistem (referans)

Şu an çalışan öğrencilerin takibi aylık bir Excel dosyasında tutuluyor: her satır bir öğrenci (öğrenci no, bölüm, öğrenim türü, çalışma birimi), her sütun ayın bir günü, çalıştığı gün "1" ile işaretlenmiş, altta günlük toplamlar var. Günlük toplam yaklaşık 100–135 öğrenci. Bu yapı, yeni sistemde "çalışma günü seçimi" ve "günlük doluluk" olarak yeniden kurulur. İleride bu Excel'den veri içe aktarma yapılabilir.

## Açık kararlar (hocayla konuşulacak)

- Gün seçimi haftalık mı, aylık tek seferde mi olacak? Önceki sistem aylıktı. Bu yüzden seçimler gerçek tarih olarak saklanır, böylece iki yöntem de desteklenir.
- "Yoğun gün" kuralı: şu an 09:00–16:00 aralığında dersi olan gün seçilemez. Hoca farklı bir eşik isteyebilir.
