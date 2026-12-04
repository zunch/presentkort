# Mottagarkonto via betalsimulatorn

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S02

## Feature Overview and Goal

**Intent**: A seller can only be paid through the betalleverantör's mottagarkonto, and the betalleverantör answers in besked that come afterwards, possibly more than once, so the platform needs a skyddslager and a simulator that exercise that asynchronous, repeated delivery before any money flow depends on it.

**Expected Outcomes**:

- [OC01] A seller applies for a mottagarkonto in the betalsimulator, and once the betalleverantör has opened it the platform lets the seller lägga upp.
- [OC02] A nekat or avbruten ansökan is shown as such, and the seller can apply again.
- [OC03] The mottagarkonto's status changes once per besked and only from the latest ansökan, however many times or however late a besked arrives, also after a restart.
- [OC04] Testers see every besked the betalsimulator has sent to the platform and can send any of them again.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr2-ansökan-om-mottagarkonto` – the acceptance criteria this story delivers, except the spärr criterion (story S09).
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the mottagarkonto criterion and "skicka samma besked mer än en gång".
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the two Reliability rows (idempotent besked; tidsgränser within 1 minute, also after a restart) and the 360 px Usability row.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json#sharedDecisions` – the entries naming story S02: mottagarkonto in Konton (with the gate on Lägg upp annons), betalleverantörens skyddslager och besked, tidsgränser i en gemensam poller, and namn på miljöns inställningar.
- `docs/adrs/ADR-004-deadline-poller.md#decision` – BackgroundService, one transaction per row, conditional UPDATE or `FOR UPDATE SKIP LOCKED`, interval per environment.
- `docs/adrs/ADR-006-payment-simulator-webhook.md#decision` – besked queued in the simulator's table, delivered by HTTP POST to the app's webhook, antiforgery exemption, own base URL.
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `mottagarkonto.html` (all four states), `betalsimulator-mottagarkonto.html`, `betalsimulator-besked.html`, and `mer.html`'s Mottagarkonto row and Testverktyg section. Page chrome per `page-inventory.md#shared-navigation-and-page-chrome`.


## Acceptance Scenarios

- **S01 [OC01] [runtime] Ansökan öppnas hela vägen**
  - **Given** Sara Säljare is logged in without a mottagarkonto, the app runs on Kestrel against a real PostgreSQL, and the browser is 360 px wide
  - **When** she opens Mottagarkonto from Mer, sees "Skaffa ett mottagarkonto", chooses Ansök hos betalleverantören, sees "Sökande: Sara Säljare" under the header "Simulator: Betalleverantör", enters bankkonto `8327-9, 123 456 789-0` and chooses Öppnat
  - **Then** she is back on Mottagarkonto, which shows "Ansökan pågår" until the poller has delivered the besked over HTTP to the app's webhook and then "Mottagarkontot är öppnat" with Lägg upp annons; Mer shows Mottagarkonto with status Öppnat, and Konton reports that the konto får lägga upp

- **S02 [OC01] Ansökan pågår erbjuder ingen ny ansökan**
  - **Given** Sara's latest ansökan has status ansökt
  - **When** she opens Mottagarkonto, opens Lägg upp annons at `/listings/new`, and opens Mer
  - **Then** Mottagarkonto shows "Ansökan pågår" and "Betalleverantören behandlar din ansökan." with no Ansök action, `/listings/new` sends her to Mottagarkonto, Mer shows status Väntar, and Konton reports that the konto inte får lägga upp

- **S03 [OC02] Nekat mottagarkonto och ny ansökan**
  - **Given** Sara has applied and chosen Nekat in the betalsimulator
  - **When** the besked has been delivered and she opens Mottagarkonto
  - **Then** it shows "Betalleverantören nekade mottagarkontot." with Ansök igen, Mer shows status Nekat, the konto inte får lägga upp, and Ansök igen opens a new ansökan in the betalsimulator that can end Öppnat

- **S04 [OC02] Avbruten ansökan lämnar inget mottagarkonto**
  - **Given** Sara has started an ansökan
  - **When** she chooses Avbryt ansökan in the betalsimulator and the besked has been delivered
  - **Then** Mottagarkonto shows "Skaffa ett mottagarkonto" with Ansök hos betalleverantören again, Mer shows status Ej öppnat, and no mottagarkonto exists for the konto

