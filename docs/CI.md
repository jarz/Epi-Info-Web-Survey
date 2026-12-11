# Web Survey CI

The [synthetic web workflow](../.github/workflows/synthetic-web.yml) runs on
pushes, pull requests, and manual dispatch. The workflow and Web Survey build,
test, browser, and hosted-probe tooling live in this repository; it does not
check out or pin Epi-Info-Workspace.

## Runner requirements

The hosted job uses `windows-2022` with Visual Studio Build Tools and its web
and SQL database workloads, IIS Express, SQL Server LocalDB, Microsoft Edge,
Node.js 22.23.5, and npm 10.9.9. It checks out Web Survey plus pinned
Database-Web and Survey API revisions as schema and fixture inputs. Keep those
cross-repository revisions in sync with compatible product changes.

## Validation performed

`eng\Invoke-WebSurveyCiValidation.ps1` is guarded to run only in GitHub Actions
on a hosted Windows runner. It restores the private legacy framework reference
assemblies, rebuilds Survey API, Database-Web, and Web Survey in Release, runs
the 195-test Web Survey unit baseline, and executes offline Edge desktop and
mobile respondent-layout smokes, Survey Manager form/widget smoke, keyboard
focus and dialog-dismissal checks, and C3/D3 rendering smoke. It then runs
synthetic WCF/MVC validation for external and integrated service modes using
an isolated LocalDB database and temporary HTTPS certificate. Hosted browser
probes cover survey response entry and manager report/export behavior. The
hosted probe also exercises the response API against LocalDB: the
shipped-default `/mvc` site (`SurveyAPIIntegration=false`) must return 404
without writing, and `/integrated` (enabled) must reject missing, malformed and
unknown `SurveyId` headers and persist POST, PUT and soft-DELETE requests. It
also sends an authenticated safe request to each hosted ManagerService V1-V4
endpoint and checks that missing and incorrect shared keys are rejected.
Representative DataService coverage reads the seeded soft-deleted response
through `GetSurveyAnswer` and checks its legacy login notice. Manager reads
also verify `GetSurveyInfo` and `GetSurveyAnswer` on V1-V4, V1
`GetOrganizationInfo`, V2/V3 `GetSurveyControlList`, and V4 organization
validation and survey listing
against the seeded organization, question and survey.

The unit gate checks the exact parameterized test identities in
[WebSurveyTestBaseline.json](../eng/WebSurveyTestBaseline.json), not only the
195-test total. It includes an in-memory MVC HTTP route/authentication check
for the response API and confirms the API route is mapped only when
`SurveyAPIIntegration` is true. Contract tests also pin the expected operation
surface and legacy fault contract for ManagerService V1 through V4; these are
contract-shape checks, not live calls to every operation. The hosted probe
also executes the representative version-specific reads listed above.
Missing, replaced, duplicate, failed and skipped results fail
the gate, even when a TRX summary claims success. Aborted runs and nonzero
runner exits also fail. Its
[failure-mode tests](../eng/tests/Test-WebSurveyTestResults.ps1) run before the
CI build. Keep identity changes and the runner's expected count under review
alongside intentional test changes; CI never regenerates the baseline.

The fast suite includes desktop/mobile numeric bounds and zero, English/French
numeric cultures, required/optional/read-only validation transitions, multi-page
answer preservation, and Unicode/quoted/multiline JSON with distinct siblings.

The workflow also restores and tests the frontend assets. It uses read-only
repository permissions and uploads no generated configuration, credentials,
databases, hosted packages, or logs. The synthetic checks do not validate
production credentials, live identity providers, SMTP, deployment, or
production hosting.

The scheduled [offline browser matrix](../.github/workflows/offline-ui-browser-matrix.yml)
runs the desktop, mobile, manager and chart UI smokes in Chromium, Firefox and
WebKit on isolated Windows runners. These use synthetic local fixtures, local
assets and a loopback-only HTTP endpoint; browser routing is not a network
security boundary. They do not substitute for hosted service flows or
physical-device checks. For local matrix testing,
install the engine from
`eng\browser-tests` with `npx playwright install <engine>`. Set
`BROWSER_ENGINE` to `chromium`, `firefox` or `webkit`; it defaults to Edge.

The desktop and Survey Manager smokes wait until the masked input has focus
and its caret is at the first slot before typing. If that never happens, they
fail with the focus, selection, value and visibility state rather than a
mismatched value.

Both workflows restore frontend assets before running browsers. The generated
JavaScript and CSS are absent from a clean checkout; restoring only Playwright
is insufficient.

The [regression coverage ledger](REGRESSION.md) distinguishes current automated
checks from required release evidence. Passing the workflows is not a substitute
for completing its uncovered cases.

## Local checks

From a Windows PowerShell session with Visual Studio Build Tools, LocalDB,
SqlPackage, IIS Express, Edge, and Node.js available:

```powershell
npm ci --ignore-scripts
npm run assets:restore
npm run assets:test
.\eng\Initialize-Build.ps1
.\eng\Invoke-Build.ps1 -Repository @('SurveyApi','Database','WebSurvey') -Configuration Release -Rebuild
.\eng\Invoke-WebSurveyTestBaseline.ps1 -Root C:\ei -WebSurveyDirectory . -OutputDirectory .\artifacts\tests\WebSurvey
Push-Location .\eng\browser-tests
npm ci --ignore-scripts
Pop-Location
node .\eng\browser-tests\web-survey-mobile-smoke.js
node .\eng\browser-tests\web-survey-desktop-smoke.js
node .\eng\browser-tests\web-survey-manager-smoke.js
node .\eng\browser-tests\web-survey-c3-smoke.js
```

The full hosted validation wrapper intentionally refuses to run outside a
GitHub-hosted Windows runner. For a local synthetic hosted run, the separate
`eng\Invoke-WebHostedWcfProbe.ps1` reads an existing HTTPS binding and uses an
isolated LocalDB fixture; it does not create or repair machine-wide bindings.
The default desktop browser is Edge. `-DesktopBrowserEngines` can extend the
desktop survey-entry and manager/report/export journeys to Firefox and WebKit;
the Android-emulated journey remains Edge. For example, with Release artifacts,
browser dependencies, and a valid binding already available on port 44302:

```powershell
.\eng\Invoke-WebHostedWcfProbe.ps1 -Product WebSurvey -HttpsPort 44302 `
    -DesktopBrowserEngines @('edge','firefox','webkit')
```

The Workspace build guide documents the separate Survey API validation lane.

## Updating the unit identity baseline

Only after reviewing intentional additions, removals or parameter changes,
extract identities from the corresponding successful TRX:

```powershell
[xml]$run = Get-Content -LiteralPath $reviewedTrx -Raw -Encoding UTF8
$identities = @($run.TestRun.TestDefinitions.UnitTest |
    ForEach-Object { $_.TestMethod.className + '.' + $_.name } |
    Sort-Object -CaseSensitive)
ConvertTo-Json -InputObject $identities |
    Set-Content -LiteralPath .\eng\WebSurveyTestBaseline.json -Encoding UTF8
```

Review the resulting diff, update the expected total when necessary, run
`eng\tests\Test-WebSurveyTestResults.ps1`, and rerun the unit baseline.
