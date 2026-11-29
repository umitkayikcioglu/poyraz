#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('All', 'Primitives', 'EntityFramework')]
    [string] $Scope = 'All',
    [string] $ResultsDirectory = 'artifacts/test-results',
    [switch] $NoRestore,
    [switch] $ReportsOnly,
    [switch] $CheckGateFailures,
    [switch] $CheckDockerFailure
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path $PSScriptRoot -Parent
$projects = @{
    Primitives = @('Poyraz.Helpers.Primitives.Unit.Tests')
    EntityFramework = @('Poyraz.EntityFramework.Unit.Tests', 'Poyraz.EntityFramework.Integration.Tests')
}
$selected = if ($Scope -eq 'All') { $projects.Primitives + $projects.EntityFramework } else { $projects[$Scope] }
$assemblies = if ($Scope -eq 'All') { @('Poyraz.Helpers.Primitives', 'Poyraz.EntityFramework') }
elseif ($Scope -eq 'Primitives') { @('Poyraz.Helpers.Primitives') } else { @('Poyraz.EntityFramework') }

function Read-TestReports([string] $Directory, [string[]] $ExpectedProjects, [string[]] $ExpectedAssemblies) {
    $counts = [ordered]@{}
    $coverageFiles = [Collections.Generic.List[IO.FileInfo]]::new()
    foreach ($project in $ExpectedProjects) {
        $projectDirectory = Join-Path $Directory $project
        $path = Join-Path $projectDirectory "$project.trx"
        if (!(Test-Path -LiteralPath $path)) { throw "Missing TRX: $project" }
        [xml] $trx = Get-Content -LiteralPath $path -Raw
        $counter = $trx.SelectSingleNode('//*[local-name()="Counters"]')
        if (!$counter -or [int]$counter.total -le 0 -or [int]$counter.executed -ne [int]$counter.total -or
            [int]$counter.passed -ne [int]$counter.total -or $trx.TestRun.ResultSummary.outcome -ne 'Completed') {
            throw "Failed, skipped or zero tests: $project"
        }
        $counts[$project] = [int]$counter.passed
        $attachments = @($trx.SelectNodes('//*[local-name()="Collector"]//*[local-name()="A"]') | Where-Object { $_.href -like '*.cobertura.xml' })
        if ($attachments.Count -eq 0) { throw "Missing coverage attachment: $project" }
        $deployment = $trx.SelectSingleNode('//*[local-name()="Deployment"]')
        $attachmentRoot = $projectDirectory
        if ($deployment) { $attachmentRoot = Join-Path $projectDirectory $deployment.runDeploymentRoot 'In' }
        foreach ($attachment in $attachments) {
            # Resolve the attachment belonging to this TRX, not other copies with the same filename.
            $attachmentPath = Join-Path $attachmentRoot ([Uri]::UnescapeDataString($attachment.href) -replace '\\', '/')
            if (!(Test-Path -LiteralPath $attachmentPath -PathType Leaf)) { throw "Missing coverage file: $attachmentPath" }
            $coverageFiles.Add((Get-Item -LiteralPath $attachmentPath))
        }
    }
    $lines = @{}
    foreach ($assembly in $ExpectedAssemblies) { $lines[$assembly] = @{} }
    foreach ($file in $coverageFiles) {
        [xml] $coverage = Get-Content -LiteralPath $file.FullName -Raw
        foreach ($package in $coverage.SelectNodes('/coverage/packages/package')) {
            $assembly = $package.name -replace '\.dll$', ''
            if (!$lines.ContainsKey($assembly)) { continue }
            foreach ($class in $package.SelectNodes('classes/class')) {
                foreach ($line in $class.SelectNodes('lines/line')) {
                    # A source line can appear in multiple classes/reports. Union hits, do not average percentages.
                    $key = ($class.filename -replace '\\', '/') + ':' + $line.number
                    $lines[$assembly][$key] = $lines[$assembly][$key] -or ([int]$line.hits -gt 0)
                }
            }
        }
    }
    $coverageResults = @{}
    foreach ($assembly in $ExpectedAssemblies) {
        $total = $lines[$assembly].Count
        if ($total -eq 0) { throw "Missing production coverage: $assembly" }
        $covered = @($lines[$assembly].Values | Where-Object { $_ }).Count
        $percentage = 100.0 * $covered / $total
        if ($percentage -lt 80.0) { throw "Line coverage below 80%: $assembly ($covered/$total; $percentage%)" }
        $coverageResults[$assembly] = @{ covered = $covered; total = $total; percent = [Math]::Round($percentage, 2) }
    }
    return @{ tests = $counts; coverage = $coverageResults }
}

