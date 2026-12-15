using System.Net;
using System.Text;
using dr_mailroom_core.Clerk;
using dr_mailroom_core.Configuration;
using dr_mailroom_core.Enums;
using dr_mailroom_core.Filtering;
using dr_mailroom_core.Infrastructure.Mailroom;
using dr_mailroom_core.Infrastructure.Mailroom.Entities;
using dr_mailroom_tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace dr_mailroom_tests.Clerk;

/// <summary>
/// Invio delle richieste a dr-clerk: una POST per job, chiusura solo su run "Queued" e solo fino all'Id letto
/// prima della chiamata; ogni altro esito lascia la richiesta in attesa.
/// </summary>
public sealed class ClerkDispatcherTests
{
    private const string BaseUrl = "http://dr-clerk:8080/";
    private const string ApiKey = "chiave-di-test";

    private readonly InMemoryMailroomDb _db = new();

    private static readonly DateTime _notifiedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>Gestore HTTP finto: registra le richieste e risponde con la funzione indicata.</summary>
    private sealed class FakeClerkHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Accepted(string status) => new(HttpStatusCode.Accepted)
    {
        Content = new StringContent(
            $$"""{"id":"00000000-0000-0000-0000-000000000001","jobName":"x","status":"{{status}}"}""",
            Encoding.UTF8,
            "application/json"),
    };

    private async Task SeedAsync(params ExtractedAttachment[] attachments)
    {
        await using var context = _db.CreateDbContext();
        context.ExtractedAttachments.AddRange(attachments);
        await context.SaveChangesAsync();
    }

    private static ExtractedAttachment Attachment(long id, ClerkJob? job, DateTime? notifiedAt = null) => new()
    {
        Id = id,
        MessageId = id,
        PartId = "1",
        OriginalFileName = $"doc-{id}.pdf",
        RelativePath = $"cartella/doc-{id}.pdf",
        Sha256 = new string('0', 64),
        SavedAtUtc = _notifiedAt,
        ClerkJob = job,
        ClerkNotifiedAtUtc = notifiedAt,
    };

    private async Task<int> DispatchAsync(FakeClerkHandler handler, string baseUrl = BaseUrl)
    {
        await using var context = _db.CreateDbContext();
        var options = new ClerkOptions { BaseUrl = baseUrl, ApiKey = ApiKey };
        var http = new HttpClient(handler) { BaseAddress = string.IsNullOrEmpty(baseUrl) ? null : new Uri(baseUrl) };
        http.DefaultRequestHeaders.Add(options.ApiKeyHeader, options.ApiKey);
        var dispatcher = new ClerkDispatcher(
            new AttachmentProvider(context, NullLogger<AttachmentProvider>.Instance),
            new ClerkClient(http, NullLogger<ClerkClient>.Instance),
            Options.Create(options),
            NullLogger<ClerkDispatcher>.Instance);
        return await dispatcher.DispatchPendingAsync(CancellationToken.None);
    }

    private async Task<Dictionary<long, DateTime?>> NotifiedByIdAsync()
    {
        await using var context = _db.CreateDbContext();
        return await context.ExtractedAttachments.ToDictionaryAsync(a => a.Id, a => a.ClerkNotifiedAtUtc);
    }

