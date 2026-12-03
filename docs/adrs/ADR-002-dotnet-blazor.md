# ADR-002: C# på .NET 10 med Blazor, statisk SSR som standard

## Status
Accepted (2026-12-03)

## Context
MVP:n är en webb som ska fungera i mobilens webbläsare (360 px), på svenska. Den har formulär för annonser, en affärssida, plattformsägarens vyer (handlarlista, reklamationer, spärr) och simulatorer där testaren väljer utfall. Ingen stack var vald (`CLAUDE.md`). Utvecklaren valde Blazor.

## Decision
- C# på .NET 10 (LTS) med ASP.NET Core Blazor Web App.
- Statisk server-side rendering (SSR) är standard. Formulär skickas med enhanced navigation.
- Interactive Server används bara på sidor som tydligt vinner på det, t.ex. plattformsägarens vyer eller simulatorpanelerna.
- Inloggning med BankID, plattformsägarlösenordet och allt annat som sätter cookies är statiska SSR-sidor.
- Ingen htmx: Blazors enhanced navigation täcker samma behov.

## Consequences
- En kodbas och ett språk, utan API-lager. Koden finns aldrig i ett tillstånd på klienten.
- Telefoner håller en uppkoppling (SignalR-krets) bara på de interaktiva sidorna, så skärmlås och deploy slår inte ut huvudflödena.
- Plattformsägarens vyer måste byggas för hand; det finns inget inbyggt admingränssnitt som i Django.
- Sidan som köparen kommer tillbaka till efter betalsimulatorn väntar på ett besked i efterhand. Den behöver uppdateras eller polla tills affären finns. Det planeras i berättelsen för FR6.
- **Reversal**: one-way door. Ett byte av språk eller ramverk innebär att allt skrivs om.

## Alternatives Considered
1. **Python + Django** – rejected av användaren till förmån för Blazor. Django gav minst kod för formulär och plattformsägarvyer tack vare det inbyggda admingränssnittet.
2. **TypeScript (SvelteKit/Next.js)** – rejected: validering, jobb och admin måste sättas ihop själv, och ekosystemet rör sig snabbt.
3. **Kotlin/Java + Spring Boot** – rejected: tyngst uppsättning för en utvecklare.
4. **Interactive Server på alla sidor** – rejected: kretsen tappas på mobilen när skärmen släcks och vid varje deploy, och BankID- och betalflödena lämnar sidan och startar om kretsen.
5. **Interactive WebAssembly/Auto (SPA)** – rejected: stor första nedladdning på mobilen och ett API att skydda.
6. **Floor option – statisk SSR överallt** – rejected som regel: interaktivitet per sida ger bättre upplevelse där den behövs. Standardläget är fortfarande statiskt.

## Implementation Notes
- Render mode sätts per sida (`@rendermode InteractiveServer`), inte globalt.
- Cookie-autentisering med ASP.NET Core. Plattformsägarrollen läggs till genom att cookien utfärdas på nytt från en statisk SSR-sida.
- Svensk kultur (`sv-SE`) för formatering av SEK och datum.

## Project Compliance
Bara webb (`docs/PRODUCT.md`, Non-Goals: native-appar). Svenskt gränssnitt och SEK (Technical constraints).

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR1, FR6, NFR Usability) · ADR-001 · ADR-009
