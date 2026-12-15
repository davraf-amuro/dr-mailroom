using dr_mailroom_core.Enums;
using dr_mailroom_core.Infrastructure.Mailroom.Entities;

namespace dr_mailroom_core.Filtering;

/// <summary>Filtri che intercettano un messaggio (ordinati per Id) e unione deduplicata dei loro processi.</summary>
public sealed record FilterMatchResult(IReadOnlyList<Filter> MatchedFilters, IReadOnlySet<ProcessType> Processes)
{
    /// <summary>Nessun filtro corrisponde.</summary>
    public static FilterMatchResult None { get; } = new([], new HashSet<ProcessType>());

    /// <summary>True se almeno un filtro corrisponde.</summary>
    public bool IsMatch => MatchedFilters.Count > 0;

    /// <summary>Sottocartella allegati: quella del primo filtro (Id più basso) che prevede l'estrazione, null se nessuno.</summary>
    public string? AttachmentSubfolder => ExtractionFilter?.AttachmentSubfolder;

    /// <summary>
    /// Job di dr-clerk per gli allegati salvati: quello dello stesso filtro che decide la sottocartella,
    /// così cartella e job vengono sempre dalla stessa configurazione; null se nessuno.
    /// </summary>
    public ClerkJob? ClerkJob => ExtractionFilter?.ClerkJob;

    /// <summary>Primo filtro (Id più basso) che prevede l'estrazione degli allegati, null se nessuno.</summary>
    private Filter? ExtractionFilter => MatchedFilters
        .FirstOrDefault(f => f.Processes.Any(p => p.ProcessType == ProcessType.AttachmentExtraction));
}
