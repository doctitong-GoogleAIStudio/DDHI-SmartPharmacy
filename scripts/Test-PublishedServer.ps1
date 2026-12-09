$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
. "$PSScriptRoot\Environment.ps1"
$qaPgPort=if($env:DDHI_QA_PG_PORT){[int]$env:DDHI_QA_PG_PORT}else{55432}
if($qaPgPort -lt 1024 -or $qaPgPort -gt 65535){throw 'Invalid isolated QA PostgreSQL port.'}
$listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
$listener.Start();$smokeApiPort=$listener.LocalEndpoint.Port;$listener.Stop()
$smokeRoot=Join-Path $PWD ('work\published-server-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $smokeRoot -Force | Out-Null
$rsa=[System.Security.Cryptography.RSA]::Create(2048)
$request=[System.Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=localhost',$rsa,[System.Security.Cryptography.HashAlgorithmName]::SHA256,[System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
$san=[System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new();$san.AddDnsName('localhost');$san.AddIpAddress([System.Net.IPAddress]::Loopback);$request.CertificateExtensions.Add($san.Build())
$certificate=$request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-5),[DateTimeOffset]::UtcNow.AddDays(1))
$certificatePassword=[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
$certificatePath=Join-Path $smokeRoot 'test-only.pfx'
[System.IO.File]::WriteAllBytes($certificatePath,$certificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx,$certificatePassword))
Add-Type -TypeDefinition @'
using System;
using System.Net.Http;
public static class DdhiPinnedSmokeClient {
 public static HttpClient Create(string thumbprint,int port) {
  var handler=new HttpClientHandler();
  handler.ServerCertificateCustomValidationCallback=(request,cert,chain,errors)=>cert!=null&&string.Equals(cert.Thumbprint,thumbprint,StringComparison.OrdinalIgnoreCase);
  return new HttpClient(handler){BaseAddress=new Uri("https://127.0.0.1:"+port+"/"),Timeout=TimeSpan.FromSeconds(10)};
 }
}
'@
$apiProcess=$null;$workerProcess=$null;$client=$null
$pgStart=Start-Process -FilePath "$PWD\.tools\postgres\pgsql\bin\pg_ctl.exe" -ArgumentList @('-D',('"'+"$PWD\work\pgdata"+'"'),'-l',('"'+"$PWD\logs\postgres.log"+'"'),'-o',('"-p '+$qaPgPort+' -h 127.0.0.1 -c shared_buffers=32MB -c max_connections=40"'),'-w','start') -WindowStyle Hidden -PassThru
$pgStart.WaitForExit()
if ($pgStart.ExitCode -ne 0) { throw 'Isolated database failed to start.' }
try {
 $database='ddhi_test_published_'+[Guid]::NewGuid().ToString('N')
 $env:PGHOST='127.0.0.1';$env:PGPORT=$qaPgPort.ToString();$env:PGUSER='ddhi_test';$env:PGPASSWORD=Get-Content work\pg-password.txt -Raw
 & '.\.tools\postgres\pgsql\bin\createdb.exe' $database
 if ($LASTEXITCODE -ne 0) { throw 'Smoke database creation failed.' }
 $env:ConnectionStrings__Pharmacy='Host=127.0.0.1;Port='+$qaPgPort+';Database='+$database+';Username=ddhi_test;Password='+$env:PGPASSWORD
 $env:ASPNETCORE_ENVIRONMENT='Production';$env:DOTNET_ENVIRONMENT='Production';$env:ASPNETCORE_URLS='https://127.0.0.1:'+$smokeApiPort
 $env:DDHI__CertificatePath=$certificatePath;$env:DDHI__CertificatePassword=$certificatePassword
 $env:DDHI__KeyDirectory=Join-Path $smokeRoot 'keys';$env:DDHI__LogDirectory=Join-Path $smokeRoot 'logs'
 $env:Kestrel__Certificates__Default__Path=$certificatePath;$env:Kestrel__Certificates__Default__Password=$certificatePassword
 $apiExe=Join-Path $PWD 'release\Server\Api\DDHI.Pharmacy.Api.exe'
 & $apiExe --migrate *> (Join-Path $smokeRoot 'migrate.log')
 if ($LASTEXITCODE -ne 0) { throw "Published migration failed. See $smokeRoot\migrate.log" }
 $env:DDHI_BOOTSTRAP_EMAIL='bootstrap-'+[Guid]::NewGuid().ToString('N')+'@test.invalid'
 $env:DDHI_BOOTSTRAP_PASSWORD='Aa!1'+[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
 & $apiExe --bootstrap *> (Join-Path $smokeRoot 'bootstrap.log')
 if ($LASTEXITCODE -ne 0) { throw "Published bootstrap failed. See $smokeRoot\bootstrap.log" }
 $apiProcess=Start-Process -FilePath $apiExe -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $smokeRoot 'api-stdout.log') -RedirectStandardError (Join-Path $smokeRoot 'api-stderr.log')
 $client=[DdhiPinnedSmokeClient]::Create($certificate.Thumbprint,$smokeApiPort)
 $ready=$false
 for ($attempt=0;$attempt -lt 40;$attempt++) {
  try { $response=$client.GetAsync('health').GetAwaiter().GetResult();if ($response.IsSuccessStatusCode) {$ready=$true;break} } catch {}
  Start-Sleep -Milliseconds 500
  if ($apiProcess.HasExited) {break}
 }
 if (-not $ready) { throw "Published HTTPS API did not become ready. See $smokeRoot" }
 $health=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
 if ($health.status -ne 'ready') {throw 'Database health is not ready.'}
 $unauth=$client.GetAsync('api/inventory').GetAwaiter().GetResult()
 if ([int]$unauth.StatusCode -ne 401) {throw 'Unauthenticated inventory was not blocked.'}
 function Send-SmokePost([string]$Path,$Body) {
  $message=[System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post,$Path)
  $message.Content=[System.Net.Http.StringContent]::new(($Body|ConvertTo-Json -Depth 10),[System.Text.Encoding]::UTF8,'application/json')
  $message.Headers.Add('Idempotency-Key',[Guid]::NewGuid().ToString())
  $response=$client.SendAsync($message).GetAwaiter().GetResult()
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if (-not $response.IsSuccessStatusCode) {throw "Published API rejected $Path with status $([int]$response.StatusCode): $text"}
  return ($text|ConvertFrom-Json)
 }
 $token=Send-SmokePost 'auth/login' @{email=$env:DDHI_BOOTSTRAP_EMAIL;password=$env:DDHI_BOOTSTRAP_PASSWORD}
 $token=Send-SmokePost 'auth/refresh' @{refreshToken=$token.refreshToken}
 if([string]::IsNullOrWhiteSpace($token.accessToken) -or [string]::IsNullOrWhiteSpace($token.refreshToken) -or $token.expiresIn -lt 600){throw 'Published token renewal failed.'}
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token.accessToken)
 $client.DefaultRequestHeaders.Add('X-Workstation','published-server-smoke')
 $me=$client.GetAsync('api/me').GetAwaiter().GetResult()
 if (-not $me.IsSuccessStatusCode) {throw 'Published authentication failed.'}
 # Exercise the new role and settings through the packaged runtime DB account.
 $interactionEmail='interaction-'+[Guid]::NewGuid().ToString('N')+'@test.invalid'
 $interactionPassword='Aa!1'+[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
 $station=Send-SmokePost 'api/workstations' @{name='Published custom checker fixture'}
 $accessPath='api/workstations/'+$station.Id+'/interaction-access'
 $null=Send-SmokePost $accessPath @{restricted=$true;address='10.234.56.78';printAllowed=$false;reason='Isolated runtime grant test';confirmed=$true}
 $null=Send-SmokePost $accessPath @{restricted=$false;address='';printAllowed=$false;reason='Remove isolated runtime restriction';confirmed=$true}
 $null=Send-SmokePost 'api/users' @{email=$interactionEmail;password=$interactionPassword;role='Clinical Interaction User';fullName='Synthetic clinician';designation='Nurse'}
 $limitedToken=Send-SmokePost 'auth/login' @{email=$interactionEmail;password=$interactionPassword}
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$limitedToken.accessToken)
 $limitedMe=$client.GetAsync('api/me').GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
 if(-not $limitedMe.interactionOnly -or $limitedMe.designation -ne 'Nurse'){throw 'Published restricted identity did not load.'}
 $blocked=$client.GetAsync('api/inventory').GetAwaiter().GetResult()
 if([int]$blocked.StatusCode -ne 403){throw 'Published interaction user could access inventory.'}
 $custom=Send-SmokePost 'api/interaction/check' @{medicines=@(@{key='text:Fictional outside-catalog A';confirmed=$true},@{key='text:Fictional outside-catalog B';confirmed=$true})}
 if($custom.medicineCount -ne 2 -or -not $custom.gaps){throw 'Published outside-catalog check did not retain unknown coverage.'}
 @{publishedRuntimeRole=$true;newRoleSeeded=$true;designationLoaded=$true;restrictedRoleDenied=$true;externalCatalogNotRequired=$true;settingsChangeAndRestoreWithoutDelete=$true;referenceOnly=$true;apiAssemblySha256=(Get-FileHash release/Server/Api/DDHI.Pharmacy.Api.dll -Algorithm SHA256).Hash;note='Isolated Production HTTPS and runtime DB role; unlisted fictional medicines only, no external provider call.'}|ConvertTo-Json|Set-Content release/Tests/CustomInteractionRuntime.json
 $mcpUnauthorized=$client.GetAsync('chatgpt/mcp').GetAwaiter().GetResult()
 if([int]$mcpUnauthorized.StatusCode -ne 401 -or -not $mcpUnauthorized.Headers.Contains('X-DDHI-MCP-Version')){throw 'Packaged MCP endpoint did not enforce authentication.'}
 $browserAccess=$client.GetAsync('api/interaction/chatgpt/status').GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
 if(-not $browserAccess.canUse -or $browserAccess.policy.apiFallbackAllowed){throw 'Packaged browser checker access/fallback policy is invalid.'}
 $browserMeds=@('FictionalAlpha','FictionalBeta')|ForEach-Object{@{id=[Guid]::NewGuid().ToString();name=$_;genericName='';brandName='';strength='';dose='1mg';frequency='OD';route='';duration='';indication='';catalogKey='';identitySource='Synthetic software fixture only';confirmed=$true;uncertaintyAcknowledged=$true;originalEntry='';form=''}}
 $browser=Send-SmokePost 'api/interaction/chatgpt/prepare' @{medicines=@($browserMeds);context=@{};confirmed=$true}
 $deniedAuto=$client.PostAsync('api/interaction/chatgpt/analyze',[Net.Http.StringContent]::new((@{id=$browser.id;revision=$browser.revision;requestId=[Guid]::NewGuid().ToString();authorized=$false}|ConvertTo-Json),[Text.Encoding]::UTF8,'application/json')).GetAwaiter().GetResult()
 if([int]$deniedAuto.StatusCode -ne 409){throw 'Packaged automatic checker did not enforce external-processing consent.'}
 $original="# Drug Interaction Checker`nDDHI ANALYSIS ID: $($browser.id)`nDDHI PROFILE SHA256: $($browser.profileHash)`n## Medication profile`n| Medication | Prescribed dose | Total daily dose |`n|---|---|---|`n| FictionalAlpha | 1mg OD | 1 mg / day |`n| FictionalBeta | 1mg OD | 1 mg / day |`n## Overall assessment`nOverall interaction severity: Insufficient evidence`n## Interaction summary`n| Parameter | Assessment |`n|---|---|`n| Interaction severity | Synthetic software test only, no clinical information supplied. |`n"
 foreach($heading in @('Mechanism of interaction','Potential adverse effects','Magnitude of interaction','Recommended management','Alternative medicines','Clinical precautions','Practical recommendation')){$original+="`n## $heading`nThis fictional software fixture checks complete original preservation without clinical recommendations, studies or actual ChatGPT output. Qualified professional review of actual clinical guidance remains necessary.`n"}
 $original+="`n## Final clinical assessment`n| Parameter | Result |`n|---|---|`n| Overall risk | Not evaluated in this fictional software test. |`n## References and limitations`nNo clinical evidence was evaluated. Patient-specific information is unavailable; never use this fictional fixture for prescribing.`nDDHI REPORT COMPLETE"
 $browser=Send-SmokePost 'api/interaction/chatgpt/import' @{id=$browser.id;revision=$browser.revision;text=$original;finished=$true;sourceAttested=$true;newConversationConfirmed=$true}
 if(-not $browser.answer.validation.complete -or $browser.answer.originalText -cne $original){throw 'Packaged browser checker altered or rejected complete original.'}
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token.accessToken)
 $null=Send-SmokePost 'api/interaction/chatgpt/policy' @{policy=@{historyEnabled=$true};confirmed=$true;reason='Isolated published history grant verification'}
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$limitedToken.accessToken)
 $savedBrowser=Send-SmokePost 'api/interaction/chatgpt/save' @{id=$browser.id;revision=$browser.revision;authorized=$true}
 $reloadedBrowser=Send-SmokePost 'api/interaction/chatgpt/load' @{recordId=$savedBrowser.recordId}
 if(-not $reloadedBrowser.fromHistory -or $reloadedBrowser.answer.originalText -cne $original){throw 'Packaged encrypted history roundtrip failed.'}
 @{publishedRuntimeRole=$true;restrictedClinicalAccess=$true;apiFallbackDisabled=$true;outsideCatalogAccepted=$true;completeOriginalPreserved=$true;encryptedHistoryRoundtrip=$true;syntheticFixtureOnly=$true;consumerSessionUsed=$false;automaticConsentEnforced=$true;pluginAuthenticationEnforced=$true;apiAssemblySha256=(Get-FileHash release/Server/Api/DDHI.Pharmacy.Api.dll -Algorithm SHA256).Hash}|ConvertTo-Json|Set-Content release/Tests/ChatGptBrowserRuntime.json
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token.accessToken)
 $chiefEmail='chief-'+[Guid]::NewGuid().ToString('N')+'@test.invalid'
 $chiefPassword='Aa!1'+[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
 $user=Send-SmokePost 'api/users' @{email=$chiefEmail;password=$chiefPassword;role='Chief Pharmacist'}
 $chiefToken=Send-SmokePost 'auth/login' @{email=$chiefEmail;password=$chiefPassword}
 $client.DefaultRequestHeaders.Authorization=[System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$chiefToken.accessToken)
 $medicine=Send-SmokePost 'api/medicines' @{genericName='Isolated smoke-test item';brandName='';strength='TEST';dosageForm='TEST';route='';manufacturer='';category='TEST ONLY';baseUnit='unit';reorderLevel=1}
 $location=Send-SmokePost 'api/locations' @{name='Isolated smoke location'}
 $supplier=Send-SmokePost 'api/suppliers' @{name='Isolated smoke supplier'}
 $received=Send-SmokePost 'api/receiving' @{medicineId=$medicine.Id;locationId=$location.Id;supplierId=$supplier.Id;reference=[Guid]::NewGuid().ToString();lot='TEST-ONLY';expiration=(Get-Date).AddYears(1).ToString('yyyy-MM-dd');quantity=1;conversionFactor=1;unitCost=0;confirmed=$true}
 $inventory=$client.GetAsync('api/inventory').GetAwaiter().GetResult()
 if (-not $inventory.IsSuccessStatusCode) {throw 'Published inventory query failed.'}
 $audit=$client.GetAsync('api/audit/verify').GetAwaiter().GetResult()
 $auditData=$audit.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
 if (-not $auditData.valid) {throw 'Published audit chain is invalid.'}
 $workerProcess=Start-Process -FilePath (Join-Path $PWD 'release\Server\Worker\DDHI.Pharmacy.Worker.exe') -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $smokeRoot 'worker-stdout.log') -RedirectStandardError (Join-Path $smokeRoot 'worker-stderr.log')
 Start-Sleep -Seconds 3
 if ($workerProcess.HasExited) {throw 'Published worker exited unexpectedly.'}
 @{productionEnvironment=$true;httpsHealth=$true;testCertificatePinned=$true;anonymousDenied=$true;bootstrapSucceeded=$true;staffAuthentication=$true;accessTokenRefresh=$true;catalogAndReceiving=$true;auditChainValid=$true;workerStarted=$true;database=$database;note='Isolated local smoke test; no hospital server or live Cerebro access.'} | ConvertTo-Json | Set-Content release\Tests\PublishedServerSmoke.json
 Get-Content release\Tests\PublishedServerSmoke.json
} finally {
 if ($client) {$client.Dispose()}
 foreach ($process in @($apiProcess,$workerProcess)) {if ($process -and -not $process.HasExited) {$process.Kill($true);$process.WaitForExit()}}
 & '.\.tools\postgres\pgsql\bin\pg_ctl.exe' -D work\pgdata -m fast -w stop
 $certificate.Dispose();$rsa.Dispose()
}
