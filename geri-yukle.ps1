# Yedekten geri yükler. Varsayılan hedef appsettings.<Ortam>.json'daki veritabanıdır ve ÜZERİNE YAZILIR (onay sorulur).
# -Hedef ile başka bir adla (örn. denemek için IskurOtomasyon_Kopya) yeni veritabanı olarak açılabilir; o zaman dosyalar
# sunucunun veri klasörüne yeni adla taşınır, asıl veritabanına dokunulmaz.
# Çalıştırma: powershell -ExecutionPolicy Bypass -File .\geri-yukle.ps1 -Yedek .\yedekler\IskurOtomasyon-2026-10-20-1530.bak [-Ortam Development] [-Mod Kayitli|Obis] [-Hedef Ad]
# -Mod Obis: hedef OBİS'li modun veritabanıdır (ConnectionStrings:ObisConnection).
param(
    [Parameter(Mandatory = $true)][string]$Yedek,
    [string]$Ortam = "Production",
    [ValidateSet("Kayitli", "Obis")][string]$Mod = "Kayitli",
    [string]$Hedef = ""
)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$file = (Resolve-Path $Yedek).Path
$settingsFile = "appsettings.$Ortam.json"
if (-not (Test-Path $settingsFile)) { throw "$settingsFile yok." }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder ((Get-Content $settingsFile -Raw -Encoding UTF8 | ConvertFrom-Json).ConnectionStrings.$(if ($Mod -eq "Obis") { "ObisConnection" } else { "DefaultConnection" }))
$database = if ($Hedef -ne "") { $Hedef } else { $builder["Initial Catalog"] }
$builder["Initial Catalog"] = "master"

if ($Hedef -eq "") {
    $answer = Read-Host "$database veritabanının üzerine '$file' yazılacak. Devam etmek için EVET yazın"
    if ($answer -ne "EVET") { Write-Host "Vazgeçildi."; exit 1 }
    # Çalışan uygulama bağlantıyı tutmasın
    Get-Process -Name IskurOtomasyon -ErrorAction SilentlyContinue | Stop-Process -Force
}

$connection = New-Object System.Data.SqlClient.SqlConnection $builder.PSBase.ConnectionString   # PSBase: PowerShell bu nesnede adı anahtar sanmasın
$connection.Open()
$command = $connection.CreateCommand()
$command.CommandTimeout = 600
$command.Parameters.AddWithValue("@db", $database) | Out-Null
$command.Parameters.AddWithValue("@file", $file) | Out-Null

$moves = ""
if ($Hedef -ne "") {
    # Yeni adla açarken veri ve log dosyaları yeni adlarla veri klasörüne taşınır (asıl veritabanının dosyalarıyla çakışmasın)
    $command.CommandText = "RESTORE FILELISTONLY FROM DISK = @file"
    $files = New-Object System.Data.DataTable
    $files.Load($command.ExecuteReader())
    $command.CommandText = "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400))"
    $dataPath = $command.ExecuteScalar()
    foreach ($row in $files.Rows) {
        $extension = if ($row.Type -eq "L") { "_log.ldf" } else { ".mdf" }
        $moves += ", MOVE N'$($row.LogicalName.Replace("'", "''"))' TO N'$((Join-Path $dataPath ($database + $extension)).Replace("'", "''"))'"
    }
}

$command.CommandText = @"
IF DB_ID(@db) IS NOT NULL
BEGIN
    DECLARE @single nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE';
    EXEC sp_executesql @single;
END
DECLARE @restore nvarchar(max) = N'RESTORE DATABASE ' + QUOTENAME(@db) + N' FROM DISK = @file WITH REPLACE, CHECKSUM$($moves.Replace("'", "''"))';
EXEC sp_executesql @restore, N'@file nvarchar(400)', @file = @file;
DECLARE @multi nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET MULTI_USER';
EXEC sp_executesql @multi;
"@
$command.ExecuteNonQuery() | Out-Null
$connection.Close()
Write-Host "Geri yüklendi: $database <- $file"
