param([Parameter(Mandatory=$true)][uri]$McpUrl)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
if($McpUrl.Scheme -ne 'https' -or $McpUrl.IsLoopback -or $McpUrl.UserInfo -or $McpUrl.Query -or $McpUrl.Fragment -or -not $McpUrl.AbsolutePath.EndsWith('/mcp')){throw 'Use the actual IT-approved HTTPS MCP endpoint, without credentials, query or fragment.'}
$handler=[System.Net.Http.HttpClientHandler]::new();$handler.AllowAutoRedirect=$false
$client=[System.Net.Http.HttpClient]::new($handler)
$client.Timeout=[TimeSpan]::FromSeconds(20)
try {
 $response=$client.GetAsync($McpUrl).GetAwaiter().GetResult()
 if([int]$response.StatusCode -ne 401 -or -not $response.Headers.Contains('X-DDHI-MCP-Version') -or ($response.Headers.GetValues('X-DDHI-MCP-Version') -join '') -ne '1'){throw 'Endpoint verification failed. Expect the DDHI MCP header and unauthenticated 401. Do not package an unverified endpoint.'}
} finally {$client.Dispose()}
$staging=Join-Path $projectRoot ('work/plugin-export-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $staging -Force | Out-Null
Copy-Item (Join-Path $projectRoot 'deployment/chatgpt-plugin/ddhi-drug-interaction/*') $staging -Recurse
$mcp=@{'$schema'='https://agent-plugins.org/schemas/1.0.0/mcp.schema.json';mcpServers=@{'ddhi-clinical-bridge'=@{type='streamable-http';url=$McpUrl.AbsoluteUri;extensions=@{'com.openai'=@{auth=@{type='api_key';headerScheme='bearer'}}}}}}
$mcp|ConvertTo-Json -Depth 12|Set-Content (Join-Path $staging 'mcp.json') -Encoding UTF8
$releasePlugins=Join-Path $projectRoot 'release/Plugins'
New-Item -ItemType Directory -Path $releasePlugins -Force | Out-Null
$archive=Join-Path $releasePlugins ('DDHI-ChatGPT-Plugin-Connected-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.zip')
Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $archive
Write-Output "Verified endpoint configuration packaged: $archive"
Write-Output 'No connection key is in the package. Install privately and authenticate through the host connection form; test actual tool discovery and a shared synthetic profile before clinical use.'
