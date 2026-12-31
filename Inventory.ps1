param(
 [Parameter(Mandatory)][ValidateSet('x64','x86','arm64')][string]$Arch,
 [Parameter(Mandatory)][string]$Binary,
 [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
$version='2.0.0-beta.6'
$info=(Get-Item -LiteralPath $Binary).VersionInfo
if($info.ProductName -cne 'FixLAN' -or $info.ProductVersion -cne $version -or $info.FileVersion -ne '2.0.0.6'){throw 'Invalid FixLAN metadata'}
$deps=Get-Content "$PSScriptRoot/src/bin/Release/net10.0-windows/win-$Arch/FixLAN.deps.json" -Raw | ConvertFrom-Json
$names=$deps.libraries.PSObject.Properties.Name
if("FixLAN/$version" -notin $names){throw 'Dependency graph mismatch'}
$parts=@()
foreach($id in $names){
 if($id -eq "FixLAN/$version"){continue}
 $pkg,$v=$id.Split('/')
 $pkg=$pkg -replace '^runtimepack\.',''
 if(!$v -or $pkg -notin @("Microsoft.NETCore.App.Runtime.win-$Arch","Microsoft.WindowsDesktop.App.Runtime.win-$Arch")){throw "Review new dependency $pkg"}
 $parts+=@{type='library';name=$pkg;version=$v;'bom-ref'=$id;purl="pkg:nuget/$pkg@$v"}
}
if($parts.Count -ne 2){throw 'Missing Windows runtime packs'}
function Get-InventoryHash([string]$File){
 return @{alg='SHA-256';content=(Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$parts+=@{type='data';name='Natural Earth land geometry';'bom-ref'='land';hashes=@(Get-InventoryHash "$PSScriptRoot/src/Land.json")}
$app=@{type='application';name='FixLAN';version=$version;'bom-ref'='fixlan';hashes=@(Get-InventoryHash $Binary)}
$doc=[ordered]@{
 bomFormat='CycloneDX';specVersion='1.6';version=1
 metadata=@{component=$app}
 components=$parts
 dependencies=@(@{ref='fixlan';dependsOn=@($parts | ForEach-Object {$_['bom-ref']})})
}
$doc | ConvertTo-Json -Depth 10 | Set-Content -Encoding utf8NoBOM -LiteralPath $Output
