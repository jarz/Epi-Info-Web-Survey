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
the 163-test Web Survey unit baseline, and executes the offline Edge mobile
and C3/D3 smokes. It then runs synthetic WCF/MVC validation for external and
integrated service modes using an isolated LocalDB database and temporary
HTTPS certificate. Hosted browser probes cover survey response entry and
manager report/export behavior.

The workflow also restores and tests the frontend assets. It uses read-only
repository permissions and uploads no generated configuration, credentials,
databases, hosted packages, or logs. The synthetic checks do not validate
production credentials, live identity providers, SMTP, deployment, or
production hosting.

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
node .\eng\browser-tests\web-survey-c3-smoke.js
```

The full hosted validation wrapper intentionally refuses to run outside a
GitHub-hosted Windows runner. The Workspace build guide documents the separate
Survey API validation lane.
