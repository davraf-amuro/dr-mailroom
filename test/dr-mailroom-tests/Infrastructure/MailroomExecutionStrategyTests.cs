using dr_mailroom_core.Infrastructure.Mailroom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace dr_mailroom_tests.Infrastructure;

/// <summary>Retry registrato da AddMailroomProvider: attivo di norma, escluso con SkipRetry. Nessuna connessione reale.</summary>
public class MailroomExecutionStrategyTests
{
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public async Task TransientError_IsRetried_UnlessContextSkipsRetryAsync(bool skipRetry, int expectedAttempts)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:" + MailroomProviderExtensions.ConnectionStringName] = "Server=localhost;Database=retry-only",
            })
            .Build();
        await using var services = new ServiceCollection().AddLogging().AddMailroomProvider(configuration).BuildServiceProvider();
        await using var context = await services.GetRequiredService<IDbContextFactory<MailroomDbContext>>().CreateDbContextAsync();
        context.SkipRetry = skipRetry;
        var attempts = 0;

        // Errore transitorio solo al primo tentativo
        var execution = context.Database.CreateExecutionStrategy().ExecuteAsync(() =>
            ++attempts == 1 ? Task.FromException(new TimeoutException()) : Task.CompletedTask);

        if (skipRetry)
        {
            await Assert.ThrowsAsync<TimeoutException>(() => execution);
        }
        else
        {
            await execution;
        }

        Assert.Equal(expectedAttempts, attempts);
    }
}
