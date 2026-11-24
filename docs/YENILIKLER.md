# Yenilikler (19 Kasım 2026 toplantısı)

Toplantıda kararlaştırılan değişiklikler. 1–8. maddeler 23 Kasım'da uygulandı (her biri ayrı commit; API öncesi son hâl `v2-yerel-sifre` etiketinde). 9. madde (okul API'si) 24 Kasım'da sahte OBİS'le uygulandı (iki giriş modu: Kayıtlı ve OBİS'li); gerçek API'nin bilgileri (9. ve 10. soruların açık kısmı) bekleniyor.

## 1. IBAN öğrencinin kendisine ait olmalı ✔ (23 Kasım)
- Kayıt formunda ve IBAN değiştirme ekranında IBAN alanının yanında, IBAN'ın öğrencinin kendi adına olması gerektiği yazacak.
- **Yapıldı:** iki formda IBAN alanının altında "IBAN kendi adınıza açılmış bir hesaba ait olmalıdır." Yalnız metin (kullanıcı kararı, 23 Kasım).

## 2. İzin: tek tür, çalışma tablosundan, otomatik onay ✔ (23 Kasım)
- Türler kalkıyor (izin / mazeret / sağlık raporu). Hepsinin adı **İzin**.
- Açıklama ya da gerekçe istenmiyor.
- Tarih aralığı seçilmiyor. Öğrenci kendi çalışma tablosunda planlı bir çalışma gününe tıklayıp **İzin al** der.
- Fakülte Yönetimi onayı yok: izin **otomatik onaylanır** ve hemen haktan düşer.
- **Yapıldı:** Çalışma Planı'nda onaylı planın bugünkü ve sonraki günlerine dokunulur, altta gün kartı açılır (**İzin al** / **İzni geri al**; yerleşim onaylı). Gün gelmeden geri alınabilir; geri alınan izin silinmez, haktan düşmez. Kalan hakkı yetmeyen gün için izin alınamaz. Alt menüdeki "Talepler" → "İzinler" (hak ve izin listesi); personelde "İzin talepleri" → "İzinler" (salt okunur); Onaylar'daki İzin / Mazeret sekmesi, Genel Bakış'taki bekleyen izin/mazeret/rapor sayıları ve belge yükleme kalktı. `AbsenceRequests` tablosu silindi, yerine `Leaves` (migration `IzinGunleri`).

## 3. Ayda en az 1 gün çalışma zorunlu ✔ (23 Kasım)
- Öğrenci her ay en az 1 gün çalışmalı (sigorta için). Örnek: haziranda 2 haftalık çalışma varsa ikisini de tamamen izinle geçiremez.
- Ayın son kalan çalışma günü için izin alınamaz.
- **Yapıldı:** plan en az 1 gün olmadan gönderilemez (zaten vardı; mesajına neden eklendi, sınav döneminde de geçerli). İzin alırken ayda izinsiz başka çalışma günü kalmıyorsa izin alınamaz (`LeaveRules.WorkingDaysLeft`): plandaki, tatil ve izinli olmayan günler sayılır; geçmiş gün ancak giriş yapılmışsa sayılır. Fakülte Yönetimi planı düzenlerken de ayın bütün günleri izinli kalamaz.

## 4. İzin hakkı programın süresine göre ✔ (23 Kasım)
- Toplam çalışma süresi **4 aydan az** ise izin hakkı **6 gün**.
- **4 ay ve fazlası** ise **10 gün**.
- **Yapıldı:** süre öğrencinin en son katılım döneminin başlangıç–bitişinden (bitiş günü dahil); açık dönemde bitiş, başladığı akademik dönemin sonu. 6, 10 ve 4 ay Ayarlar > İzin ve devamsızlık'ta (`LeaveRules.Allowance`).

## 5. İŞKUR boyunca en fazla 140 iş günü ✔ (23 Kasım)
- Öğrencinin tüm İŞKUR süresi boyunca çalışabileceği en fazla gün sayısı **140 iş günü**.
- Önceki yılların verisi saklanmalı. Örnek: ilk yılında 100 gün çalışan öğrenci ikinci yılına başlarken 40 günü kalmış görünür.
- **Yapıldı:** gerçekleşen (girişi olan geçmiş gün) + planlı (bugünkü ve ileri, izinli değil) günler, bütün yıllar; aşan plan gönderilemez, personel de aşacak şekilde düzenleyemez. Kalan gün Çalışma Planı'nda ve öğrenci detayında (`ProgramDayRules`). 140 sabittir: Ayarlar > Çalışma kuralları'nda "İŞKUR boyunca en fazla gün" olarak yalnız gösterilir, değiştirilemez (kullanıcı kararı, 23 Kasım).

## 6. Öğrenciler listesinde toplu birim atama ✔ (23 Kasım)
- Listede öğrenciler seçilebilecek: önce üstteki **Seç** düğmesine basılır, sonra birkaç öğrenci işaretlenir.
- Seçilen öğrencilerin hepsine tek seferde birim atanır.
- **Yapıldı:** "Seç" → onay kutuları ve "Tümünü seç" → birim seç → "Birim ata". Pasif öğrenci de seçilebilir; zaten o birimde olan atlanır (kullanıcı kararları, 23 Kasım).

## 7. Ödeme listesi Excel'inde T.C. olacak ✔ (23 Kasım)
- Ödeme listesinin Excel çıktısına T.C. kimlik no sütunu eklenecek.
- **Yapıldı:** ilk sütun T.C. kimlik no; ay sonu dökümündeki gibi ekranda maskeli, CSV ve Excel'de tam (kullanıcı kararı, 23 Kasım).

## 8. Rol adları değişiyor ✔ (23 Kasım)
- **Bölüm Başkanı → Birim Yetkilisi**
- **Danışman → Sorumlu Personel**
- **Yapıldı:** yalnız adlar (kullanıcı kararı, 23 Kasım): arayüz metinleri, e-postalar, rapor sütunları ve belgeler. Koddaki `DepartmentHead`/`Advisor` rol adları, veritabanı ve yetki kapsamı aynı; Birim Yetkilisi yine kendi bölümünü görür. Eski işlem kayıtları eski adlarla kalır. `vizesunum/` teslim edildiği için değişmedi.

## 9. Kullanıcı bilgileri okul API'sinden gelecek
- Kullanıcıların bilgileri okulun API'sinden alınacak.
- **Öğrenci eklerken** yalnızca öğrenci numarası girilir; öğrencinin bilgileri API'den gelir.
- **Birim yetkilisi eklerken** yalnızca sicil numarası girilir; hocanın bilgileri (e-posta dahil) API'den gelir.
- **Tek kullanımlık (geçici) şifre kalkacak.** Şu anda eklenen kişiye ekranda bir kez geçici şifre gösteriliyor (`Rules/TemporaryPassword.cs`).
- **"Kayıt ol" adımı kalkacak.** Kişi öğrenci numarası ya da sicil numarasıyla kaydedilince bilgilerinin hepsi gelir. Şu anda öğrenci ilk girişte kayıt formunu doldurmak zorunda (`StudentRegistrationController`, `RegistrationRequiredFilter`).
- Herkes sisteme **sicil numarası** (personel) ya da **öğrenci numarası** (öğrenci) ile girecek; bu zorunlu olacak.
- **Şifre: Selçuk OBİS şifresi.** Kişi numarasını ve OBİS şifresini yazar; şifre üniversitenin API'si üzerinden doğrulanır. Sistem kendi şifresini tutmaz.
- **Yapıldı (24 Kasım, sahte OBİS ile):** iki giriş modu, sunumda hangisi istenirse: **Kayıtlı** (bugünkü sistem, `v2-yerel-sifre` ile aynı davranış) ve **OBİS'li**. OBİS'li modda giriş OBİS şifresiyle, kişi numarasıyla OBİS'ten getirilip eklenir, geçici şifre/Şifre değiştir/Şifremi unuttum yok, ilk girişte yalnız IBAN. Kullanıcı kararları: modların veritabanı ayrı; Fakülte Yönetimi de OBİS ile girer; sahte OBİS IBAN dışında her şeyi verir; giriş ekranı bizde kalır (SSO çıkarsa yalnız giriş değişir). Gerçek API gelince yalnız `HttpObisClient` yazılır. Ayrıntı: `PROJE-REHBERI.md` > İki giriş modu.

## Sonradan: yarım gün kalktı ✔ (23 Kasım)
- Hocayla toplantıda konuşuldu: sistemde yarım gün çalışma olmayacak, her gün tam gün (09:00–16:00, 7 saat). Gereksinim §4.1 madde 7 (öğleden önce / öğleden sonra) kalktı.
- **Yapıldı:** takvimde gün onay kutusuyla seçilir; her gün 1 sayılır (haftalık sınır, 140 gün, izin, devamsızlık); Ayarlar'daki yarım gün ayrımı ve raporlardaki çalışma saati filtresi kalktı; ödenecek tutar = gerçekleşen gün × günlük ücret. `PlanDays.Shift` ve `Leaves.Days` silindi (migration `TamGun`). 140 gün sabit, Ayarlar'da salt okunur (kullanıcı kararı).

---

## Uygulamadan önce netleşmesi gerekenler
1. ~~**IBAN:**~~ **Cevap: yalnız metin.** Yalnızca uyarı metni mi olacak, yoksa "IBAN'ın bana ait olduğunu onaylıyorum" kutusu ya da "aynı IBAN iki öğrencide olamaz" kontrolü de eklenecek mi?
2. ~~**İzin geri alma:**~~ **Cevap: gün gelmeden geri alınır; izin bugün ve sonraki günler için alınır; yarım gün planlı günde 0,5 düşer (23 Kasım: yarım gün kalktı, her izin 1 gün).** Öğrenci aldığı izni iptal edebilecek mi? Yarım gün izin olacak mı? İzin en geç kaç gün önceden (ya da aynı gün) alınabilir?
3. ~~**Eski izin kayıtları:**~~ **Cevap: türler koddan da kalktı, her şey İzin; eski veri gerçek olmadığı için dönüştürülmedi.** Var olan mazeret ve sağlık raporu kayıtları "İzin" olarak mı görünecek? Sağlık raporu bundan sonra da haktan düşecek mi? (Şu anda düşmüyor.)
4. ~~**Ayda en az 1 gün:**~~ **Cevap: sınav döneminde de geçerli.** Sınav döneminde de geçerli mi? Şu anda sınav döneminde en az gün kuralı aranmıyor.
5. ~~**6/10 gün:**~~ **Cevap: katılım döneminden, her dönem ayrı; geçen yıl çalışıp yeniden gelen öğrencinin 140 günden kalan hakkı azsa kısa dönem açılır ve 6 gün olur.** "Toplam çalışma süresi" katılım döneminin başlangıç–bitiş tarihleri arasından mı hesaplanacak? Her yıl (dönem) için ayrı mı hesaplanacak?
6. ~~**140 gün:**~~ **Cevap: gerçekleşen + planlı, sınırda plan engellenir; yalnız sistemdeki kayıtlar (elle giriş yok).** Planlanan günler mi sayılacak, gerçekleşen günler mi? Yarım gün 0,5 mi sayılacak? Sınıra ulaşınca plan girişi engellenecek mi, yoksa sadece uyarı mı verilecek? Sistemden önceki yılların günleri elle mi girilecek?
7. ~~**Birim Yetkilisi:**~~ **Cevap: yalnız ad.** Yalnızca adı mı değişiyor, yoksa yetki kapsamı da değişiyor mu? Şu anda bölüm başkanı kendi **bölümünün** öğrencilerini görüyor. Birim yetkilisi kendi **biriminin** öğrencilerini mi görecek?
8. ~~**Sorumlu Personel:**~~ **Cevap: yalnız ad, işlevler aynı.** Görevler, notlar ve devamsızlık bildirimi aynı kalıyor mu, yoksa sadece ad mı değişiyor?
9. **Okul API'si:** Adresi, erişim yöntemi (anahtar ya da token) ve belgeleri ne zaman gelecek? Öğrenci için hangi alanlar dönüyor (ad, e-posta, bölüm, öğrenim türü, telefon, T.C., kayıt yılı)? Hoca için hangileri (ad, e-posta, birim)?
10. ~~**Şifre:** Kişi numarasıyla girerken neyle doğrulanacak?~~ **Cevap:** Selçuk OBİS şifresi, üniversite API'si üzerinden. Hâlâ açık: API'nin bir şifre doğrulama ucu var mı, yoksa giriş OBİS'in kendi sayfasına yönlendirilerek mi yapılacak (SSO)? Bu, giriş ekranının bizde kalıp kalmayacağını belirler. Fakülte Yönetimi hesapları da OBİS ile mi girecek?
11. ~~**API'de olmayan bilgiler:**~~ **Cevap (24 Kasım):** ilk girişte yalnız IBAN soran form (telefon/e-posta API'de yoksa onlar da). **API'de olmayan bilgiler:** IBAN okuldan gelmez. Öğrenci IBAN'ı (ve API vermiyorsa telefonu) nerede girecek? İlk girişte yalnızca IBAN soran kısa bir form mu olacak?
12. ~~**Diğer roller:**~~ **Cevap (24 Kasım):** bütün personel (Fakülte Yönetimi dahil) sicil numarasıyla OBİS'ten eklenir ve OBİS ile girer; ekleyen Fakülte Yönetimi (Kullanıcılar sayfası, bugünkü gibi). **Diğer roller:** Fakülte Yönetimi ve Sorumlu Personel de sicil numarasıyla mı eklenecek? Sorumlu Personeli kim ekleyecek?
13. ~~**Geliştirme ve sunum:**~~ **Cevap (24 Kasım, kullanıcı):** sahte OBİS; iki mod da hazır, ayrı veritabanlarıyla. Bilgiler eklerken bir kez alınır, ad/e-posta/bölüm her girişte tazelenir; OBİS'e ulaşılamazsa giriş yapılamaz, ekleme yapılamaz (anlaşılır mesaj). **Geliştirme ve sunum:** API'ye erişim yokken ya da API çökerse ne olacak? Geliştirme ve sunum için örnek veri döndüren sahte bir API mi kullanılsın? Bilgiler kaydedilirken API'den bir kez mi alınacak, yoksa her girişte güncellenecek mi?

