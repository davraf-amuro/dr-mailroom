using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace dr_mailroom_core.Infrastructure.Mailroom;

/// <summary>
/// Retry sui guasti transitori di SQL Server, escluso per i contesti con <see cref="MailroomDbContext.SkipRetry"/>:
/// i controlli di stato e di avvio devono rispondere subito.
/// </summary>
public sealed class MailroomExecutionStrategy(
    ExecutionStrategyDependencies dependencies,
    int maxRetryCount,
    TimeSpan maxRetryDelay,
    IEnumerable<int> errorNumbersToAdd)
    : SqlServerRetryingExecutionStrategy(dependencies, maxRetryCount, maxRetryDelay, errorNumbersToAdd)
{
    /// <summary>False se il contesto in uso esclude il retry; altrimenti decide la strategia di SQL Server.</summary>
    protected override bool ShouldRetryOn(Exception exception) =>
        Dependencies.CurrentContext.Context is not MailroomDbContext { SkipRetry: true }
        && base.ShouldRetryOn(exception);
}
