#requires -Version 7.4
[CmdletBinding()]
param([string]$Archive)

# Pobierane są wyłącznie referencje do kompilacji, bez instalowania oprogramowania.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$version = '0.6.5.1'
$uri = "https://github.com/LemonLoader/MelonLoader/releases/download/$version/melon_data.zip"
$zipHash = '1C8BAB9B0BF7A462F5EFE03E8DC253F0F520357915641669D0910F6A9800F3A6'
$files = [ordered]@{
    'MelonLoader.dll' = '5CD70450DB040884645CC87694335EB2DEFBB8CE840FC149EED709EAD3D2B03F'
    '0Harmony.dll' = 'ECA2CA748BBB311544535CA8DA12657C7A683C524E23E26DAA22C7B611DEF41D'
    'Il2CppInterop.Runtime.dll' = '694E07434AF361D50097E14AA5162D59AD6DD5E431781330A546441AF5F3EA34'
}
$destination = Join-Path $PSScriptRoot 'GameLibs'
$missing = foreach ($name in $files.Keys) {
    $target = Join-Path $destination $name
    if (!(Test-Path -LiteralPath $target)) { $name }
    elseif ((Get-FileHash -LiteralPath $target).Hash -ne $files[$name]) {
        throw "Inna wersja $name w GameLibs. Zachowano plik. Przenieś go przed ponowieniem."
    }
}
if (!$missing) {
    Write-Host "Sprawdzono biblioteki LemonLoader $version."
    return
}
$temp = [IO.Directory]::CreateTempSubdirectory('quest-qol-')
try {
    if (!$Archive) {
        $Archive = Join-Path $temp.FullName 'melon_data.zip'
        $ProgressPreference = 'SilentlyContinue'
        Write-Host "Pobieram melon_data.zip z oficjalnego wydania LemonLoader $version."
        Invoke-WebRequest -Uri $uri -OutFile $Archive -MaximumRetryCount 2 -TimeoutSec 120
    }
    $Archive = (Resolve-Path -LiteralPath $Archive).Path
    if ((Get-FileHash -LiteralPath $Archive).Hash -ne $zipHash) {
        throw 'Nieprawidłowa suma SHA-256 archiwum. Przerwano rozpakowywanie.'
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($Archive)
    try {
        foreach ($name in $missing) {
            $entry = $zip.GetEntry("MelonLoader/net8/$name")
            if (!$entry) { throw "Brak $name w archiwum." }
            $local = Join-Path $temp.FullName $name
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $local)
            if ((Get-FileHash -LiteralPath $local).Hash -ne $files[$name]) {
                throw "Nieprawidłowa suma SHA-256 pliku $name."
            }
        }
    } finally { $zip.Dispose() }
    $null = [IO.Directory]::CreateDirectory($destination)
    foreach ($name in $missing) {
        [IO.File]::Copy((Join-Path $temp.FullName $name), (Join-Path $destination $name), $false)
    }
    Write-Host "Zapisano zweryfikowane biblioteki w $destination."
} finally {
    foreach ($name in @($files.Keys) + @('melon_data.zip')) {
        [IO.File]::Delete((Join-Path $temp.FullName $name))
    }
    $temp.Delete()
}