## Eski kararlarla çelişenler (uygulanınca güncellenecek)
- ~~`CLAUDE.md` ve `docs/PLAN.md`: izin türleri, Fakülte Yönetimi onayı ve sabit 10 günlük izin hakkı.~~ Güncellendi (23 Kasım): tek tür izin, onaysız; hak 6/10 gün, Ayarlar'da.
- ~~5 Kasım kararı "ödeme listesinde T.C. yok" ifadesi Madde 7 ile değişiyor.~~ Güncellendi (23 Kasım): ekranda maskeli, CSV/Excel'de tam.
- ~~Rol adları: arayüz metinleri, belgeler (`docs/`, `vizesunum/`) ve kullanım kılavuzu.~~ Güncellendi (23 Kasım): arayüz, `docs/` ve kullanım kılavuzu. `vizesunum/` teslim edildiği için eski adlarla kaldı; koddaki yorumlar da eski adları kullanabilir (`CLAUDE.md`).
- ~~`CLAUDE.md` > Kayıt ve atama: geçici şifrenin ekranda bir kez gösterilmesi ve öğrencinin ilk girişte kayıt formunu doldurmak zorunda olması Madde 9 ile değişiyor.~~ Güncellendi (24 Kasım): iki mod ayrı ayrı yazıldı; OBİS'li modda bölüm OBİS'ten eşleşirse seçili gelir, Fakülte Yönetimi değiştirebilir.
