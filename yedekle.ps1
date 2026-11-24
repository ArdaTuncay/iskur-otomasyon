# Veritabanı yedeği alır: yedekler\<veritabanı>-<yıl-ay-gün-saat>.bak (SQL Server'ın kendi BACKUP komutu, ek araç yok).
# Bağlantı dizesi appsettings.<Ortam>.json dosyasından okunur. Yedek gerçek kişi verisi içerir: yedekler\ klasörü
# .gitignore'dadır, repoya girmez; kurulum.ps1 App_Data'yı temizlediği için yedekler onun dışında tutulur.
# Çalıştırma (proje kökünde): powershell -ExecutionPolicy Bypass -File .\yedekle.ps1 [-Ortam Development] [-Mod Kayitli|Obis]
# -Mod Obis: OBİS'li modun veritabanı (ConnectionStrings:ObisConnection) yedeklenir.
param([string]$Ortam = "Production", [ValidateSet("Kayitli", "Obis")][string]$Mod = "Kayitli")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$settingsFile = "appsettings.$Ortam.json"
if (-not (Test-Path $settingsFile)) { throw "$settingsFile yok." }
$connectionString = (Get-Content $settingsFile -Raw -Encoding UTF8 | ConvertFrom-Json).ConnectionStrings.$(if ($Mod -eq "Obis") { "ObisConnection" } else { "DefaultConnection" })
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $connectionString
$database = $builder["Initial Catalog"]
$builder["Initial Catalog"] = "master"

$folder = Join-Path $PSScriptRoot "yedekler"
New-Item -ItemType Directory -Force $folder | Out-Null
$file = Join-Path $folder ("{0}-{1}.bak" -f $database, (Get-Date -Format "yyyy-MM-dd-HHmm"))

$connection = New-Object System.Data.SqlClient.SqlConnection $builder.PSBase.ConnectionString   # PSBase: PowerShell bu nesnede adı anahtar sanmasın
$connection.Open()
$command = $connection.CreateCommand()
$command.CommandTimeout = 600
# Ad ve yol parametre olarak verilir (QUOTENAME ile köşeli parantez): dosya adındaki karakterler komutu bozamaz
$command.CommandText = "DECLARE @sql nvarchar(max) = N'BACKUP DATABASE ' + QUOTENAME(@db) + N' TO DISK = @file WITH INIT, CHECKSUM'; EXEC sp_executesql @sql, N'@file nvarchar(400)', @file = @file;"
$command.Parameters.AddWithValue("@db", $database) | Out-Null
$command.Parameters.AddWithValue("@file", $file) | Out-Null
$command.ExecuteNonQuery() | Out-Null
$connection.Close()

Write-Host "Yedek alındı: $file ($([math]::Round((Get-Item $file).Length / 1KB)) KB)"
