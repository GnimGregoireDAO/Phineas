using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Infrastructure.Listings;

namespace Phineas.Tests.Infrastructure;

public sealed class OllamaListingGeneratorTests
{
    private static readonly ListingPrompt Prompt = new("Honda", "Civic", 2022, 18500, "Gris", null, "fr", null);

    [Fact]
    public async Task GenerateAsync_ValidResponse_ReturnsDraftAndUsesOllamaEndpoint()
    {
        var handler = new StubHandler(_ => Ok(Envelope("{\"title\":\"Honda Civic\",\"description\":\"Berline fiable.\"}")));

        var draft = await CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        draft.Should().Be(new ListingDraft("Honda Civic", "Berline fiable."));
        handler.LastUri!.AbsoluteUri.Should().Be("http://ollama.test/api/generate");
        handler.LastBody.Should().Contain("\"model\":\"test-model\"");
        handler.LastBody.Should().Contain("\"stream\":false");
        handler.LastBody.Should().Contain("\"format\":\"json\"");
        handler.Authorization.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_JsonInsideCodeFence_IsAccepted()
    {
        var handler = new StubHandler(_ => Ok(Envelope("```json\n{\"title\":\"Titre\",\"description\":\"Texte\"}\n```")));

        var draft = await CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        draft.Title.Should().Be("Titre");
    }

    [Fact]
    public async Task GenerateAsync_429_ThrowsRateLimited()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderRateLimitedException>();
    }

    [Fact]
    public async Task GenerateAsync_500_ThrowsUnavailable()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
    }

    [Fact]
    public async Task GenerateAsync_ConnectionRefused_ThrowsUnavailable()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("connection refused"));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
    }

    [Theory]
    [InlineData("pas du json")]
    [InlineData("{}")]
    [InlineData("{\"response\":\"\"}")]
    public async Task GenerateAsync_MalformedResponse_ThrowsInvalidResponse(string body)
    {
        var handler = new StubHandler(_ => Ok(body));

        var act = () => CreateGenerator(handler).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderInvalidResponseException>();
    }

    [Fact]
    public async Task GenerateAsync_Disabled_ThrowsUnavailableWithoutCallingOllama()
    {
        var handler = new StubHandler(_ => Ok(Envelope("{}")));

        var act = () => CreateGenerator(handler, enabled: false).GenerateAsync(Prompt, CancellationToken.None);

        await act.Should().ThrowAsync<ListingProviderUnavailableException>();
        handler.Calls.Should().Be(0);
    }

    private static OllamaListingGenerator CreateGenerator(StubHandler handler, bool enabled = true) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test/") },
            Options.Create(new ListingGeneratorOptions
            {
                Provider = ListingGeneratorRegistration.OllamaProvider,
                Enabled = enabled,
                BaseUrl = "http://ollama.test",
                Model = "test-model"
                // No ApiKey: Ollama is free and local.
            }));

    private static string Envelope(string content) =>
        JsonSerializer.Serialize(new { model = "test-model", response = content, done = true });

    private static HttpResponseMessage Ok(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public Uri? LastUri { get; private set; }

        public string LastBody { get; private set; } = string.Empty;

        public string? Authorization { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            LastBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);

            return respond(request);
        }
    }
}
