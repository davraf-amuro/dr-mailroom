using dr_mailroom_core.Enums;

namespace dr_mailroom_core.Infrastructure.Mailroom;

/// <summary>Richiesta a dr-clerk in attesa per un job: allegati che la aspettano e Id più alto al momento della lettura.</summary>
public sealed record ClerkPendingJob(ClerkJob Job, long MaxAttachmentId, int AttachmentCount);
