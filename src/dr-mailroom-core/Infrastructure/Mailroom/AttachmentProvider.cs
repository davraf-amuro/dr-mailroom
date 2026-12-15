using dr_mailroom_core.Enums;
using dr_mailroom_core.Infrastructure.Mailroom.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace dr_mailroom_core.Infrastructure.Mailroom;

/// <summary>Accesso dati agli allegati salvati: base dell'idempotenza dell'estrazione (UNIQUE MessageId, PartId).</summary>
public class AttachmentProvider(MailroomDbContext context, ILogger<AttachmentProvider> logger)
{
    /// <summary>PartId degli allegati del messaggio già salvati su disco.</summary>
    public async Task<HashSet<string>> GetExtractedPartIdsAsync(long messageId, CancellationToken cancellationToken)
    {
        // Leggo da DB le parti già estratte del messaggio
        var partIds = await context.ExtractedAttachments
            .Where(a => a.MessageId == messageId)
            .Select(a => a.PartId)
            .ToListAsync(cancellationToken);

        return partIds.ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Registra un allegato appena scritto su disco.</summary>
    public async Task AddAsync(ExtractedAttachment attachment, CancellationToken cancellationToken)
    {
        context.ExtractedAttachments.Add(attachment);

        try
        {
            // Scrivo su DB l'allegato salvato
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Stacco l'entità: un SaveChanges successivo sullo stesso contesto non deve riprovare l'insert
            context.Entry(attachment).State = EntityState.Detached;
            throw;
        }

        logger.LogInformation(
            "Allegato {PartId} del messaggio {MessageId} salvato in {RelativePath} ({SizeBytes} byte)",
            attachment.PartId, attachment.MessageId, attachment.RelativePath, attachment.SizeBytes);
    }

    /// <summary>
    /// Richieste a dr-clerk in attesa, una per job: quanti allegati aspettano e l'Id più alto letto ora.
    /// L'Id massimo delimita cosa si potrà marcare come inviato dopo la risposta di dr-clerk.
    /// </summary>
    public async Task<List<ClerkPendingJob>> GetPendingClerkJobsAsync(CancellationToken cancellationToken)
    {
        // Leggo da DB gli allegati con un job di dr-clerk non ancora accolto, raggruppati per job
        return await context.ExtractedAttachments
            .Where(a => a.ClerkJob != null && a.ClerkNotifiedAtUtc == null)
            .GroupBy(a => a.ClerkJob!.Value)
            .Select(g => new ClerkPendingJob(g.Key, g.Max(a => a.Id), g.Count()))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Segna come accolte da dr-clerk le richieste del job fino all'Id indicato compreso: un allegato salvato
    /// dopo la lettura (Id maggiore) resta in attesa per l'invio successivo.
    /// </summary>
    public async Task<int> MarkClerkNotifiedAsync(ClerkJob job, long maxAttachmentId, DateTime notifiedAtUtc, CancellationToken cancellationToken)
    {
        // Leggo da DB, tracciati, gli allegati da aggiornare
        var pending = await context.ExtractedAttachments
            .AsTracking()
            .Where(a => a.ClerkJob == job && a.ClerkNotifiedAtUtc == null && a.Id <= maxAttachmentId)
            .ToListAsync(cancellationToken);

        foreach (var attachment in pending)
        {
            attachment.ClerkNotifiedAtUtc = notifiedAtUtc;
        }

        // Scrivo su DB l'avvenuta accettazione
        await context.SaveChangesAsync(cancellationToken);
        return pending.Count;
    }

    /// <summary>Allegati salvati per un messaggio, per l'endpoint di consultazione.</summary>
    public async Task<List<TResult>> GetAttachmentsAsync<TResult>(
        long messageId,
        System.Linq.Expressions.Expression<Func<ExtractedAttachment, TResult>> selector,
        CancellationToken cancellationToken)
    {
        // Leggo da DB gli allegati del messaggio, proiettati sul DTO richiesto
        return await context.ExtractedAttachments
            .Where(a => a.MessageId == messageId)
            .OrderBy(a => a.PartId)
            .Select(selector)
            .ToListAsync(cancellationToken);
    }
}
