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
    [switch]$KeepTemporary,
    [switch]$EvaluatorSelfTest,
    [switch]$FunctionSelfTest
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$scriptPath = [IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)
$lockCommon = Join-Path (Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $scriptPath))) 'scripts\DependencyLockCommon.ps1'
if (Test-Path -LiteralPath $lockCommon) { . $lockCommon }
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

function Get-LockSnapshot([string]$Path) {
    $snapshot = @{}
    $paths = @(Assert-DependencyLockInventory -RepositoryRoot $Path)
    foreach ($full in $paths) { $snapshot[$full] = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant() }
    return $snapshot
}

function Compare-LockSnapshot($Before, [string]$Path) {
    $after = Get-LockSnapshot $Path
    $missing = @($Before.Keys | Where-Object { -not $after.Contains($_) })
    $unexpected = @($after.Keys | Where-Object { -not $Before.Contains($_) })
    $changed = @($Before.Keys | Where-Object { $after.Contains($_) -and $after[$_] -ne $Before[$_] })
    [ordered]@{ expected = $Before.Count; actual = $after.Count; missing = $missing; unexpected = $unexpected; changed = $changed; preserved = ($missing.Count -eq 0 -and $unexpected.Count -eq 0 -and $changed.Count -eq 0) }
}

function Get-ExpectedDiagnostic([string]$Name) {
    switch ($Name) {
        'low' { 'NU1901' }; 'moderate' { 'NU1902' }; 'high' { 'NU1903' }; 'critical' { 'NU1904' }
        'retrieval-failure' { 'NU1900' }; 'incomplete' { 'NU1905' }
    }
}

function Parse-AuditTranscript([string[]]$Lines) {
    $ops = @(); $completions = @(); $active = $null; $diagnostics = @(); $failure = $null
    foreach ($line in $Lines) {
        if ($line -match '^Auditing (.+) \((win-x64|normal), direct and transitive\)$') { $active = [ordered]@{ target=$Matches[1]; graph=$Matches[2]; coverage=$null }; $ops += [pscustomobject]$active; continue }
        if ($line -match '^NuGet audited (\d+)/(\d+) projects including project references\.$' -and $active) { $active.coverage = "$($Matches[1])/$($Matches[2])"; continue }
        if ($line -match '^Dependency audit passed for all six projects \((win-x64|normal)\)\.$') { $completions += $Matches[1]; continue }
        if ($line -match '^NuGet audit restore failed for (.+) \((win-x64|normal), exit (\d+)\)\.$') { $failure = [ordered]@{ target=$Matches[1]; graph=$Matches[2]; exitCode=[int]$Matches[3] } }
        if ($active -and $line -match ('^' + [regex]::Escape($active.target) + ' (NU\d{4})')) { $diagnostics += [ordered]@{ target=$active.target; graph=$active.graph; code=$Matches[1] } }
    }
    $expectedTargets = @('CEI_Report_Gen.sln','src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj','src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj','tools/UpdateTemplateTags/UpdateTemplateTags.csproj')
    $expected = @(); foreach($g in @('win-x64','normal')) { foreach($t in $expectedTargets) { $expected += "$g|$t" } }
    $actual = @($ops | ForEach-Object { "$($_.graph)|$($_.target)" })
    [pscustomobject]@{ operations=$ops; completions=$completions; diagnostics=$diagnostics; failure=$failure; sequenceValid=([string]::Join('|',$actual) -eq [string]::Join('|',$expected) -and @($completions).Count -eq 2) }
}

function Get-NativeRequestEvidence([string[]]$Lines, [int]$Offset) {
    $phase = @($Lines | Select-Object -Skip $Offset | Where-Object { $_ -notmatch '^GET /shutdown$' })
    [pscustomobject]@{ requests=$phase; serviceIndex=($phase -contains 'GET /v3/index.json'); vulnerabilityIndex=($phase -contains 'GET /v3/vulnerabilities/index.json'); vulnerabilityPage=($phase -contains 'GET /v3/vulnerabilities/base.json'); count=$phase.Count }
}

