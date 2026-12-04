# Grund och inloggning med BankID

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S01

## Feature Overview and Goal

**Intent**: Every user flow in the MVP starts with a konto identified by (simulated) BankID, and every later story needs a solution whose module boundaries hold, so that going live means swapping the simulators behind their skyddslager rather than changing the affär.

**Expected Outcomes**:

- [OC01] A tester logs in with the BankID-simulator by choosing a testidentitet and an outcome; the first login creates the konto and requires an e-postadress, and later logins reach the same konto.
- [OC02] The plattformsägarroll is reachable only with the plattformsägarlösenord, and only for the current session.
- [OC03] Every page says the app runs in testläge, and reklamationstid (N), påminnelsetid and reservationstid are read from the environment's settings, with the app refusing to start when påminnelsetid is not shorter than N.
- [OC04] Later stories build on one module per bounded context whose boundaries, migrations and test suites are already in place and enforced.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr1-inloggning-med-bankid` – the acceptance criteria this story delivers, except the spärr criterion (story S09).
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the BankID-simulator, the three settings, the startup refusal and the testläge notice.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the personnummer and plattformsägarroll Security rows and the 360 px Usability row bind this story.
- `docs/wireframes/mvp-tryggt-kop-och-salj/page-inventory.md#shared-navigation-and-page-chrome` – the page chrome contract (appfält, testlägesremsa, nedre navigering, desktop layout, simulator header).
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `logga-in.html` (standard, efter avbruten eller misslyckad inloggning), `bankid-simulator.html`, `ange-epost.html` (variants A and B), `plattformsagare-losenord.html` (variants A and B), and `mer.html` without its Mottagarkonto, Inkorg and Testverktyg rows (stories S02 and S04). Visual style follows `docs/design/Presentkortsapp.pdf` as the PRD's `#ui-wireframes` section describes.
- `docs/adrs/ADR-001-modular-monolith.md#decision` – modules, public functions only, shared transaction, architecture test.
- `docs/adrs/ADR-002-dotnet-blazor.md#decision` – static SSR by default; cookie-setting pages are static SSR; `sv-SE`.
- `docs/adrs/ADR-003-postgresql.md#implementation-notes` – EF Core migrations in source, one schema, tables grouped per module.
- `docs/adrs/ADR-009-test-stack.md#decision` – xUnit, Testcontainers with `WebApplicationFactory`, Playwright at 360 px as its own suite.
- `docs/DECISIONS.md#still-current` – timestamps in UTC; Swedish domain terms in code, English technical names.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` – `sharedDecisions` "Namn på miljöns inställningar" (the setting names this story binds) and "Normalisering av koden före HMAC" (the shared project every module may reference).


## Acceptance Scenarios

- **S01 [OC01,OC04] [runtime] Första inloggningen skapar kontot och kräver e-post (walking skeleton)**
  - **Given** no konto exists with personnummer 19900101-1234, the app runs against a real PostgreSQL, and the browser is 360 px wide
  - **When** the tester chooses Logga in med BankID, picks Ny testidentitet with personnummer 19900101-1234 and namn Sara Säljare in the BankID-simulator, chooses Lyckas, and on Skapa konto enters `sara@exempel.se` and chooses Fortsätt
  - **Then** Skapa konto first shows Sara Säljare and 19900101-1234 as coming from BankID, one konto with that personnummer, namn and e-postadress is stored, the tester is logged in, and Mer shows Sara Säljare and `sara@exempel.se` without the personnummer

- **S02 [OC01] Återkommande inloggning når samma konto**
  - **Given** a konto with personnummer 19900101-1234 and an e-postadress exists, and this browser has used that testidentitet before
  - **When** the tester logs in again, picks Sara Säljare from Tidigare använda testidentiteter and chooses Lyckas
  - **Then** the tester is logged in on that konto without being asked for an e-postadress, no second konto exists, and the simulator's list shows only testidentiteter used in this browser, never another konto's personnummer

- **S03 [OC01] Avbruten eller misslyckad inloggning**
  - **Given** a logged-out tester in the BankID-simulator
  - **When** the tester chooses Avbryts, and on a second attempt Misslyckas
  - **Then** each time Logga in shows "Inloggningen genomfördes inte." with Försök igen, no konto is created, and the tester is not logged in

- **S04 [OC01] Ogiltig e-postadress och konto utan e-post**
  - **Given** a tester on Skapa konto after a first login
  - **When** the tester enters `sara@` and chooses Fortsätt, and then opens another page of the app instead of correcting it
  - **Then** Skapa konto shows "Ange en giltig e-postadress, till exempel namn@exempel.se." at the field and stores nothing, and the other page sends the tester back to Skapa konto, also after a new BankID login with the same personnummer

- **S05 [OC01] Tillbaka dit inloggningen började**
  - **Given** a logged-out visitor who is sent to Logga in from an app page (story S05's Köp passes the annons page this way)
  - **When** the visitor completes the BankID login, including Skapa konto on a first login
  - **Then** the visitor lands back on that app page; a return address outside the app, or none, lands on the start page instead

- **S06 [OC02] Rätt plattformsägarlösenord ger rollen för sessionen**
  - **Given** a logged-in konto and the environment's plattformsägarlösenord
  - **When** the konto opens Plattformsägare from Mer, enters the correct password and chooses Fortsätt som plattformsägare
  - **Then** Mer shows Plattformsägare (aktiv) and pages that require the plattformsägarroll open; after Logga ut and a new BankID login with the same testidentitet the role is gone

- **S07 [OC02] Fel plattformsägarlösenord**
  - **Given** a logged-in konto without the plattformsägarroll
  - **When** it enters a wrong plattformsägarlösenord
  - **Then** the page shows "Fel lösenord. Du fortsätter som vanligt konto." with the field emptied, and the konto continues without the role

- **S08 [OC02] Rollen går inte att nå med bara en identitet i BankID-simulatorn**
  - **Given** any testidentitet, including the one the plattformsägare normally logs in with
  - **When** it logs in with BankID alone and requests a page that requires the plattformsägarroll, and a logged-out visitor requests the plattformsägarlösenord page
  - **Then** the logged-in konto is refused, and the logged-out visitor is sent to Logga in

- **S09 [OC03] Testläget syns på varje sida**
  - **Given** any page this story builds, logged in or out, at 360 px and above 768 px
  - **When** it is shown
  - **Then** the testlägesremsa "Testläge – inga riktiga pengar. Mejl hamnar i Inkorg. Använd påhittade uppgifter." is directly below the header, Logga in and the BankID-simulator say to use påhittade personnummer och namn, app pages have the nedre navigering Annonser · Mina köp · Sälj · Inkorg · Mer at 360 px and a horizontal navigering above 768 px, and the BankID-simulator has the header "Simulator: BankID" and no navigering

- **S10 [OC03] Inställningarna läses ur miljön**
  - **Given** an environment that sets reklamationstid to 10 minutes and påminnelsetid to 2 minutes and does not set reservationstid
  - **When** the app starts
  - **Then** it runs with reklamationstid 10 minutes, påminnelsetid 2 minutes and reservationstid 15 minutes, and changing the environment's values changes them without a code change

- **S11 [OC03] Appen vägrar starta med motsägande inställningar**
  - **Given** an environment where påminnelsetid is 10 minutes and reklamationstid is 10 minutes, or where reklamationstid, påminnelsetid or the plattformsägarlösenord is missing
  - **When** the app starts
  - **Then** it stops before serving any request, with a message naming the setting at fault and, for the first case, that påminnelsetid must be shorter than reklamationstid

- **S12 [OC01] Mer och utloggning**
  - **Given** a logged-in konto, and separately a logged-out visitor
  - **When** each opens Mer, and the logged-in konto then chooses Logga ut
  - **Then** the logged-in konto sees its namn and e-postadress, the Plattformsägare row, Om testläget and Logga ut; the logged-out visitor sees no profile and no menu rows, only Logga in med BankID; after Logga ut the session is gone and Mer shows the logged-out state


## Structural Criteria

- **SC01** Module boundaries hold: the web host, the shared project `Presentkort.Shared`, and one module each for Annonser (with Handlarlista), Affär, Konton, Notifieringar, and the BankID-, betalleverantör- and e-post-simulators exist; no module depends on another module's non-public types or maps another module's tables, every module may reference the shared project, and the shared project references no module (ADR-001).
- **SC02** One database transaction spans modules: changes made through two modules' persistence in one unit of work commit together and roll back together (ADR-001, ADR-003).
- **SC03** The schema comes only from EF Core migrations in source, applied to an empty database at startup, with no pending model changes; personnummer is unique per konto.
- **SC04** The solution builds and tests on .NET 10 from a clean checkout, and the project's instruction file lists the build, run, test-all and run-one-test commands for both suites.


## Scope & Boundaries

### Work Areas
- Solution root: SDK pin, shared build properties, solution file, local PostgreSQL for development, Key Dev Commands in `CLAUDE.md`.
- Web host (Blazor Web App): layout, page chrome, start page, module registration, settings validation, cookie authentication and the plattformsägare authorization policy.
- Module projects for every bounded context and simulator in SC01; Konton and the BankID-simulator carry this story's behaviour, the others are empty shells later stories fill.
- Shared project `Presentkort.Shared`: the unit of work over one connection and transaction; story S03 adds the kod protector to it.
- Konton: konto, BankID skyddslager, Skapa konto, Mer, Logga ut, plattformsägarlösenord, and the public konto and session functions.
- Test projects: xUnit integration suite with Testcontainers and the architecture test; Playwright suite at 360 px.

### What We're NOT Doing
- Spärr: no spärr field, gate or Konton page – story S09 owns FR1's spärr criterion.
- Mer's Mottagarkonto, Inkorg and Testverktyg rows – stories S02 and S04 add them with their pages.
- The plattformsägare startsida and its pages – story S03 starts that area; until then a correct password returns to Mer.
- The annonslista on the start page – story S03 replaces this story's placeholder start page.
- The deadline poller and the betalsimulator – story S02; this story only reads the settings they use.
- Health check endpoint, Bicep and the GitHub Actions workflow – story S10.
- Kod and HMAC keys (ADR-005) – story S03.
- Changing the e-postadress after Skapa konto, e-post verification or uniqueness – FR1 asks for none.
- Lockout or rate limiting of the plattformsägarlösenord – prototype stage with påhittade data (`docs/PRODUCT.md#proportionality`).
- A design system with colour and typography tokens – the wireframes are grayscale and no design system exists; follow the layout and the PDF's style.


