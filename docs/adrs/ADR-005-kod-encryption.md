# ADR-005: Koden krypteras med AES-GCM, dubblettkontroll med HMAC

## Status
Accepted (2026-12-03)

## Context
Koden är en värdehandling som ska lagras krypterad och bara synas för behöriga (PRD, NFR Security). FR3 förbjuder samma kod hos samma handlare i en annons som är `aktiv`, `reserverad` eller `såld`. Kryptering med slumpad nonce går inte att söka på med likhet.

## Decision
- Appen krypterar koden med AES-256-GCM (`System.Security.Cryptography.AesGcm`). Nyckeln kommer ur miljöns hemligheter.
- Varje chiffertext bär ett nyckel-id, så att nyckeln kan bytas.
- En separat HMAC-nyckel ger kolumnen `HMAC(handlare + normaliserad kod)`. Dubblettkontrollen använder den kolumnen, bara bland annonser med de spärrande statusarna.
- Klartexten finns bara i minnet vid utlämning och visning.

## Consequences
- Koden går inte att läsa i databasen eller säkerhetskopior utan nyckeln.
- Dubblettkontrollen fungerar utan att koden avkrypteras.
- Nycklarna måste hanteras: förlorad nyckel betyder förlorade koder, och nyckelbyte kräver omkryptering eller att gamla nyckel-id:n behålls.
- **Reversal**: two-way door. Ett byte av schema kräver omkryptering av lagrade koder.

## Alternatives Considered
1. **ASP.NET Core Data Protection** – rejected: inte i första hand avsett för långtidslagring, nyckelringen måste lagras och skyddas, och dubblettkontrollen behöver ändå en HMAC.
2. **Floor option – bara kryptering av disk hos värden** – rejected: koden kan läsas av alla med databasåtkomst och i säkerhetskopior, vilket inte uppfyller NFR:ns syfte.

## Implementation Notes
- Nycklarna läggs i Azure App Service-inställningar eller Key Vault (ADR-007). I test används genererade nycklar.
- Normalisering före HMAC, t.ex. trimning och versaler, beslutas i berättelsen för FR3.
- Test söker igenom mejl och loggar efter koden (NFR Security).

## Project Compliance
Plattformen hanterar aldrig kortdata eller kundmedel (`docs/PRODUCT.md`, Non-Goals). Koden är presentkortets kod, inte betalkortsdata. GDPR (Regulatory).

## References
`docs/specs/mvp-tryggt-kop-och-salj/prd.md` (FR3, NFR Security, Data Requirements) · ADR-007