function Invoke-FunctionSelfTest {
    $root = Join-Path ([IO.Path]::GetTempPath()) ('spingen-fixture-function-test-' + [Guid]::NewGuid().ToString('N')); New-Item -ItemType Directory -Force $root | Out-Null
    try {
        foreach($p in (Get-DependencyLockPaths $root)) { New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null; [IO.File]::WriteAllText($p,'{}') }
        $valid = $true; try { $before = Get-LockSnapshot $root } catch { $valid = $false }
        $missing = $false; Remove-Item (Get-DependencyLockPaths $root)[0]; try { [void](Get-LockSnapshot $root) } catch { $missing = $true }
        $transcript = @('NU1901 low and NU1902 moderate warn.','Auditing CEI_Report_Gen.sln (win-x64, direct and transitive)','CEI_Report_Gen.sln NU1901','Auditing src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj (win-x64, direct and transitive)','NuGet audited 4/4 projects including project references.','Auditing src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj (win-x64, direct and transitive)','NuGet audited 3/3 projects including project references.','Auditing tools/UpdateTemplateTags/UpdateTemplateTags.csproj (win-x64, direct and transitive)','NuGet audited 2/2 projects including project references.','Dependency audit passed for all six projects (win-x64).','Auditing CEI_Report_Gen.sln (normal, direct and transitive)','Auditing src/CEI.ReportGenerator.SmokeTests/CEI.ReportGenerator.SmokeTests.csproj (normal, direct and transitive)','NuGet audited 4/4 projects including project references.','Auditing src/CEI.ReportImporter.App/CEI.ReportImporter.App.csproj (normal, direct and transitive)','NuGet audited 3/3 projects including project references.','Auditing tools/UpdateTemplateTags/UpdateTemplateTags.csproj (normal, direct and transitive)','NuGet audited 2/2 projects including project references.','Dependency audit passed for all six projects (normal).')
        $parsed = Parse-AuditTranscript $transcript; $policyExcluded = -not (@($parsed.diagnostics).Count -eq 0)
        $http = Get-NativeRequestEvidence @('GET /v3/index.json','GET /v3/vulnerabilities/index.json','GET /v3/vulnerabilities/base.json','GET /shutdown') 0
        $results = @([pscustomobject]@{test='valid inventory';passed=$valid},[pscustomobject]@{test='missing lock rejected';passed=$missing},[pscustomobject]@{test='operation parser';passed=$parsed.sequenceValid},[pscustomobject]@{test='policy announcement excluded';passed=$policyExcluded},[pscustomobject]@{test='native HTTP evidence';passed=($http.serviceIndex -and $http.vulnerabilityIndex -and $http.vulnerabilityPage)})
        $results | ConvertTo-Json -Depth 6; if(@($results|Where-Object{-not $_.passed}).Count){exit 1}
    } finally { if(Test-Path $root){Remove-Item $root -Recurse -Force} }
}

function Evaluate-Case($Result) {
    if (-not $Result.PSObject.Properties['classification']) { $Result | Add-Member -NotePropertyName classification -NotePropertyValue $null }
    $expected = Get-ExpectedDiagnostic $Result.case
    $blocking = $Result.case -notin @('low','moderate')
    $hasDiagnostic = @($Result.diagnostics) -contains $expected
    $lockOk = [bool]$Result.lockPreservation.preserved
    $coverageOk = if ($blocking) { $true } else { [bool]$Result.coverage.complete }
    $failFastOk = if ($blocking) { [bool]$Result.failFast.observed } else { $true }
    $resultOutput = if ($Result.PSObject.Properties['output']) { [string]$Result.output } else { '' }
    $environmentBlocked = ($resultOutput -match 'MSB4184|Access to the path|PlatformNotSupportedException|did not become ready|timed out')
    if ($environmentBlocked) { $Result.classification = 'BLOCKED' }
    elseif ($hasDiagnostic -and $lockOk -and $coverageOk -and $failFastOk -and (($blocking -and $Result.integratedExitCode -ne 0) -or (-not $blocking -and $Result.integratedExitCode -eq 0))) { $Result.classification = 'PASS' }
    else { $Result.classification = 'FAIL' }
    return $Result
}

