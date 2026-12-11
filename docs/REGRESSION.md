# Regression coverage and release evidence

This ledger covers the shipped controller and service surfaces identified in
[RouteConfig](../Epi.Web/App_Start/RouteConfig.cs) and the
[WCF host](../Epi.Web.WCF.PublishServer). It records automated subsets and their
remaining acceptance cases, not a claim of exhaustive coverage. Keep it current
when adding a route, field, check-code feature, integration or service version.
Use [CI.md](CI.md) for executable commands.

## Coverage ledger

Owner roles are responsibilities to assign before release, not approvals.
Every row requires evidence against the release candidate; missing evidence is
blocked, never passed.

| ID / owner role | Surface and automated entry points | Required cases not established by those checks |
| --- | --- | --- |
| ENTRY / respondent QA | Home, Survey and Final: [controller tests](../Epi.Web.Test/Controllers), [desktop hosted](../eng/browser-tests/web-survey-desktop-hosted.js) in Edge, Firefox and WebKit, [mobile hosted](../eng/browser-tests/web-survey-answer-entry.js) in Edge | Publish a fresh survey, complete all pages, validate required/hidden/disabled fields, save and resume in a new browser session, submit twice, verify exactly one final record. Include closed/missing surveys and interruptions. |
| RESUME / respondent QA | Login, Response and saved links: the mobile hosted probe saves and reloads a draft. | Correct/incorrect passcodes, expired sessions, deep links, sign-out, fresh-context resume and no access to another response. Do not log passcodes or resume URLs. |
| FIELDS / forms maintainer | [DynamicForms fields](../Epi.DynamicForms.Core/Fields), [form tests](../Epi.Web.Test/Utility/FormProviderTests.cs): desktop/mobile numeric bounds and zero in en-US/fr-FR, required/optional/read-only/error transitions; desktop/mobile smokes | Apply these cases to every remaining supported field family; include defaults, mirror fields, date cultures, source selections and actual persisted values. |
| CHECKCODE / forms maintainer | [check-code engine](../Epi.Web.CheckCodeEngine), hosted dialog and relate-click probes | Enumerate supported statements and before/after/click events; verify ordering, calculations, branching, cancellation, validation and page transitions against independent expected answers. |
| HIERARCHY / data maintainer | FormResponse and Survey related navigation: mobile hosted probe creates/reopens two children; [hosted probe](../eng/Invoke-WebHostedWcfProbe.ps1) checks stored relationships. [JSON tests](../Epi.Web.Test/Json/SurveyResponseJsonTests.cs) distinguish siblings; [XML merge tests](../Epi.Web.Test/Utility/SurveyHelperTests.cs) preserve other pages. | Edit/cancel/delete one branch without changing its sibling; multiple levels, concurrent edits, lock/unlock/recovery, interrupted saves, no orphans or duplicates. |
| PUBLISH / publisher QA | Account and SurveyManager: [legacy publisher tests](../Epi.Web.SurveyManager.Test/Publisher_Tests/Publishing_Survey_Test.cs) are not part of the unit gate. | Run these only with isolated, explicit SQL fixtures. Verify organization validation/reset, normal/admin publishing, republishing with existing answers, uploads, invalid templates and organization isolation. Exercise the shipped Windows client as well as the web manager. |
| SOURCES / data maintainer | [source mapping tests](../Epi.Web.Test/Mapping/When_Mapping_Source_Tables.cs), [autocomplete tests](../Epi.Web.Test/Controllers/SurveyController_Tests/When_Getting_Autocomplete_Values.cs), offline/hosted autocomplete | Upload/edit/download value sets, invalid and duplicate inputs, related columns, update permissions, stored source-table values and reloads. |
| API / service maintainer | [response Web API controller](../Epi.Web/Controllers/SurveyResponseController.cs): controller tests verify POST/PUT status and Location, repository context, DELETE success/rejection, and malformed/null/missing-identity JSON handling. An in-memory `HttpServer` test exercises the MVC route and `APIKeyHandler` for valid, absent, malformed and unknown survey IDs; route tests map `DefaultApi` only when `SurveyAPIIntegration` is true. The [hosted probe](../eng/Invoke-WebHostedWcfProbe.ps1) checks IIS Express and LocalDB: the disabled `/mvc` site returns 404 for POST/PUT/DELETE without writing; `/integrated` rejects missing/malformed/unknown survey IDs (400/401/401), persists POST (201, StatusId 3, MA source), refuses a repeat POST (403) without overwriting, updates or creates through PUT (200/201), soft-deletes (StatusId 0, XML kept), rejects unknown DELETE (403) and, as legacy behaviour, revives a soft-deleted response through PUT. | Production deployment, key handling and remote error-detail policy; unknown or invalid question names, validation-error responses, `fkey` child responses, `_updatestamp` timestamps and concurrent writes. |
| WCF / service maintainer | [service-authentication and contract-surface tests](../Epi.Web.Test/Security/DataServiceAuthenticationTests.cs) pin the ManagerService V1-V4 operation names and legacy fault contract. The [HTTPS client probe](../eng/probes/WebWcfClientProbe.cs) exercises DataService `HasResponse` and reads the seeded soft-deleted response through DataService `GetSurveyAnswer`, asserting its legacy login notice; calls `GetOrganizationNames` on each manager version and rejects missing/incorrect keys; reads the seeded survey and soft-deleted response through `GetSurveyInfo` and `GetSurveyAnswer` on V1-V4; reads the seeded organization through V1 `GetOrganizationInfo`, seeded question controls through V2/V3 `GetSurveyControlList`, and checks V4 organization validation and `GetAllSurveysByOrgKey` against the synthetic database. | Live operation/message compatibility for remaining DataService and ManagerService methods, representative request/response and fault payloads, unavailable services and transaction boundaries. Contract-shape tests and representative reads do not establish that every operation executes correctly. |
| REPORT / analyst QA | Report and manager report list: [hosted report/export probe](../eng/browser-tests/web-survey-manager-report-export.js) in Edge, Firefox and WebKit, offline C3/D3 rendering | Approved synthetic copies of each stored gadget family/version; exact titles/series/values, empty datasets, WordCloud and dialogs. One synthetic report is not the historical report corpus. |
| EXPORT / analyst QA | Manager CSV and XLSX template downloads: hosted report/export probe parses headers and rows, checks exact synthetic values and row widths; serializer coverage includes commas, quotes, CRLF and missing/extra fields | Extend end-to-end export fixtures to empty/single/multipage, draft/final, parent/child, Unicode and multiline answers; compare every ID/value and total independently. The current synthetic export is not the full export contract. |
| PRINT / respondent QA | [Print controller](../Epi.Web/Controllers/PrintController.cs), Survey print actions | Print previews and paper/PDF content, hierarchy, long answers, page breaks, hidden fields and cross-browser layout. |
| DISPLAY / browser QA | [display-mode tests](../Epi.Web.Test/App_Start/When_Selecting_A_Display_Mode.cs), ViewSwitcher tests, hosted display-mode probe; four offline smokes on Edge/Chromium/Firefox/WebKit | Actual Razor pages across portrait/landscape/tablet, cookie overrides and fresh sessions; real iOS Safari/iPad and Android Chrome. Offline fixtures and Android user-agent emulation are not real-device evidence. |
| CONFIG / operator | EIWST, integrated/remote selection, [key tests](../Epi.Web.Test/Security), [rotation tool](../Epi.Web.KeyRotation/README.md) | Deployment-specific encrypted configuration, URL/branding options, token consumers, multi-site key rotation dry-run/apply/restore with organization data and a fresh client read. |
| NOTIFY / integration owner | Post notification/sign-out; hosted mobile probe checks email validation without delivering mail. | Captured SMTP recipients/content, resume link behavior, rejected delivery, timeout and no false success; identity/records-link integration in a nonproduction tenant. |
| ACCESSIBILITY / accessibility QA | Hosted axe-core scans cover desktop respondent pages, datepicker, tooltip and Check Code dialog plus manager/report pages in Edge, Firefox and WebKit; Android-emulated mobile landing/form, Exit dialog and Check Code input variants in Edge. Serious/critical findings fail the gate. Offline smokes cover desktop keyboard focus and desktop/manager Escape. | Actual pages: error association/announcements, focus restoration, full keyboard completion, zoom/reflow, touch targets and desktop/mobile screen readers. Automated scans do not replace manual review. |
| VISUAL / browser QA | Current chart/widget render assertions | Approved reference images for landing, populated form, errors, hierarchy, manager, reports and print on pinned OS/browser/font/viewport. Review diffs; never automatically accept candidate images. |
| OPERATIONS / operator | [hosted cleanup tests](../eng/tests), clean restore/build, temporary LocalDB and HTTPS harness | Full IIS/SQL fresh install, upgrade, app-pool recycle, virtual paths, certificate/permission configuration, backup/restore and rollback; no shared or production resources. |
| PERFORMANCE / performance owner | No production-like performance gate | Fixed synthetic data/concurrency profiles; comparable reference/candidate runs, approved latency/error budgets, long-form save, listing, reporting and paged export; exact record counts before/after. |

