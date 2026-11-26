using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Infrastructure.Listings;

namespace Phineas.Tests.Infrastructure;

public sealed class HttpListingGeneratorTests
{
    private static readonly ListingPrompt Prompt = new("Honda", "Civic", 2022, 18500, "Gris", null, "fr", null);

    [Fact]
    public async Task GenerateAsync_ValidResponse_ReturnsDraftAndSendsConfiguredModel()
    {
        var handler = new StubHandler(_ => Ok(Envelope("{\"title\":\"Honda Civic 2022\",\"description\":\"Berline fiable.\"}")));

        var draft = await CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        draft.Should().Be(new ListingDraft("Honda Civic 2022", "Berline fiable."));
        handler.LastUri!.AbsoluteUri.Should().Be("https://llm.test/v1/chat/completions");
        handler.LastBody.Should().Contain("\"model\":\"test-model\"");
    }

    [Fact]
    public async Task GenerateAsync_JsonInsideCodeFence_IsAccepted()
    {
        var handler = new StubHandler(_ => Ok(Envelope("```json\n{\"title\":\"Titre\",\"description\":\"Texte\"}\n```")));

        var draft = await CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        draft.Title.Should().Be("Titre");
    }

    [Fact]
    public async Task GenerateAsync_429_ThrowsRateLimitedWithRetryAfter()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            return response;
        });

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<ListingProviderRateLimitedException>()).Which;
        exception.RetryAfter.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task GenerateAsync_500_ThrowsUnavailable()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
    }

    [Theory]
    [InlineData("pas du json")]
    [InlineData("{\"choices\":[]}")]
    public async Task GenerateAsync_MalformedEnvelope_ThrowsInvalidResponse(string body)
    {
        var handler = new StubHandler(_ => Ok(body));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderInvalidResponseException>();
    }

    [Fact]
    public async Task GenerateAsync_MissingDescription_ThrowsInvalidResponse()
    {
        var handler = new StubHandler(_ => Ok(Envelope("{\"title\":\"Titre seulement\"}")));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderInvalidResponseException>();
    }

    [Fact]
    public async Task GenerateAsync_Timeout_ThrowsUnavailable()
    {
        var handler = new StubHandler(_ => throw new TaskCanceledException("timeout"));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
    }

    [Fact]
    public async Task GenerateAsync_Disabled_ThrowsUnavailableWithoutCallingProvider()
    {
        var handler = new StubHandler(_ => Ok(Envelope("{}")));

        var act = () => CreateGenerator(handler, enabled: false).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
        handler.Calls.Should().Be(0);
    }

    private static HttpListingGenerator CreateGenerator(StubHandler handler, bool enabled = true) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("https://llm.test/v1/") },
            Options.Create(new ListingGeneratorOptions
            {
                Enabled = enabled,
                BaseUrl = "https://llm.test/v1",
                Model = "test-model",
                ApiKey = "test-key"
            }));

    private static string Envelope(string content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });

    private static HttpResponseMessage Ok(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public Uri? LastUri { get; private set; }

        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastUri = request.RequestUri;
            LastBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);

            return respond(request);
        }
    }
}