    [Fact]
    public async Task Queued_PostsOncePerJob_WithApiKey_AndClosesPendingAsync()
    {
        await SeedAsync(
            Attachment(1, ClerkJob.Bollette),
            Attachment(2, ClerkJob.Bollette),
            Attachment(3, ClerkJob.Cu),
            Attachment(4, ClerkJob.Bollette, _notifiedAt),
            Attachment(5, null));
        var handler = new FakeClerkHandler(_ => Accepted(ClerkJobRoutes.QueuedStatus));

        var accepted = await DispatchAsync(handler);

        Assert.Equal(2, accepted);
        Assert.Equal(
            ["http://dr-clerk:8080/api/v1/jobs/bollette", "http://dr-clerk:8080/api/v1/jobs/cu"],
            handler.Requests.Select(r => r.RequestUri!.ToString()).Order());
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal(HttpMethod.Post, r.Method);
            Assert.Equal(ApiKey, Assert.Single(r.Headers.GetValues(ClerkOptions.DefaultApiKeyHeader)));
        });

        var notified = await NotifiedByIdAsync();
        Assert.NotNull(notified[1]);
        Assert.NotNull(notified[2]);
        Assert.NotNull(notified[3]);
        Assert.Equal(_notifiedAt, notified[4]);
        Assert.Null(notified[5]);
    }

    [Theory]
    [InlineData("Running")]
    [InlineData("Completed")]
    public async Task RunNotQueued_LeavesRequestPendingAsync(string status)
    {
        await SeedAsync(Attachment(1, ClerkJob.Fatture));

        var accepted = await DispatchAsync(new FakeClerkHandler(_ => Accepted(status)));

        Assert.Equal(0, accepted);
        Assert.Null((await NotifiedByIdAsync())[1]);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ErrorStatus_LeavesRequestPendingAsync(HttpStatusCode statusCode)
    {
        await SeedAsync(Attachment(1, ClerkJob.BustePaga));

        var accepted = await DispatchAsync(new FakeClerkHandler(_ => new HttpResponseMessage(statusCode)));

        Assert.Equal(0, accepted);
        Assert.Null((await NotifiedByIdAsync())[1]);
    }

    [Fact]
    public async Task NetworkError_LeavesRequestPending_AndDoesNotThrowAsync()
    {
        await SeedAsync(Attachment(1, ClerkJob.BustePaga));

        var accepted = await DispatchAsync(new FakeClerkHandler(_ => throw new HttpRequestException("rete giù")));

        Assert.Equal(0, accepted);
        Assert.Null((await NotifiedByIdAsync())[1]);
    }

    [Fact]
    public async Task AttachmentSavedDuringCall_StaysPendingForNextDispatchAsync()
    {
        await SeedAsync(Attachment(1, ClerkJob.Bollette));

        // dr-clerk risponde Queued, ma nel frattempo un consumatore salva un altro allegato dello stesso job
        var handler = new FakeClerkHandler(_ =>
        {
            using var context = _db.CreateDbContext();
            context.ExtractedAttachments.Add(Attachment(2, ClerkJob.Bollette));
            context.SaveChanges();
            return Accepted(ClerkJobRoutes.QueuedStatus);
        });

        await DispatchAsync(handler);

        var notified = await NotifiedByIdAsync();
        Assert.NotNull(notified[1]);
        Assert.Null(notified[2]);
    }

    [Fact]
    public async Task Disabled_NoRequests_NothingClosedAsync()
    {
        await SeedAsync(Attachment(1, ClerkJob.Cu));
        var handler = new FakeClerkHandler(_ => Accepted(ClerkJobRoutes.QueuedStatus));

        var accepted = await DispatchAsync(handler, baseUrl: string.Empty);

        Assert.Equal(0, accepted);
        Assert.Empty(handler.Requests);
        Assert.Null((await NotifiedByIdAsync())[1]);
    }

    [Theory]
    [InlineData(ClerkJob.BustePaga, "api/v1/jobs/buste-paga")]
    [InlineData(ClerkJob.Cu, "api/v1/jobs/cu")]
    [InlineData(ClerkJob.Bollette, "api/v1/jobs/bollette")]
    [InlineData(ClerkJob.Fatture, "api/v1/jobs/fatture")]
    public void EnqueuePath_MatchesClerkRoutes(ClerkJob job, string expected) =>
        Assert.Equal(expected, ClerkJobRoutes.EnqueuePath(job));

    [Fact]
    public void ClerkJob_ComesFromSameFilterAsSubfolder()
    {
        var alertOnly = new Filter
        {
            Id = 1,
            ClerkJob = ClerkJob.Cu,
            Processes = [new FilterProcess { ProcessType = ProcessType.Alert }],
        };
        var extraction = new Filter
        {
            Id = 2,
            AttachmentSubfolder = "Bollette",
            ClerkJob = ClerkJob.Bollette,
            Processes = [new FilterProcess { ProcessType = ProcessType.AttachmentExtraction }],
        };
        var laterExtraction = new Filter
        {
            Id = 3,
            AttachmentSubfolder = "Altro",
            ClerkJob = ClerkJob.Fatture,
            Processes = [new FilterProcess { ProcessType = ProcessType.AttachmentExtraction }],
        };

        var match = new FilterMatchResult(
            [alertOnly, extraction, laterExtraction],
            new HashSet<ProcessType> { ProcessType.Alert, ProcessType.AttachmentExtraction });

        Assert.Equal("Bollette", match.AttachmentSubfolder);
        Assert.Equal(ClerkJob.Bollette, match.ClerkJob);
        Assert.Null(FilterMatchResult.None.ClerkJob);
    }
}
