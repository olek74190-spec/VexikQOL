#requires -Version 7.4
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$null = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot 'GameLibs\MelonLoader.dll'))
$path = Join-Path $PSScriptRoot 'QoL_Plugin\bin\Release\net8.0\QoL_Plugin.dll'
$dll = [Reflection.Assembly]::LoadFrom($path)
$entry = $dll.GetType('QoLPlugin.QoLMod', $true)
if ($entry.BaseType.FullName -ne 'MelonLoader.MelonMod') { throw 'Błędna klasa bazowa.' }
$info = @($dll.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'MelonInfoAttribute' })
if ($info.Count -ne 1 -or $info[0].ConstructorArguments[0].Value -ne $entry -or
    $info[0].ConstructorArguments[2].Value -ne '0.2.0') { throw 'Błędny MelonInfo.' }
foreach ($name in 'OnInitializeMelon','OnUpdate','OnDeinitializeMelon') {
    if ($entry.GetMethod($name).DeclaringType -ne $entry) { throw $name }
}
if ($null -ne $dll.GetType('QoLPlugin.Mock.MockGameProvider')) { throw 'Włączono symulację.' }
Write-Host 'OK  MelonMod 0.2.0, cykl życia, bez MockGameProvider'
$type = $dll.GetType('QoLPlugin.Vr.MenuButton', $true)
$button = [Activator]::CreateInstance($type, $true)
$read = $type.GetMethod('Read', [Reflection.BindingFlags]'NonPublic,Instance')
$edges = foreach ($pressed in $false,$true,$true,$true,$false,$true,$false) {
    $read.Invoke($button, [object[]]@($pressed))
}
if (($edges -join ',') -ne 'False,True,False,False,False,True,False') { throw 'Nieprawidłowa obsługa Y.' }
Write-Host 'OK  Dwa naciśnięcia, przytrzymanie nie powiela zdarzeń'
$testDir = [IO.Directory]::CreateTempSubdirectory('QoL-Test-')
$testFile = Join-Path $testDir.FullName 'owo.json'
try {
    $cfg = [Activator]::CreateInstance($dll.GetType('QoLPlugin.Configuration.OwoConfig', $true))
    $import = $dll.GetType('QoLPlugin.Configuration.LoaderSettingsImporter', $true).GetMethod('TryImport')
    [IO.File]::WriteAllText($testFile,'{"ip":"192.168.10.23","port":54021,"autoDiscover":false,"updatedAtUnixMs":12345}')
    $argsOwo = [object[]]@($testDir.FullName, $cfg)
    if (!$import.Invoke($null, $argsOwo) -or $cfg.Ip -ne '192.168.10.23' -or
        $cfg.Port -ne 54021 -or $cfg.AutoDiscover -or $import.Invoke($null, $argsOwo)) { throw 'Import OWO.' }
    Write-Host 'OK  Import OWO i ochrona przed ponownym nadpisaniem zmienionych ustawień'
} finally {
    [IO.File]::Delete($testFile)
    $testDir.Delete()
}
$rank = $dll.GetType('QoLPlugin.Ranking.RankSystem', $true).GetMethod('Evaluate')
$stats = [Activator]::CreateInstance($rank.GetParameters()[0].ParameterType)
$settings = [Activator]::CreateInstance($rank.GetParameters()[1].ParameterType)
if ($rank.Invoke($null, [object[]]@($stats,$settings)).Current.Name -ne 'Silver') { throw 'Silver' }
$stats.OresMined = 10000000
if ($rank.Invoke($null, [object[]]@($stats,$settings)).Current.Name -ne 'Sunstone') { throw 'Sunstone' }
Write-Host 'OK  Lokalne rangi Silver i Sunstone na danych testowych'
Write-Host 'Testy logiki działają bez uruchamiania Unity, urządzenia XR oraz kamizelki.'
