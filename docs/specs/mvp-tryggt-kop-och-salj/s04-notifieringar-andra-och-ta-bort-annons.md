# Notifieringar, ändra och ta bort annons

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S04

## Feature Overview and Goal

**Intent**: Every later money flow tells its parties what happened by mejl, so the platform needs one notification seam that delivers each händelse exactly once and never carries the kod; and a seller must be able to keep an aktiv annons correct, or withdraw it, while no buyer can be offered a card that no longer covers the reklamationstid.

**Expected Outcomes**:

- [OC01] Each konto reads its own simulated mejl in Inkorg, newest first with unread marked, and never another konto's.
- [OC02] A händelse gives each recipient exactly one mejl, delivered after the change is saved, and the kod never appears in a mejl or a log.
- [OC03] A seller ändrar pris, saldo, giltighetsdatum or kod of an aktiv annons under the same rules as lägga upp, or tar bort it; an annons that is not aktiv, or not the seller's, cannot be changed or removed.
- [OC04] An aktiv annons whose card no longer covers the whole reklamationstid (N) becomes borttagen without anyone acting, and the seller gets a mejl saying why.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr13-notifieringar` – the händelse table, after-save delivery, no kod, one mejl per händelse; this story sends only the 'Annons borttagen av plattformen' row, for giltighetsdatum.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr4-ändra-och-ta-bort-annons` – the acceptance criteria this story delivers whole.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr5-bläddra-bland-annonser` – only the automatic removal criterion; the rest is story S03's.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr14-testläge-simulatorer-och-inställningar` – the e-postsimulator criterion: every mejl lands in the recipient's inkorg in the app.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the kod Security row (0 occurrences in mejl, logs or other views, checked by a sweeping test) and the Reliability rows for one mejl per händelse and deadlines within 1 minute, also after a restart.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` `sharedDecisions` "Notifieringar efter commit med dedupliceringsnyckel", "Tidsgränser i en gemensam poller" and "Normalisering av koden före HMAC" – the seam this story owns, the poller it registers in, and the duplicate rule a changed kod follows.
- `docs/adrs/ADR-008-no-outbox-in-mvp.md#decision` – no outbox; mejl after commit with a deduplication key; the påminnelse (story S07) is written inside its own transaction.
- `docs/adrs/ADR-004-deadline-poller.md#decision` – one transaction per row, conditional update or `FOR UPDATE SKIP LOCKED`, an index on the deadline column.
- `docs/adrs/ADR-005-kod-encryption.md#decision` – a changed kod is re-encrypted and gets a new HMAC; plaintext only in memory.
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `inkorg.html` (list and tom inkorg), `mejl.html`, `andra-annons.html` (form, field error, the "Dina ändringar sparades." snackbar), `ta-bort-annons-dialog.html`, `min-annons-aktiv.html` (its Ändra and Ta bort actions), `min-annons-sald.html` (only the Reserverad and Borttagen variants, the Borttagen reasons "Borttagen av dig" and "Borttagen: kortet gäller inte längre hela reklamationstiden"), and `mer.html` (only the Inkorg row with its unread count).


## Acceptance Scenarios

- **S01 [OC03] Säljaren ändrar pris och kod på en aktiv annons**
  - **Given** Sara Säljare's aktiv annons for Stadens Bokhandel with saldo 500 kr, pris 420 kr, giltighetsdatum 2027-03-31 and kod `QW7R-2K9M-XP4T`, and N is 10 minutes
  - **When** Sara opens Ändra annons, sets pris to 400 kr and kod to `ZZ11-2233`, and chooses Spara
  - **Then** she is back on Min annons with "Dina ändringar sparades.", the annons is still aktiv with pris 400 kr and kod `ZZ11-2233`, the annonslista shows it at 400 kr in its previous place, and the annons records when it was changed

