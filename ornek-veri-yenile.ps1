# Örnek veriyi yeniler (sadece yerel geliştirme veritabanı). Sırasıyla: çalışan uygulamayı durdurur, veritabanını
# silip yeniden kurar, eski verinin dosyalarını (App_Data: yüklenen belgeler, deneme mailleri) siler ve uygulamayı başlatır.
# Örnek verideki tarihler kurulduğu güne göre hesaplanır; sunumdan önce bir kez çalıştırmak yeterli.
# Çalıştırma (proje kökünde): powershell -ExecutionPolicy Bypass -File .\ornek-veri-yenile.ps1
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

# 1. Çalışan uygulamayı durdur: 5166 portunu dinleyen süreç IskurOtomasyon ise (başka bir programa dokunulmaz)
$connection = Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($connection) {
    $process = Get-Process -Id $connection.OwningProcess
    if ($process.ProcessName -eq "IskurOtomasyon") {
        Stop-Process -Id $process.Id -Force
        Start-Sleep -Seconds 1
        Write-Host "Çalışan uygulama durduruldu."
    }
}

# 2. Veritabanını sil ve migration'larla yeniden kur (örnek veri uygulama açılırken eklenir)
dotnet ef database drop --force
if ($LASTEXITCODE -ne 0) { throw "Veritabanı silinemedi." }
dotnet ef database update
if ($LASTEXITCODE -ne 0) { throw "Veritabanı kurulamadı." }

# 3. Silinen kayıtlara ait dosyalar
if (Test-Path "App_Data") {
    Remove-Item "App_Data" -Recurse -Force
    Write-Host "App_Data (yüklenen belgeler ve deneme mailleri) temizlendi."
}

# 4. Uygulamayı başlat; örnek veri bugünün tarihine göre eklenir. Durdurmak için Ctrl+C.
Write-Host "Uygulama başlıyor: http://localhost:5166"
dotnet run --launch-profile http
