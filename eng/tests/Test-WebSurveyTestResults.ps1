[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$helper = Join-Path (Split-Path $PSScriptRoot -Parent) 'Test-WebSurveyTestResults.ps1'
$root = Join-Path ([IO.Path]::GetTempPath()) ("epi-web-test-results-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
$baseline = Join-Path $root 'baseline.json'
$trx = Join-Path $root 'results.trx'

function New-TestDocument {
    [xml]@'
<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <TestDefinitions>
    <UnitTest id="a" name="Save"><TestMethod className="Synthetic.Tests" name="Save" /></UnitTest>
    <UnitTest id="b" name="Reload(&quot;donn&#233;es &#10003;&quot;)"><TestMethod className="Synthetic.Tests" name="Reload" /></UnitTest>
  </TestDefinitions>
  <Results>
    <UnitTestResult testId="a" testName="Save" outcome="Passed" />
    <UnitTestResult testId="b" testName="Reload(&quot;donn&#233;es &#10003;&quot;)" outcome="Passed" />
  </Results>
  <ResultSummary outcome="Completed"><Counters total="2" executed="2" passed="2" failed="0" /></ResultSummary>
</TestRun>
'@
}

function Assert-Rejected {
    param([xml]$Document, [string]$Reason, [string]$Message, [int]$ExitCode = 0)
    $Document.Save($trx)
    $failure = $null
    try { & $helper -Trx $trx -ExpectedTests $baseline -ExitCode $ExitCode | Out-Null }
    catch { $failure = $_ }
    if (-not $failure -or $failure.ToString() -notmatch $Message) {
        throw "The result gate did not reject $Reason with the expected diagnostic: $failure"
    }
    Write-Output "PASS: rejects $Reason"
}

try {
    $reload = 'Reload("donn' + [char]0xE9 + 'es ' + [char]0x2713 + '")'
    $identities = @('Synthetic.Tests.Save', "Synthetic.Tests.$reload")
    [IO.File]::WriteAllText($baseline, (ConvertTo-Json -InputObject $identities), [Text.UTF8Encoding]::new($false))
    $document = New-TestDocument
    $document.Save($trx)
    $result = & $helper -Trx $trx -ExpectedTests $baseline -ExitCode 0
    if ($result.Total -ne 2 -or $result.Passed -ne 2 -or $result.Failed -ne 0) {
        throw 'The valid result did not preserve its counters.'
    }
    Write-Output 'PASS: accepts complete passing results'

    $document = New-TestDocument
    [void]$document.TestRun.Results.RemoveChild($document.TestRun.Results.LastChild)
    Assert-Rejected $document 'a missing result' 'discovery/execution'

    $document = New-TestDocument
    $document.TestRun.TestDefinitions.UnitTest[1].SetAttribute('name', 'Replacement')
    $document.TestRun.Results.UnitTestResult[1].SetAttribute('testName', 'Replacement')
    Assert-Rejected $document 'a replacement test with the same total' 'Unexpected or duplicate test identity'

    foreach ($outcome in @('Failed', 'NotExecuted')) {
        $document = New-TestDocument
        $document.TestRun.Results.UnitTestResult[1].SetAttribute('outcome', $outcome)
        Assert-Rejected $document "$outcome despite passing counters" 'required test did not pass'
    }

    $document = New-TestDocument
    $document.TestRun.Results.UnitTestResult[1].SetAttribute('testId', 'a')
    Assert-Rejected $document 'a duplicate result' 'unknown or duplicate test ID'

    $document = New-TestDocument
    $document.TestRun.ResultSummary.SetAttribute('outcome', 'Aborted')
    Assert-Rejected $document 'an aborted run with passing results' 'successful completed run'

    $document = New-TestDocument
    $document.TestRun.ResultSummary.Counters.SetAttribute('passed', '3')
    Assert-Rejected $document 'fabricated summary counters' 'counters do not match'

    $document = New-TestDocument
    [void]$document.TestRun.ResultSummary.RemoveChild($document.TestRun.ResultSummary.Counters)
    Assert-Rejected $document 'missing summary counters' 'no test counters'

    Assert-Rejected (New-TestDocument) 'a failed runner with a passing TRX' 'exit code 23' 23
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}