- **S02 [OC03] Ändringen nekas av samma regler som vid upplägg**
  - **Given** Sara's aktiv annons with saldo 500 kr and N of 10 days
  - **When** she saves Ändra annons with, in turn, pris 600 kr, saldo 0 kr, a giltighetsdatum 3 days ahead, and an empty kod
  - **Then** each time the field is marked with story S03's message for that rule, the other entered values stay in the form, and the stored annons is unchanged

- **S03 [OC03] En ändrad kod som redan finns hos handlaren nekas**
  - **Given** Sara's aktiv annons for Stadens Bokhandel, another aktiv annons for Stadens Bokhandel with kod `ABCD1234`, and a borttagen annons for Stadens Bokhandel with kod `EFGH5678`
  - **When** Sara changes her kod to `abcd-1234 `, then to `efgh-5678`, and separately saves her annons with only a new pris and her kod unchanged
  - **Then** `abcd-1234 ` is refused with "Koden finns redan till salu eller är såld hos den här handlaren." at the kod field, `efgh-5678` is saved, and the pris-only change is saved (an annons never collides with its own kod)

- **S04 [OC03] Handlaren går inte att ändra**
  - **Given** Sara's aktiv annons for Stadens Bokhandel
  - **When** she opens Ändra annons, and separately posts the form with another handlare's id
  - **Then** the page shows Stadens Bokhandel as text with "Handlaren går inte att ändra – ta bort annonsen och lägg upp en ny" and no handlare control, and the posted handlare is ignored

- **S05 [OC03] Säljaren tar bort en aktiv annons**
  - **Given** Sara's aktiv annons for Stadens Bokhandel at 420 kr
  - **When** she chooses Ta bort on Min annons, first chooses Avbryt in the dialog, then chooses Ta bort again and confirms Ta bort
  - **Then** Avbryt leaves it aktiv; after the confirmation she lands on Mina annonser, the annons is borttagen with the reason "Borttagen av dig" on Min annons, it is gone from the annonslista, and no mejl is sent

- **S06 [OC03] En annons som inte är aktiv eller tillhör någon annan går inte att ändra eller ta bort**
  - **Given** Sara's annonser in status reserverad, såld and borttagen, and Karl Köpare logged in
  - **When** Sara opens Ändra annons or posts a change or a removal for each of hers, and Karl opens Ändra annons or posts a change or removal for Sara's aktiv annons
  - **Then** nothing is stored; Sara is sent to Min annons, which offers no Ändra or Ta bort and for the reserverad one says "En köpare håller på att betala. Annonsen kan inte ändras just nu."; Karl gets the app's not-found page and never sees the kod

- **S07 [OC04,OC02] [runtime] En annons som inte längre gäller hela reklamationstiden tas bort**
  - **Given** N is 10 minutes, Sara's aktiv annons for Stadens Bokhandel at 420 kr has giltighetsdatum 2026-12-22, and a reserverad annons of hers has the same giltighetsdatum
  - **When** the clock reaches 2026-12-22 23:49:59 Swedish time, and then 23:50:01, with the deadline poller running
  - **Then** at 23:49:59 both are unchanged; within one poller interval after 23:50:01 the aktiv annons is borttagen with the reason "Borttagen: kortet gäller inte längre hela reklamationstiden" and is gone from the annonslista, the reserverad annons is unchanged, and Sara's inkorg holds one mejl "Annonsen har tagits bort" naming Stadens Bokhandel and the reason, with a link to Min annons; the same happens when the app was stopped at 23:50:01 and starts later

- **S08 [OC01] Inkorgen visar kontots mejl**
  - **Given** Sara has three mejl from 2026-11-15, 2026-12-01 and 2026-12-03, of which the last two are unread, and Karl has none
  - **When** Sara opens Mer, then Inkorg, then the 2026-12-03 mejl; and Karl opens Inkorg
  - **Then** Mer's Inkorg row shows "2 olästa"; Inkorg lists the three newest first with the unread ones marked and the notice that the e-post is simulated; the mejl shows ämne, Från Presentkort, Till `sara@exempel.se`, Skickat in Swedish time, its text and its link, and is read afterwards so Mer shows "1 oläst"; Karl sees "Inga mejl ännu." and Mer shows no count for him

