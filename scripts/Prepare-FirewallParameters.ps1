param(
    [Parameter(Mandatory)][string]$SqlServerName,
    [Parameter(Mandatory)][string[]]$ClientIpv4Addresses,
    [string]$OutputPath = 'work/firewall.parameters.json'
)
$ErrorActionPreference = 'Stop'
if($ClientIpv4Addresses.Count -eq 0){throw 'At least one exact reviewed public IPv4 address is required'}
foreach($value in $ClientIpv4Addresses){
    $parsed=$null
    if(-not [Net.IPAddress]::TryParse($value,[ref]$parsed) -or $parsed.AddressFamily -ne [Net.Sockets.AddressFamily]::InterNetwork -or $parsed.ToString() -ne $value){throw 'Only canonical exact IPv4 addresses are accepted'}
    $octets=$parsed.GetAddressBytes()
    if($octets[0] -eq 0 -or $octets[0] -eq 10 -or $octets[0] -eq 127 -or $octets[0] -ge 224 -or ($octets[0] -eq 169 -and $octets[1] -eq 254) -or ($octets[0] -eq 172 -and $octets[1] -ge 16 -and $octets[1] -le 31) -or ($octets[0] -eq 192 -and $octets[1] -eq 168)){throw 'Blanket Azure, private, loopback, link-local and multicast addresses are not accepted'}
}
$parameters=@{
    '$schema'='https://schema.management.azure.com/schemas/2019-04-01/deploymentParameters.json#'
    contentVersion='1.0.0.0'
    parameters=@{sqlServerName=@{value=$SqlServerName};clientIpv4Addresses=@{value=@($ClientIpv4Addresses|Select-Object -Unique)}}
}
$parent=Split-Path $OutputPath -Parent
if($parent){New-Item -ItemType Directory -Force $parent|Out-Null}
$parameters|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $OutputPath
Write-Output 'Prepared firewall parameters only. No Azure request, firewall change or deployment was performed.'
