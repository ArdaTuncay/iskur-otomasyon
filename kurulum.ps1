# Sıfırdan kurulum (sunum / demo): uygulamayı durdurur, veritabanını silip migration'larla yeniden kurar, App_Data'yı
# (yüklenen belgeler, mailler) temizler ve uygulamayı Production ortamında ağa açık (telefondan erişilebilir) başlatır.
# Kurulum verisi (ayarlar, bölümler, birimler, dönem, ilk personel, örnek öğrenciler) uygulama açılırken
# appsettings.Production.json > "Setup" bölümünden eklenir. Örnek öğrencinin "bugün" onaylı günü olduğu için sunum günü çalıştırın.
# Çalıştırma (proje kökünde): powershell -ExecutionPolicy Bypass -File .\kurulum.ps1 [-Mod Kayitli|Obis]
# -Mod (24 Kasım): Kayitli (varsayılan; yerel şifre, veritabanı ConnectionStrings:DefaultConnection) ya da Obis (OBİS şifresi,
# sahte OBİS; veritabanı ConnectionStrings:ObisConnection). İki modun veritabanı ayrıdır; biri kurulunca öteki bozulmaz.
# App_Data (yüklenen belgeler, mailler) ise ortaktır ve her kurulumda temizlenir.
param([ValidateSet("Kayitli", "Obis")][string]$Mod = "Kayitli")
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
$env:Auth__Mode = if ($Mod -eq "Obis") { "Obis" } else { "Local" }   # ef ve uygulama moda göre veritabanını seçer
Write-Host "Mod: $Mod"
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

# 5. Sunum bilgileri: Wi-Fi IP'si, telefon ve QR Ekranı adresleri, şifrelerin bulunduğu ayar anahtarları.
#    Şifrelerin kendisi yazdırılmaz; appsettings.Production.json dosyasından okunur.
$config = Get-Content "appsettings.Production.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$wifi = Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias "Wi-Fi*" -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -notlike "169.254.*" } | Select-Object -First 1
Write-Host ""
Write-Host "==================== Sunum bilgileri ===================="
if ($wifi) {
    Write-Host "Wi-Fi IP adresi  : $($wifi.IPAddress)"
    Write-Host "Telefondan giriş : http://$($wifi.IPAddress):5166"
    Write-Host "QR Ekranı        : http://$($wifi.IPAddress):5166/Staff/Qr  (bilgisayarda da bu adresle açın, localhost ile değil)"
} else {
    Write-Host "Wi-Fi bağlantısı bulunamadı. Bilgisayarı telefonun hotspot'una bağlayın. Diğer adresler:"
    Get-NetIPAddress -AddressFamily IPv4 |
        Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" } |
        ForEach-Object { Write-Host ("  {0}: http://{1}:5166" -f $_.InterfaceAlias, $_.IPAddress) }
}
Write-Host "Şifreler appsettings.Production.json dosyasında (değerleri burada yazılmaz):"
if ($Mod -eq "Obis") {
    # Sahte OBİS: herkesin OBİS şifresi Obis:FakePassword, o yoksa Setup:SamplePassword
    Write-Host ("  {0,-24} -> Obis:FakePassword (yoksa Setup:SamplePassword)" -f "Herkes (OBİS şifresi)")
    Write-Host "  OBİS'ten eklenebilecek: öğrenci 121-125, personel 3001-3002"
} else {
    Write-Host ("  {0,-24} -> Setup:StaffPassword" -f "Personel $($config.Setup.StaffLoginNo)")
    if ($config.Setup.SampleStudents) {
        Write-Host ("  {0,-24} -> Setup:SamplePassword" -f "Örnek öğrenciler 101-120")
        Write-Host ("  {0,-24} -> Setup:SamplePassword" -f "Bölüm başk. 2001, danışman 2002")
    }
}
Write-Host "========================================================="
Write-Host ""

# 6. Uygulamayı başlat; kurulum verisi açılışta eklenir, uyarılar ("Kurulum: ...") bu pencerede görünür. Durdurmak: Ctrl+C
dotnet run --no-launch-profile --urls "http://0.0.0.0:5166"
