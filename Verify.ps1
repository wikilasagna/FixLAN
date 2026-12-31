# PowerShell 7.4+ on Windows. Use a trusted copy of this script.
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Directory).Path
$public='MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE6CJFFB0Nk/9ItKMFFeKMGSDehddNUSzV5swQZFOosgxM7TaLx2WE1VcrElBHSc0gIu7d5jb8V9rUenQosTxl1w=='
$key=[Security.Cryptography.ECDsa]::Create()
try{
 $used=0
 $key.ImportSubjectPublicKeyInfo([Convert]::FromBase64String($public),[ref]$used)
 $bytes=[IO.File]::ReadAllBytes("$root/SHA256SUMS.txt")
 $sig=[IO.File]::ReadAllBytes("$root/SHA256SUMS.txt.sig")
 if(!$key.VerifyData($bytes,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)){throw 'Invalid signature'}
 $count=0
 foreach($line in ([Text.Encoding]::ASCII.GetString($bytes) -split '\r?\n')){
  if(!$line){continue}
  if($line -cnotmatch '^([a-f0-9]{64})  (FixLAN-[a-zA-Z0-9.\-]+\.zip)$'){throw 'Invalid entry'}
  $hash=$Matches[1];$name=$Matches[2]
  if(!(Test-Path -LiteralPath "$root/$name")){continue}
  if((Get-FileHash -LiteralPath "$root/$name").Hash -ne $hash){throw "Mismatch $name"}
  "OK $name";$count++
 }
 if(!$count){throw 'No matching archives'}
}finally{$key.Dispose()}