## Architecture Decision

**Approach**: A Blazor Web App host plus one class library per module whose internals are `internal`; each module's DbContext is internal, maps only its own tables (prefixed by module in one schema), keeps its own migrations, and enlists in one scoped connection and transaction through a shared unit of work. Konton owns the cookie session and the BankID skyddslager, which talks in-process to the BankID-simulator module the way a real BankID start-and-collect does, so the simulator is replaceable. Settings bind from `Installningar:Reklamationstid`, `Installningar:Paminnelsetid`, `Installningar:Reservationstid` (TimeSpan values) and `Plattformsagare:Losenord`, and the connection string from `ConnectionStrings:Presentkort`, the names in the plan's shared decision "Namn på miljöns inställningar" that story S10 sets as app settings.
**Why this over the floor**: The floor, one project without module rules, is ruled out by ADR-001 ("Moduler når varandra bara genom varandras publika funktioner … kontrolleras med ett arkitekturtest") and by the PRD vision that going live swaps simulators without changing the affär.
**Flow**:
1. Logga in (static SSR) posts to Konton's BankID skyddslager, which starts an order at the BankID-simulator and redirects to the simulator page with the order reference and the return address.
2. The simulator records the chosen identity and outcome for the order and redirects to Konton's return endpoint.
3. Konton collects the result: failed or cancelled → Logga in with the error; success → find or create the konto by personnummer and sign in.
4. A konto without e-postadress is held at Skapa konto by a gate on every app page until it saves one; then it goes to the return address.
5. Plattformsägarlösenord (static SSR) re-issues the cookie with the role claim; Logga ut clears it.
6. Konton's public functions give later modules the current konto (id, namn, e-postadress, plattformsägarroll) and a konto's namn and e-postadress by id.

