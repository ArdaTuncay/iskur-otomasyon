# Teknoloji Fakültesi İŞKUR Otomasyonu — Yazılım Geliştirme Gereksinimleri ve İşleyiş Dokümanı

Kaynak: hocanın gönderdiği `iskur.pdf` (20 Ekim 2026; metin aynen aktarıldı). Vize teslim esasları: `docs/VIZE-ESASLARI.md`. Her maddenin nasıl karşılandığı: `docs/GEREKSINIM-ANALIZI.md`.

## 1. Projenin Amacı

Teknoloji Fakültesi bünyesinde yürütülen İŞKUR öğrenci programı süreçlerinin dijital ortamda yönetilmesi amacıyla bir web otomasyonu geliştirilecektir. Otomasyon; öğrenci kayıtlarının tutulması, aylık çalışma günlerinin belirlenmesi, devam ve izin takibi, danışman atamaları, görevlerin değerlendirilmesi ve aylık raporların oluşturulması süreçlerini kapsayacaktır.

Geliştirilecek sistem yalnızca bilgi girişine yönelik bir uygulama olmayacaktır. Bütün veriler ilişkisel bir veritabanında saklanacak; geçmiş yıllara ve aylara ilişkin bilgilere erişilebilecek, farklı kriterlere göre sorgulama ve filtreleme yapılabilecek, raporlar alınabilecek ve yetkili kullanıcılar işlemleri sistem üzerinden yönetebilecektir.

Yazılım geliştirme çalışması kapsamında hem veritabanı tasarımı hem de kullanıcı arayüzü ve uygulama geliştirme gerçekleştirilecektir.

## 2. Kullanıcı Rolleri ve Yetkileri

Sistemde dört temel kullanıcı rolü bulunacaktır. Her kullanıcının yalnızca kendi görev ve yetkileri kapsamında işlem yapabilmesi sağlanacaktır.

### 2.1. Dekanlık ve Fakülte Sekreterliği

Bu kullanıcılar fakülte genelindeki tüm İŞKUR öğrencilerini ve ilgili kayıtları görüntüleyebilecek, yetkileri kapsamında yönetebilecektir.

Sistemde aşağıdaki işlemler yapılabilmelidir:

- Fakültedeki tüm öğrencilerin kayıtlarını, hangi birimlere atanacağını belirleme, değiştirme ve mevcut atamaları görüntüleme, çalışma günlerini, devam durumlarını ve izin bilgilerini görüntüleme/değiştirebilme.
- Öğrencileri bölüm, danışman, yıl, ay, çalışma durumu ve benzeri kriterlere göre filtreleme.
- Öğrencilerin toplam çalışma saatlerini ve devamsızlık durumlarını inceleme.
- İzin haklarını takip etme, gelen izin taleplerini onaylama/ret verme, izin sayılarını takip etme.
- Devamsızlık sınırına yaklaşan veya sınırı aşan öğrencileri belirleme.
- Gerekli incelemeleri yaparak mevzuat ve yetki sınırları çerçevesinde işten/programdan ilişik kesme sürecini yürütme ve karar kaydını oluşturma.
- Her ayın sonunda öğrenci bazında çalışma dökümü oluşturma.
- Raporları ekranda görüntüleme ve uygun formatlarda dışa aktarma.
- Geçmiş yıllara ve aylara ait kayıtları inceleme.
- Kullanıcı, bölüm, danışman ve öğrenci kayıtlarını yetkileri kapsamında yönetme.

Aylık çalışma dökümünde en az aşağıdaki bilgiler bulunmalıdır:

- T.C. kimlik numarası
- Ad ve soyadı
- IBAN
- Öğrencinin bölümü
- Çalıştığı birim
- İlgili ay ve yıl
- Planlanan çalışma günleri
- Gerçekleşen çalışma günleri
- Toplam çalışma saati
- İzinli gün sayısı

Raporlar tek bir öğrenci için hazırlanabileceği gibi bölüm veya fakülte genelinde toplu olarak da oluşturulabilmelidir.

### 2.2. Bölüm Başkanları

Bölüm başkanları yalnızca kendi bölümlerine atanmış İŞKUR öğrencilerini görüntüleyip yönetebilecektir.

