# Piano: correzione documentazione e tag 0.3.0

Data: 2026-12-15
Stato: IN CORSO
Branch: plan/doc-0-3-0 (approvato, in entrambi i repo)
Richiesta: "dr-professor deve correggere la documentazione poi tag minor e push"

## Scope

- dr-mailroom: `README.md`, `docs/*.md` tracciati (esclusi `docs/*-wiki.md`, ignorati e con segreti)
- dr-mailroom-fe: `README.md`, `docs/*.md`
- Tag annotato `0.3.0` (minor dopo `0.2.2`) su `main` in entrambi i repo, push di main e tag

## Fuori scope

- Codice applicativo, configurazioni, `.env`, `config.json`, `spectre.conf`
- `docs/*-wiki.md` (locali, ignorati da git)
- Release GitHub (solo tag)

## Fasi

### Fase 1: revisione doc dr-mailroom con /dr-professor — [x]
Dipende da: — | Modello: sessione (sub-agente)
Allinea la doc ai cambi dal tag 0.2.2 (`git log 0.2.2..main`): avvio job dr-clerk, log Graylog, retry SQL, pin pacchetti, accesso via nginx-proxy. Corregge incoerenze, refusi, versioni/firme in fondo, link rotti.

### Fase 2: revisione doc dr-mailroom-fe con /dr-professor — [x]
Dipende da: — | Modello: sessione (sub-agente)
Stesso lavoro sui cambi `0.2.2..main` del FE (selezione job dr-clerk, stato nel dialogo allegati, bundle ECharts, proxy).

### Fase 3: gate, merge e tag — [ ]
Dipende da: 1, 2
Lint BE (`dotnet format` ×3) e FE (`npm run lint`) con exit code citato, controllo EOL; commit sul branch, PR → main, merge; `git tag -a 0.3.0` su main, push del tag; cancellazione del branch dopo `rev-list` = 0.

### Fase 4: verifica finale — [ ]
Sub-agente opus isolato: piano + diff della doc.

## Criteri di verifica

- [ ] Doc coerente con il codice di `main` (nessun riferimento superato, firme di revisione aggiornate)
- [ ] Nessun segreto nei file committati
- [ ] Lint ed EOL puliti in entrambi i repo
- [ ] Tag `0.3.0` su `main` e su `origin` in entrambi i repo
- [ ] Solo `main` in entrambi i repo
