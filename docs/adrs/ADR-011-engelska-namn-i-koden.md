# ADR-011: Engelska namn i koden, även för domäntermer

## Status
Accepted (2026-12-04)

## Context
`docs/DECISIONS.md` (Still Current, "Domäntermer i koden") sade att koden använder de svenska termerna i `docs/UBIQUITOUS_LANGUAGE.md` för domänbegrepp och engelska för tekniska namn. Under bygget av S01 (`docs/specs/mvp-tryggt-kop-och-salj/s01-grund-och-inloggning-med-bankid.md`) beslutade användaren att variabelnamn, konstanter, endpoints, kommentarer och liknande alltid ska vara på engelska, och valde helt engelska namn framför engelska namn med svenska domäntermer.

## Decision
- All kod är på engelska: projekt, namnrymder, typer, medlemmar, variabler, konstanter, kommentarer, test- och filnamn, routes, formulärfält, cookies, inställningsnycklar, tabeller och kolumner.
- Domäntermer översätts med kolumnen **Code name** i `docs/UBIQUITOUS_LANGUAGE.md`; varje term har exakt ett kodnamn. Ett begrepp utan rad i ordlistan får ett kodnamn i den berättelse som inför det, och en term som får en rad får sitt kodnamn samtidigt.
- Gränssnittets texter är fortfarande på svenska (PRD:ns Technical constraints), och dokumentationen följer ordlistans svenska termer.
- Produktnamnet `Presentkort` är ett egennamn och står kvar i lösningens och projektens namn.
- Kodnamn som S01 inför utöver ordlistan: personnummer → `PersonalIdentityNumber`, påminnelsetid → `ReminderLeadTime`, reservationstid → `ReservationTimeout`, testidentitet → `TestIdentity`, plattformsägarlösenord → `PlatformOwnerPassword`, skyddslager → `AntiCorruptionLayer`, inkorg → `Inbox`, testläge → `TestMode`.
- Modulerna heter `Presentkort.Accounts`, `Presentkort.Listings`, `Presentkort.Deals`, `Presentkort.Notifications`, `Presentkort.Simulators.BankId`, `Presentkort.Simulators.PaymentProvider` och `Presentkort.Simulators.Email`; betalleverantörens skyddslager (ADR-010) heter `Presentkort.PaymentProvider`.
- Miljöns inställningar heter `Settings:ComplaintPeriod`, `Settings:ReminderLeadTime`, `Settings:ReservationTimeout`, `PlatformOwner:Password` och `ConnectionStrings:Presentkort`.

## Consequences
- Koden läses utan svenska av den som kan engelska, och ramverkskod och domänkod blandar inte språk.
- Ordlistan blir översättningstabellen mellan dokumenten och koden: ett kodnamn som saknas där är ett fel att rätta i ordlistan, inte i koden.
- Planens delade beslut och de FIS som skrevs före beslutet (S02–S10) nämner svenska namn, till exempel `Installningar:PollerIntervall`, `/annonser/ny`, `/betalleverantor/webhook` och `Presentkort.Simulatorer.Betalleverantor`. De översätts med ordlistan när respektive berättelse körs, och planen bör ändras så att de delade besluten nämner de engelska namnen.
- **Reversal**: two-way door, men dyr: ett byte tillbaka är ett mekaniskt men stort namnbyte i kod, tester och migreringar.

## Alternatives Considered
1. **Engelska namn med svenska domäntermer** (`KontoRepository`, `Settings:Reklamationstid`) – rejected av användaren till förmån för helt engelska namn.
2. **Engelska namn med svenska URL:er** (`/logga-in`, `/annonser/ny`) – rejected: endpoints ska också vara på engelska.
3. **Floor option – svenska domäntermer i koden** (det tidigare beslutet) – rejected av användaren.

## Project Compliance
Ersätter Still Current-noten "Domäntermer i koden" i `docs/DECISIONS.md`. Påverkar inte ADR-001–ADR-010 utom namnen som ADR-010 nämner, vilka nu heter enligt ordlistans kodnamn.

## References
`docs/UBIQUITOUS_LANGUAGE.md` · `docs/DECISIONS.md` · ADR-001 · ADR-010 · `docs/specs/mvp-tryggt-kop-och-salj/plan.json`