Sistemde aşağıdaki işlemler yapılabilmelidir:

- Bölümde görev yapan tüm İŞKUR öğrencilerini görüntüleme.
- Öğrencilerin danışman öğretim elemanlarını atama, değiştirme ve mevcut atamaları görüntüleme.
- Öğrencilerin aylık çalışma günlerini ve çalışma saatlerini inceleme.
- Öğrencilerin karekod üzerinden kaydedilen devam durumlarını takip etme.
- İzin taleplerini ve kullanılan izinleri görüntüleme.
- Devamsızlık durumlarını izleme.
- Danışman öğretim elemanlarının öğrenci hakkındaki notlarını ve görev değerlendirmelerini görüntüleme.
- Danışmanlardan gelen devamsızlık bildirimlerini inceleme, gerekli durumlarda dekanlığa bildirme.
- Bölüm, danışman, ay ve yıl bazında filtreleme ve raporlama yapma.

### 2.3. Danışman Öğretim Elemanları

Danışman öğretim elemanları kendilerine atanmış öğrencilerle ilgili bilgileri görüntüleyebilecektir.

Sistemde aşağıdaki işlemler yapılabilmelidir:

- Danışmanı olduğu öğrencilerin çalışma günlerini ve saatlerini görüntüleme.
- Öğrencilerin devam durumlarını takip etme.
- Öğrencilerin izin durumlarını görüntüleme.
- Öğrencilere ilişkin açıklama ve değerlendirme notları ekleme.
- Öğrencilere verilen görevleri sisteme kaydetme veya mevcut görevleri görüntüleme.
- Görevleri "Tamamlandı" veya "Tamamlanmadı" olarak işaretleme.
- Öğrencinin gelmediği veya devam durumunda sorun yaşandığı günleri bölüm başkanına bildirme.
- Geçmiş görev ve değerlendirme kayıtlarını görüntüleme.

Danışman öğretim elemanlarının yaptığı değerlendirmeler tarih bilgisiyle birlikte saklanmalıdır. Böylece geçmişte hangi öğrencinin hangi görevi aldığı ve görevin ne zaman tamamlandığı izlenebilir.

### 2.4. Öğrenciler

Öğrenciler kendilerine ait bilgilere erişebilecek ve izin verilen alanları düzenleyebilecektir.

Sistemde aşağıdaki işlemler yapılabilmelidir:

- Kişisel profil bilgilerini görüntüleme ve düzenleme.
- Her ay için belirlenen vakitlerde olmak kaydıyla çalışma günü ve saatlerini belirleme.
- Aylık çalışma planını kaydetme ve belirlenen süre içinde gerekli düzeltmeleri yapma.
- Çalışma planının durumunu görüntüleme.
- İzin talep formu oluşturma (10 gün izin hakkını takip etme, kalan günleri formda bilgilendirme) ve talebin durumunu takip etme.
- Kullanılan izin günlerini ve kalan izin hakkını görüntüleme.
- Toplam planlanan ve gerçekleşen çalışma saatlerini görüntüleme.
- Karekod ile kaydedilen devam durumlarını kontrol etme.
- Danışman tarafından verilen görevleri ve bu görevlerin tamamlanma durumunu görüntüleme.
- Kendisine ait geçmiş ay ve yılların kayıtlarını inceleme.

Öğrenciler yalnızca kendi kişisel bilgilerini ve kayıtlarını görüntüleyebilmeli; başka öğrencilerin kişisel verilerine erişememelidir.

## 3. Öğrenci Kayıt ve Profil Modülü

Sistemde ilk girişte kayıt oluşturulacaktır. Programdan onay alan öğrencilerin bilgileri bu ilk kayıt aracılığıyla alınacak ve veritabanına kaydedilecektir.

Kayıt formunda aşağıdaki alanlar bulunmalıdır:

- Ad ve soyadı
- T.C. kimlik numarası
- IBAN
- Öğrencinin Bölümü
- Öğrenci numarası
- İletişim bilgileri (e-posta, cep telefon numarası)
- Görev yaptığı birim (ilk kayıtta değil, dekanlık birim ataması bölüm de danışman ataması yaptıktan sonra profilde bu bilgi görüntülenmeli)
- Danışman öğretim elemanı (ilk kayıtta değil, dekanlık birim ataması bölüm de danışman ataması yaptıktan sonra profilde bu bilgi görüntülenmeli)
- Kayıt Yılı
- Aktif/Pasif durumu