ASSUMPTION: Per-module DbContexts sharing one connection and transaction, with tables prefixed per module in one schema, is the reading of ADR-001 and ADR-003 – a decision for one shared DbContext would change the persistence seam every later story uses.
ASSUMPTION: Npgsql's retrying execution strategy (`EnableRetryOnFailure`) is not enabled, because it rejects the user-initiated transactions the shared unit of work uses – a move to an execution strategy would wrap every unit of work in it.


## Constraints & Gotchas

- **Constraint**: The machine has .NET SDK 8, 10 and 11 installed, and an unpinned `dotnet new` or build picks SDK 11 – Workaround: pin SDK 10 in `global.json` (roll forward within 10.0) before creating projects, and target `net10.0` from shared build properties.
- **Constraint**: Sign-in, sign-out and the role re-issue set cookies, which needs an HTTP response that has not started – Workaround: handle those posts on static SSR pages or minimal API endpoints, never in an interactive component (ADR-002).
- **Constraint**: Several DbContexts in one database share EF's default `__EFMigrationsHistory` table – Workaround: give each module's context its own history table name, and apply each context's migrations at startup.
- **Constraint**: Playwright drives a real browser, which cannot reach `WebApplicationFactory`'s in-memory TestServer – Workaround: run the E2E host on Kestrel with the same Testcontainers PostgreSQL; .NET 10's `WebApplicationFactory<TEntryPoint>` offers `UseKestrel()` and `UseKestrel(int port)`, called before `StartServer()` (learn.microsoft.com, `WebApplicationFactory<TEntryPoint>.UseKestrel`, aspnetcore-10.0), and the fixture picks a free port first and passes it to `UseKestrel(port)`.
- **Constraint**: Playwright browsers are not installed by `dotnet build` – Workaround: install Chromium with the generated `playwright.ps1` after building the E2E project, and record the command in Key Dev Commands.
- **Constraint**: Testcontainers needs Docker running locally, which it is on this machine; Npgsql accepts only UTC for `timestamptz` (`docs/DECISIONS.md#still-current`).


