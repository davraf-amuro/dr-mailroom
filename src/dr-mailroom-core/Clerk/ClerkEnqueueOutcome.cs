namespace dr_mailroom_core.Clerk;

/// <summary>Esito di una richiesta di avvio di un job a dr-clerk.</summary>
public enum ClerkEnqueueOutcome
{
    /// <summary>Run in coda e non ancora partito: leggerà tutti gli allegati già salvati.</summary>
    Queued,

    /// <summary>dr-clerk ha risposto con un run già partito: potrebbe aver letto la cartella prima dei nuovi allegati, si riprova.</summary>
    AlreadyRunning,

    /// <summary>dr-clerk non raggiungibile o non pronto (rete, timeout, 503, 401...): si riprova.</summary>
    Unavailable,
}
