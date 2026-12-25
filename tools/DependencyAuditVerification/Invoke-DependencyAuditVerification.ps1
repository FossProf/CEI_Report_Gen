[CmdletBinding()]
param(
    [ValidateSet('all', 'low', 'moderate', 'high', 'critical', 'retrieval-failure', 'incomplete')]
    [string]$Case = 'all',

    [string]$RepositoryRoot = '',

    [switch]$Server,

    [int]$Port = 0,

    [string]$ServerCase,

    [string]$ServerLog

    ,
    [switch]$KeepTemporary
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$scriptPath = [IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)
if ([string]::IsNullOrWhiteSpace($RepositoryRoot)) {
    $RepositoryRoot = [IO.Path]::GetFullPath((Join-Path (Split-Path -Parent (Split-Path -Parent $scriptPath)) '..'))
}
$PowerShellExecutable = if (Get-Command pwsh -ErrorAction SilentlyContinue) { (Get-Command pwsh).Source } else { (Get-Command powershell.exe).Source }

function Get-FreeLoopbackPort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return ([Net.IPEndPoint]$listener.LocalEndpoint).Port }
    finally { $listener.Stop() }
}

function Get-CaseSeverity([string]$Name) {
    switch ($Name) {
        'low' { return 0 }
        'moderate' { return 1 }
        'high' { return 2 }
        'critical' { return 3 }
        default { return 0 }
    }
}

function Get-ServiceIndex([int]$Port, [string]$Name) {
    $resources = @(
        [ordered]@{
            '@id' = "http://127.0.0.1:$Port/v3/vulnerabilities/index.json"
            '@type' = 'VulnerabilityInfo/6.7.0'
            comment = 'Disposable SPINgen security verification fixture.'
        }
    )
    if ($Name -eq 'incomplete') { $resources = @() }
    return ([ordered]@{ version = '3.0.0'; resources = $resources } | ConvertTo-Json -Depth 6 -Compress)
}

function Get-VulnerabilityIndex([int]$Port, [string]$Name) {
    if ($Name -eq 'incomplete') { return '[]' }
    return @(
        [ordered]@{
            '@name' = 'base'
            '@id' = "http://127.0.0.1:$Port/v3/vulnerabilities/base.json"
            '@updated' = (Get-Date).ToUniversalTime().ToString('o')
        }
    ) | ConvertTo-Json -Depth 6 -Compress
}

function Get-VulnerabilityPage([string]$Name) {
    $severity = Get-CaseSeverity $Name
    return ([ordered]@{
        'documentformat.openxml.framework' = @(
            [ordered]@{
                severity = $severity
                url = "https://example.invalid/spingen-fixture/$Name"
                versions = '[3.5.1, 3.5.2)'
            }
        )
    } | ConvertTo-Json -Depth 8 -Compress)
}

function Start-FixtureServer {
    param(
        [Parameter(Mandatory = $true)][int]$Port,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$LogPath
    )

    $serverArguments = @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + $scriptPath + '"'),
        '-Server', '-Port', "$Port", '-ServerCase', $Name, '-ServerLog', $LogPath
    )
    return Start-Process -FilePath $PowerShellExecutable -ArgumentList $serverArguments -WindowStyle Hidden -PassThru
}

function Invoke-AuditCase {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Root
    )

    $caseRoot = Join-Path $Root $Name
    $checkout = Join-Path $caseRoot 'checkout'
    $cache = Join-Path $caseRoot 'packages'
    $httpCache = Join-Path $caseRoot 'http-cache'
    $configPath = Join-Path $checkout 'NuGet.Config'
    $logPath = Join-Path $caseRoot 'requests.log'
    $port = Get-FreeLoopbackPort
    New-Item -ItemType Directory -Force -Path $caseRoot | Out-Null

    git clone --quiet --no-local $RepositoryRoot $checkout
    New-Item -ItemType Directory -Force -Path $cache, $httpCache | Out-Null

    $config = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <auditSources>
    <clear />
    <add key="synthetic" value="http://127.0.0.1:$port/v3/index.json" allowInsecureConnections="true" />
  </auditSources>
