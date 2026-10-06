# Nasıl başlarsın

Bu klasör projenin başlangıç paketi. İçinde henüz uygulama kodu yok: Claude Code için talimatlar (`CLAUDE.md`), tasarım dosyaları (`design/`) ve plan (`docs/`) var.

## 1. Bilgisayarında gerekenler

- .NET SDK (güncel LTS)
- SQL Server: geliştirme için LocalDB veya SQL Server Express yeterli
- Git
- Claude Code (hesap gerekir). Güncel kurulum adımları: https://code.claude.com/docs/quickstart

Bir şeyin kurulumu takılırsa Claude Code'a "bende X yok, nasıl kurarım" diye sorabilirsin.

## 2. Klasörü hazırla

1. Bu klasörü bilgisayarında bir yere çıkar (örn. `C:\Projeler\iskur-otomasyon`).
2. `design/screenshots/` klasörünü oluştur ve tasarım sayfasından ekranların görüntülerini içine koy. Dosya adlarını ekran adıyla aynı yap (örn. `Ogrenci-Secim.png`). Bu zorunlu değil ama Claude Code'un tasarımı birebir yakalamasını kolaylaştırır.
3. Terminali bu klasörde aç.

## 3. Başla

```
claude
```

Açılınca `docs/PROMPTLAR.md` içindeki **1. komutla** başla. Komutları sırayla birer birer ver, her birinin sonunda sonucu çalıştırıp kontrol et.

## Klasör yapısı

```
iskur-otomasyon/
├── CLAUDE.md              Claude Code'un otomatik okuduğu proje bilgisi
├── BASLA.md               bu dosya
├── docs/
│   ├── PLAN.md            aşamalar ve veritabanı taslağı
│   └── PROMPTLAR.md       sırayla vereceğin komutlar
└── design/
    ├── README.md          tasarım kuralları, renkler, ekran davranışları
    └── screens/           tüm ekranların kaynak dosyaları
```
