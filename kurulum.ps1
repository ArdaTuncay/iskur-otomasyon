# Sıfırdan kurulum (sunum / demo): uygulamayı durdurur, veritabanını silip migration'larla yeniden kurar, App_Data'yı
# (yüklenen belgeler, mailler) temizler ve uygulamayı Production ortamında ağa açık (telefondan erişilebilir) başlatır.
# Kurulum verisi (ayarlar, bölümler, birimler, dönem, ilk personel, örnek öğrenciler) uygulama açılırken
# appsettings.Production.json > "Setup" bölümünden eklenir. Örnek öğrencinin "bugün" onaylı günü olduğu için sunum günü çalıştırın.
# Çalıştırma (proje kökünde): powershell -ExecutionPolicy Bypass -File .\kurulum.ps1
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

# 1. Ayar dosyası var ve doldurulmuş olmalı
if (-not (Test-Path "appsettings.Production.json")) {
    throw "appsettings.Production.json yok. appsettings.Production.example.json dosyasını bu adla kopyalayıp BURAYA-... yer tutucularını doldurun."
}
if ((Get-Content "appsettings.Production.json" -Raw -Encoding UTF8) -match "BURAYA-") {
    throw "appsettings.Production.json içinde doldurulmamış yer tutucu (BURAYA-...) var."
}

# 2. Çalışan uygulamayı durdur: 5166 portunu dinleyen süreç IskurOtomasyon ise (başka bir programa dokunulmaz)
$connection = Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($connection) {
    $process = Get-Process -Id $connection.OwningProcess
    if ($process.ProcessName -eq "IskurOtomasyon") {
        Stop-Process -Id $process.Id -Force
        Start-Sleep -Seconds 1
        Write-Host "Çalışan uygulama durduruldu."
    }
}

# 3. Veritabanını Production ayarlarıyla sil ve migration'larla yeniden kur
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet tool restore | Out-Null
dotnet ef database drop --force
if ($LASTEXITCODE -ne 0) { throw "Veritabanı silinemedi." }
dotnet ef database update
if ($LASTEXITCODE -ne 0) { throw "Veritabanı kurulamadı." }

# 4. Silinen kayıtlara ait dosyalar
if (Test-Path "App_Data") {
    Remove-Item "App_Data" -Recurse -Force
    Write-Host "App_Data (yüklenen belgeler ve mailler) temizlendi."
}

# 5. Telefondan açılacak adresler (bilgisayar ve telefon aynı ağda, ör. telefonun hotspot'u)
Write-Host ""
Write-Host "Telefondan ve QR Ekranı için kullanılacak adres (Wi-Fi olanı; QR Ekranı'nı da bu adresle açın, localhost ile değil):"
Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" } |
    ForEach-Object { Write-Host ("  {0}: http://{1}:5166" -f $_.InterfaceAlias, $_.IPAddress) }
Write-Host ""

# 6. Uygulamayı başlat; kurulum verisi açılışta eklenir, uyarılar ("Kurulum: ...") bu pencerede görünür. Durdurmak: Ctrl+C
dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"