## Implementation Plan

### Implementation Tasks

- **TI01** The solution exists on pinned .NET 10 with the web host, every module project in SC01, the two test projects, a local `dotnet-ef` tool, a documented local PostgreSQL, and a Key Dev Commands section in `CLAUDE.md` (build, run, test all, run one test for each suite, install Playwright browsers).
  - Project names use ASCII forms of the domain terms (`Presentkort.Konton`, `Presentkort.Affar`, `Presentkort.Simulatorer.BankId`), per `docs/DECISIONS.md#still-current`.
  - **Verify**: `cmd: dotnet build` – succeeds from the project root with SDK 10 selected; `cmd: git grep -n "Key Dev Commands" CLAUDE.md` – the section exists with a run-one-test row per suite.
  - **SATISFIES**: SC04

- **TI02** An architecture test fails when a module uses another module's non-public types or when a module's persistence maps a table outside its own prefix. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Arkitektur/ModulgranserTests.cs#ModulerBerorBaraPaVarandrasPublikaFunktioner` – passes on the solution, covers every module in SC01 and allows `Presentkort.Shared` for all of them; a temporary reference from Annonser to a Konton internal type makes it fail (checked once, then removed).
  - **SATISFIES**: SC01

- **TI03** Konton's konto table is created by migrations applied at startup, with personnummer unique, and the unit of work commits or rolls back changes from two modules' DbContexts together; the integration suite runs against a Testcontainers PostgreSQL. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Persistens/EnhetAvArbeteTests.cs#TvaModulersAndringarCommitasOchRullasTillbakaTillsammans` – a rollback leaves neither change and a commit keeps both, on a real PostgreSQL; `tests/Presentkort.Tests/Persistens/MigreringarTests.cs#TomDatabasFarSchematVidStart` – an empty database gets the schema at startup and a second konto with the same personnummer is rejected; `cmd: dotnet ef migrations has-pending-model-changes --project src/Presentkort.Konton --startup-project src/Presentkort.Web` – no pending changes.
  - **SATISFIES**: SC02, SC03

- **TI04** The app binds and validates the three settings and the plattformsägarlösenord at startup: reservationstid defaults to 15 minutes; reklamationstid, påminnelsetid and the password are required; påminnelsetid must be positive and shorter than reklamationstid.
  - ASSUMPTION: Reklamationstid, påminnelsetid and the plattformsägarlösenord have no default and a missing one refuses startup – a decision on production defaults for N (`docs/PRODUCT.md#open-questions`) would add a default.
  - **Verify**: `tests/Presentkort.Tests/Installningar/InstallningarTests.cs#LasesUrMiljonMedStandardForReservationstid` – scenario S10's values are read from configuration and change with it; `tests/Presentkort.Tests/Installningar/InstallningarTests.cs#VagrarStartaMedOgiltigaInstallningar` – each case in scenario S11 fails host start with a message naming the setting.
  - **SATISFIES**: S10, S11

