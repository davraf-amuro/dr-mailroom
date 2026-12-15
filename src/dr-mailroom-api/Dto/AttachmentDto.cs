using System.Linq.Expressions;
using dr_mailroom_core.Enums;
using dr_mailroom_core.Infrastructure.Mailroom.Entities;

namespace dr_mailroom_api.Dto;

/// <summary>
/// Allegato salvato su disco; RelativePath è relativo alla cartella radice configurata.
/// ClerkJob null = nessun job di dr-clerk; ClerkNotifiedAtUtc null con ClerkJob valorizzato = richiesta in attesa.
/// </summary>
public record AttachmentDto(long Id, string PartId, string OriginalFileName, string RelativePath, long SizeBytes, string Sha256, DateTime SavedAtUtc, ClerkJob? ClerkJob, DateTime? ClerkNotifiedAtUtc)
{
    /// <summary>Proiezione EF-traducibile: new-initializer con accesso diretto ai membri.</summary>
    public static Expression<Func<ExtractedAttachment, AttachmentDto>> Projection =>
        e => new(e.Id, e.PartId, e.OriginalFileName, e.RelativePath, e.SizeBytes, e.Sha256, e.SavedAtUtc, e.ClerkJob, e.ClerkNotifiedAtUtc);
}
