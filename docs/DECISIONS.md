# Decisions

<!-- One Current ADRs row per ADR, keyed on its ID; the `andthen:decide` skill writes them.
     Status: Proposed | Accepted | Deprecated. A superseded row moves to Superseded; a rejected
     ADR leaves the index, and its file keeps the record. -->

## Current ADRs

| ID | Title | Status | Scope |
|----|-------|--------|-------|
| [ADR-001](adrs/ADR-001-modular-monolith.md) | Modulär monolit med delad transaktion mellan moduler | Accepted | deployment shape and module communication |
| [ADR-002](adrs/ADR-002-dotnet-blazor.md) | C# på .NET 10 med Blazor, statisk SSR som standard | Accepted | language, web framework, rendering |
| [ADR-003](adrs/ADR-003-postgresql.md) | PostgreSQL via EF Core | Accepted | database |
| [ADR-004](adrs/ADR-004-deadline-poller.md) | Tidsgränser via poller i appen över databasen | Accepted | deadlines and background work |
| [ADR-005](adrs/ADR-005-kod-encryption.md) | Koden krypteras med AES-GCM, dubblettkontroll med HMAC | Accepted | storing koden |
| [ADR-006](adrs/ADR-006-payment-simulator-webhook.md) | Betalsimulatorns besked via HTTP till appens egen webhook | Accepted | payment simulator integration |
| [ADR-007](adrs/ADR-007-azure-hosting.md) | Drift i Azure Sweden Central | Accepted | hosting |
| [ADR-008](adrs/ADR-008-no-outbox-in-mvp.md) | Ingen outbox i MVP:n; påminnelsen i samma transaktion | Accepted | notifieringar delivery |
| [ADR-009](adrs/ADR-009-test-stack.md) | Teststack: xUnit, Testcontainers och Playwright | Accepted | testing |
| [ADR-010](adrs/ADR-010-mottagarkonto-sparr-och-skyddslager.md) | Mottagarkonto i Konton, spärr via applikationstjänst och betalleverantörens skyddslager som egen modul | Accepted | mottagarkonto, spärr and payment-provider calls |
| [ADR-011](adrs/ADR-011-engelska-namn-i-koden.md) | Engelska namn i koden, även för domäntermer | Accepted | naming in code |

## Superseded

<!-- Never delete a superseded row: its lineage tells agents why the code is shaped as it is. -->

| Prior Decision | Superseded By | Notes |
|----------------|---------------|-------|

## Still Current

<!-- Load-bearing choices that don't warrant an ADR, one bullet each:
     `- **<Topic>**: <decision + brief rationale>`. State each as it holds now, rewriting or
     deleting it when a later choice changes it; promote a contested one to an ADR. -->

- **Tidpunkter**: Alla tidpunkter lagras i UTC (`timestamptz`; Npgsql tar bara emot UTC). Svensk tid används bara vid visning och för slutet av giltighetsdatumet.
- **Namn i koden**: All kod är på engelska, även domäntermerna, som översätts med kolumnen Code name i `docs/UBIQUITOUS_LANGUAGE.md` (ADR-011). Gränssnittet och dokumentationen är på svenska.

## Pending

<!-- Decisions under discussion, not yet accepted. -->