Öğrencinin programa başlangıç ve bitiş tarihleri ile aktif/pasif durumu tutulmalıdır. Böylece bir öğrenci farklı dönemlerde programa katılmışsa geçmiş kayıtları kaybolmadan incelenebilmelidir.

## 4. Aylık Çalışma Planı Modülü

Her öğrenci için her ay ayrı bir çalışma planı oluşturulacaktır. Öğrenciler ilgili ayın çalışma günlerini sistem üzerinden belirleyecektir.

### 4.1. Çalışma günü belirleme kuralları

Çalışma planı hazırlanırken aşağıdaki kurallar uygulanmalıdır:

1. Öğrenci haftada en az 1 gün, en fazla 3 gün çalışma planlamalıdır.
2. Resmî tatil günleri çalışma günü olarak seçilememelidir.
3. Öğrenci, dersinin bulunduğu günlerde çalışmayı seçmemelidir. Ders programı otomatik olarak alınmayacaksa bu kontrol öğrenci beyanına dayalı olacaktır. Bilgilendirme notu yazılabilir.
4. Öğrenci öncelikle dersinin bulunmadığı ve çalışmaya uygun olan boş günleri seçmelidir.
5. Öğrencinin uygun boş günü bulunmuyorsa dolu gün seçimiyle ilgili durumunu açıklayabileceği bir not alanı bulunmalıdır. Bu durumun değerlendirilmesi yetkili birimlerce yapılmalıdır.
6. Vize ve final dönemlerinde öğrenci, ilgili günleri isteğe bağlı olarak çalışma planının dışında bırakabilmelidir.
7. Yarım gün çalışma seçeneği sunulmalıdır. "Öğleden önce" ve "Öğleden sonra" seçenekleri bulunmalıdır.
8. Öğrenci her ay için ayrı bir plan oluşturmalı ve önceki aylara ait planlar korunmalıdır.

Çalışma planı oluşturulurken takvim görünümü kullanılmalıdır. Öğrencinin günleri kolayca ayırt edebilmesi için renkli bir gösterim yapılabilir:

- Yeşil: Çalışmaya uygun veya seçilmiş gün.
- Kırmızı: Resmî tatil ya da çalışma için uygun olmayan gün.
- Sarı: Ders bulunan veya öğrencinin açıklama girmesi gereken gün.
- Gri: Henüz belirlenmemiş gün.

(Tavsiye) Renklerin yanında açıklayıcı metin veya simgeler de kullanılabilir; yalnızca renge dayalı bir gösterim yeterli olmayabilir.

Öğrencinin aylık planı kaydedildiğinde ilgili ay ve yıl ile ilişkilendirilmeli, yetkili kullanıcılar tarafından görüntülenebilmelidir. Planın onaylanıp onaylanmadığı ve hangi tarihte değiştirildiği de takip edilmelidir.

## 5. İzin ve Devamsızlık Takip Modülü

Öğrencilerin gelemeyecekleri günler için sistem üzerinden izin talep formu oluşturabilmeleri sağlanacaktır.

İzin formunda aşağıdaki alanlar bulunmalıdır:

- Öğrenci bilgileri
- İzin başlangıç ve bitiş tarihi
- İzin türü
- İzin gerekçesi
- Varsa açıklama veya belge
- Başvuru tarihi
- Onay durumu (bu kısımlar dekanlık/fakülte sekreteri tarafında gerçekleşir, son durum burada görüntülenir)
- Onaylayan kullanıcı (bu kısımlar dekanlık/fakülte sekreteri tarafında gerçekleşir, son durum burada görüntülenir)
- Onay tarihi (bu kısımlar dekanlık/fakülte sekreteri tarafında gerçekleşir, son durum burada görüntülenir)
- İzin süresinin gün veya saat cinsinden karşılığı

İzinler sistemde "Bekliyor", "Onaylandı" veya "Reddedildi" gibi durumlarla izlenebilmelidir.

### 5.1. İzin hakkının otomatik hesaplanması