- **S05 [OC03,OC04] Samma besked två gånger behandlas som ett**
  - **Given** Sara's "Mottagarkonto öppnat" besked has been delivered once
  - **When** a tester chooses Skicka igen on it in the besked list, and separately the same besked is posted to the webhook twice at the same time
  - **Then** the list shows Skickat "2 gånger" after the next delivery, both deliveries are acknowledged, the besked is recorded as processed once, and the mottagarkonto's status and ansökan are unchanged by the repeats

- **S06 [OC03] Besked för en äldre ansökan ignoreras**
  - **Given** Sara's first ansökan was nekat and her new ansökan has status ansökt
  - **When** the nekat besked for the first ansökan is sent again, and an öppnat besked referring to the first ansökan arrives
  - **Then** both are acknowledged and ignored: the new ansökan stays ansökt and the konto inte får lägga upp

- **S07 [OC03] [runtime] Köat besked levereras efter omstart**
  - **Given** the betalsimulator has a besked with status Köat because the webhook could not be reached, and the app is stopped
  - **When** the app starts
  - **Then** the besked is delivered and processed within one poller interval of the start, and the list shows it as Levererat; a delivery the webhook does not acknowledge leaves it Köat and the next interval tries again

- **S08 [OC04] Beskedlistan**
  - **Given** a logged-in konto, and besked of several types and statuses in the betalsimulator
  - **When** it opens Mer, chooses "Simulator: besked från betalleverantören", and then chooses the filter Mottagarkonto
  - **Then** the page "Besked till plattformen" under the header "Simulator: Betalleverantör" lists every besked newest first with typ, referens, skapat, skickat (antal gånger), status Köat or Levererat and Skicka igen; the filter Mottagarkonto shows only mottagarkonto besked, Alla shows all again, and "Tillbaka till appen" returns to Mer

