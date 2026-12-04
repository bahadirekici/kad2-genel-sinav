<#
.SYNOPSIS
    Soru dosyalarini Kad2.Web\wwwroot\data klasorune kopyalar ve manifest.json'u yeniler.

.DESCRIPTION
    Uygulama calisma aninda manifest.json'u okur, sonra icindeki dosyalari ceker.
    Yeni bir bolum dosyasi ekledikten ya da mevcut bir dosyayi guncelledikten sonra
    bu script'i calistirmak yeterlidir; koda dokunmak gerekmez.

.EXAMPLE
    pwsh tools/sync-data.ps1
    pwsh tools/sync-data.ps1 -Source D:\yedek\data
    pwsh tools/sync-data.ps1 -ManifestOnly
#>
[CmdletBinding()]
param(
    [string]$Source = (Join-Path $env:USERPROFILE 'info_reel_app\assets\data'),
    [switch]$ManifestOnly
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$target = Join-Path $repoRoot 'Kad2.Web\wwwroot\data'

if (-not (Test-Path $target)) {
    New-Item -ItemType Directory -Path $target -Force | Out-Null
}

if (-not $ManifestOnly) {
    if (-not (Test-Path $Source)) {
        throw "Kaynak klasor bulunamadi: $Source"
    }

    $copied = 0
    foreach ($file in Get-ChildItem -Path $Source -Filter *.json -File) {
        Copy-Item -Path $file.FullName -Destination (Join-Path $target $file.Name) -Force
        $copied++
    }

    Write-Host "$copied dosya kopyalandi: $Source -> $target"
}

$files = Get-ChildItem -Path $target -Filter *.json -File |
    Where-Object { $_.Name -ne 'manifest.json' } |
    Sort-Object Name |
    Select-Object -ExpandProperty Name

$manifest = [ordered]@{
    generatedAt = (Get-Date).ToString('o')
    files       = @($files)
}

$manifestPath = Join-Path $target 'manifest.json'
# BOM'suz UTF-8: Out-File / Set-Content BOM ekler, System.Text.Json bunu sevmez.
$json = $manifest | ConvertTo-Json -Depth 3
[System.IO.File]::WriteAllText($manifestPath, $json, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "manifest.json yazildi: $($files.Count) dosya"