Öğrencinin izin hakkı sistem tarafından otomatik takip edilmelidir. Mevcut uygulamada öğrencilerin toplam izinlerini takip eden bir sistem bulunmadığı için bu özellik otomasyonun temel bileşenlerinden biri olacaktır.

Sistemde aşağıdaki bilgiler ayrı ayrı tutulmalıdır:

- Toplam izin hakkı
- Kullanılan izin
- Onay bekleyen izin talepleri
- Kalan izin hakkı
- Devamsızlık günleri
- Sağlık raporu veya diğer özel durumlar
- İzin hakkına ilişkin uyarılar

Mevcut uygulamada belirtilen 10 günlük izin sınırı, sistemde yetkili kullanıcıların tanımlayabileceği bir parametre olarak ele alınmalıdır. Böylece kurallar değiştiğinde yazılım kodunu değiştirmeden ilgili sınır güncellenebilir.

Sistem, izin hakkına yaklaşan veya sınırı aşma riski bulunan öğrenciler için uyarı vermelidir. İzin hakkının aşılması durumunda ilgili kayıt fakülte sekreterliği ve dekanlık ekranlarında belirgin biçimde gösterilmelidir.

Önemli: İzin ve devamsızlık sınırları, sağlık raporu istisnaları ve ilişik kesme koşulları güncel İŞKUR mevzuatı ve üniversitenin uygulama esaslarına göre yetkili birimlerce kesinleştirilmelidir. Yazılım, bu kuralları otomatik hesaplayıp uyarı üretmeli; nihai idari kararları kendiliğinden vermemelidir.

## 6. Dinamik Karekod ile Devam Takibi

Öğrencilerin devam durumlarının izlenmesi için dinamik karekod (QR kod) sistemi geliştirilecektir.

Sistem aşağıdaki şekilde çalışmalıdır:

1. Yetkili kullanıcı tarafından belirlenen çalışma günü ve saat aralığında sistem üzerinden dinamik bir karekod (30 saniyede yenilenen) oluşturulur.
2. Öğrenci, kendisine ait kullanıcı hesabıyla sisteme giriş yaptıktan sonra karekodu okutarak devam kaydı oluşturur.
3. Sistem; öğrenciyi, tarihi, saati, çalışma planını ve karekodun geçerlilik durumunu kontrol eder.
4. Başarılı kayıt sonrasında öğrencinin devam durumu veritabanına işlenir.
5. Yetkili kullanıcılar günlük, aylık ve yıllık devam kayıtlarını görüntüleyebilir.
6. Öğrenci kendi devam kayıtlarını profil ekranından takip edebilir.

Karekodun sabit bir görsel olarak sürekli kullanılmaması gerekir. Başka kişiler tarafından paylaşılmasını ve tekrar kullanılmasını önlemek amacıyla yenilenen, süre sonunda geçersiz hâle gelen bir yapı tasarlanmalıdır.

Sistem aynı öğrencinin aynı zaman aralığında birden fazla kayıt oluşturmasını engellemeli; geçersiz veya süresi dolmuş karekodla işlem yapılmasına izin vermemelidir. Hatalı kayıtların yetkili kullanıcılarca düzeltilmesi gerekirse düzeltme nedeni ve işlemi yapan kullanıcı kaydedilmelidir.

Karekod ile devam kaydı, izin ve çalışma planı bilgileriyle ilişkilendirilmelidir. Böylece planlanan çalışma günleri ile gerçekleşen devam durumu karşılaştırılabilir.

## 7. Aylık Çalışma Saati ve Raporlama Modülü

Sistem, her öğrenci için çalışma saatlerini otomatik hesaplamalıdır.

Aşağıdaki raporlar oluşturulabilmelidir:

- Öğrenci bazında aylık çalışma raporu
- Bölüm bazında aylık çalışma raporu
- Fakülte genelinde aylık çalışma raporu
- Öğrenci bazında yıllık çalışma raporu
- Planlanan ve gerçekleşen çalışma günleri karşılaştırması
- Toplam çalışma saati raporu
- İzin ve devamsızlık raporu
- Danışman bazında öğrenci ve görev raporu
- Aktif ve pasif öğrenciler listesi
- İzin hakkı sınırına yaklaşan öğrenciler listesi
- İlişik kesme değerlendirmesi gerektiren durumlar listesi

