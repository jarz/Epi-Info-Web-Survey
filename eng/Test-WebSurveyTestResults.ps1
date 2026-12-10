[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Trx,
    [Parameter(Mandatory)]
    [int]$ExitCode,
    [string]$ExpectedTests
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($ExpectedTests)) {
    $ExpectedTests = Join-Path $PSScriptRoot 'WebSurveyTestBaseline.json'
}
if ($ExitCode -ne 0) { throw "VSTest failed with exit code $ExitCode." }
$expected = Get-Content -LiteralPath $ExpectedTests -Raw -Encoding UTF8 | ConvertFrom-Json
$expectedNames = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($name in $expected) {
    if ($name -isnot [string] -or [string]::IsNullOrWhiteSpace($name) -or -not $expectedNames.Add($name)) {
        throw 'The approved test baseline contains an empty, invalid or duplicate identity.'
    }
}
if ($expectedNames.Count -eq 0) { throw 'The approved test baseline is empty.' }

[xml]$document = Get-Content -LiteralPath $Trx -Raw -Encoding UTF8
$definitions = @($document.SelectNodes("/*[local-name()='TestRun']/*[local-name()='TestDefinitions']/*[local-name()='UnitTest']"))
$results = @($document.SelectNodes("/*[local-name()='TestRun']/*[local-name()='Results']/*[local-name()='UnitTestResult']"))
if ($definitions.Count -ne $expectedNames.Count -or $results.Count -ne $expectedNames.Count) {
    throw "Test discovery/execution differs from the approved baseline: expected $($expectedNames.Count), defined $($definitions.Count), results $($results.Count)."
}

$byId = [Collections.Generic.Dictionary[string, System.Xml.XmlElement]]::new([StringComparer]::Ordinal)
$discoveredNames = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($definition in $definitions) {
    $method = $definition.SelectSingleNode("*[local-name()='TestMethod']")
    $id = $definition.GetAttribute('id')
    if (-not $method -or [string]::IsNullOrWhiteSpace($id) -or $byId.ContainsKey($id)) {
        throw 'A test definition is missing its method/ID or repeats another ID.'
    }
    $identity = $method.GetAttribute('className') + '.' + $definition.GetAttribute('name')
    if (-not $expectedNames.Contains($identity) -or -not $discoveredNames.Add($identity)) {
        throw "Unexpected or duplicate test identity: $identity"
    }
    $byId.Add($id, $definition)
}

$executedIds = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($result in $results) {
    $id = $result.GetAttribute('testId')
    if (-not $byId.ContainsKey($id) -or -not $executedIds.Add($id)) {
        throw 'A test result has an unknown or duplicate test ID.'
    }
    if ($result.GetAttribute('testName') -cne $byId[$id].GetAttribute('name')) {
        throw 'A test result does not match its definition.'
    }
    if ($result.GetAttribute('outcome') -cne 'Passed') {
        throw "A required test did not pass: $($result.GetAttribute('testName'))"
    }
}

$summary = $document.SelectSingleNode("/*[local-name()='TestRun']/*[local-name()='ResultSummary']")
if (-not $summary -or @('Completed', 'Passed') -cnotcontains $summary.GetAttribute('outcome')) {
    throw 'VSTest TRX does not report a successful completed run.'
}
$counters = $summary.SelectSingleNode("*[local-name()='Counters']")
if (-not $counters) { throw 'VSTest TRX has no test counters.' }
$counts = @{}
foreach ($name in @('total', 'executed', 'passed', 'failed')) {
    $value = 0
    if (-not [int]::TryParse($counters.GetAttribute($name), [ref]$value) -or $value -lt 0) {
        throw "VSTest TRX has an invalid $name counter."
    }
    $counts[$name] = $value
}
if ($counts.total -ne $expectedNames.Count -or $counts.executed -ne $counts.total -or
    $counts.passed -ne $counts.total -or $counts.failed -ne 0) {
    throw 'VSTest counters do not match the required passing results.'
}
[pscustomobject]@{
    Total = $counts.total
    Executed = $counts.executed
    Passed = $counts.passed
    Failed = $counts.failed
}