- **TI05** The app layout carries the page chrome from the page inventory (appfält, testlägesremsa, nedre navigering at 360 px, horizontal navigering and a 720 px column above 768 px), simulator pages use their own header without navigering, and `/` is a placeholder start page with the chrome. Depends on TI01.
  - ASSUMPTION: The navigering links to the final routes of Mina köp, Sälj and Inkorg, which show the app's not-found page until stories S03–S05 build them – a request to hide unbuilt tabs would make the navigering conditional.
  - **Verify**: `tests/Presentkort.E2E/SidramTests.cs#TestlageSynsPaVarjeSida` – at 360 px and 1280 px every page of this story shows the testlägesremsa text and the navigering of scenario S09, and the BankID-simulator shows "Simulator: BankID" and no navigering.
  - **SATISFIES**: S09

- **TI06** The BankID-simulator module offers Välj testidentitet (previously used identities in this browser, or Ny testidentitet with personnummer `ÅÅÅÅMMDD-NNNN` and namn) and the outcomes Lyckas, Avbryts and Misslyckas, and Konton's BankID skyddslager turns its result into a login or the Logga in error. Depends on TI05.
  - ASSUMPTION: The simulator remembers previously used testidentiteter in its own browser cookie, so no konto's personnummer is shown to another browser (NFR Security) – a request for a shared list across browsers would need a NFR exception.
  - ASSUMPTION: The simulator checks only the personnummer's format and a non-empty namn, no checksum, since identities are påhittade – a request for checksum validation adds one rule.
  - **Verify**: `tests/Presentkort.E2E/InloggningTests.cs#AvbrutenOchMisslyckadInloggning` – scenario S03's message, retry and no konto; `tests/Presentkort.E2E/InloggningTests.cs#AterkommandeInloggningNarSammaKonto` – scenario S02, including that a second browser context sees no previously used identities.
  - **SATISFIES**: S02, S03

- **TI07** Konton creates the konto from the BankID identity, holds a konto without e-postadress at Skapa konto until a valid one is saved, signs it in with a cookie, and returns it to a local return address. Depends on TI03, TI06.
  - ASSUMPTION: A valid e-postadress is trimmed, has no whitespace, one `@`, a non-empty local part and a domain containing a dot – a stricter or looser rule from the user changes one validator.
  - **Verify**: `tests/Presentkort.E2E/InloggningTests.cs#OgiltigEpostOchKontoUtanEpost` – scenario S04, including the redirect after a new BankID login; `tests/Presentkort.E2E/InloggningTests.cs#TillbakaDitInloggningenBorjade` – scenario S05 for a local address after first and later login, and for an external address and none.
  - **SATISFIES**: S04, S05

- **TI08** Mer shows the logged-in and logged-out states of scenario S12 from Konton's public current-konto function, and Logga ut ends the session. Depends on TI07.
  - **Verify**: `tests/Presentkort.E2E/MerTests.cs#MerInloggadUtloggadOchLoggaUt` – both states, no personnummer on Mer, and the logged-out state after Logga ut; `tests/Presentkort.Tests/Konton/KontoFunktionerTests.cs#AktuelltKontoOchKontoViaId` – the public functions return id, namn, e-postadress and plattformsägarroll for the signed-in konto and namn and e-postadress by id.
  - **SATISFIES**: S12

- **TI09** The plattformsägarlösenord page grants the role claim for the session on the correct password, compared in constant time, refuses it on a wrong one, and an authorization policy guards plattformsägare pages. Depends on TI07.
  - ASSUMPTION: After the correct password the konto returns to Mer showing Plattformsägare (aktiv), because story S03 builds the plattformsägare startsida – story S03 changes the target.
  - **Verify**: `tests/Presentkort.E2E/PlattformsagareTests.cs#RattOchFelLosenord` – scenarios S06 and S07, including the role gone after Logga ut and a new login; `tests/Presentkort.Tests/Konton/PlattformsagarrollTests.cs#RollenNasInteMedBaraBankId` – scenario S08 against a test-host page requiring the policy, for several identities and logged out.
  - **SATISFIES**: S06, S07, S08

