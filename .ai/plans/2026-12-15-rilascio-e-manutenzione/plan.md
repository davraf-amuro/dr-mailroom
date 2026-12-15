# Piano: rilascio dell'avvio dei job di dr-clerk e lavori non urgenti

Data: 2026-12-15
Stato: COMPLETATO
Branch: `plan/avvio-job-clerk` (rilascio) e `plan/manutenzione` (nuovo, in dr-mailroom e dr-mailroom-fe); a fine lavoro solo `main` (preferenza dell'utente)
Richiesta: "dr-clerk a posto, la chiave non importa siamo dentro casa, esito non è competenza, fai anche i non urgenti"

## Fuori dal piano per decisione dell'utente
- Job `fatture` di dr-clerk: confermato funzionante
- Chiave API servita in chiaro da `config.json`: accettata (rete di casa)
- Esito dell'estrazione letto da dr-clerk: non di competenza di dr-mailroom

## Fasi
### Fase 1: rilascio avvio job dr-clerk — [x]
- PR `plan/avvio-job-clerk` → `main` in dr-mailroom e dr-mailroom-fe, merge (merge commit)
- `dotnet ef database update` (migrazione `ClerkJob`, solo colonne nullable e un indice: additiva), **prima** del container
- `.env` di dr-mailroom (non committato): `Mailroom__Clerk__BaseUrl=http://dr-clerk:8080`, `Mailroom__Clerk__ApiKey` = chiave di dr-clerk
- `docker compose up -d --build` nei due repo; verifica: health, log di `ClerkDispatchJob` senza errori

### Fase 2: pacchetti vulnerabili (sub-agente, branch `plan/manutenzione` in dr-mailroom) — [x]
- NU1902/NU1903 su `Microsoft.Bcl.Cryptography`, `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml` (dipendenze indirette): riferimento esplicito alla versione corretta più recente compatibile con .NET 10
- Verifica: `dotnet build` senza NU190x, test verdi, `dotnet list package --vulnerable --include-transitive` vuoto

### Fase 3: bundle del frontend oltre 500 kB (sub-agente, branch `plan/manutenzione` in dr-mailroom-fe) — [x]
- Individuare il chunk grande e dividerlo (route a caricamento differito o `manualChunks`), senza alzare il limite dell'avviso
- Verifica: `npm run build` senza avviso, lint e Vitest verdi

### Fase 4: API raggiungibile dagli altri dispositivi — [x]
- `C:\docker\nginx-proxy\conf.d\spectre.conf`: copia di sicurezza, poi `location /api/` in `mailroom.spectre.local` → `http://dr-mailroom-api:8080`; `nginx -t` prima del reload
- dr-mailroom `docker-compose.yml`: rete esterna `spectre-net` in più (porta 5180 resta: redirect OAuth su localhost)
- `config.json` del FE (non committato): `apiBaseUrl` = `http://mailroom.spectre.local` (stessa origine: niente CORS)
- Documenti: `docs/avvio-e-configurazione.md`, `docs/architettura.md` (limite noto), README/`config.example.json` del FE
- Limite che resta: il collegamento di una casella Gmail si fa solo da questo PC (Google accetta `http` solo su `localhost`)

### Fase 5: merge, rilascio, pulizia — [x]
- PR `plan/manutenzione` → `main` nei due repo, merge, container ricostruiti, branch cancellati (locali e remoti) dopo `rev-list` = 0

## Perimetro negativo
- Non toccherò: dr-clerk, gli altri blocchi di `spectre.conf`, gli altri stack Docker, i dati del database oltre la migrazione

## Criteri di verifica finale
- [x] Migrazione applicata, `ClerkDispatchJob` gira senza errori nel container
- [x] Build backend senza avvisi NU190x; `dotnet list package --vulnerable --include-transitive` senza voci
- [x] `npm run build` senza avviso sui chunk
- [x] `http://mailroom.spectre.local/api/v1/...` risponde tramite il proxy; l'interfaccia funziona con `apiBaseUrl` sul dominio
- [x] Lint, test e EOL puliti in entrambi i repo
- [x] Solo `main` in entrambi i repo, allineato al remoto

## Esito

- Verifica finale (sub-agente opus, sola lettura): "Piano verificato".
- Scostamento voluto: `config.example.json` e README del frontend restano su `http://localhost:5180`, il valore per lo sviluppo. Il valore per il container dietro il proxy (`http://mailroom.spectre.local`) è documentato in `docs/sviluppo.md` e `docs/container.md` del frontend.
- Limite residuo: il collegamento di una casella Gmail funziona solo dal PC (redirect URI `localhost:5180`).
