# Drift i Azure

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S10

## Feature Overview and Goal

**Intent**: The MVP's success metric needs invited testers other than the developer to walk all five paths through the affär, which they can only do on an app that is reachable and keeps its deadline poller running, so the app must run in Azure as ADR-007 decides, deployed without manual build steps.

**Expected Outcomes**:

- [OC01] Azure App Service and the developer can tell whether the deployed app and its database are healthy.
- [OC02] Secrets and per-environment settings reach the app only as App Service settings, never from the repository, and the app starts with exactly the settings the template sets.
- [OC03] The infrastructure of ADR-007 is described as Bicep the developer deploys, and every push to `main` is built, tested and, only when green, deployed by GitHub Actions.


## Required Context

- `docs/adrs/ADR-007-azure-hosting.md#decision` – the resources, region, deploy route and secret placement this story implements.
- `docs/adrs/ADR-005-kod-encryption.md#implementation-notes` – the kod and HMAC keys are environment secrets.
- `docs/adrs/ADR-009-test-stack.md#consequences` – Docker is needed in CI; Playwright is its own suite.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#in-scope` – the developer, not this story, runs the first real deploy against the Azure subscription.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Namn på miljöns inställningar" – every setting the app reads, each of which the template sets.
- `docs/specs/mvp-tryggt-kop-och-salj/s01-grund-och-inloggning-med-bankid.md#architecture-decision` – the setting names the app binds (`Settings:*`, `PlatformOwner:Password`, `ConnectionStrings:Presentkort`; S01 built them under these names, see its Implementation Observations).
- `docs/specs/mvp-tryggt-kop-och-salj/s02-mottagarkonto-via-betalsimulatorn.md#architecture-decision` – `PaymentProviderSimulator:WebhookUrl` (the app's own address + `/payment-provider/webhook`) and `Settings:PollerInterval`.
- `docs/specs/mvp-tryggt-kop-och-salj/s03-handlarlista-lagga-upp-och-bladdra.md#architecture-decision` – the kod and HMAC key setting names (`GiftCardCode:*`).


## Acceptance Scenarios

- **S01 [OC01] [runtime] Hälsokontrollen svarar frisk**
  - **Given** the app runs with a reachable PostgreSQL and valid settings
  - **When** an anonymous client requests `GET /health`
  - **Then** the response is 200 with body `Healthy`, without a redirect to Logga in or Skapa konto and without page chrome

- **S02 [OC01] [runtime] Hälsokontrollen svarar ofrisk utan databas**
  - **Given** the app has started and its PostgreSQL then becomes unreachable
  - **When** an anonymous client requests `GET /health`
  - **Then** the response is 503 with body `Unhealthy`, and the body carries no connection string, host name or exception text

- **S03 [OC02] [runtime] Appen startar med mallens inställningar**
  - **Given** a configuration holding only the app setting names the Bicep template sets for the web app (with `__` read as `:`), each with a test value, `ConnectionStrings__Presentkort` pointing at a real PostgreSQL
  - **When** the app host starts
  - **Then** it starts, applies its migrations and answers `GET /health` with 200, so no setting the app requires is missing from the template or named differently there


## Structural Criteria

- **SC01** The template provisions ADR-007's shape, all in Sweden Central: a Linux App Service plan on Basic B1 (the lowest tier with Always On) with one instance; a web app on the .NET 10 runtime with Always On, WebSockets, HTTPS only, minimum TLS 1.2, FTP disabled and health check path `/health`; an Azure Database for PostgreSQL Flexible Server on the Burstable tier (`Standard_B1ms`) at the PostgreSQL major version the integration suite's Testcontainers image uses, with database `presentkort`, SSL required and a firewall that admits only Azure services.
- **SC02** The template compiles and passes the Bicep linter with no errors or warnings.
- **SC03** No secret value is in the repository: the kod key, HMAC key, plattformsägarlösenord and PostgreSQL administrator password are `@secure()` parameters without defaults, enter at deploy time from the deployer's environment, are stored as App Service settings, and no template output carries them.
- **SC04** GitHub Actions deploys with no long-lived credential: the template creates a user-assigned managed identity with a federated credential for pushes to the repository's `main` branch and a role assignment scoped to the web app alone, and outputs the client, tenant and subscription ids the workflow needs.
- **SC05** The workflow builds the solution, runs the integration and Playwright suites, and compiles and lints the template on pull requests and on pushes to `main`; only a push to `main` whose every check passed publishes the app and deploys it to the web app; the workflow passes actionlint.
- **SC06** The `CLAUDE.md` Key Dev Commands list the commands to compile and lint the template, lint the workflow, and deploy the template to a resource group with the environment variables it reads.


## Scope & Boundaries

### Work Areas
- Web host: the `/health` endpoint and its database check.
- `infra/`: the Bicep template, its parameters file and linter configuration.
- `.github/workflows/`: the build, test and deploy workflow.
- `tests/Presentkort.Tests/Operations/`: the health check and template-settings tests.
- `CLAUDE.md`: Key Dev Commands rows for the template and workflow.

### What We're NOT Doing
- Running a real deploy, `az deployment` or `what-if` against Azure – the developer does the first deploy (`docs/specs/mvp-tryggt-kop-och-salj/prd.md#in-scope`); no subscription is available to the executor.
- Key Vault – ADR-007 allows App Service settings, and one environment with påhittade data does not need it (`docs/PRODUCT.md#proportionality`).
- Deploying the template from the workflow – the developer deploys infrastructure; the workflow deploys only the app, so the secrets stay out of GitHub.
- A second environment, deployment slots, autoscale, VNet or private endpoints, custom domain, Application Insights or alerts – one environment at prototype stage (`docs/PRODUCT.md#proportionality`); B1 has no slots.
- A migration step in the workflow – story S01 applies EF Core migrations at startup.
- Choosing the production value of N or påminnelsetid – an open question in `docs/PRODUCT.md#open-questions`; they are deploy-time parameters.
- Reading the kod and HMAC keys in the app – story S03 does; this story only sets them.


## Architecture Decision

**Approach**: One `infra/main.bicep` deployed to a resource group by the developer with the Azure CLI, a `.bicepparam` file that reads every secret with `readEnvironmentVariable()`, and one GitHub Actions workflow that tests every change and deploys the published app with `azure/login` over OIDC to the managed identity the template creates.
**Why this over the floor**: The floor, creating the resources by hand and deploying from the developer's machine, is ruled out by the story's scope ("Infrastructure as code (Bicep) … a GitHub Actions workflow that builds, tests and deploys") and ADR-007 ("Deploy med GitHub Actions").

ASSUMPTION: The template is deployed by the developer and the workflow deploys only the app – a wish to deploy infrastructure from the workflow moves the secrets into GitHub secrets and adds a deployment step.
ASSUMPTION: The template creates the deploy identity and its federated credential, and the developer copies its outputs into GitHub repository variables – a preference for a service principal created by hand drops the identity resources from the template.


## Constraints & Gotchas

- **Constraint**: The template's app settings carry every setting in the plan's shared decision "Namn på miljöns inställningar", and this story runs last, after story S09 – Workaround: scenario S03's test reads the names from the template, so a setting the app requires but the template lacks fails it.
- **Constraint**: `PaymentProviderSimulator__WebhookUrl` is the site's own URL + `/payment-provider/webhook`, and reading the web app's `defaultHostName` inside its own `siteConfig.appSettings` is a Bicep self-reference – Workaround: set all app settings through one child `Microsoft.Web/sites/config` resource named `appsettings`, or build the URL as `https://{name}.azurewebsites.net` from the name parameter.
- **Constraint**: The kod and HMAC key names are the ones story S03 binds (`GiftCardCode:ActiveKeyId`, `GiftCardCode:EncryptionKeys:<id>`, `GiftCardCode:HmacKey`), set as `GiftCardCode__ActiveKeyId`, `GiftCardCode__EncryptionKeys__<id>` (one entry for the active key id) and `GiftCardCode__HmacKey`, keys as base64 of 32 random bytes, so ADR-005's key rotation adds a key id without renaming a setting.
- **Constraint**: Behind App Service the request reaches the app over HTTP, and story S01's secure cookie and local return address need the original scheme and host – Workaround: set `ASPNETCORE_FORWARDEDHEADERS_ENABLED` to `true` in the app settings.
- **Constraint**: Swedish formatting (`sv-SE`) and Swedish time for giltighetsdatum (`docs/DECISIONS.md#still-current`) need ICU and time zone data at runtime – Workaround: never enable invariant globalization in the published app.
- **Constraint**: The host shell is PowerShell, and `bicep` is the standalone Bicep CLI on `PATH`, not `az bicep` (not installed here) – Workaround: the workflow uses the Bicep CLI the GitHub runner provides; Key Dev Commands name `bicep` directly.
- **Constraint**: ASSUMPTION: App Service on Linux offers the `DOTNETCORE|10.0` runtime stack in Sweden Central – if the developer's first deploy refuses it, the fallback is a self-contained publish on the newest offered stack.


## Implementation Plan

### Implementation Tasks

- **TI01** The web host maps an anonymous `/health` endpoint whose check opens a connection to the app's PostgreSQL through the shared persistence seam, returning the plain status text only.
  - It must sit outside story S01's Skapa konto gate and page chrome, and reach no module's internal types (story S01's architecture test, SC01 there, keeps passing).
  - **Verify**: `tests/Presentkort.Tests/Operations/HealthCheckTests.cs#HealthyWhenDatabaseIsReachable` – scenario S01's status, body, no redirect and no chrome, against a Testcontainers PostgreSQL; `tests/Presentkort.Tests/Operations/HealthCheckTests.cs#UnhealthyWithoutDatabase` – scenario S02 after stopping the container, including that the body equals `Unhealthy` exactly.
  - **SATISFIES**: S01, S02

- **TI02** `infra/main.bicep` provisions the plan, web app and PostgreSQL Flexible Server of SC01, with a linter configuration that keeps the core rules on.
  - ASSUMPTION: PostgreSQL uses public access with the Azure-services firewall rule and no VNet – a request for private networking needs a higher App Service tier and a VNet.
  - **Verify**: `cmd: bicep build infra/main.bicep --stdout` – compiles, and the JSON holds every SC01 property and value; `cmd: bicep lint infra/main.bicep` – exits 0 with no warning lines.
  - **SATISFIES**: SC01, SC02

- **TI03** The web app's app settings carry `ConnectionStrings__Presentkort` (a plain app setting, not a connection-string entry) to the `presentkort` database with SSL required, `Settings__ComplaintPeriod`, `Settings__ReminderLeadTime`, `Settings__ReservationTimeout`, `Settings__PollerInterval`, `PlatformOwner__Password`, `PaymentProviderSimulator__WebhookUrl` (the site's own URL + `/payment-provider/webhook`, per the Constraints), the three kod key settings of the Constraints (`GiftCardCode__ActiveKeyId`, `GiftCardCode__EncryptionKeys__<id>`, `GiftCardCode__HmacKey`) and `ASPNETCORE_FORWARDEDHEADERS_ENABLED`, from parameters, with `infra/main.bicepparam` reading each secret from an environment variable. Depends on TI01, TI02.
  - ASSUMPTION: Reklamationstid and påminnelsetid are required parameters without default and reservationstid defaults to 15 minutes, matching story S01's startup validation – a decision on the testers' N adds defaults to the parameters file.
  - **Verify**: `tests/Presentkort.Tests/Operations/InfraSettingsTests.cs#AppStartsWithTemplateSettings` – scenario S03, with the names taken from the template file rather than listed in the test; `cmd: bicep lint infra/main.bicep` – the secure-parameter and secret-output rules report nothing; `cmd: git grep -n -E "@secure\(\)" infra/main.bicep` – one hit per secret of SC03, and `inspect: infra/main.bicepparam` – each secret comes from `readEnvironmentVariable()` with no literal value.
  - **SATISFIES**: S03, SC03

- **TI04** The template creates the deploy identity, its federated credential for `repo:<owner>/<repo>:ref:refs/heads/main` from a parameter, the role assignment on the web app, and outputs of SC04. Depends on TI02.
  - **Verify**: `cmd: bicep build infra/main.bicep --stdout` – the JSON has the identity, a federated credential with issuer `https://token.actions.githubusercontent.com` and that subject, a role assignment whose scope is the web app, and the three id outputs, none of them a secret.
  - **SATISFIES**: SC04

- **TI05** `.github/workflows/deploy.yml` runs build, both test suites (Docker for Testcontainers, Chromium installed for Playwright) and the template's build and lint on pull requests and pushes to `main`, and a deploy job that needs them, runs only for pushes to `main`, logs in with OIDC from repository variables and deploys the published app to the web app named by a repository variable. Depends on TI02, TI04.
  - ASSUMPTION: CI runs the Playwright suite as well as the integration suite – a wish for faster CI moves Playwright to a separate, non-blocking job.
  - **Verify**: `cmd: docker run --rm -v "${PWD}:/repo" -w /repo rhysd/actionlint:latest` – no findings; `inspect: .github/workflows/deploy.yml` – the deploy job's `needs`, its `if` on push to `main`, `permissions: id-token: write`, no `environment:` key, and no secret value or publish profile.
  - **SATISFIES**: SC05

- **TI06** `CLAUDE.md` Key Dev Commands list compiling and linting the template, linting the workflow, and `az deployment group create` with `infra/main.bicepparam`, naming the environment variables the parameters file reads and the outputs to copy into GitHub repository variables, and stating that the deployer needs Owner or User Access Administrator on the resource group (the template creates a role assignment) and that the deploy job must have no `environment:`, because the federated credential's subject matches `refs/heads/main`. Depends on TI03, TI04, TI05.
  - **Verify**: `cmd: git grep -n -E "bicep lint|actionlint|az deployment group create" CLAUDE.md` – each command appears in the Key Dev Commands section, with the environment variables listed beside the deploy command; `cmd: git grep -n -E "User Access Administrator" CLAUDE.md` – the role requirement is stated beside the deploy command, together with the no-`environment:` rule.
  - **SATISFIES**: SC06


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
