$ErrorActionPreference='Stop'
$engine=Get-Content Adapter.ps1 -Raw
$engine=$engine.Replace('$request=ConvertFrom-Json -InputObject ([Console]::In.ReadToEnd())','').Replace('[Console]::Write((ConvertTo-Json -Depth 5 -Compress -InputObject @($items.Values | Sort-Object Key)))','')
$script:n=[pscustomobject]@{Name='Demo';InterfaceGuid=[guid]::Empty;HardwareInterface=$true;ifIndex=777}
$script:buffer=[pscustomobject]@{RegistryKeyword='*ReceiveBuffers';DisplayName='RX';RegistryValue=@('768');NumericParameterMinValue=128;NumericParameterMaxValue=4096;NumericParameterStepValue=128;DefaultRegistryValue='1024'}
$script:ip=[pscustomobject]@{NlMtu=1472}
$script:tcp=[pscustomobject]@{AutoTuningLevelLocal='Restricted';AutoTuningLevelGroupPolicy='NotConfigured'}
function Read-DemoNic {$script:n}
function Read-DemoDriver {$script:buffer}
function Read-DemoIP {$script:ip}
function Read-DemoTCP {$script:tcp}
function Write-DemoDriver {param($InputObject,$RegistryValue,[switch]$NoRestart) $script:buffer.RegistryValue=@($RegistryValue)}
function Write-DemoIP {param($NlMtuBytes) $script:ip.NlMtu=$NlMtuBytes}
function Write-DemoTCP {param($AutoTuningLevelLocal) $script:tcp.AutoTuningLevelLocal=$AutoTuningLevelLocal}
$engine=$engine.Replace('Get-NetAdapterAdvancedProperty','Read-DemoDriver').Replace('Get-NetAdapter','Read-DemoNic').Replace('Get-NetIPInterface','Read-DemoIP').Replace('Get-NetTCPSetting','Read-DemoTCP').Replace('Set-NetAdapterAdvancedProperty','Write-DemoDriver').Replace('Set-NetIPInterface','Write-DemoIP').Replace('Set-NetTCPSetting','Write-DemoTCP')
if($engine -match '(Set|Get)-Net'){throw 'mock'}
$mock=[scriptblock]::Create($engine)
$request=@{Adapter=[guid]::Empty;Apply=@(@{Key='TCP';Was='Restricted';Value='Normal'},@{Key='MTU';Was='1472';Value='1492'},@{Key='*ReceiveBuffers';Was='768';Value='1024'})}
& $mock
if($ip.NlMtu -ne 1492 -or $buffer.RegistryValue[0] -ne '1024' -or $tcp.AutoTuningLevelLocal -ne 'Normal'){throw 'failed apply'}
$failed=$false;try{& $mock}catch{$failed=$true}
if(!$failed){throw 'stale'}
foreach($change in $request.Apply){$change.Was,$change.Value=$change.Value,$change.Was}
& $mock
if($ip.NlMtu -ne 1472 -or $buffer.RegistryValue[0] -ne '768' -or $tcp.AutoTuningLevelLocal -ne 'Restricted'){throw 'failed restore'}
'PASS apply, stale, restore'