</configuration>
"@
    [IO.File]::WriteAllText($configPath, $config, [Text.UTF8Encoding]::new($false))

    $server = Start-FixtureServer -Port $port -Name $Name -LogPath $logPath
    try {
        $ready = $false
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            try {
                Invoke-WebRequest -UseBasicParsing -Uri "http://127.0.0.1:$port/v3/index.json" -TimeoutSec 2 | Out-Null
                $ready = $true
                break
            }
            catch { Start-Sleep -Milliseconds 200 }
        }
        if (-not $ready) { throw "Fixture server did not become ready on loopback port $port." }

        $service = Invoke-RestMethod -Uri "http://127.0.0.1:$port/v3/index.json"
        $protocolEvidence = [ordered]@{ serviceIndex = $true; vulnerabilityIndex = $false; vulnerabilityPage = $false; requests = @() }
        if ($service.resources.Count -gt 0) {
            $vulnerabilityIndexUri = $service.resources[0].'@id'
            try {
                $index = @(Invoke-RestMethod -Uri $vulnerabilityIndexUri)
                $protocolEvidence.vulnerabilityIndex = $true
                if ($index.Count -gt 0) {
                    Invoke-RestMethod -Uri $index[0].'@id' | Out-Null
                    $protocolEvidence.vulnerabilityPage = $true
                }
            }
            catch {
                if ($Name -notin @('retrieval-failure', 'incomplete')) { throw }
            }
        }

        $oldNugetPackages = $env:NUGET_PACKAGES
        $oldHttpCache = $env:NUGET_HTTP_CACHE_PATH
        try {
            $env:NUGET_PACKAGES = $cache
            $env:NUGET_HTTP_CACHE_PATH = $httpCache
            Push-Location $checkout
            try {
                try {
                    $output = @(& $PowerShellExecutable -NoProfile -ExecutionPolicy Bypass -File 'scripts/Test-DependencySecurity.ps1' 2>&1)
                    $exitCode = $LASTEXITCODE
                }
                catch {
                    $output = @($_)
                    $exitCode = if ($LASTEXITCODE) { $LASTEXITCODE } else { 1 }
                }
            }
            finally { Pop-Location }
        }
        finally {
            $env:NUGET_PACKAGES = $oldNugetPackages
            $env:NUGET_HTTP_CACHE_PATH = $oldHttpCache
        }

        $diagnostics = @($output | ForEach-Object { "$($_)" } | Where-Object { $_ -match '\bNU\d{4}\b' })
        $protocolEvidence.requests = if (Test-Path -LiteralPath $logPath) { @(Get-Content -LiteralPath $logPath) } else { @() }
        $result = [ordered]@{
            case = $Name
            affectedPackage = 'DocumentFormat.OpenXml.Framework'
            resolvedVersion = '3.5.1'
            versionRange = '[3.5.1, 3.5.2)'
            nativeExitCode = $exitCode
            integratedExitCode = $exitCode
            diagnostics = $diagnostics
            protocol = $protocolEvidence
            requestLog = 'requests.log'
            expected = if ($Name -in @('low', 'moderate')) { 'nonzero advisory warning; complete audit succeeds' } else { 'blocking audit failure' }
        }
        $result | ConvertTo-Json -Depth 8
    }
    finally {
        try { Invoke-WebRequest -UseBasicParsing -Uri "http://127.0.0.1:$port/shutdown" -TimeoutSec 2 | Out-Null } catch { }
        if ($server -and -not $server.HasExited) {
            if (-not $server.WaitForExit(5000)) {
                Stop-Process -Id $server.Id -Force -ErrorAction SilentlyContinue
                $server.WaitForExit(2000)
            }
        }
    }
}

if ($Server) {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $Port)
    $listener.Start()
    try {
        while ($true) {
            $client = $listener.AcceptTcpClient()
            $stream = $client.GetStream()
            $reader = [IO.StreamReader]::new($stream, [Text.Encoding]::ASCII, $false, 1024, $true)
            $requestLine = $reader.ReadLine()
            while ($null -ne ($header = $reader.ReadLine()) -and $header.Length -gt 0) { }
            $parts = @($requestLine -split ' ')
            $rawPath = if ($parts.Count -gt 1) { $parts[1] } else { '/' }
            $path = ($rawPath -split '\?')[0]
            Add-Content -LiteralPath $ServerLog -Value ("GET {0}" -f $path)
            if ($path -eq '/shutdown') {
                $body = '{}'
                $bytes = [Text.Encoding]::UTF8.GetBytes($body)
                $response = "HTTP/1.1 200 OK`r`nContent-Type: application/json`r`nContent-Length: $($bytes.Length)`r`nConnection: close`r`n`r`n"
                $responseBytes = [Text.Encoding]::ASCII.GetBytes($response)
                $stream.Write($responseBytes, 0, $responseBytes.Length)
                $stream.Write($bytes, 0, $bytes.Length)
                $stream.Dispose(); $client.Dispose()
                break
            }
            $status = 200
            $body = switch ($path) {
                '/v3/index.json' { Get-ServiceIndex -Port $Port -Name $ServerCase }
                '/v3/vulnerabilities/index.json' {
                    if ($ServerCase -eq 'retrieval-failure') { $status = 500; '{"error":"synthetic retrieval failure"}' }
                    else { Get-VulnerabilityIndex -Port $Port -Name $ServerCase }
                }
                '/v3/vulnerabilities/base.json' { Get-VulnerabilityPage -Name $ServerCase }
                default { $status = 404; '{"error":"not found"}' }
            }
            $bytes = [Text.Encoding]::UTF8.GetBytes($body)
            $reason = if ($status -eq 200) { 'OK' } elseif ($status -eq 404) { 'Not Found' } else { 'Internal Server Error' }
            $response = "HTTP/1.1 $status $reason`r`nContent-Type: application/json`r`nContent-Length: $($bytes.Length)`r`nConnection: close`r`n`r`n"
            $responseBytes = [Text.Encoding]::ASCII.GetBytes($response)
            $stream.Write($responseBytes, 0, $responseBytes.Length)
            $stream.Write($bytes, 0, $bytes.Length)
            $stream.Dispose(); $client.Dispose()
        }
    }
    finally { $listener.Stop() }
    exit 0
}

$root = Join-Path ([IO.Path]::GetTempPath()) ('spingen-dependency-audit-fixture-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $root | Out-Null
try {
    $cases = if ($Case -eq 'all') { @('low', 'moderate', 'high', 'critical', 'retrieval-failure', 'incomplete') } else { @($Case) }
    foreach ($name in $cases) {
        Write-Host "=== $name ==="
        Invoke-AuditCase -Name $name -Root $root
    }
}
finally {
    if (-not $KeepTemporary -and (Test-Path -LiteralPath $root)) { Remove-Item -LiteralPath $root -Recurse -Force }
}
