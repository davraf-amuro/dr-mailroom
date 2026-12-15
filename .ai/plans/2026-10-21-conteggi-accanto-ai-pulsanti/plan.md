# Piano: conteggi accanto ai pulsanti di eliminazione
Data: 2026-10-21
Stato: COMPLETATO
Approvazione: utente, 2026-10-21 (ExitPlanMode); deploy Docker chiesto in chat
Branch: `plan/conteggi-pulsanti` (dr-mailroom-fe), non committato

## Obiettivo
In `/stats/messages`, intestazione del mittente nel formato richiesto dall'utente:
`851 mail [Elimina tutte]   640 senza 📎 [Elimina senza 📎]`. Ogni numero sta accanto al proprio pulsante.

## Analisi
- Il totale c'è già (`totalCount`). Le mail senza allegati vengono contate solo quando si apre la conferma (`useTrashSender`).
- L'API supporta già `withoutAttachmentsOnly` su `GET .../messages`: basta una seconda chiamata con `pageSize=1`, in parallelo alla lettura della griglia. Nessuna modifica all'API.
- Il secondo conteggio usa gli stessi filtri del totale (ricerca per oggetto compresa), così i due numeri restano confrontabili.
- "Elimina senza 📎" si disattiva quando le mail senza allegati sono 0.

## Scope (dr-mailroom-fe)
- [x] `src/composables/stats/useSenderMessages.ts` — `withoutAttachmentsCount`, letto in parallelo alla griglia
- [x] `src/views/SenderMessagesView.vue` — ordine numero → pulsante per entrambe le coppie; disattivazione con 0
- [x] test di `useSenderMessages` (e della vista, se esiste) aggiornati

### Perimetro negativo
- Nessuna modifica all'API, al DB, a `useTrashSender` o ai testi delle conferme.
- Commit, push e deploy solo se richiesti.

## Fasi
### Fase 1: composable + vista — [x]
### Fase 2: lint, type-check, test, build — [x]

## Criteri di completamento
- [x] Ogni numero compare accanto al proprio pulsante, nell'ordine richiesto
- [x] Il conteggio senza allegati coincide con quello mostrato nella conferma
- [x] Lint, type-check, test e build verdi

## Esito verifica (2026-10-21)
- Lint, format, type-check ok; 305 test superati (nuovo `useSenderMessages.spec.ts`); build ok.
- Container `dr-mailroom-fe` ricostruito, `/stats/messages` 200.
- Il numero "senza 📎" usa la stessa query della conferma (`withoutAttachmentsOnly`). Il confronto a mano nel browser resta da fare.