function Invoke-EvaluatorSelfTest {
    $tests = @(
        @{ name='high-success'; case='high'; code=0; diagnostics=@('NU1903'); lock=$true; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='low-failure'; case='low'; code=1; diagnostics=@('NU1901'); lock=$true; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='blocking-no-diagnostic'; case='critical'; code=1; diagnostics=@(); lock=$true; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='environment-block'; case='low'; code=1; diagnostics=@(); lock=$true; coverage=$true; failfast=$true; output='MSB4184'; expected='BLOCKED' },
        @{ name='missing-lock'; case='low'; code=0; diagnostics=@('NU1901'); lock=$false; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='changed-lock'; case='low'; code=0; diagnostics=@('NU1901'); lock=$false; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='unexpected-lock'; case='low'; code=0; diagnostics=@('NU1901'); lock=$false; coverage=$true; failfast=$true; expected='FAIL' },
        @{ name='incomplete-coverage'; case='low'; code=0; diagnostics=@('NU1901'); lock=$true; coverage=$false; failfast=$true; expected='FAIL' },
        @{ name='continued-after-block'; case='high'; code=1; diagnostics=@('NU1903'); lock=$true; coverage=$true; failfast=$false; expected='FAIL' },
        @{ name='timeout'; case='high'; code=$null; diagnostics=@(); lock=$true; coverage=$true; failfast=$true; output='timed out'; expected='BLOCKED' },
        @{ name='valid-low'; case='low'; code=0; diagnostics=@('NU1901'); lock=$true; coverage=$true; failfast=$true; expected='PASS' },
        @{ name='valid-high'; case='high'; code=1; diagnostics=@('NU1903'); lock=$true; coverage=$true; failfast=$true; expected='PASS' }
    )
    $results = foreach ($test in $tests) {
        $testOutput = if ($test.ContainsKey('output')) { $test.output } else { '' }
        $r = [pscustomobject]@{ case=$test.case; diagnostics=$test.diagnostics; integratedExitCode=$test.code; output=$testOutput; lockPreservation=[pscustomobject]@{ preserved=$test.lock }; coverage=[pscustomobject]@{ complete=$test.coverage }; failFast=[pscustomobject]@{ observed=$test.failfast } }
        $actual = (Evaluate-Case $r).classification
        [pscustomobject]@{ name=$test.name; expected=$test.expected; actual=$actual; passed=($actual -eq $test.expected) }
    }
    $results | ConvertTo-Json -Depth 5
    if (@($results | Where-Object { -not $_.passed }).Count -gt 0) { exit 1 }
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

    & git clone --quiet --no-local $RepositoryRoot $checkout
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $checkout '.git'))) { throw "git clone failed for case $Name (exit $LASTEXITCODE)." }
    $sourceCommit = (git -C $RepositoryRoot rev-parse HEAD).Trim()
    $clonedCommit = (git -C $checkout rev-parse HEAD).Trim()
    if ($sourceCommit -ne $clonedCommit) { throw "Clone revision mismatch for case $Name." }
    $lockBefore = Get-LockSnapshot $checkout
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
                $outFile = Join-Path $caseRoot 'integrated.out.txt'; $errFile = Join-Path $caseRoot 'integrated.err.txt'
                $proc = Start-Process -FilePath $PowerShellExecutable -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File','scripts/Test-DependencySecurity.ps1') -WorkingDirectory $checkout -RedirectStandardOutput $outFile -RedirectStandardError $errFile -WindowStyle Hidden -PassThru
                if (-not $proc.WaitForExit(900000)) { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue; $output = @('Integrated audit timed out after 900 seconds.'); $exitCode = $null }
                else { $output = @(Get-Content $outFile, $errFile -ErrorAction SilentlyContinue); $exitCode = $proc.ExitCode }
            }
            finally { Pop-Location }
        }
        finally {
            $env:NUGET_PACKAGES = $oldNugetPackages
            $env:NUGET_HTTP_CACHE_PATH = $oldHttpCache
        }

        $diagnosticLines = @($output | ForEach-Object { "$($_)" } | Where-Object { $_ -match '\bNU\d{4}\b' })
        $diagnostics = @($diagnosticLines | ForEach-Object { if ($_ -match '(NU\d{4})') { $Matches[1] } } | Select-Object -Unique)
        $lockAfter = Compare-LockSnapshot $lockBefore $checkout
        $coverage = [ordered]@{ complete = (($output -join "`n") -match '4/4' -and ($output -join "`n") -match '3/3' -and ($output -join "`n") -match '2/2'); smoke = (($output -join "`n") -match '4/4'); importer = (($output -join "`n") -match '3/3'); utility = (($output -join "`n") -match '2/2') }
        $failFast = [ordered]@{ observed = ($Name -in @('high','critical','retrieval-failure','incomplete') -and -not (($output -join "`n") -match 'Dependency audit passed for all six projects')); subsequentOperations = (($output -join "`n") -match 'normal') }
        $protocolEvidence.requests = if (Test-Path -LiteralPath $logPath) { @(Get-Content -LiteralPath $logPath) } else { @() }
        $result = [ordered]@{
            case = $Name
            affectedPackage = 'DocumentFormat.OpenXml.Framework'
            resolvedVersion = '3.5.1'
            versionRange = '[3.5.1, 3.5.2)'
            fixtureExitCode = $null
            nativeExitCode = $null
            integratedExitCode = $exitCode
            diagnostics = $diagnostics
            diagnosticLines = $diagnosticLines
            output = ($output -join "`n")
            coverage = $coverage
            failFast = $failFast
            lockPreservation = $lockAfter
            protocol = $protocolEvidence
            requestLog = 'requests.log'
            expected = if ($Name -in @('low', 'moderate')) { 'nonzero advisory warning; complete audit succeeds' } else { 'blocking audit failure' }
        }
        Evaluate-Case $result | ConvertTo-Json -Depth 10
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

if ($FunctionSelfTest) { Invoke-FunctionSelfTest; exit 0 }
if ($EvaluatorSelfTest) { Invoke-EvaluatorSelfTest; exit 0 }

$root = Join-Path ([IO.Path]::GetTempPath()) ('spingen-dependency-audit-fixture-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $root | Out-Null
try {
    $cases = if ($Case -eq 'all') { @('low', 'moderate', 'high', 'critical', 'retrieval-failure', 'incomplete') } else { @($Case) }
    $results = @()
    foreach ($name in $cases) {
        Write-Host "=== $name ==="
        $json = Invoke-AuditCase -Name $name -Root $root
        $results += ($json | ConvertFrom-Json)
    }
    $summary = [ordered]@{ fixtureExitCode = if (@($results | Where-Object classification -ne 'PASS').Count -eq 0) { 0 } else { 1 }; cases = $results }
    $summary | ConvertTo-Json -Depth 12
    if ($summary.fixtureExitCode -ne 0) { exit 1 }
}
finally {
    if (-not $KeepTemporary -and (Test-Path -LiteralPath $root)) { Remove-Item -LiteralPath $root -Recurse -Force }
}