Raporlar ilgili ay, yıl, bölüm, danışman, öğrenci ve program durumuna göre filtrelenebilmelidir.

Fakülte sekreterliği ve dekanlık, her ayın sonunda öğrenci bazında son döküm alabilmelidir. Bu dökümde T.C. kimlik numarası, ad-soyad, IBAN, bölüm, ilgili ayda gerçekleşen çalışma günleri ve toplam çalışma saati gibi bilgiler yer almalıdır.

Raporlar gerektiğinde Excel veya CSV formatında dışa aktarılabilmelidir.

## 8. Görev ve Danışman Değerlendirme Modülü

Öğrencilerin program kapsamında yürüttükleri görevlerin takip edilebilmesi için ayrı bir modül oluşturulmalıdır.

Bu modülde:

- Öğrenciye görev atanabilmeli.
- Görevin açıklaması ve atanma tarihi kaydedilebilmeli.
- Görev için hedef tarih belirlenebilmeli.
- Danışman öğretim elemanı görevle ilgili not ekleyebilmeli.
- Görev "Tamamlandı" veya "Tamamlanmadı" şeklinde işaretlenebilmeli.
- Gerektiğinde görev durumu güncellenebilmeli.
- Önceki değerlendirmeler ve değişiklikler korunmalı.
- Bölüm başkanı kendi bölümündeki öğrencilere ait görev ve değerlendirme kayıtlarını görüntüleyebilmeli.

Danışmanların öğrenciyle ilgili devamsızlık bildirimleri de bu modül veya ayrı bir bildirim ekranı üzerinden bölüm başkanına iletilebilmelidir.

## 9. Veritabanı Tasarımı ve Geçmiş Kayıtların Korunması

Veriler ilişkisel bir veritabanında, birbirleriyle ilişkili tablolar hâlinde saklanmalıdır. Verilerin tek bir tabloya yığılması yerine her veri grubunun uygun bir yapıda tutulması gerekmektedir.

Veritabanında en az aşağıdaki veri grupları düşünülmelidir:

- Kullanıcılar ve yetkiler
- Öğrenci profilleri
- Bölümler
- Danışman atamaları
- İŞKUR programı ve katılım dönemleri
- Aylık çalışma planları
- Çalışma günü ve saatleri
- Karekod üzerinden oluşturulan devam kayıtları
- İzin talepleri ve izin hareketleri
- Görevler ve danışman değerlendirmeleri
- Aylık ve yıllık raporlar için gerekli ilişkiler
- İşlem ve değişiklik geçmişi

Veritabanı tasarımında aşağıdaki ilkeler uygulanmalıdır:

1. Her öğrenciye ve her kayda benzersiz bir kimlik verilmelidir.
2. Aynı öğrencinin farklı yıllardaki ve aylardaki kayıtları birbirinden ayırt edilebilmelidir.
3. Bir öğrencinin danışmanı değiştiğinde geçmiş danışmanlık kayıtları kaybolmamalıdır.
4. Önceki aylara ait çalışma planları ve devam kayıtları yeni ayın verileriyle üzerine yazılmamalıdır.
5. İzin talepleri, onaylar ve düzeltmeler geçmişi korunacak biçimde tutulmalıdır.
6. Bir öğrencinin programdan ayrılması durumunda geçmiş kayıtları silinmemeli; öğrencinin durumu uygun biçimde güncellenmelidir.
7. Mükerrer öğrenci kayıtlarını önlemek için gerekli benzersizlik ve veri doğrulama kontrolleri yapılmalıdır.
8. Yedekleme ve veri kurtarma süreçleri düşünülmelidir.

## 10. Sorgulama, Filtreleme ve Veri Yönetimi

Otomasyonun en önemli özelliklerinden biri, geçmiş yıllara ve aylara ilişkin kayıtların kolaylıkla sorgulanabilmesidir.

Kullanıcı yetkisine bağlı olarak aşağıdaki filtreler sunulmalıdır:

