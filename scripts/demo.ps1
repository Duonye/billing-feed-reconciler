param([string]$BaseUrl='http://localhost:5080',[string]$AccessKey=$env:ACCESS_KEY,[switch]$ExpectFirstFailure,[string]$EvidencePath='work/demo-evidence.json')
$ErrorActionPreference='Stop'
$headers=@{'X-Access-Key'=$AccessKey}
$ready=$false
for($i=0;$i -lt 60;$i++){try{Invoke-RestMethod "$BaseUrl/health/ready" -TimeoutSec 2 | Out-Null;$ready=$true;break}catch{Start-Sleep -Seconds 2}}
if(-not $ready){throw 'App readiness failed'}
$database=Invoke-WebRequest "$BaseUrl/api/diagnostics/database" -Headers $headers -TimeoutSec 60
if($database.StatusCode -ne 200){throw 'Database/schema diagnostic failed; readiness alone does not establish SQL availability'}
$csv=Get-Content "$PSScriptRoot/../samples/demo.csv" -Raw
$first=Invoke-RestMethod "$BaseUrl/api/batches" -Method Post -Headers $headers -ContentType 'text/csv' -Body $csv
$id=$first.id
if($ExpectFirstFailure){
  if($first.attempt.status -ne 'Failed' -or $first.attempt.failureCode -ne 'PaymentApiHttp503'){throw 'Expected deliberate first-request 503 failure'}
  $empty=Invoke-RestMethod "$BaseUrl/api/ledger" -Headers $headers
  if($empty.count -ne 0){throw 'Failure recovery demo requires a fresh ledger; failed import must persist no payments'}
  $recovery=Invoke-RestMethod "$BaseUrl/api/batches/$id/retry" -Method Post -Headers $headers
  if($recovery.status -ne 'Completed'){throw 'Recovery failed'}
}elseif($first.attempt.status -ne 'Completed'){throw 'Initial import failed'}
$before=Invoke-RestMethod "$BaseUrl/api/ledger" -Headers $headers
$rerun=Invoke-RestMethod "$BaseUrl/api/batches" -Method Post -Headers $headers -ContentType 'text/csv' -Body $csv
if($rerun.id -ne $id -or $rerun.attempt.status -ne 'Completed'){throw 'Rerun did not reuse batch'}
$after=Invoke-RestMethod "$BaseUrl/api/ledger" -Headers $headers
if(($before|ConvertTo-Json -Depth 5 -Compress) -ne ($after|ConvertTo-Json -Depth 5 -Compress)){throw 'Ledger changed after rerun'}
if($after.count -ne 4 -or $after.totals.Count -ne 1 -or $after.totals[0].currency -ne 'CAD' -or $after.totals[0].amount -ne 255){throw 'Unexpected demonstration ledger'}
$review=Invoke-RestMethod "$BaseUrl/api/batches/$id" -Headers $headers
$expected=@{'INV-1'='Matched';'INV-2'='DuplicatePayment';'INV-3'='MissingPayment';'INV-4'='AmountMismatch'}
$latest=@($review.findings|Where-Object attemptId -eq $rerun.attempt.id)
if($latest.Count -ne 4){throw 'Expected four findings'}
foreach($f in $latest){if($expected[$f.invoiceId] -ne $f.classification){throw "Wrong classification for $($f.invoiceId)"}}
if($ExpectFirstFailure -and ($review.attempts.Count -ne 3 -or $review.findings.Count -ne 8)){throw 'Fresh recovery demo expected three audit attempts and eight findings'}
$evidence=@{observedAt=[DateTimeOffset]::UtcNow.ToString('o');batchId=$id;firstAttempt=$first.attempt;before=$before;after=$after;review=$review;recovery=$recovery}
$parent=Split-Path $EvidencePath -Parent;if($parent){New-Item -ItemType Directory -Force $parent|Out-Null}
$evidence|ConvertTo-Json -Depth 15|Set-Content $EvidencePath
Write-Output "Verified classifications, recovery=$ExpectFirstFailure, stable ledger: 4 payments / CAD 255.00. Evidence: $EvidencePath"