- **TI10** The Playwright suite runs the first login end to end at 360 px against the app on Kestrel with a Testcontainers PostgreSQL, and nothing in it is doubled. Depends on TI07, TI08.
  - **Verify**: `tests/Presentkort.E2E/InloggningTests.cs#ForstaInloggningenSkaparKontoOchKraverEpost` – every Then clause of scenario S01, with the stored konto checked through Konton's public function.
  - **SATISFIES**: S01


## Discovered Requirements

- **All code in English, domain terms included** – Identifiers, constants, routes, form fields, cookies, setting keys, tables, test names and comments are English; domain terms use the Code name column of `docs/UBIQUITOUS_LANGUAGE.md`, and only UI text stays Swedish. **Rationale**: the FIS followed the earlier Still Current note "Domäntermer i koden" (Swedish domain terms in code); the user overruled it during execution ("variabelnamn, konstanter, endpoints, kommentarer osv ska alltid vara på engelska") and chose fully English names. **Interpretation**: recorded as ADR-011 with the glossary's Code name column, the Still Current note rewritten and a Never rule in `CLAUDE.md`; every FIS name below is read through that translation, listed under DRIFT. **Traced from**: TI01 (user instruction during execution). **Date**: 2026-12-04.


## Implementation Observations

#### DRIFT

- design-changed: SC01's projects are `Presentkort.Accounts`, `Presentkort.Listings`, `Presentkort.Deals`, `Presentkort.Notifications`, `Presentkort.Simulators.BankId`, `Presentkort.Simulators.PaymentProvider` and `Presentkort.Simulators.Email` (ADR-011) | Stale targets: this FIS (SC01, Work Areas, TI01), `docs/adrs/ADR-010-mottagarkonto-sparr-och-skyddslager.md` (module names) | –
- design-changed: the settings are `Settings:ComplaintPeriod`, `Settings:ReminderLeadTime`, `Settings:ReservationTimeout` and `PlatformOwner:Password` instead of `Installningar:Reklamationstid`, `Installningar:Paminnelsetid`, `Installningar:Reservationstid` and `Plattformsagare:Losenord`; `ConnectionStrings:Presentkort` is unchanged | Stale targets: `plan.json` sharedDecision "Namn på miljöns inställningar", this FIS (Architecture Decision) | –
- design-changed: the routes are `/login` (failure state `/login?failed=1`), `/create-account`, `/more`, `/platform-owner/password`, `/access-denied`, `/accounts/bankid/return`, `/not-found`, `/error`; the navigation links to `/my-purchases`, `/my-listings` and `/inbox`, and the Sälj tab also covers `/listings/new` | Stale targets: `plan.json` sharedDecision "Mottagarkonto i Konton …" (`/annonser/ny`), `s02-…` and `s03-…` FIS | –
- design-changed: the proof targets are renamed. TI02 `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions`; TI03 `tests/Presentkort.Tests/Persistence/UnitOfWorkTests.cs#ChangesFromTwoModulesCommitAndRollBackTogether`, `tests/Presentkort.Tests/Persistence/MigrationTests.cs#EmptyDatabaseGetsSchemaAtStartup` and `cmd: dotnet ef migrations has-pending-model-changes --project src/Presentkort.Accounts --startup-project src/Presentkort.Web`; TI04 `tests/Presentkort.Tests/Configuration/AppSettingsTests.cs#ReadFromEnvironmentWithDefaultReservationTimeout` and `#RefusesToStartWithInvalidSettings`; TI05 `tests/Presentkort.E2E/PageChromeTests.cs#TestModeShownOnEveryPage`; TI06 `tests/Presentkort.E2E/LoginTests.cs#CancelledAndFailedLogin` and `#ReturningLoginReachesSameAccount`; TI07 `tests/Presentkort.E2E/LoginTests.cs#InvalidEmailAndAccountWithoutEmail` and `#ReturnsWhereLoginStarted`; TI08 `tests/Presentkort.E2E/MoreTests.cs#MoreLoggedInLoggedOutAndLogout` and `tests/Presentkort.Tests/Accounts/AccountFunctionsTests.cs#CurrentAccountAndAccountById`; TI09 `tests/Presentkort.E2E/PlatformOwnerTests.cs#CorrectAndWrongPassword` and `tests/Presentkort.Tests/Accounts/PlatformOwnerRoleTests.cs#RoleCannotBeReachedWithBankIdAlone`; TI10 `tests/Presentkort.E2E/LoginTests.cs#FirstLoginCreatesAccountAndRequiresEmail` | Stale targets: this FIS (Implementation Tasks) | –