- Yıl
- Ay
- Bölüm
- Öğrenci
- Danışman
- Program başlangıç ve bitiş tarihi
- Aktif/pasif durumu
- Çalışma günü
- Çalışma saati
- Devam durumu
- İzin durumu
- Görev tamamlama durumu
- İzin hakkı ve devamsızlık sınırı

Örneğin fakülte sekreterliği, belirli bir yılda belirli bir ayda çalışan öğrencileri listeleyebilmeli; bir bölüm başkanı kendi bölümündeki öğrencilerin yıllık çalışma saatlerini karşılaştırabilmeli; bir danışman ise yalnızca kendi öğrencilerinin tamamlanmamış görevlerini filtreleyebilmelidir.

Filtreleme işlemleri yalnızca ekranda görüntüleme amacıyla değil, rapor oluşturma ve dışa aktarma işlemleriyle birlikte çalışmalıdır.

## 11. Güvenlik ve Kişisel Verilerin Korunması

Sistemde T.C. kimlik numarası, IBAN ve iletişim bilgileri gibi kişisel veriler bulunacağı için güvenlik, yazılım geliştirme sürecinin temel bir parçası olmalıdır.

Bu kapsamda:

- Rol ve yetki tabanlı erişim kontrolü uygulanmalıdır.
- Kullanıcılar yalnızca görevleri için gerekli bilgilere erişebilmelidir.
- Öğrenciler başka öğrencilerin kişisel bilgilerini görüntüleyememelidir.
- Parolalar açık metin olarak saklanmamalıdır.
- Kişisel verilerin görüntülenmesi, değiştirilmesi ve dışa aktarılması gibi önemli işlemler kayıt altına alınmalıdır.
- Yetkisiz erişime ve veri kaybına karşı önlemler alınmalıdır.
- Veritabanı yedekleme ve geri yükleme süreçleri tasarlanmalıdır.
- Gerçek öğrenci verileriyle geliştirme ve test yapılması gerekiyorsa yetkilendirme ve veri güvenliği tedbirleri uygulanmalıdır.

## 12. Geliştirme Sürecinde Beklenen Çıktılar

Yazılım geliştirme çalışmasının sonunda aşağıdaki çıktılar hazırlanmalıdır:

1. Gereksinim analizi: Kullanıcı rolleri, süreçler, kurallar ve sistem gereksinimlerini açıklayan doküman.
2. Veritabanı tasarımı: Tablolar, alanlar, ilişkiler, birincil ve yabancı anahtarları gösteren şema.
3. Kullanıcı arayüzü: Öğrenci, danışman, bölüm başkanı ve fakülte yönetimi ekranları.
4. Çalışma planı modülü: Aylık çalışma günü seçimi ve kural kontrolleri.
5. İzin ve devam modülü: İzin talepleri, izin hakkı takibi ve dinamik karekod ile devam kaydı.
6. Görev ve değerlendirme modülü: Görev atama, not ekleme ve tamamlama durumu takibi.
7. Raporlama modülü: Aylık/yıllık sorgulama, filtreleme ve rapor dışa aktarma.
8. Yetkilendirme sistemi: Kullanıcı rollerine göre erişim ve işlem sınırları.
9. Test senaryoları: Hatalı veri girişi, yetkisiz erişim, çalışma günü sınırları, izin hesaplamaları, karekod geçerliliği ve raporların doğruluğunu kontrol eden testler.
10. Kullanım ve teknik dokümantasyon: Sistemin kurulumu, veritabanı yapısı ve kullanıcıların sistemi nasıl kullanacağına ilişkin açıklamalar.

## Sonuç

Geliştirilecek Teknoloji-İŞKUR Otomasyonu; öğrenci kayıtlarını, çalışma planlarını, devam durumlarını, izinleri, görevleri ve raporları bütünleşik biçimde yöneten bir sistem olacaktır. Sistemin başarısı yalnızca ekranların çalışmasına değil, veritabanının doğru tasarlanmasına, kayıtların geçmişe dönük korunmasına, kullanıcı yetkilerinin doğru uygulanmasına ve raporların güvenilir sonuçlar üretmesine bağlıdır.

Bu nedenle geliştirme sürecinde öncelikle gereksinim analizi ve veritabanı tasarımı yapılmalı; ardından modüller aşamalı olarak geliştirilip test edilmelidir.
