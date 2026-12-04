# Spärr och borttagen handlare

**Plan**: docs/specs/mvp-tryggt-kop-och-salj/plan.json
**Story-ID**: S09

## Feature Overview and Goal

**Intent**: The plattformsägare must be able to stop a säljare who fuskar, and to stop selling gift cards from a handlare whose villkor no longer allow vidareförsäljning, without touching the money in affärer that have already started.

**Expected Outcomes**:

- [OC01] The plattformsägare spärrar a konto from Konton, an annons, an affär or a reklamation; the konto's aktiva annonser become `borttagen` and the säljare is told why.
- [OC02] A spärrat konto cannot ansöka om mottagarkonto or lägga upp annonser until the spärr is hävd, but still logs in, buys and continues its affärer.
- [OC03] Removing a handlare stops offering it in new annonser and removes its aktiva annonser with a mejl to each säljare; adding it again leaves those annonser `borttagen`.
- [OC04] Reservations and affärer that have started continue, except that a reserverad annons whose betalning then fails or is avbruten ends `borttagen` instead of `aktiv`.


## Required Context

- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr12-spärr` – the acceptance criteria this story delivers.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr11-handlarlista` – the removal and re-add criteria (adding and the duplicate-name rule are story S03's).
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr1-inloggning-med-bankid`, `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr2-ansökan-om-mottagarkonto`, `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr3-lägga-upp-annons` – the spärr criterion of each, which stories S01–S03 left to this story.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#fr13-notifieringar` – the "Annons borttagen av plattformen" row for spärr and borttagen handlare.
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#edge-cases` – the rows "Säljaren spärras eller handlaren tas bort medan annonsen är `reserverad`" and "Köparens konto spärras under en affär".
- `docs/specs/mvp-tryggt-kop-och-salj/prd.md#non-functional-requirements` – the personnummer, kod and plattformsägarroll Security rows and the 360 px Usability row.
- `docs/specs/mvp-tryggt-kop-och-salj/plan.json` – `sharedDecisions` "Mottagarkonto i Konton; spärr och borttagen handlare via applikationstjänst" (the seam this story owns) and "Notifieringar efter commit med dedupliceringsnyckel" (story S04's function this story calls).
- `docs/wireframes/mvp-tryggt-kop-och-salj/` – design contract for the states this story owns: `konton.html`, `sparra-dialog.html`, `sparrat-konto.html`, `ta-bort-handlare-dialog.html`, the Ta bort action and re-add note in `handlarlista.html`, the Spärra säljaren action in `reklamation.html`, the "Konton och spärr" row in `plattformsagare.html`, and the "Borttagen: handlaren har tagits bort från handlarlistan" and "Borttagen: kontot är spärrat" reasons in `min-annons-sald.html`.
- `docs/adrs/ADR-001-modular-monolith.md#decision` – cross-module changes in one transaction through public functions; transaction boundary in the application service.
- `docs/adrs/ADR-002-dotnet-blazor.md#decision` – static SSR by default; Interactive Server allowed on plattformsägare views.
- `docs/adrs/ADR-008-no-outbox-in-mvp.md#decision` – these mejl go after commit, deduplicated per annons and händelsetyp.


## Acceptance Scenarios

- **S01 [OC01,OC04] [runtime] Spärr från Konton tar bort säljarens aktiva annonser (walking path)**
  - **Given** Sara Säljare has two aktiva annonser, one reserverad annons and one såld annons whose affär is in `kod utlämnad`, and a logged-in konto has the plattformsägarroll, at 360 px
  - **When** the plattformsägare opens Konton och spärr, searches "Sara", chooses Spärra, sees "Spärra Sara Säljare?" with "2 aktiva annonser tas bort, och säljaren får mejl." and chooses Spärra
  - **Then** Konton shows Sara Säljare as "Spärrad sedan" today's date with Häv spärr and no Spärra; both aktiva annonser are `borttagen` and gone from the annonslista; Sara's Inkorg holds one mejl per removed annons saying it was removed because the konto is spärrat, with no kod; her Min annons page shows "Borttagen: kontot är spärrat"; the reserverad annons is still reserverad and the affär is still in `kod utlämnad`

- **S02 [OC01] Spärra från en annons, en affär och en reklamation**
  - **Given** the plattformsägare and an annons, an affär and an öppen reklamation whose säljare is Maja Månsson, not spärrat
  - **When** the plattformsägare opens each of the annons page, the affär page and the reklamation page
  - **Then** each offers Spärra säljaren, which opens the same confirmation for Maja Månsson with her current number of aktiva annonser; after confirming on one page, none of the three pages nor Konton offers Spärra for her, and a second submission of the stale confirmation changes nothing and sends no further mejl

- **S03 [OC02] Spärrat konto får inte ansöka eller lägga upp**
  - **Given** a spärrat konto without mottagarkonto, and another spärrat konto with an öppnat mottagarkonto
  - **When** each chooses Sälj and then Lägg upp annons (`/listings/new`), opens Mottagarkonto, and submits the Lägg upp annons form or the ansökan om mottagarkonto directly
  - **Then** Sälj opens Mina annonser as for any konto; Lägg upp annons and Mottagarkonto each show the Spärrat konto page, "Kontot får inte lägga upp annonser" with "Till annonserna", instead of the form or any ansökan; Lägg upp annons never redirects the first to Mottagarkonto; and the direct submissions are refused with no annons and no ansökan stored

- **S04 [OC02,OC04] Spärrat konto loggar in, köper och fortsätter sina affärer**
  - **Given** Karl Köpare is spärrat and is köpare in an affär in `kod utlämnad`, and Sara Säljare is spärrat and is säljare in another affär in `kod utlämnad`
  - **When** Karl logs in with BankID, buys an aktiv annons from another säljare with betalning Lyckas, and bekräftar his earlier affär
  - **Then** the login succeeds, the new affär is created with the kod lämnad ut, his earlier affär gets utbetalning begärd, and Sara's affär still offers its köpare Bekräfta and Reklamera

- **S05 [OC02] Häv spärr**
  - **Given** Sara Säljare is spärrat, has an öppnat mottagarkonto, and two annonser were removed by the spärr
  - **When** the plattformsägare chooses Häv spärr on Konton, and Sara then chooses Sälj and lägger upp a valid annons
  - **Then** Konton lists her without spärr and offers Spärra again, the new annons is `aktiv`, and the two earlier annonser remain `borttagen`

- **S06 [OC03,OC04] [runtime] Ta bort en handlare**
  - **Given** Filmstaden is on the handlarlista with four aktiva annonser from two säljare, one reserverad annons and one såld annons whose affär is in `kod utlämnad`
  - **When** the plattformsägare chooses Ta bort for Filmstaden, sees "Ta bort Filmstaden från handlarlistan?" with "4 aktiva annonser tas bort, och säljarna får mejl." and confirms
  - **Then** Filmstaden is gone from the handlarlista and from the handlare choices in Lägg upp annons, its four aktiva annonser are `borttagen` with "Borttagen: handlaren har tagits bort från handlarlistan", each säljare gets one mejl per removed annons with that reason and no kod, and the reserverad annons and the affär are unchanged

- **S07 [OC03] Borttagen handlare går inte att välja**
  - **Given** Filmstaden has been removed, and a säljare with an öppnat mottagarkonto holds a Lägg upp annons form loaded before the removal
  - **When** the säljare submits it with Filmstaden
  - **Then** the annons is refused at the handlare field and nothing is stored

- **S08 [OC03] En borttagen handlare läggs till igen**
  - **Given** Filmstaden was removed together with its four aktiva annonser
  - **When** the plattformsägare adds a handlare named "Filmstaden"
  - **Then** it is not refused as a duplicate, it is valbar in new annonser again, and the four annonser remain `borttagen`

- **S09 [OC04] Reserverad annons vars betalning inte genomförs blir borttagen**
  - **Given** an annons is reserverad, and then its säljare is spärrat (in a second case: its handlare is removed)
  - **When** the betalsimulator's besked says the betalning misslyckades, and the same besked is delivered again (in a third case: the reservationstid passes and the avbrott is confirmed)
  - **Then** the reservation ends, the annons becomes `borttagen` with the spärr (or handlare) reason instead of `aktiv`, it never appears in the annonslista, and the säljare gets exactly one mejl about it

- **S10 [OC04] Reserverad annons vars betalning hålls kvar blir såld som vanligt**
  - **Given** an annons is reserverad, and then its säljare is spärrat and its handlare removed
  - **When** the betalsimulator's besked says the betalning hålls kvar
  - **Then** the annons is `såld`, the affär is created in `kod utlämnad` with the kod lämnad ut, and no "annons borttagen" mejl is sent

- **S11 [OC01,OC03] Bara plattformsägaren spärrar och tar bort handlare**
  - **Given** a logged-in konto without the plattformsägarroll, and a logged-out visitor
  - **When** each opens the annons page, and requests Konton och spärr, the spärr confirmation, Häv spärr and handlare removal directly
  - **Then** the annons page offers no Spärra säljaren, the logged-in konto is refused and the visitor is sent to Logga in, nothing is spärrat or removed, and no personnummer is shown


## Structural Criteria

- **SC01** Konton (`Presentkort.Accounts`) depends on neither Annonser nor Affär (`Presentkort.Listings`, `Presentkort.Deals`): spärr, häv spärr and handlare removal run in an application service outside Konton that calls Konton's and Annonser's public functions (plan `sharedDecisions`, ADR-001).
- **SC02** Each spärr and each handlare removal commits the spärr (or the handlare's removal) and its annonser's `borttagen` together or not at all, and its mejl are sent only after that commit.


## Scope & Boundaries

### Work Areas
- Konton: spärr on the konto (tidpunkt, hävd tidpunkt) with migration; public functions to spärra, häva and ask whether a konto is spärrat; the "får lägga upp" query and the ansökan om mottagarkonto refuse a spärrat konto.
- Annonser: removal of a säljare's or a handlare's aktiva annonser with a reason; handlare off and back on the list; Lägg upp annons offering and accepting only handlare on the list; the release of a reservation ending in `borttagen`; Min annons reasons.
- Application service `BlockAndMerchantService` for spärr, häv spärr and handlare removal (web host, `Presentkort.Web`), and the release path's mejl.
- Pages: Konton och spärr, spärr confirmation, Spärrat konto, Ta bort handlare confirmation, Spärra säljaren on annons, affär and reklamation pages, the plattformsägare startsida's Konton och spärr row.
- Tests in `tests/Presentkort.Tests` and `tests/Presentkort.E2E`.

### What We're NOT Doing
- Restoring annonser on häv spärr or on re-adding a handlare – FR11 and FR12 keep them `borttagen`.
- Ending or cancelling reservations or affärer at spärr or handlare removal – FR11, FR12 and the edge cases let them continue.
- A mejl on spärr, on häv spärr, or to a köpare – FR13 lists only "Annons borttagen av plattformen", to the säljare.
- A spärr reason text, history or audit log – FR12 and Data Requirements store only tidpunkt and hävd.
- Renaming or editing a handlare – FR11 has add and remove only.


## Architecture Decision

**Approach**: A `BlockAndMerchantService` application service in the web host (`Presentkort.Web`) owns the transaction: it calls Konton (spärra, häva) or Annonser's handlarlista (ta bort) and then Annonser (ta bort aktiva annonser för säljare or handlare, with reason) in one unit of work, then calls story S04's notification function per removed annons after commit. The release of a reservation (story S05's släpp reservation, used by stories S05 and S06) decides `aktiv` or `borttagen` at release time from the current state: säljare spärrat (Konton's query) or handlare off the list. The plan's shared decisions are the decision for this seam, and ADR-010 records them.
**Why this over the floor**: The floor, a Konton function that also removes annonser, is ruled out by the plan's shared decision "Konton beror aldrig på Annonser" and ADR-001's single transaction, which a post-commit event would break.

ASSUMPTION: A reserverad annons's end state is decided from the state at release, not flagged at spärr time, so a spärr hävd before the betalning fails lets the annons return to `aktiv` – a requirement that the spärr at reservation time decides would need a flag on the reservation.


## Constraints & Gotchas

- **Constraint**: Under PostgreSQL's default isolation, a lägga upp committing alongside a spärr or handlare removal can leave a new `aktiv` annons behind – Workaround: spärr and lägga upp both lock the konto row (through Konton's public functions), and handlare removal and lägga upp both lock the handlare row, before reading or writing annonser.
- **Constraint**: Stories S05 and S06 end reservations from the besked handler and the poller – Workaround: both must reach this story's release outcome through story S05's single release function; a second path would leave a spärrat säljare's annons `aktiv`.


## Implementation Plan

### Implementation Tasks

- **TI01** Konton stores a spärr with its tidpunkt and hävd tidpunkt, offers spärra (a no-op for an already spärrat konto), häva and "är spärrat", and story S02's "får lägga upp" query and ansökan om mottagarkonto refuse a spärrat konto.
  - **Verify**: `tests/Presentkort.Tests/Accounts/BlockTests.cs#BlockUnblockAndMayPublish` – spärra twice gives one spärr, "får lägga upp" is false while spärrat with an öppnat mottagarkonto and true after häva, and an ansökan for a spärrat konto is refused with nothing stored.
  - **SATISFIES**: S03, S05

- **TI02** Annonser sets a säljare's or a handlare's `aktiv` annonser to `borttagen` with reason spärr or borttagen handlare (story S04's `RemovalReason` gains `Blocked` and `MerchantRemoved`) and returns them, leaving `reserverad` and `såld` annonser alone; handlarlista removal takes the handlare off the list, re-adding the same name puts it back without restoring annonser, and Lägg upp annons offers and accepts only handlare on the list. Depends on TI01.
  - **Verify**: `tests/Presentkort.Tests/Listings/RemovalTests.cs#RemovesOnlyActiveListingsWithReason` – only aktiva annonser change, each with its reason; `tests/Presentkort.Tests/Listings/MerchantListTests.cs#RemovedMerchantCannotBeChosenAndIsAddedAgain` – scenario S07's refusal and scenario S08's re-add.
  - **SATISFIES**: S07, S08

- **TI03** The application service spärrar, häver and removes a handlare in one transaction and sends one "annons borttagen" mejl per removed annons with its reason after commit. Depends on TI02; follows story S04's notification function.
  - **Verify**: `tests/Presentkort.Tests/Accounts/BlockAndMerchantServiceTests.cs#AllOrNoChangeAndEmailAfterCommit` – a failure injected after the annonser change leaves the spärr and the annonser unchanged and no mejl; a commit gives one mejl per annons with the reason and no kod; `tests/Presentkort.Tests/Architecture/ModuleBoundaryTests.cs#ModulesDependOnlyOnEachOthersPublicFunctions` – still passes, with Konton not referencing Annonser or Affär.
  - **SATISFIES**: SC01, SC02

- **TI04** Ending a reservation makes the annons `borttagen` with the spärr or handlare reason when the säljare is spärrat or the handlare is off the list, and sends the säljare's mejl after commit, for both the misslyckad or avbruten besked and the reservationstid avbrott; a kvarhållen betalning is unaffected. Depends on TI03.
  - **Verify**: `tests/Presentkort.Tests/Deals/ReservationAfterBlockTests.cs#FailedPaymentGivesRemoved` – scenario S09's three cases through the webhook (besked delivered twice) and the poller, with one mejl each; `tests/Presentkort.Tests/Deals/ReservationAfterBlockTests.cs#HeldPaymentGivesDeal` – scenario S10.
  - **SATISFIES**: S09, S10

- **TI05** A spärrat konto opening Lägg upp annons at `/listings/new` (story S02's gate) or the Mottagarkonto page sees the Spärrat konto page from `sparrat-konto.html` before any mottagarkonto redirect or ansökan, Sälj still opens Mina annonser, and direct submissions are refused. Depends on TI01.
  - **Verify**: `tests/Presentkort.E2E/BlockTests.cs#BlockedAccountCannotApplyOrPublish` – every Then clause of scenario S03.
  - **SATISFIES**: S03

- **TI06** Konton och spärr lists konton with namn, personnummer, e-postadress, aktiva annonser, affärer and spärr status, filtered by the search, with Spärra (through the confirmation from `sparra-dialog.html`) or Häv spärr; the plattformsägare startsida links to it with the number spärrade. Depends on TI03.
  - **Verify**: `tests/Presentkort.E2E/BlockTests.cs#BlockFromAccountsRemovesActiveListings` – every Then clause of scenario S01, run against the app on Kestrel with a real PostgreSQL; `tests/Presentkort.E2E/BlockTests.cs#Unblock` – scenario S05.
  - **SATISFIES**: S01, S05

- **TI07** The annons, affär and reklamation pages offer Spärra säljaren to the plattformsägarroll only, opening the same confirmation, and the action is not offered for a spärrat säljare. Depends on TI06.
  - ASSUMPTION: Spärra on an affär targets its säljare, as on the reklamation page – a requirement to spärra the köpare from an affär adds a second action.
  - ASSUMPTION: No wireframe shows the action on the annons and affär pages; it is a link below the page's content like the reklamation page's "Separat åtgärd" – a wireframe for them changes only placement.
  - **Verify**: `tests/Presentkort.E2E/BlockTests.cs#BlockFromListingDealAndComplaint` – scenario S02, including the stale confirmation; `tests/Presentkort.Tests/Accounts/BlockAuthorizationTests.cs#OnlyPlatformOwnerBlocksAndRemovesMerchants` – scenario S11 for every spärr, häv and handlare-removal endpoint.
  - **SATISFIES**: S02, S11

- **TI08** The handlarlista offers Ta bort with the confirmation from `ta-bort-handlare-dialog.html`, counting the handlare's aktiva annonser when it opens. Depends on TI03.
  - **Verify**: `tests/Presentkort.E2E/MerchantListTests.cs#RemoveMerchant` – every Then clause of scenario S06 at 360 px, including the Min annons reason.
  - **SATISFIES**: S06

- **TI09** A spärrat konto logs in, buys and continues its affärer as in scenario S04. Depends on TI01.
  - **Verify**: `tests/Presentkort.E2E/BlockTests.cs#BlockedAccountLogsInBuysAndContinues` – every Then clause of scenario S04.
  - **SATISFIES**: S04


## Discovered Requirements

- **Mottagarkonto seams from story S02** – The ansökan starts in `RecipientAccountPage.ApplyAsync` (`src/Presentkort.Web/Components/Pages/RecipientAccountPage.razor`), which allows it only without mottagarkonto or after a nekat one, through `IPaymentProvider.StartRecipientAccountApplicationAsync`; "får lägga upp" is `IAccounts.MayPublishAsync` (öppnat mottagarkonto). Rationale: the FIS was written before story S02 named them. Interpretation: add the spärr refusal to these two places. Traced from: S02/TI07. Date: 2026-12-04.


## Implementation Observations

#### Notes

- Code names translated to English per ADR-011 (plan sharedDecision "Namn i koden (ADR-011)") before execution; scope unchanged.