## Required evidence

Record a row per case and matrix combination with:

- Ledger ID, case ID, assigned reviewer and automation command or manual steps.
- Accepted reference commit, candidate commit and any uncommitted-diff identifier;
  pinned Database-Web/Survey API revisions and schema/configuration profile.
- Fixture version, browser/OS/device, service mode, locale/viewport and role.
- Precondition, action, expected UI/contract/data outcome, actual outcome and
  pass/fail/blocked result. Check durable data using a new session or independent
  test-database read, not merely the original page's state.
- Redacted evidence location and any approved nonblocking deviation. A rerun
  does not erase an earlier failure or establish that a flaky case is reliable.

Freeze the accepted reference, historical-format fixture corpus, visual
tolerances and performance budgets before evaluating the candidate. They cannot
be inferred from a green current-branch run. Use independently authored expected
values rather than generating expected exports with the exporter under test.

Keep all records synthetic. Never upload generated configuration, databases,
raw traces, tokens, passcodes or unreviewed screenshots/logs. Existing workflows
remain read-only and do not upload such artifacts.

## Release gate

1. Run the PR checks on the candidate and the broader browser checks. Require
   all expected test identities/results, not only a process exit code or count.
2. Complete each uncovered required case in the ledger on isolated infrastructure.
   Record missing devices, fixtures, providers and environments as blocked.
3. Confirm no unexplained browser errors, new migration warnings, data mismatch,
   cross-organization disclosure, missing/duplicate response or critical
   accessibility barrier. Verify failure, interruption and cleanup paths too.
4. Review the reference comparisons and rehearsal/rollback evidence. The QA
   and release owners sign off only when every required row has passing evidence.

The hosted provisioner deliberately rejects execution outside a disposable
GitHub-hosted Windows runner. Do not spoof runner variables or weaken the guard
to obtain local results on a shared machine.