#### Notes

- ASSUMPTION: The test-only page that requires the plattformsägarroll (`/test/platform-owner`) lives in the test host as a startup filter, not in the app, because no plattformsägare page exists before story S03 – story S03's first real page can replace it in scenario S06's proof.
- ASSUMPTION: A logged-in konto without the plattformsägarroll is redirected to an Åtkomst nekad page (`/access-denied`) offering the plattformsägarlösenord; the wireframes have no page for this – a wireframe for it would change one page.
- ASSUMPTION: The BankID order is bound to the browser that started it with a short-lived HttpOnly cookie, so a return address from another browser does not log anyone in – a real BankID integration keeps the same check in the skyddslager.
- ASSUMPTION: The visual style is a dark theme with one accent colour, taken from the PRD's description of `docs/design/Presentkortsapp.pdf` (dark background, tabs, bottom navigation); the PDF itself could not be rendered in this session – a look at the PDF or a design system would change the colour values in `src/Presentkort.Web/wwwroot/app.css` only.
- ASSUMPTION: The architecture test reads IL with Mono.Cecil instead of NetArchTest (ADR-001 names it as an example), because NetArchTest matches dependency names by prefix and would flag public types sharing a prefix with an internal one – a switch back changes only the test.
- ASSUMPTION: `global.json` opts into Microsoft Testing Platform for `dotnet test`, because xunit.v3 4.x no longer runs under VSTest on the .NET 10 SDK – a test framework change would revisit it.
- Each module with tables has an internal design-time factory, used by `dotnet ef` and by the architecture test's table-prefix check, which also fails when a module's DbContext lacks one.
- Blazor HTML-encodes non-ASCII characters in server-rendered markup (`S&#xE4;ljare`); the HTTP test client decodes before matching text.
- NOTICED BUT NOT TOUCHING: `plan.json` sharedDecisions and the FIS for S02–S10 still name Swedish identifiers, settings and routes (`Installningar:PollerIntervall`, `/annonser/ny`, `/betalleverantor/webhook`, `Presentkort.Simulatorer.Betalleverantor`, `Kod:*`); ADR-011 says to translate them through the glossary, and the plan should be revised to say so.
- Review (fixed): a session whose cookie still carried the missing-email claim after the e-postadress was saved in another browser looped between the gate and Skapa konto; the create-account page now re-issues the session cookie. Proof: `tests/Presentkort.Tests/Accounts/EmailGateTests.cs#EmailSavedInAnotherBrowserOpensTheApp`.
- Visual validation (fixed): no focus outline on the page heading that `FocusOnNavigate` focuses, simulator rows no longer shift when selected, and the app bar title is centred above 768 px.
- NOTICED BUT NOT TOUCHING: the "Plattformsägare (aktiv)" row on Mer links to `/platform-owner`, which story S03 builds; until then it shows the not-found page.
- NOTICED BUT NOT TOUCHING: `AccountRepository.SaveEmailAsync` updates by id only, so two concurrent Skapa konto submits could overwrite a just-saved e-postadress; a guard on `Email IS NULL` needs a decision on what the losing request shows.
- NOTICED BUT NOT TOUCHING: `AccountRepository.FindOrCreateAsync` recovers from a unique violation with a second query, which fails inside an outer transaction (PostgreSQL aborts it); the only caller, the BankID return, runs outside one.
- NOTICED BUT NOT TOUCHING: `ModuleBoundaryTests` lists the modules by hand, so a module added later and not listed escapes the boundary checks; the list could be derived from the Web project's references.
- NOTICED BUT NOT TOUCHING: the BankID simulator page links to `/login` for an unknown or finished order, a route Accounts owns, which the architecture test cannot see.
- NOTICED BUT NOT TOUCHING: `/access-denied` offers the plattformsägarlösenord also to a logged-out visitor who types the address; the button leads to Logga in first.
