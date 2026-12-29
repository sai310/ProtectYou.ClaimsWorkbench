using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ProtectYou.Claims.Api.Errors;
using ProtectYou.Claims.Api.Middleware;

namespace ProtectYou.Claims.Api.Tests;

public sealed class ClaimsApiTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private ClaimsApiFactory _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new ClaimsApiFactory();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Dashboard_ReturnsCountsAndSeparateCurrencyTotals()
    {
        using var response = await _client.GetAsync("/api/v1/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, body.RootElement.GetProperty("openCount").GetInt32());
        Assert.Equal(2, body.RootElement.GetProperty("inReviewCount").GetInt32());
        Assert.Equal(1, body.RootElement.GetProperty("closedCount").GetInt32());
        Assert.Equal(3, body.RootElement.GetProperty("exposureByCurrency").GetArrayLength());
        Assert.Equal(23000m, GetExposure(body.RootElement, "USD"));
        Assert.Equal(185000m, GetExposure(body.RootElement, "INR"));
    }

    [Fact]
    public async Task ClaimsList_SearchFiltersAndPaginates()
    {
        using var filtered = await _client.GetAsync("/api/v1/claims?q=water&status=InReview&type=Property&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        using var filteredBody = JsonDocument.Parse(await filtered.Content.ReadAsStringAsync());
        Assert.True(filteredBody.RootElement.GetProperty("totalCount").GetInt32() == 1,
            filteredBody.RootElement.ToString());
        Assert.Contains("CLM-DEMO-2402", filteredBody.RootElement.GetProperty("items")[0].GetProperty("claimReference").GetString());

        using var firstPage = await _client.GetAsync("/api/v1/claims?status=InReview&type=Property&page=1&pageSize=1");
        using var secondPage = await _client.GetAsync("/api/v1/claims?status=InReview&type=Property&page=2&pageSize=1");
        using var firstBody = JsonDocument.Parse(await firstPage.Content.ReadAsStringAsync());
        using var secondBody = JsonDocument.Parse(await secondPage.Content.ReadAsStringAsync());
        Assert.Equal(2, firstBody.RootElement.GetProperty("totalCount").GetInt32());
        Assert.NotEqual(
            firstBody.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid(),
            secondBody.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ClaimDetail_ReturnsClaimantAndUnknownClaimReturnsProblemDetails404()
    {
        using var found = await _client.GetAsync("/api/v1/claims/30000000-0000-0000-0000-000000000001");
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        using var body = JsonDocument.Parse(await found.Content.ReadAsStringAsync());
        Assert.Equal("Avery Morgan", body.RootElement.GetProperty("claimant").GetProperty("fullName").GetString());
        Assert.Equal("USD", body.RootElement.GetProperty("currencyCode").GetString());

        using var missing = await _client.GetAsync($"/api/v1/claims/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        await AssertProblemDetailsAsync(missing, 404);
    }

    [Fact]
    public async Task StatusUpdate_ReturnsUpdatedClaimAnd409ForInvalidOrStaleTransitions()
    {
        const string openClaim = "30000000-0000-0000-0000-000000000001";
        using var valid = await _client.PatchAsJsonAsync($"/api/v1/claims/{openClaim}/status",
            new { status = "InReview", version = 0 });
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        using var validBody = JsonDocument.Parse(await valid.Content.ReadAsStringAsync());
        Assert.Equal("InReview", validBody.RootElement.GetProperty("status").GetString());
        Assert.Equal(1, validBody.RootElement.GetProperty("version").GetInt32());

        using var stale = await _client.PatchAsJsonAsync($"/api/v1/claims/{openClaim}/status",
            new { status = "Open", version = 0 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await AssertProblemDetailsAsync(stale, 409);

        using var invalidTransition = await _client.PatchAsJsonAsync(
            "/api/v1/claims/30000000-0000-0000-0000-000000000003/status",
            new { status = "Open", version = 2 });
        Assert.Equal(HttpStatusCode.Conflict, invalidTransition.StatusCode);
        await AssertProblemDetailsAsync(invalidTransition, 409);
    }

    [Fact]
    public async Task StatusUpdate_UnknownStatusIs400ProblemDetails()
    {
        using var response = await _client.PatchAsJsonAsync(
            "/api/v1/claims/30000000-0000-0000-0000-000000000001/status",
            new { status = "Pending", version = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetailsAsync(response, 400);
    }

    [Fact]
    public async Task NotesCreation_RecordsNoteAndActivity()
    {
        const string claimId = "30000000-0000-0000-0000-000000000001";
        using var created = await _client.PostAsJsonAsync($"/api/v1/claims/{claimId}/notes", new { body = "Called claimant; requested repair estimate." });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var note = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.Equal("adjuster.alex", note.RootElement.GetProperty("authorDisplayName").GetString());

        using var activity = await _client.GetAsync($"/api/v1/claims/{claimId}/activity");
        Assert.Equal(HttpStatusCode.OK, activity.StatusCode);
        using var activityBody = JsonDocument.Parse(await activity.Content.ReadAsStringAsync());
        Assert.Contains(activityBody.RootElement.EnumerateArray(), item => item.GetProperty("type").GetString() == "NoteAdded");
    }

    [Fact]
    public async Task NotesValidation_Returns400ProblemDetails()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/v1/claims/30000000-0000-0000-0000-000000000001/notes", new { body = " " });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemDetailsAsync(response, 400);
    }

    [Fact]
    public async Task DocumentUploadAndDownload_ReturnsMetadataAndRawBytes()
    {
        const string claimId = "30000000-0000-0000-0000-000000000001";
        var bytes = new byte[] { 10, 20, 30, 40 };
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "estimate.pdf");

        using var upload = await _client.PostAsync($"/api/v1/claims/{claimId}/documents", form);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        using var metadata = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var documentId = metadata.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("estimate.pdf", metadata.RootElement.GetProperty("originalFilename").GetString());

        using var download = await _client.GetAsync($"/api/v1/claims/{claimId}/documents/{documentId}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType!.MediaType);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        Assert.Contains("estimate.pdf", download.Content.Headers.ContentDisposition!.FileName);

        using var missing = await _client.GetAsync($"/api/v1/claims/{claimId}/documents/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        await AssertProblemDetailsAsync(missing, 404);
    }

    [Fact]
    public async Task DocumentUpload_MissingFileReturns400AndOversizeReturns413()
    {
        const string claimId = "30000000-0000-0000-0000-000000000001";
        using var noFile = new MultipartFormDataContent();
        using var invalid = await _client.PostAsync($"/api/v1/claims/{claimId}/documents", noFile);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        await AssertProblemDetailsAsync(invalid, 400);

        using var tooLarge = new MultipartFormDataContent();
        var content = new ByteArrayContent(new byte[(int)10 * 1024 * 1024 + 1]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        tooLarge.Add(content, "file", "oversized.bin");
        using var oversized = await _client.PostAsync($"/api/v1/claims/{claimId}/documents", tooLarge);
        Assert.Equal((HttpStatusCode)413, oversized.StatusCode);
        await AssertProblemDetailsAsync(oversized, 413);
    }

    [Fact]
    public async Task Swagger_DescribesVersionedApi()
    {
        using var response = await _client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("3.0.1", document.RootElement.GetProperty("openapi").GetString());
        Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/api/v1/dashboard", out _));
    }

    [Fact]
    public async Task Cors_AllowsOnlyAngularOriginAndHandlesPreflight()
    {
        using var allowedRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        allowedRequest.Headers.Add("Origin", CorsPolicies.AngularDevelopmentOrigin);
        using var allowed = await _client.SendAsync(allowedRequest);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(CorsPolicies.AngularDevelopmentOrigin, allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());

        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/v1/claims");
        preflight.Headers.Add("Origin", CorsPolicies.AngularDevelopmentOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", "PATCH");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var preflightResponse = await _client.SendAsync(preflight);
        Assert.Equal(HttpStatusCode.NoContent, preflightResponse.StatusCode);
        Assert.Equal(CorsPolicies.AngularDevelopmentOrigin,
            preflightResponse.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("PATCH", preflightResponse.Headers.GetValues("Access-Control-Allow-Methods").Single());

        using var rejectedRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        rejectedRequest.Headers.Add("Origin", "http://localhost:4300");
        using var rejected = await _client.SendAsync(rejectedRequest);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.False(rejected.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task RequestLogging_RecordsMethodPathStatusAndElapsedTimeWithoutReadingBody()
    {
        var logger = new CapturingLogger<HttpRequestLoggingMiddleware>();
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/claims/example/notes";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("sensitive request body"));
        var middleware = new HttpRequestLoggingMiddleware(request =>
        {
            request.Response.StatusCode = StatusCodes.Status201Created;
            return Task.CompletedTask;
        }, logger);

        await middleware.InvokeAsync(context);

        var message = Assert.Single(logger.Messages);
        Assert.Contains("POST /api/v1/claims/example/notes responded 201 in", message);
        Assert.Contains("ms", message);
        Assert.DoesNotContain("sensitive request body", message);
        Assert.Equal(0, context.Request.Body.Position);
    }

    [Fact]
    public async Task UnexpectedException_ReturnsGeneric500ProblemDetailsWithoutExceptionText()
    {
        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        var handler = new ClaimsExceptionHandler(NullLogger<ClaimsExceptionHandler>.Instance);

        Assert.True(await handler.TryHandleAsync(context, new InvalidOperationException("sensitive internal detail"), CancellationToken.None));

        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal("The request could not be completed.", problem.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain("sensitive internal detail", problem.RootElement.ToString());
        Assert.False(problem.RootElement.TryGetProperty("stackTrace", out _));
    }

    private static decimal GetExposure(JsonElement root, string currencyCode) =>
        root.GetProperty("exposureByCurrency").EnumerateArray()
            .Single(item => item.GetProperty("currencyCode").GetString() == currencyCode)
            .GetProperty("amount").GetDecimal();

    private static async Task AssertProblemDetailsAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(status, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("title", out _));
        Assert.True(problem.RootElement.TryGetProperty("type", out _));
        Assert.False(problem.RootElement.TryGetProperty("stackTrace", out _));
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
            NullLogger<T>.Instance.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Messages.Add(formatter(state, exception));
    }
}
