[CmdletBinding()]
param(
    [ValidateRange(1024, 65535)]
    [int]$HttpsPort = 44500
)

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop' -or
    $env:GITHUB_ACTIONS -ne 'true' -or
    $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $env:RUNNER_OS -ne 'Windows') {
    throw 'CI validation requires Windows PowerShell on a GitHub-hosted Windows runner.'
}

$eng = $PSScriptRoot
$webSurvey = Split-Path $eng -Parent
$root = Split-Path $webSurvey -Parent
$artifacts = Join-Path $webSurvey 'artifacts'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$testPlatform = & (Join-Path $eng 'Get-WebTestPlatform.ps1')
$vs = & $vswhere -latest -products '*' -property installationPath
if ($LASTEXITCODE -ne 0 -or -not $vs) { throw 'Visual Studio was not found.' }
$sqlPackage = Join-Path $vs 'Common7\IDE\Extensions\Microsoft\SQLDB\DAC\SqlPackage.exe'
$requiredInputs = @(
    $vswhere,
    $testPlatform.MSBuild,
    $testPlatform.VSTest,
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    $sqlPackage,
    'C:\Program Files\IIS Express\iisexpress.exe',
    'C:\Program Files\IIS Express\config\templates\PersonalWebServer\applicationhost.config',
    (Join-Path $webSurvey 'Epi Info Web Survey.sln'),
    (Join-Path $root 'Epi-Info-Survey-API\Epi.Web.SurveyAPI.sln'),
    (Join-Path $root 'Epi-Info-Database-Web\EpiInfo.Database.EIWeb\EpiInfo.Database.EIWeb.sln')
)
foreach ($path in $requiredInputs) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required CI input not found: $path" }
}

$localDb = Get-Command SqlLocalDB.exe -ErrorAction SilentlyContinue
if (-not $localDb) {
    $sqlRoot = Join-Path $env:ProgramFiles 'Microsoft SQL Server'
    $candidate = Get-ChildItem -LiteralPath $sqlRoot -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending |
        ForEach-Object { Join-Path $_.FullName 'Tools\Binn\SqlLocalDB.exe' } |
        Where-Object { Test-Path -LiteralPath $_ } |
        Select-Object -First 1
    if (-not $candidate) { throw 'SQL Server LocalDB was not found.' }
    $env:PATH = (Split-Path $candidate -Parent) + [IO.Path]::PathSeparator + $env:PATH
    $localDb = Get-Command SqlLocalDB.exe
}
$localDbVersions = @(& $localDb.Source versions)
if ($LASTEXITCODE -ne 0 -or -not (($localDbVersions -join '').Trim())) {
    throw 'SQL Server LocalDB could not report installed versions.'
}
& $sqlPackage /Version
if ($LASTEXITCODE -ne 0) { throw 'SqlPackage could not report its version.' }
& $testPlatform.MSBuild /version /nologo
if ($LASTEXITCODE -ne 0) { throw 'MSBuild could not report its version.' }

$node = Get-Command node.exe -ErrorAction SilentlyContinue
$npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
if (-not $node -or -not $npm) { throw 'Node.js and npm are required for browser validation.' }
$nodeVersion = & $node.Source --version
if ($LASTEXITCODE -ne 0 -or $nodeVersion -notmatch '^v(\d+)\.' -or [int]$Matches[1] -lt 20) {
    throw 'Node.js 20 or later is required for browser validation.'
}
$edgePaths = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
    (Join-Path $env:ProgramFiles 'Microsoft\Edge\Application\msedge.exe'),
    (Join-Path $env:LOCALAPPDATA 'Microsoft\Edge\Application\msedge.exe')
)
if (-not @($edgePaths | Where-Object { Test-Path -LiteralPath $_ }).Count) {
    throw 'Microsoft Edge is required for browser validation.'
}
Write-Output "Node.js $nodeVersion and Microsoft Edge are available."

& (Join-Path $eng 'Initialize-Build.ps1')
& (Join-Path $eng 'tests\Test-WebTestPlatformDiscovery.ps1')
& (Join-Path $eng 'tests\Test-WebTestPackageLayout.ps1')
& (Join-Path $eng 'tests\Test-WebSurveyTestResults.ps1')
& (Join-Path $eng 'tests\Test-GitHubHostedWebValidation.ps1')
& (Join-Path $eng 'Invoke-Build.ps1') -Repository @('SurveyApi', 'Database', 'WebSurvey') `
    -Configuration Release -Rebuild -Root $root -OutputDirectory (Join-Path $artifacts 'build')

$browserTests = Join-Path $eng 'browser-tests'
Push-Location $browserTests
try {
    try {
        $ErrorActionPreference = 'Continue'
        & $npm.Source ci --ignore-scripts
        $npmExitCode = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = 'Stop' }
    if ($npmExitCode -ne 0) { throw "Browser dependency installation failed ($npmExitCode)." }
}
finally { Pop-Location }

& (Join-Path $eng 'Invoke-WebSurveyTestBaseline.ps1') -Root $root `
    -WebSurveyDirectory $webSurvey -OutputDirectory (Join-Path $artifacts 'tests\WebSurvey')
foreach ($smoke in @(
    'web-survey-desktop-smoke.js',
    'web-survey-mobile-smoke.js',
    'web-survey-manager-smoke.js',
    'web-survey-c3-smoke.js'
)) {
    & $node.Source (Join-Path $browserTests $smoke)
    if ($LASTEXITCODE -ne 0) { throw "Web Survey offline browser smoke failed: $smoke ($LASTEXITCODE)." }
}

& (Join-Path $eng 'tests\Test-GitHubHostedWebCleanup.ps1') -HttpsPort $HttpsPort
& (Join-Path $eng 'Invoke-GitHubHostedWebValidation.ps1') -HttpsPort $HttpsPort -Validation {
    param($port)
    & (Join-Path $eng 'Invoke-WebHostedWcfProbe.ps1') -Product WebSurvey -HttpsPort $port
    & (Join-Path $eng 'tests\Test-WebHostedDatabaseCleanup.ps1') -Product WebSurvey -HttpsPort $port
}
Write-Output 'CI validation passed for WebSurvey.'