- **S09 [OC01] Utloggad besökare skickas till inloggningen**
  - **Given** a logged-out visitor
  - **When** the visitor opens Mottagarkonto or Lägg upp annons at `/listings/new` by its address
  - **Then** the visitor is sent to Logga in and, after the BankID login of a konto without mottagarkonto, lands on Mottagarkonto in both cases (story S01's return address, then the gate on `/listings/new`)

- **S10 [OC03] Ogiltigt besked och okänd referens**
  - **Given** the app's webhook for the betalleverantör
  - **When** it receives a body that is not a besked in the betalleverantör's format, and separately a well-formed besked whose referens matches no ansökan
  - **Then** the first is rejected with a client error and the second is acknowledged, and neither changes any mottagarkonto


## Structural Criteria

- **SC01** Module boundaries hold: the betalleverantör's skyddslager reaches the betalsimulator only through the simulator's public start-ansökan function and the webhook's HTTP besked, the betalsimulator references no Konton type, and Konton references neither (ADR-001, `plan.json#sharedDecisions`); the architecture test covers every module this story adds.
- **SC02** The bankkonto stays at the betalleverantör: it is stored only in the betalsimulator's tables, never in Konton's or the skyddslager's, and never written to a log (PRD `#data-requirements`).
- **SC03** The poller claims each row with a conditional UPDATE or `FOR UPDATE SKIP LOCKED` and handles it in its own transaction, so two pollers running at once never deliver the same queued besked in the same pass, and one registered handler's failure does not stop the others (ADR-004); handlers read now from the injected `TimeProvider` and pass it to every deadline or race query, never the database's clock.
- **SC04** The new tables come only from EF Core migrations in source with each module's own history table, with no pending model changes, an index on the column the poller queries, and a unique besked-id in the skyddslager's processed table.


## Scope & Boundaries

### Work Areas
- Poller: the BackgroundService, handler registration, the interval setting, the `TimeProvider` registration and the test-only trigger for one pass, in the shared host seam.
- Betalsimulator module: ansökan and besked tables, public start-ansökan function, ansökan page, besked list with filters and Skicka igen, delivery handler.
- Betalleverantörens skyddslager: webhook endpoint, besked format, deduplication, translation to Konton.
- Konton: mottagarkonto status per ansökan, the public "får lägga upp" query and the functions the skyddslager calls.
- Web host: Mottagarkonto page, the gate and placeholder at `/listings/new`, Mer's Mottagarkonto row and Testverktyg section, settings binding.
- Test projects: integration tests for poller, webhook, delivery and Konton; Playwright tests at 360 px; the architecture test.

### What We're NOT Doing
- The spärr gate on ansökan and on lägga upp – story S09 adds it to Konton's "får lägga upp" query and to Mottagarkonto.
- The lägg upp annons form at `/listings/new` – story S03 replaces this story's placeholder there with the form, behind this story's gate.
- The Sälj tab and Mina annonser – Sälj always opens Mina annonser, which story S03 builds; only Lägg upp annons is gated.
- Betalning, utbetalning, återbetalning and avbrott besked – stories S05–S08 add their besked types to the same simulator, list and skyddslager; the list's other filter chips stay empty until then.
- Deadline handlers for reservation, reklamationstid, påminnelse and giltighetsdatum – stories S04, S06 and S07 register them in this poller.
- Mer's Inkorg row and any mejl about the mottagarkonto – story S04, and FR13 has no mottagarkonto event.
- Webhook signature verification – ADR-006 defers it to the live theme.
- Changing or closing an öppnat mottagarkonto, or showing the bankkonto in the app – FR2 asks for neither, and the bankkonto stays at the betalleverantör.


## Architecture Decision

**Approach**: The betalsimulator is the module `Presentkort.Simulators.PaymentProvider`, which stores each ansökan with its bankkonto and queues one besked per chosen outcome with a unique besked-id; a delivery handler registered in a generic poller POSTs queued besked as JSON to the URL in the required setting `PaymentProviderSimulator:WebhookUrl` (the app's own address + `/payment-provider/webhook`; startup refuses without it, as story S01's settings do). The skyddslager is its own module `Presentkort.PaymentProvider` that owns the webhook endpoint `/payment-provider/webhook` and a processed-besked table, starts an ansökan through the simulator's public function the way a real provider's onboarding API is called, and in one unit of work records the besked-id and calls Konton's public function for the referenced ansökan. Konton keeps one row per ansökan (provider reference, status, time) and treats the newest as the konto's mottagarkonto. The poller waits in real time with `Settings:PollerInterval`, default 15 seconds; handlers read now from an injected `TimeProvider` (`TimeProvider.System`, which story S01's host already registers as a singleton, `FakeTimeProvider` in tests) and pass it as a parameter to every deadline or race query, never `now()` or `CURRENT_TIMESTAMP` in SQL; tests run one poller pass on demand through a test-only trigger. The Lägg upp annons address `/listings/new` is gated here: logged out → Logga in, no öppnat mottagarkonto → Mottagarkonto, otherwise a placeholder story S03 replaces with the form. Code names this story introduces (ADR-011): besked → `ProviderMessage`, ansökan om mottagarkonto → `RecipientAccountApplication`, bankkonto → `BankAccount`, the Mottagarkonto page → `/recipient-account`, the betalsimulator's pages under `/simulator/payment-provider` (as story S01's `/simulator/bankid`), and the outcomes öppnat, nekat, avbruten → `Opened`, `Denied`, `Cancelled` with ansökt → `Applied`; tables take the prefixes `payment_provider_` and `payment_provider_simulator_`.
**Why this over the floor**: The floor, an in-process call from the simulator straight into Konton, is ruled out by ADR-006 ("Pollern … skickar beskedet som HTTP POST till appens webhook-ändpunkt") and the shared decision that later stories add their besked types to this skyddslager; a skyddslager inside Konton is ruled out because the same skyddslager must call Affär (stories S05–S08), and ADR-001 forbids Konton depending on it.
**Flow**:
1. Mottagarkonto's Ansök (static SSR post) asks the skyddslager to start an ansökan: the simulator creates it with the seller's namn and returns its reference and page address; Konton records the ansökan as ansökt; the seller is redirected to the simulator.
2. The seller enters the bankkonto and chooses an outcome; the simulator stores it, queues the besked and redirects to Mottagarkonto.
3. The poller's delivery handler claims queued besked, POSTs each, and marks it Levererat on a 2xx response, counting the delivery.
4. The webhook deduplicates on besked-id and, in the same transaction, passes the outcome to Konton, which ignores it unless the reference is the konto's newest ansökan.


## Constraints & Gotchas

- **Constraint**: The delivery handler POSTs over HTTP, but the integration suite's `WebApplicationFactory` serves on an in-memory TestServer – Workaround: in that suite, give the delivery handler's named HttpClient the server handler of story S01's `PresentkortApp`; the Playwright suite runs on story S01's Kestrel host `E2EApp`. ASSUMPTION: `E2EApp` already picks a free port for `UseKestrel(port)`; it also passes that port to `PaymentProviderSimulator:WebhookUrl`, since the webhook URL is required at startup – a webhook URL resolved after start would make the setting optional.
- **Constraint**: A test waiting on the poller would be slow at the 15-second default – Workaround: integration tests run a pass on demand through the test-only trigger; the Playwright suite sets `Settings:PollerInterval` to about one second and waits for the page state with a timeout, never a fixed sleep.
- **Constraint**: The webhook receives a POST from no browser form – Workaround: exempt only that endpoint from antiforgery (ADR-006).


## Implementation Plan

### Implementation Tasks

- **TI01** A poller BackgroundService runs every registered handler at startup and then every `Settings:PollerInterval` in real time, isolating each handler's failure; modules register handlers through one public registration function; handlers read now from the `TimeProvider.System` singleton story S01's host registers and pass to their queries, and a test-only trigger runs one pass on demand.
  - **Verify**: `tests/Presentkort.Tests/Poller/PollerTests.cs#RunsRegisteredHandlersAtStartAndEveryInterval` – a test handler runs right after start and again after one interval, and a throwing handler leaves the other running; the interval defaults to 15 seconds when unset; with a `FakeTimeProvider` registered, the handler receives the faked now, and the test-only trigger runs one pass without waiting for the interval.
  - **SATISFIES**: SC03

- **TI02** The betalsimulator module stores ansökningar (reference, sökande namn, bankkonto, outcome) and queued besked (besked-id, typ, referens, skapat, number of deliveries, status), created by its own migrations, and offers the public start-ansökan function. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Persistence/MigrationTests.cs#EmptyDatabaseGetsSchemaAtStartup` – extended to the new modules' tables and the poller index; `cmd: dotnet ef migrations has-pending-model-changes --project src/Presentkort.Simulators.PaymentProvider --startup-project src/Presentkort.Web` – no pending changes.
  - **SATISFIES**: SC04

- **TI03** Konton keeps the mottagarkonto per ansökan and offers public functions to record a new ansökan as ansökt, apply an outcome (öppnat, nekat, avbruten) for a reference, read the konto's current status, and answer "får lägga upp" (öppnat; story S09 adds the spärr).
  - **Verify**: `tests/Presentkort.Tests/Accounts/RecipientAccountTests.cs#StatusFollowsLatestApplication` – each outcome gives the status and "får lägga upp" of scenarios S01–S04, an avbruten ansökan leaves no mottagarkonto, and an outcome for an older reference changes nothing (scenario S06).
  - **SATISFIES**: S06, SC04

- **TI04** The skyddslager's webhook accepts besked in the betalleverantör's JSON format, records each besked-id once in its processed table in the same transaction as the Konton call, acknowledges repeats and unknown references, and rejects malformed bodies. Depends on TI03.
  - **Verify**: `tests/Presentkort.Tests/PaymentProvider/WebhookTests.cs#SameMessageTwiceIsProcessedOnce` – sequential and concurrent duplicates are both acknowledged and processed once (scenario S05's webhook half); `tests/Presentkort.Tests/PaymentProvider/WebhookTests.cs#MessageForOlderApplicationIsIgnored` – scenario S06 through the webhook; `tests/Presentkort.Tests/PaymentProvider/WebhookTests.cs#InvalidMessageRejectedAndUnknownReferenceAcknowledged` – scenario S10.
  - **SATISFIES**: S05, S06, S10, SC04

- **TI05** The betalsimulator's delivery handler, registered in the poller, POSTs each queued besked to `PaymentProviderSimulator:WebhookUrl`, marks it Levererat and counts the delivery on a 2xx response, and leaves it Köat otherwise. Depends on TI01, TI02, TI04.
  - **Verify**: `tests/Presentkort.Tests/Simulators/MessageDeliveryTests.cs#QueuedMessageDeliveredAfterStart` – scenario S07: a besked queued before the host starts is processed within one interval, and a non-2xx response leaves it Köat until a later pass succeeds; `tests/Presentkort.Tests/Poller/PollerTests.cs#TwoPollersNeverTakeTheSameRow` – two delivery passes run at once deliver each queued besked once.
  - **SATISFIES**: S07, SC03

- **TI06** The betalsimulator's ansökan page shows the sökande's namn, takes a bankkonto and offers Öppnat, Nekat and Avbryt ansökan; choosing one stores it, queues one besked and returns to Mottagarkonto, and a second choice on the same ansökan is refused. Depends on TI02.
  - ASSUMPTION: The bankkonto is accepted when it holds a clearingnummer and a kontonummer of digits with optional spaces, commas and dashes, since it is påhittat and never leaves the simulator – a stricter rule from the user changes one validator.
  - ASSUMPTION: Avbryt ansökan reaches the platform as a besked like the other outcomes, so it follows the same idempotency and stale rules – a provider that only redirects back would move it to the return path.
  - **Verify**: `tests/Presentkort.Tests/Persistence/BankAccountTests.cs#BankAccountOnlyInSimulatorTables` – after an ansökan with a distinctive bankkonto, no text column outside the betalsimulator's tables and no captured log line contains it.
  - **SATISFIES**: S04, SC02

- **TI07** Mottagarkonto shows the four states of `mottagarkonto.html` from Konton's current status, starts a new ansökan through the skyddslager from the Inget and Nekat states, and while ansökt reloads itself until the besked has been processed and offers "Fortsätt hos betalleverantören" back to that same open ansökan. Depends on TI03, TI06.
  - ASSUMPTION: The ansökt state links back to the open ansökan in the simulator, so a tester who left the simulator without choosing is not stuck in ansökt – a rule that an abandoned ansökan expires or may be replaced would change this state.
  - ASSUMPTION: The ansökt state refreshes itself every few seconds on the static SSR page (ADR-002) – story S05's choice for "väntar på besked" may replace it.
  - **Verify**: `tests/Presentkort.E2E/RecipientAccountTests.cs#PendingApplicationOffersNoNewApplication` – scenario S02; `tests/Presentkort.E2E/RecipientAccountTests.cs#DeniedAndApplyAgain` – scenario S03; `tests/Presentkort.E2E/RecipientAccountTests.cs#CancelledApplicationLeavesNoRecipientAccount` – scenario S04.
  - **SATISFIES**: S02, S03, S04

- **TI08** Lägg upp annons at `/listings/new` sends a logged-out visitor to Logga in, a konto that inte får lägga upp to Mottagarkonto, and shows one that får lägga upp a placeholder story S03 replaces with the form; Mer shows the Mottagarkonto row with status Ej öppnat, Väntar, Nekat or Öppnat, and the Testverktyg section linking to the besked list. Depends on TI07.
  - ASSUMPTION: The Mottagarkonto badge for a nekat ansökan reads "Nekat", which the wireframe's list of examples leaves out – a different word changes one label.
  - **Verify**: `tests/Presentkort.E2E/RecipientAccountTests.cs#PublishRequiresLoginAndRecipientAccount` – scenario S09 entering through the Mottagarkonto and `/listings/new` addresses and `/listings/new`'s redirect in scenario S02; Mer's statuses are asserted in the scenario S01–S04 tests.
  - **SATISFIES**: S09, S02

- **TI09** The besked list "Besked till plattformen" shows every besked newest first with the filter chips Alla, Betalning, Mottagarkonto, Utbetalning and Återbetalning, and Skicka igen queues exactly the same besked (same besked-id) for another delivery. Any logged-in konto reaches it from Mer. Depends on TI05.
  - **Verify**: `tests/Presentkort.E2E/MessageListTests.cs#ListFilterAndSendAgain` – scenario S08, and scenario S05's Skicka igen half: Skickat reads "2 gånger" after the next delivery and Mottagarkonto is unchanged.
  - **SATISFIES**: S08, S05

- **TI10** The architecture test covers the skyddslager and betalsimulator modules and enforces SC01's references. Depends on TI04, TI06.
  - **Verify**: `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions` – passes with the skyddslager module `Presentkort.PaymentProvider` added to its hand-written module list (story S01 already lists `Presentkort.Simulators.PaymentProvider`); a temporary reference from the betalsimulator to a Konton type makes it fail (checked once, then removed).
  - **SATISFIES**: SC01

- **TI11** The Playwright suite runs scenario S01 at 360 px against the app on Kestrel with a Testcontainers PostgreSQL, with the besked travelling through the real poller and webhook and nothing doubled. Depends on TI07, TI08, TI09.
  - **Verify**: `tests/Presentkort.E2E/RecipientAccountTests.cs#ApplicationOpenedAllTheWay` – every Then clause of scenario S01, with "får lägga upp" checked through Konton's public function and the besked shown as Levererat in the besked list.
  - **SATISFIES**: S01


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
- ASSUMPTION: Mottagarkonto's back arrow and active tab point to Mer (`/more`), the entry point this story builds, instead of the wireframe's Mina annonser, which does not exist until story S03 – story S03 may repoint the back arrow to `/my-listings`.
- ASSUMPTION: "Fortsätt hos betalleverantören" reads the simulator page address from the skyddslager's own table `payment_provider_started_application`, recorded when the ansökan starts, because SC01 allows the skyddslager no other simulator function than start-ansökan – a provider API that regenerates onboarding links would replace the table.
- ASSUMPTION: An outcome changes the ansökan only while it is the konto's newest and still ansökt, so a besked is final once applied – a provider that can reverse an outcome would relax the second condition.
- ASSUMPTION: The webhook rejects a besked type it does not know with 400, like any other body outside the format; stories S05–S08 add their types to `ProviderMessageWebhook` and `ProviderMessageType` – a provider adding types unannounced would make unknown types an acknowledged no-op.
- ASSUMPTION: Nekat, like Öppnat, requires a valid bankkonto in the simulator; Avbryt ansökan requires none – a simulator that lets Nekat pass without one changes one condition in `RecipientAccountApplicationPage`.
- ASSUMPTION: The besked list requires a logged-in konto (logged out → Logga in) and is open to a konto without e-postadress like the other simulator pages – "any logged-in konto reaches it from Mer" read as a login requirement.
- ASSUMPTION: The ansökt state reloads itself through `wwwroot/reload.js`, which re-arms on every enhanced navigation from a `data-reload-after` marker, instead of a meta refresh, which an enhanced navigation away would not cancel – story S05's "väntar på besked" can reuse the marker.
- ASSUMPTION: The poller's first pass waits for `ApplicationStarted`, so the delivery handler's first POST reaches a listening server – a handler that must run before the server starts would need its own hook.
- Test host: `PresentkortApp` sets `Settings:PollerInterval` to one hour so integration tests run passes only through `RunPollerPassAsync()` (`tests/Presentkort.Tests/TestHost/PaymentProviderSteps.cs`); its `Webhook` probe can fail or delay the simulator's calls and records the bodies that reached the platform; `Logs` keeps every log line. The E2E host sets the interval to one second and the webhook URL to its Kestrel port.
- Architecture test: besides SC01's rules it forbids Deals, Listings and Notifications from referencing the skyddslager (ADR-010) and any simulator from referencing a platform module, and flags a table carrying another module's longer prefix (`payment_provider_` is the start of `payment_provider_simulator_`). Falsified once with a temporary `typeof(Presentkort.Accounts.RecipientAccountStatus)` in the simulator ("Presentkort.Simulators.PaymentProvider references Presentkort.Accounts, which it must not depend on."), then removed.
- Falsified once each, then restored: without the "newest ansökan" clause `RecipientAccountTests#StatusFollowsLatestApplication` fails (line 51, two open ansökningar); without `FOR UPDATE SKIP LOCKED` `PollerTests#TwoPollersNeverTakeTheSameRow` fails (12 deliveries, expected 6).
- Docs: `CLAUDE.md` full tier runs the migration check for the two new modules; `docs/UBIQUITOUS_LANGUAGE.md` gains ansökan om mottagarkonto, besked and bankkonto with their code names (ADR-011).
- Open review notes (Routing: Note): `src/Presentkort.Simulators.PaymentProvider/PaymentProviderSimulator.cs` `ListMessagesAsync` loads every besked and filters the category in memory, which is fine at prototype scale and worth a query filter once stories S05–S08 add types. Route strings such as `/recipient-account`, `/login` and `/simulator/payment-provider/messages` repeat as literals across modules. The simulator's ansökan page needs no login, so anyone with its unguessable link can choose the outcome. The architecture test lets the skyddslager use any public simulator type, not only `IPaymentProviderSimulator` and `RecipientAccountApplicationStarted`, so an allow-list would tighten SC01.
- Visual notes (P4, not fixed): a Köat besked whose deliveries all failed reads "0 gånger", because Skickat counts acknowledged deliveries. The reference is 12 px in the 360 px cards. Nekat adds a "Mottagarkonto" h1 that the wireframe lacks. The wireframe's icon and logo placeholders are not drawn.
- Reviewed: A fresh reviewer ran `andthen:review --quick --fix` with the code lens. It found the architecture test missing the Konton → betalsimulator rule (F1, fixed, then proved to fail on a deliberate break). It also flagged the Domain Map's missing Betalleverantör → Konton row (F2, fixed as a tidy). F3–F6 stay open as the notes above. Visual validation captured 360 and 1280 px and judged every view a pass, with no P1 or P2. It found one P3, the Skapat and Skickat columns wrapping at 1280 px, which was fixed with `white-space: nowrap` and both suites re-run green; that view was not recaptured. Four P4 notes stay open.
