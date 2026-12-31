param([ValidateSet('x64','x86','arm64')][string]$Arch='x64',[string]$Binary,[string]$Cache)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if(!$Cache){$Cache=(& dotnet nuget locals global-packages --list).Split(' ',2)[1].Trim()}
if(!$Binary){$Binary="artifacts/win-$Arch/FixLAN.exe"}
$reader=[IO.BinaryReader]::new([IO.File]::OpenRead((Resolve-Path $Binary)))
try{
 $reader.BaseStream.Position=60
 $reader.BaseStream.Position=$reader.ReadUInt32()+4
 if($reader.ReadUInt16() -ne @{x64=0x8664;x86=0x14c;arm64=0xaa64}[$Arch]){throw 'Wrong PE architecture'}
}finally{$reader.Dispose()}
$dir="artifacts/beta7-$Arch"
New-Item $dir,dist -ItemType Directory -Force|Out-Null
Copy-Item $Binary "$dir/FixLAN.exe"
Copy-Item PRIVACY.fr.md,PRIVACY.de.md,PRIVACY.es.md,PRIVACY.pt.md,PRIVACY.zh-Hans.md,PRIVACY.ja.md,PRIVACY.ko.md,CODE_SIGNING_POLICY.md,UNINSTALL.md,PRIVACY.it.md,LICENSE,README.md,README.it.md,PRIVACY.md,SECURITY.md,THIRD-PARTY.md,CHANGELOG.md $dir
$assets=Get-Content src/obj/project.assets.json -Raw|ConvertFrom-Json
$pack=$assets.project.frameworks.PSObject.Properties.Value.downloadDependencies | Where-Object name -eq "Microsoft.NETCore.App.Runtime.win-$Arch" | Select-Object -First 1
$version=($pack.version.Trim('[',']').Split(',')[0]).Trim()
$runtime=Join-Path $Cache "microsoft.netcore.app.runtime.win-$Arch/$version"
Copy-Item "$runtime/LICENSE.TXT" "$dir/DOTNET-LICENSE.txt"
Copy-Item "$runtime/THIRD-PARTY-NOTICES.TXT" "$dir/DOTNET-NOTICES.txt"
Copy-Item "$Cache/microsoft.windowsdesktop.app.runtime.win-$Arch/$version/LICENSE" "$dir/DESKTOP-LICENSE.txt"
& "$PSScriptRoot/Inventory.ps1" -Arch $Arch -Binary "$dir/FixLAN.exe" -Output "$dir/FixLAN.cdx.json"
$include=@('PRIVACY.fr.md','PRIVACY.de.md','PRIVACY.es.md','PRIVACY.pt.md','PRIVACY.zh-Hans.md','PRIVACY.ja.md','PRIVACY.ko.md','FixLAN.exe','README.md','README.it.md','PRIVACY.md','PRIVACY.it.md','SECURITY.md','CODE_SIGNING_POLICY.md','UNINSTALL.md','CHANGELOG.md','LICENSE','THIRD-PARTY.md','DOTNET-LICENSE.txt','DOTNET-NOTICES.txt','DESKTOP-LICENSE.txt','FixLAN.cdx.json')
$files=$include | ForEach-Object {Join-Path $dir $_}
Compress-Archive -LiteralPath $files -DestinationPath "dist/FixLAN-2.0.0-beta.7-win-$Arch.zip" -Force