function Test-ReportGate([string] $Directory) {
    $fixtures = Join-Path $Directory ('gate-fixtures-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
    $projectDirectory = Join-Path $fixtures 'Fixture'
    New-Item -ItemType Directory -Path $projectDirectory -Force | Out-Null
    $trxPath = Join-Path $projectDirectory 'Fixture.trx'
    $coveragePath = Join-Path $projectDirectory 'fixture.cobertura.xml'
    $goodTrx = '<TestRun><ResultSummary outcome="Completed"><Counters total="1" executed="1" passed="1" failed="0" /><CollectorDataEntries><Collector><UriAttachments><UriAttachment><A href="fixture.cobertura.xml" /></UriAttachment></UriAttachments></Collector></CollectorDataEntries></ResultSummary></TestRun>'
    $goodTrx | Set-Content -LiteralPath $trxPath
    $lineXml = (1..1000 | ForEach-Object { '<line number="{0}" hits="{1}" />' -f $_, [int]($_ -le 800) }) -join ''
    '<coverage><packages><package name="Fixture.dll"><classes><class filename="Fixture.cs"><lines>' + $lineXml + '</lines></class></classes></package></packages></coverage>' | Set-Content -LiteralPath $coveragePath
    Read-TestReports $fixtures @('Fixture') @('Fixture') | Out-Null
    $cases = @('missing-trx', 'zero-tests', 'failed-tests', 'skipped-tests', 'missing-attachment', 'missing-coverage', 'coverage-79.9')
    $goodCoverage = Get-Content -LiteralPath $coveragePath -Raw
    foreach ($case in $cases) {
        $goodTrx | Set-Content -LiteralPath $trxPath
        $goodCoverage | Set-Content -LiteralPath $coveragePath
        switch ($case) {
            'missing-trx' { Remove-Item -LiteralPath $trxPath }
            'zero-tests' { $goodTrx.Replace('="1"', '="0"') | Set-Content -LiteralPath $trxPath }
            'failed-tests' { $goodTrx.Replace('passed="1"', 'passed="0"').Replace('failed="0"', 'failed="1"') | Set-Content -LiteralPath $trxPath }
            'skipped-tests' { $goodTrx.Replace('executed="1"', 'executed="0"') | Set-Content -LiteralPath $trxPath }
            'missing-attachment' { $goodTrx.Replace('<A href="fixture.cobertura.xml" />', '') | Set-Content -LiteralPath $trxPath }
            'missing-coverage' { Remove-Item -LiteralPath $coveragePath }
            'coverage-79.9' { $goodCoverage.Replace('number="800" hits="1"', 'number="800" hits="0"') | Set-Content -LiteralPath $coveragePath }
        }
        $rejected = $false
        try { Read-TestReports $fixtures @('Fixture') @('Fixture') | Out-Null } catch { $rejected = $true }
        if (!$rejected) { throw "Report gate accepted invalid fixture: $case" }
    }
    # One project's valid coverage must not conceal another project's missing attachment file.
    $secondProject = Join-Path $fixtures 'SecondFixture'
    New-Item -ItemType Directory -Path $secondProject -Force | Out-Null
    $goodTrx | Set-Content -LiteralPath $trxPath
    if (Test-Path -LiteralPath $coveragePath) { Remove-Item -LiteralPath $coveragePath }
    $goodTrx | Set-Content -LiteralPath (Join-Path $secondProject 'SecondFixture.trx')
    $goodCoverage | Set-Content -LiteralPath (Join-Path $secondProject 'fixture.cobertura.xml')
    $rejected = $false
    try { Read-TestReports $fixtures @('Fixture', 'SecondFixture') @('Fixture') | Out-Null } catch { $rejected = $true }
    if (!$rejected) { throw 'Another project concealed missing coverage.' }
    $goodCoverage.Replace('number="800" hits="1"', 'number="800" hits="0"') | Set-Content -LiteralPath $coveragePath
    $duplicateDirectory = Join-Path $projectDirectory 'duplicate'
    New-Item -ItemType Directory -Path $duplicateDirectory -Force | Out-Null
    $goodCoverage | Set-Content -LiteralPath (Join-Path $duplicateDirectory 'fixture.cobertura.xml')
    $rejected = $false
    try { Read-TestReports $fixtures @('Fixture') @('Fixture') | Out-Null } catch { $rejected = $true }
    if (!$rejected) { throw 'Unrelated coverage concealed the current low-coverage result.' }
    return $cases + @('one-project-coverage-missing', 'unrelated-coverage-cannot-mask-low-result')
}

Push-Location $repo
try {
    $results = [IO.Path]::GetFullPath($ResultsDirectory, $repo)
    if (!$ReportsOnly) {
        # A fresh directory prevents a failed run from inheriting old successful reports.
        $results = Join-Path $results ([DateTime]::UtcNow.ToString('yyyyMMddHHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
        New-Item -ItemType Directory -Path $results -Force | Out-Null
        foreach ($project in $selected) {
            $path = "tests/$project/$project.csproj"
            if (!(Test-Path -LiteralPath $path)) { throw "Missing test project: $path" }
            [string[]] $restoreOptions = @()
            if ($NoRestore) { $restoreOptions += '--no-restore' }
            & dotnet test $path -c Debug @restoreOptions --settings tests/coverage.runsettings --collect 'Code Coverage;Format=Cobertura' --logger "trx;LogFileName=$project.trx" --results-directory (Join-Path $results $project)
            if ($LASTEXITCODE -ne 0) { throw "Test execution failed: $project (exit $LASTEXITCODE). Results: $results" }
        }
    }
    $summary = Read-TestReports $results $selected $assemblies
    if ($CheckGateFailures) { $summary.gateFailuresRejected = @(Test-ReportGate $results) }
    if ($CheckDockerFailure) {
        if ($Scope -eq 'Primitives') { throw 'Docker failure check requires the EntityFramework scope.' }
        $previousEndpoint = $env:POYRAZ_TEST_DOCKER_ENDPOINT
        try {
            $env:POYRAZ_TEST_DOCKER_ENDPOINT = 'tcp://127.0.0.1:1'
            $negativeDirectory = Join-Path $results 'unavailable-docker'
            New-Item -ItemType Directory -Path $negativeDirectory -Force | Out-Null
            & dotnet test tests/Poyraz.EntityFramework.Integration.Tests/Poyraz.EntityFramework.Integration.Tests.csproj -c Debug --no-build --no-restore --filter 'FullyQualifiedName~FindByIdAsync_SingleKeyEntity' --logger 'trx;LogFileName=unavailable-docker.trx' --results-directory $negativeDirectory *> (Join-Path $negativeDirectory 'output.log')
            if ($LASTEXITCODE -eq 0) { throw 'Unavailable Docker unexpectedly passed.' }
            [xml] $negativeTrx = Get-Content (Join-Path $negativeDirectory 'unavailable-docker.trx') -Raw
            $negativeCounter = $negativeTrx.SelectSingleNode('//*[local-name()="Counters"]')
            if ([int]$negativeCounter.failed -lt 1 -or [int]$negativeCounter.passed -ne 0) { throw 'Missing expected infrastructure failure.' }
            if ($negativeTrx.OuterXml -notmatch 'Docker|docker') { throw 'Negative test failed for a reason unrelated to Docker.' }
            $summary.dockerFailureRejected = $true
        }
        finally { $env:POYRAZ_TEST_DOCKER_ENDPOINT = $previousEndpoint }
    }
    $summary | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $results 'summary.json')
    $summary | ConvertTo-Json -Depth 6 | Write-Output
    Write-Output "Results: $results"
}
finally { Pop-Location }