- **S09 [OC01] Inkorg och mejl är privata**
  - **Given** a mejl to Sara, and a logged-out visitor and Karl logged in
  - **When** the visitor opens Inkorg, and Karl opens the address of Sara's mejl
  - **Then** the visitor is sent to Logga in and returns to Inkorg afterwards, and Karl gets the app's not-found page while Sara's mejl stays unread

- **S10 [OC02] Samma händelse ger ett mejl**
  - **Given** a händelse for an annons whose notification has already been delivered to Sara
  - **When** the same händelse is notified again, and separately two notifications with one new key reach Sara at the same moment, and one key is notified to both Sara and Karl
  - **Then** Sara's inkorg holds one mejl per key and Karl's holds his own one, with no error to the caller

- **S11 [OC02] Ett mejl skrivet i en transaktion som rullas tillbaka finns inte**
  - **Given** an open unit of work that changes another module's row
  - **When** a notification is made inside it and the unit of work rolls back, and the same is then done with a commit
  - **Then** after the rollback neither the row change nor the mejl exists and the key is still free; after the commit both exist (story S07's påminnelse relies on this)

- **S12 [OC02] [runtime] Koden syns aldrig i mejl eller logg**
  - **Given** the app logs every category at its most detailed level
  - **When** Sara lägger upp an annons with kod `QW7R-2K9M-XP4T`, ändrar its kod to `ZZ11-2233` once successfully and once to a duplicate, the poller removes another annons of hers with kod `MN45-6789` for giltighetsdatum, and she tar bort the first annons
  - **Then** no inkorg row (ämne, text, länk) and no log line or exception text contains any of those kods as written or normalized


## Structural Criteria

- **SC01** The kod guard of scenario S12 is one reusable test fixture that takes a set of kods and sweeps every inkorg row and every captured log line, so stories S05, S07 and S08 run it over their own flows.
- **SC02** Ändring and borttagning take effect only through an update conditioned on the annons being aktiv and owned by the seller, so a status change committed between page load and save (story S05's reservation) wins and the save stores nothing.


## Scope & Boundaries

### Work Areas
- Notifieringar module (`Presentkort.Notifications`): the public notify function, its deduplication table, and its e-post skyddslager.
- E-post-simulator module (`Presentkort.Simulators.Email`): inkorg storage per konto with read state, the Inkorg (`/inbox`, the tab story S01's navigation already links to) and Mejl (`/inbox/{id}`) pages, and the unread count Konton's Mer reads.
- Konton's Mer page (`Presentkort.Accounts`, `/more`): the Inkorg row.
- Annonser (`Presentkort.Listings`): ändra and ta bort with the borttagen reason, the Ändra annons page (`/my-listings/{id}/edit`), the Ta bort dialog, Min annons's Ändra and Ta bort actions and its Reserverad and Borttagen variants, and the giltighetsdatum deadline handler registered in story S02's poller.
- Test suites: Notifieringar integration tests, the kod guard fixture, E2E tests for Inkorg, Ändra and Ta bort.

### What We're NOT Doing
- Any FR13 mejl except 'annons borttagen' for giltighetsdatum – stories S05, S07, S08 and S09 add theirs through this story's function.
- The Borttagen reasons for spärr and borttagen handlare – story S09 adds them.
- Min annons's Såld variant and its affär section – story S05.
- A mejl when the seller removes the annons – FR13 notifies only removal by the platform.
- Changing the handlare – FR4 forbids it.
- Re-checking mottagarkonto or spärr on ändring – a spärrat konto's aktiva annonser are already borttagen (story S09).
- Outbox, retry of a mejl lost between commit and delivery, or real e-post – ADR-008.
- Deleting mejl, marking mejl unread, or paging the inkorg – no source asks for it, and prototype scale (`docs/PRODUCT.md#proportionality`) keeps inkorger short.


## Architecture Decision

**Approach**: Notifieringar exposes one public function taking mottagarens konto, händelsetyp, dedupliceringsnyckel, ämne, text, länk and länktext. It reserves the (mottagare, nyckel) pair in its own table with an insert that does nothing on conflict and, only when it inserted, looks up the recipient's e-postadress through Konton's public function and delivers through its e-post skyddslager to the e-post-simulator's public deliver function, which stores the mejl in that konto's inkorg. Both writes join the open unit of work when the caller has one (story S07's påminnelse) and otherwise run in their own; every other caller commits its change first and then notifies. Annonser keeps a borttagen reason beside the status, and its deadline handler takes each aktiv annons past the giltighet threshold with a conditional update in its own transaction, commits, then notifies. Code names (ADR-011): the function is `INotifications.NotifyAsync(recipientAccountId, eventType, deduplicationKey, subject, body, link, linkText)`; the deduplication table is `notifications_notification` and the inkorg table `email_simulator_email`, with mejl → `Email` and inkorg → `Inbox`; this story's händelsetyp is `ListingRemoved`; the borttagen reason is stored as `RemovalReason` with `BySeller` ("Borttagen av dig") and `ValidityTooShort` ("Borttagen: kortet gäller inte längre hela reklamationstiden"); the kod guard fixture is `GiftCardCodeGuard` in `tests/Presentkort.Tests/TestHost/`.
**Why this over the floor**: The floor, writing inkorg rows directly from each module, is ruled out by ADR-001 (modules reach each other only through public functions) and by FR13's "Om samma händelse behandlas flera gånger, ska plattformen skicka mejlet en gång", which needs one place that deduplicates.

ASSUMPTION: Deduplication is per (mottagare, nyckel), so one händelse keyed by affär or annons plus händelsetyp reaches buyer and seller once each – a reading that keys on nyckel alone would need a händelsetyp per recipient in every later story.
ASSUMPTION: The caller passes the länktext ("Öppna affären", "Öppna annonsen") with the länk – a fixed label per link target would move it into Notifieringar.


## Constraints & Gotchas

- **Constraint**: The poller tests in scenarios S07 and S12 must move the clock without waiting – Workaround: the deadline handler reads now from story S02's injected `TimeProvider` and passes it as a parameter to its query, never `now()` or `CURRENT_TIMESTAMP` in SQL; the tests replace it with a `FakeTimeProvider` and run a poller pass on demand through story S02's test-only trigger.
- **Constraint**: The giltighet threshold must equal story S03's lägga upp rule (the card holds until the end of giltighetsdatum in Swedish time, compared with N) – Workaround: ändring and the deadline handler call story S03's rule, never a second computation; removal happens when strictly less than N remains, the same boundary at which lägga upp refuses.
- **Constraint**: EF Core logs parameter values only with sensitive data logging, and model binding can log posted form values at Debug – Workaround: sensitive data logging stays off in every environment, and the scenario S12 fixture captures the Trace level so a regression shows.


## Implementation Plan

### Implementation Tasks

- **TI01** Notifieringar's public notify function delivers a mejl to the recipient's inkorg at most once per (mottagare, nyckel), also under concurrent calls, and joins an open unit of work or runs its own, per the Architecture Decision.
  - Pattern: the shared `UnitOfWork` (`Presentkort.Shared.Persistence`) and Konton's `IAccounts.GetAccountDetailsAsync` (name and e-postadress by konto id) from story S01; a unique index on (mottagare, nyckel).
  - **Verify**: `tests/Presentkort.Tests/Notifications/NotificationTests.cs#SameEventGivesOneEmail` – scenario S10's three cases, the concurrent one with two parallel calls on a real PostgreSQL; `tests/Presentkort.Tests/Notifications/NotificationTests.cs#EmailInRolledBackTransactionDoesNotExist` – scenario S11, including that a later notification with the rolled-back key is delivered.
  - **SATISFIES**: S10, S11

- **TI02** The Inkorg and Mejl pages show the logged-in konto's mejl per scenario S08 and the wireframes, mark a mejl read when it is opened, refuse anyone else's, and Mer's Inkorg row shows the unread count. Depends on TI01.
  - ASSUMPTION: An unread count of one reads "1 oläst" – the wireframe shows only the plural.
  - **Verify**: `tests/Presentkort.E2E/InboxTests.cs#InboxShowsAccountsEmail` – scenario S08 at 360 px with mejl seeded through TI01's function; `tests/Presentkort.E2E/InboxTests.cs#InboxAndEmailArePrivate` – scenario S09, including that Sara's mejl is still unread afterwards.
  - **SATISFIES**: S08, S09

- **TI03** The kod guard fixture captures every log category at Trace in the integration host and sweeps captured log lines, exception text and all inkorg rows for a given set of kods, as written and normalized per the shared normalization rule. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Notifications/GiftCardCodeGuardTests.cs#FindsCodeInLogsAndEmail` – the fixture fails when a planted log line or inkorg row contains a kod in either form and passes when none does.
  - **SATISFIES**: SC01

- **TI04** Ändra annons saves pris, saldo, giltighetsdatum and kod of the seller's aktiv annons after story S03's field, giltighet and duplicate checks (the annons itself excluded), re-encrypts a changed kod with a new HMAC, records when it changed, never changes the handlare, and returns to Min annons with the snackbar; Min annons offers Ändra while aktiv.
  - Pattern: story S03's lägga upp form, validation and kod protection.
  - ASSUMPTION: A change does not move the annons in the annonslista, which stays newest-first by when it was created – ordering by last change would make an edited annons look new.
  - **Verify**: `tests/Presentkort.E2E/EditListingTests.cs#SellerChangesPriceAndCode` – scenario S01, the new kod read back on Min annons and the list order unchanged; `tests/Presentkort.Tests/Listings/EditListingTests.cs#EditRefusedBySameRules` – each case in scenario S02 leaves the stored annons unchanged and returns the field's message; `tests/Presentkort.Tests/Listings/EditListingTests.cs#ChangedCodeThatAlreadyExistsRefused` – scenario S03's three cases; `tests/Presentkort.Tests/Listings/EditListingTests.cs#MerchantCannotBeChanged` – scenario S04's posted handlare is ignored; `tests/Presentkort.E2E/EditListingTests.cs#MerchantShownAsText` – scenario S04's page.
  - **SATISFIES**: S01, S02, S03, S04

- **TI05** Ta bort on Min annons opens the confirmation dialog; confirming sets the seller's aktiv annons to borttagen with the reason `BySeller` and returns to Mina annonser, and Min annons shows the Borttagen variant with its reason. Depends on TI04.
  - **Verify**: `tests/Presentkort.E2E/RemoveListingTests.cs#SellerRemovesActiveListing` – scenario S05, including Avbryt, the absence from the annonslista, and an empty inkorg for Sara.
  - **SATISFIES**: S05

- **TI06** Ändring and borttagning apply only through an update conditioned on status aktiv and the seller's ownership; a non-aktiv annons sends its seller to Min annons, and this task builds Min annons's Reserverad variant with no actions (story S05 extends the same page with the Såld variant); another konto gets not-found. Depends on TI04, TI05.
  - **Verify**: `tests/Presentkort.Tests/Listings/EditAndRemoveGuardTests.cs#ListingNotActiveCannotBeChanged` – each status of scenario S06, set in the test's arrange step, refuses ändring and borttagning with nothing stored; `tests/Presentkort.Tests/Listings/EditAndRemoveGuardTests.cs#StatusChangedAfterLoadWins` – a status set to reserverad between loading the form and saving leaves the save without effect; `tests/Presentkort.E2E/EditListingTests.cs#OtherSellersListing` – scenario S06's Karl gets not-found and the page source holds no kod, and Sara's reserverad annons shows the Reserverad text without Ändra or Ta bort.
  - **SATISFIES**: S06, SC02

- **TI07** A deadline handler registered in story S02's poller sets each aktiv annons with less than N left of its giltighetsdatum to borttagen with the reason `ValidityTooShort`, one row per transaction with a conditional update, then notifies the seller with the key annons plus händelsetyp `ListingRemoved`; the giltighet column is indexed. Depends on TI01, TI05.
  - ASSUMPTION: The mejl reads ämne "Annonsen har tagits bort" and text "Din annons för {handlare} ({pris} kr) har tagits bort: kortet gäller inte längre hela reklamationstiden.", with länktext "Öppna annonsen" – a wording from the user replaces the strings.
  - **Verify**: `tests/Presentkort.Tests/Listings/ValidityTests.cs#ListingNotCoveringComplaintPeriodIsRemoved` – scenario S07 with a fake clock on the real host and PostgreSQL: the boundary at 23:49:59 and 23:50:01, the reserverad annons untouched, exactly one mejl with the reason and link after two poller passes, and a host started after the deadline removing it on its first pass.
  - **SATISFIES**: S07

- **TI08** The flows of scenario S12 run under the kod guard and leave no kod in any mejl or log. Depends on TI03, TI04, TI05, TI07.
  - **Verify**: `tests/Presentkort.Tests/Listings/CodeNeverShownTests.cs#EditRemoveAndExpiryLeaveNoCode` – scenario S12's flows run through the app's endpoints and the poller, then TI03's fixture passes for all three kods.
  - **SATISFIES**: S12


## Discovered Requirements

- **Poller API from story S02** – A module registers a deadline handler with `services.AddPollerHandler<THandler>()` (`Presentkort.Shared.Polling`); the handler implements `IPollerHandler.RunAsync(DateTimeOffset now, CancellationToken ct)`, receives the pass's now from the injected `TimeProvider` and claims each row in its own unit of work. Integration tests run a pass with `app.RunPollerPassAsync()` (`tests/Presentkort.Tests/TestHost/PaymentProviderSteps.cs`); `PresentkortApp` sets `Settings:PollerInterval` to one hour, so a test that needs passes in real time sets it itself, and the E2E host runs it every second. Rationale: the FIS was written before story S02 named the seam. Interpretation: use these names; the shared decision "Tidsgränser i en gemensam poller" is unchanged. Traced from: S02/TI01. Date: 2026-12-04.

- **Annonser's surface from story S03** – Listings exposes `IListings` (`src/Presentkort.Listings/IListings.cs`) with `PublishAsync(PublishRequest)` validating FR3 and returning per-field errors keyed by `PublishRequest` property names (messages in `ListingErrors`); a listing has `Status`, `CreatedAt` and `ChangedAt` (UTC), the code is `EncryptedCode` (via `GiftCardCodeProtector` in `Presentkort.Shared.GiftCardCodes`) plus `CodeHmac` under the partial unique index `ix_listings_listing_code_hmac_blocking`. Min annons is `src/Presentkort.Web/Components/Pages/MyListingPage.razor` at `/my-listings/{id}`; it already renders every status of the seller's own listing with its badge, showing the code only while `Active`. Swedish end of day is `SwedishFormat.EndOfDay` and durations `SwedishFormat.Duration` (`Presentkort.Shared.Formatting`). Rationale: this FIS was written before S03 placed them. Interpretation: Ändra reuses PublishAsync's rules (refactor them into one validator rather than duplicating), updates `ChangedAt`, recomputes the HMAC so the duplicate check excludes the listing itself, and the automatic removal sets `Status` to `Removed` through Listings' persistence. Traced from: S03/TI04, S03/TI09. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
