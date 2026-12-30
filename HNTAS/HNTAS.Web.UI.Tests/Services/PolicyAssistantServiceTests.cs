using System.Net;
using System.Text.Json;
using HNTAS.Web.UI.Services;
using Moq;
using Moq.Protected;

namespace HNTAS.Web.UI.Tests.Services;

public class PolicyAssistantServiceTests
{
    private const string AnswerJson = """
        {"status":"answered","answer":"Read the published policy.","sources":[
          {"title":"Policy","section":"Chapter 2","version":"2026-01","url":"https://example.gov.uk/policy.pdf#page=21"}
        ]}
        """;

    [Theory]
    [InlineData("https://assistant.example.gov.uk", "/v1/answers")]
    [InlineData("https://assistant.example.gov.uk/policy/", "/policy/v1/answers")]
    public async Task AskAsync_PostsQuestionAndReadsAnswer(string baseUrl, string expectedPath)
    {
        string? requestBody = null;
        var handler = CreateHandler(async request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(expectedPath, request.RequestUri!.AbsolutePath);
            Assert.Null(request.Headers.Authorization);
            requestBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(AnswerJson) };
        });
        var service = CreateService(handler, baseUrl);

        var reply = await service.AskAsync("What is HNTAS?", CancellationToken.None);

        using var body = JsonDocument.Parse(requestBody!);
        Assert.Equal("What is HNTAS?", body.RootElement.GetProperty("question").GetString());
        Assert.Equal("answered", reply.Status);
        Assert.Equal("Read the published policy.", reply.Answer);
        var source = Assert.Single(reply.Sources);
        Assert.Equal("Policy", source.Title);
        Assert.Equal("Chapter 2", source.Section);
        Assert.Equal("2026-01", source.Version);
        Assert.Equal("https://example.gov.uk/policy.pdf#page=21", source.Url);
    }

    [Theory]
    [InlineData("not_found")]
    [InlineData("needs_clarification")]
    [InlineData("outside_capability")]
    [InlineData("blocked")]
    [InlineData("greeting")]
    public async Task AskAsync_PreservesMessageResponses(string status)
    {
        var json = JsonSerializer.Serialize(new { status, answer = "Helpful message", sources = Array.Empty<object>() });
        var service = CreateService(CreateHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        })));

        var reply = await service.AskAsync("Question", CancellationToken.None);

        Assert.Equal(status, reply.Status);
        Assert.Equal("Helpful message", reply.Answer);
        Assert.Empty(reply.Sources);
    }

    [Fact]
    public async Task AskAsync_PreservesLegacyNoAnswerResponse()
    {
        var service = CreateService(CreateHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"status":"not_found","answer":null,"sources":[]}""")
        })));

        var reply = await service.AskAsync("Unknown policy?", CancellationToken.None);

        Assert.Equal("not_found", reply.Status);
        Assert.Null(reply.Answer);
        Assert.Empty(reply.Sources);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("""{"status":"answered","answer":"Answer","sources":[]}""")]
    [InlineData("""{"status":"answered","answer":null,"sources":[]}""")]
    [InlineData("""{"status":"not_found","answer":" ","sources":[]}""")]
    [InlineData("""{"status":"needs_clarification","answer":null,"sources":[]}""")]
    [InlineData("""{"status":"outside_capability","answer":"","sources":[]}""")]
    [InlineData("""{"status":"blocked","answer":"Message","sources":[{"title":"Policy","section":"1","version":"1","url":"https://example.gov.uk"}]}""")]
    [InlineData("""{"status":"unknown","answer":"Message","sources":[]}""")]
    [InlineData("""{"status":"answered","answer":"Answer","sources":[null]}""")]
    public async Task AskAsync_RejectsMalformedAnswers(string json)
    {
        var service = CreateService(CreateHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        })));

        await Assert.ThrowsAsync<JsonException>(() => service.AskAsync("Question", CancellationToken.None));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://example.gov.uk/policy")]
    [InlineData("//example.gov.uk/policy")]
    [InlineData("https://user:password@example.gov.uk/policy")]
    public async Task AskAsync_RejectsUnsafeReferenceLinks(string url)
    {
        var json = AnswerJson.Replace("https://example.gov.uk/policy.pdf#page=21", url);
        var service = CreateService(CreateHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        })));

        await Assert.ThrowsAsync<JsonException>(() => service.AskAsync("Question", CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not a URL")]
    [InlineData("file:///tmp/assistant")]
    [InlineData("https://assistant.example.gov.uk?query=1")]
    public async Task AskAsync_RejectsMissingOrInvalidConfiguration(string? baseUrl)
    {
        var handler = new Mock<HttpMessageHandler>(MockBehavior.Strict);
        var service = CreateService(handler, baseUrl);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AskAsync("Question", CancellationToken.None));
        handler.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task AskAsync_PreservesUpstreamFailureStatus(HttpStatusCode status)
    {
        var service = CreateService(CreateHandler(_ => Task.FromResult(new HttpResponseMessage(status))));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            service.AskAsync("Question", CancellationToken.None));

        Assert.Equal(status, exception.StatusCode);
    }

    private static Mock<HttpMessageHandler> CreateHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected().Setup<Task<HttpResponseMessage>>("SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken _) => send(request));
        return handler;
    }

    private static PolicyAssistantService CreateService(Mock<HttpMessageHandler> handler,
        string? baseUrl = "https://assistant.example.gov.uk/")
    {
        return new PolicyAssistantService(new HttpClient(handler.Object), baseUrl);
    }
}
