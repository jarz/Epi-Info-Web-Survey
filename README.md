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

When using the multi-repository Epi Info workspace, see [the workspace build instructions](https://github.com/jarz/Epi-Info-Workspace/blob/main/BUILDING.md). Its build runner uses full-framework MSBuild and keeps compiled outputs separate from checked-in binaries. Compilation does not validate deployment or database connectivity.

The fork's [synthetic web workflow](.github/workflows/synthetic-web.yml) runs on pushes, pull requests and manual dispatch using pinned workspace, database and Survey API revisions. It exercises the unit baseline and synthetic WCF/MVC wiring on a disposable Windows runner; it does not deploy or validate production hosting.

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

