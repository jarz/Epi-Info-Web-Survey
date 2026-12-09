<H2>Epi Info™ Web Survey</H2>

A free and open source tool developed by CDC for the public health community for one-click publishing of Epi Info™ surveys on the web to collect data from a broad audience. Epidemiologists can distribute links to the surveys via emails, blogs, social media and QR codes, and survey participants can anonymously provide secure responses. The anonymous collected data is stored in a centralized database for instantaneous access and analysis.

For additional info, please watch this (post video link here)

Epi Info™ for Web & Cloud [Website](https://www.cdc.gov/epiinfo/cloud.html)

<H3>Needed</H3> 

Relatively decent Windows machine running 10 or 11.  
Git for Windows (free). [Download](https://git-scm.com/download/win)  
Visual Studio Community Edition (free). [Download](https://visualstudio.microsoft.com/vs/community/)   
Access to a MS SQL Server database with write permissions.  

<H3>Building the Project - Summary</H3>

The production projects target .NET Framework 4.8. Install Visual Studio 2022 (or Build Tools) with the .NET desktop and web build workloads, WCF tooling, and the 4.8 targeting pack, then restore NuGet packages before compiling.

Restore packages explicitly before building; the obsolete checked-in NuGet executable and in-build restore targets are no longer used. [NuGet.Config](NuGet.Config) declares the public feed and puts `packages.config` restores in the ignored repository `packages` directory. PackageReference uses the global NuGet cache or `NUGET_PACKAGES` when set. `Epi.Web.Common`, `Epi.Web.BLL`, DynamicForms, `Epi.Web.EF`, and the WCF host use centrally versioned PackageReference with lock files, enforced when `CI=true`; the classic MVC host retains `packages.config` during the incremental migration.

The [test project](Epi.Web.Test/Epi.Web.Test.csproj) also uses locked PackageReference. On .NET Framework 4.8 NuGet selects the framework-provided ValueTuple implementation rather than copying the legacy package DLL into the test output.

Generated `bin` and `obj` files are not tracked. The MVC host restores Unity
2.1.505.0 and Unity.Mvc3 1.1, matching the DLLs in the earlier published site.
The plugin and parser references use the existing binaries in
`Epi.Web.CheckCodeEngine`, not copies in the website's `bin` directory. These
are still checked-in binary dependencies, not source or NuGet replacements.

Before building, use Node 22.23.5 and npm 10.9.9 from the repository root:

```powershell
npm ci --ignore-scripts
npm run assets:restore
npm run assets:test
```

Locked npm packages supply Bootstrap 4.6.2 and C3 0.7.15 CSS and JavaScript,
and D3 5.8.2 JavaScript, at their existing website paths with licenses. The
report layout also loads jQuery 3.8.0, jQuery Migrate 3.6.0 and jQuery UI
1.13.3 from locked local assets rather than a CDN, with their licenses. The
report WordCloud script and license are restored from locked `wordcloud`
1.1.1. Asset restoration preserves
the site's seven customized defaults and rejects unexpected upstream source
layouts; the web build checks the generated script's SHA-256. Survey Manager's
SheetJS 0.20.3 script and Apache-2.0 license are restored from the locked
SheetJS package; the script retains its previous integrity hash, checked by
the browser, and the web build checks its SHA-256. These generated files and
`node_modules` are not tracked. The report route replaces its vulnerable
jQuery 1.12.4 asset with jQuery 3.8.0 and Migrate 3.6.0. The UI upgrade
incorporates the security fixes in the
[1.13 upgrade guide](https://jqueryui.com/upgrade-guide/1.13/), but changes
some datepicker and position input handling; existing stored report gadgets
have not all been tested. The isolated report route passed the hosted synthetic
report smoke in MVC and integrated modes: the C3 chart, WordCloud, dialog,
Bootstrap tooltip ownership and zero jQuery Migrate warnings. The desktop and
mobile survey layouts now use the same local jQuery 3.8.0, Migrate 3.6.0 and
jQuery UI 1.13.3 assets. The mobile MVC views remain separate and retain their
native date/time controls and dialogs; the offline Edge smoke and hosted
synthetic survey flow cover autocomplete, dialog behavior and response entry.
jQuery 3.8.0 is selected because the current jQuery UI distribution requires
jQuery below 4.0.0.
The UI 1.14 line removes IE support and disables legacy widget compatibility
by default, so it is deferred. Asset restoration removes only unmodified
obsolete jQuery and jQuery UI report assets; modified copies stop restoration
for review. Bootstrap 4.6.2 is
unsupported; the upgrade removes npm's previous Bootstrap 4.2.1 advisory, but
has not been validated against every report gadget or production deployment.
The web build checks the Bootstrap CSS and JavaScript hashes so stale or
modified copies fail the build. During asset restoration,
two affected D3 color-parser expressions in the generated D3 5.8.2 browser
bundle receive the upstream
[ReDoS fix](https://github.com/d3/d3-color/pull/100); restoration fails closed
if the expected expressions change. The web build checks the patched bundle's
SHA-256, so a stale or modified asset is rejected. npm audit still reports the vulnerable
transitive `d3-color` package in `node_modules`; that package file is not
published, while the D3 browser distribution is patched. This is not a D3
upgrade. Asset restoration rejects missing or stale npm package versions; run
`npm ci` before restoring assets. Unused Bootstrap 3, jQuery, jQuery UI,
jQuery Validation and jQuery Unobtrusive package references and their retired
browser files have been removed; the active browser stack is pinned through
npm. Remaining package warnings and browser-asset evidence are documented in
the [Workspace modernization notes](https://github.com/jarz/Epi-Info-Workspace/blob/main/WEB-SURVEY-BROWSER-ASSETS.md).

The [CI build instructions](docs/CI.md) document the verified Windows build, local test commands, and hosted validation scope. Its build runner uses full-framework MSBuild and keeps compiled outputs separate from checked-in binaries. Compilation does not validate deployment or database connectivity.

The [synthetic web workflow](.github/workflows/synthetic-web.yml) runs on pushes, pull requests, and manual dispatch using tooling maintained in this repository and pinned Database and Survey API revisions as cross-repository inputs. It exercises the unit baseline, offline browser smokes, and synthetic WCF/MVC wiring on a disposable Windows runner; it does not deploy or validate production hosting.

<H3>Building the Project</H3>

(coming soon) 

<H3>Configuring Web Survey</H3>

The [root Web.config](Epi.Web/Web.config) is a secret-free starting template, not a deployable configuration. It targets .NET Framework 4.8 and defaults to integrated, in-process services. The application rejects its blank encryption keys on startup. Before deployment:

1. Follow the [key generation guide](Epi.Web.KeyRotation/README.md#new-deployment). Put the deployment-specific connection key settings and the encrypted `EIWSEntities` (Entity Framework metadata connection string) and `EIWSADO` (SQL connection string) values in the protected deployment configuration. Supply an encrypted `AdminKey` if administrator operations are needed. Do not commit keys or connection strings.
2. Set `URL` and `ResponseURL` to the deployment's survey and response URL prefixes, and configure other URLs, email, support and integrations only as required. Survey Manager generates a token when the request has a user name, so configure its token keys for that path. If using `ViewRecordsURL`, configure matching token keys in both applications.
3. Use HTTPS with a trusted certificate. Remote WCF services require a separate random 64-character hexadecimal `DataServiceSharedKey`, configured identically in every authorized caller and host; see the [WCF authorization guide](Epi.Web.KeyRotation/README.md#wcf-service-authorization). Metadata publishing is disabled by the template.

For external service mode, set `INTEGRATED_SERVICE_MODE` to `false` and `ENDPOINT_USED` to the name of a `system.serviceModel/client` endpoint. Add an endpoint with an HTTPS address, `basicHttpBinding`, `bindingConfiguration="SecureDataService"`, and `contract="DataServiceClient.IDataService"`. Configure the matching shared key and trusted certificate. The MVC app continues to use its local `ManagerServiceV4` implementation in both modes; it requires the local encrypted database connection strings. Integrated mode does not use the external data-service client endpoint or SOAP credential.

For an existing deployment, **do not simply replace its keys**: back up and follow the [rotation procedure](Epi.Web.KeyRotation/README.md#existing-deployment) to re-encrypt configuration and existing organization data together. Merge the template's assembly redirects and desired settings into the protected configuration rather than overwriting deployment-specific values. Validate the actual IIS deployment, database, URLs and integrations; the synthetic tests do not establish production readiness.

=== readme editing work in progress below ===

Epi Info 7 Introduction to Web Survey
https://github.com/Epi-Info/Epi-Info-Web-Survey/assets/18171996/f2484513-bda0-4603-981c-4d08f8db8015

