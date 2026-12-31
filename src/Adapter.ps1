$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$request=ConvertFrom-Json -InputObject ([Console]::In.ReadToEnd())
$id=[guid]$request.Adapter
$nic=Get-NetAdapter | Where-Object {([guid]$_.InterfaceGuid) -eq $id} | Select-Object -First 1
if(!$nic){throw 'Adapter offline'}
$items=@{}
function Add-Item($key,$name,$value,$target,$values,$labels,$auto){
 if($null -eq $value -or [string]$value -eq ''){return}
 $items[$key]=[pscustomobject]@{Key=$key;Label=$name;Current=[string]$value;Goal=[string]$target;Values=[string[]]@($values);Labels=[string[]]@($labels);Auto=[bool]$auto}
}
$props=@{}
if($nic.HardwareInterface){
 $allowed='*SpeedDuplex','*EEE','*RSS','*ReceiveBuffers','*TransmitBuffers','*RscIPv4','*LsoV2IPv4','*InterruptModeration','EnableGreenEthernet'
 $all=Get-NetAdapterAdvancedProperty -Name ([WildcardPattern]::Escape($nic.Name)) -ErrorAction SilentlyContinue
 foreach($p in $all){
  $k=$p.RegistryKeyword
  if($k -notin $allowed -or @($p.RegistryValue).Count -ne 1){continue}
  $v=[string]$p.RegistryValue[0]
  $values=[string[]]@($p.ValidRegistryValues | Where-Object {$_ -match '^\d+$'})
  $labels=[string[]]@($p.ValidDisplayValues)
  $def=[string]$p.DefaultRegistryValue
  if($k -in '*ReceiveBuffers','*TransmitBuffers' -and !$values.Count){
    $values=[string[]]@(@($v,$def,([string]$p.NumericParameterMaxValue)) | Where-Object {$_ -match '^[1-9]\d*$'} | Select-Object -Unique)
    $min=[int]$p.NumericParameterMinValue
    $max=[int]$p.NumericParameterMaxValue
    $step=[math]::Max(1,[int]$p.NumericParameterStepValue)
    if($min -gt 0 -and $max -ge $min){
     $more=@(128,256,512,1024,2048,4096,8192)+@($request.Apply|Where-Object Key -eq $k|ForEach-Object {$_.Value})
     foreach($num in $more){
      if("$num" -match '^[1-9]\d{0,6}$' -and [int]$num -ge $min -and [int]$num -le $max -and (([int]$num-$min)%$step) -eq 0 -and "$num" -notin $values){$values+="$num"}
     }
    }
    $labels=$values
  }
  if($values.Count -lt 2 -or $v -notin $values){continue}
  if($labels.Count -ne $values.Count){$labels=$values}
  $goal=$v
  if($def -in $values){$goal=$def}
  if($k -eq '*SpeedDuplex' -and '0' -in $values){$goal='0'}
  $auto=($k -eq '*SpeedDuplex' -and $goal -eq '0') -or ($k -in '*RSS','*RscIPv4','*LsoV2IPv4' -and $goal -eq '1') -or ($k -in '*ReceiveBuffers','*TransmitBuffers' -and [int]$goal -gt [int]$v)
  Add-Item $k $p.DisplayName $v $goal $values $labels $auto
  $props[$k]=$p
 }
 $ip=Get-NetIPInterface -InterfaceIndex $nic.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue | Select-Object -First 1
 if($ip -and $ip.NlMtu -ge 1280 -and $ip.NlMtu -le 9000){
  $mtu=[string[]]@(@([string]$ip.NlMtu,'1280','1400','1452','1492','1500')|Select-Object -Unique)
  foreach($e in $request.Apply){if($e.Key -eq 'MTU' -and $e.Value -match '^\d{4}$' -and [int]$e.Value -ge 1280 -and [int]$e.Value -le 9000 -and $e.Value -notin $mtu){$mtu+=[string]$e.Value}}
  Add-Item 'MTU' 'MTU IPv4' $ip.NlMtu $ip.NlMtu $mtu $mtu $false
 }
}
$tcp=Get-NetTCPSetting -SettingName Internet -ErrorAction SilentlyContinue
$levels='Disabled','HighlyRestricted','Restricted','Normal','Experimental'
if($tcp -and [string]$tcp.AutoTuningLevelLocal -in $levels -and [string]$tcp.AutoTuningLevelGroupPolicy -eq 'NotConfigured'){
 Add-Item 'TCP' 'TCP Auto-Tuning - Internet' $tcp.AutoTuningLevelLocal 'Normal' $levels $levels ($nic.HardwareInterface -and [string]$tcp.AutoTuningLevelLocal -ne 'Experimental')
}
if($request.Apply){
 foreach($change in $request.Apply){
  $entry=$items[$change.Key]
  if(!$entry -or $entry.Current -ne $change.Was -or $change.Value -notin $entry.Values){throw 'Stale or invalid value'}
 }
 foreach($change in $request.Apply){
  $key=$change.Key
  $dest=[string]$change.Value
  if($key -eq 'TCP'){Set-NetTCPSetting -SettingName Internet -AutoTuningLevelLocal $dest -ErrorAction Stop}
  elseif($key -eq 'MTU'){Set-NetIPInterface -InterfaceIndex $nic.ifIndex -AddressFamily IPv4 -NlMtuBytes ([uint32]$dest) -ErrorAction Stop}
  else {Set-NetAdapterAdvancedProperty -InputObject $props[$key] -RegistryValue $dest -NoRestart -ErrorAction Stop}
 }
}
[Console]::Write((ConvertTo-Json -Depth 5 -Compress -InputObject @($items.Values | Sort-Object Key)))
