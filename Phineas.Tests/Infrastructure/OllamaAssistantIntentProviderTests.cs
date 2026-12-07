using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Assistant;
using Phineas.Application.Assistant.DTOs;
using Phineas.Application.Assistant.Exceptions;
using Phineas.Infrastructure.Assistant;

namespace Phineas.Tests.Infrastructure;

public sealed class OllamaAssistantIntentProviderTests
{
    [Fact]
    public async Task InterpretAsync_SendsStaticSchemaAndParsesTypedIntent()
    {
        var handler = new OllamaResponseHandler(HttpStatusCode.OK, WrapIntent("""
            {"outcome":"Search","clarification":null,"make":"Honda","model":null,
             "yearFrom":2020,"yearTo":null,"mileageFrom":null,"mileageTo":null,
             "color":null,"status":null,"sortBy":"year","descending":true,
             "page":1,"pageSize":20}
            """));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions
        {
            Endpoint = "http://127.0.0.1:11434/api/generate",
            Model = "qwen2.5:3b"
        }));

        var intent = await provider.InterpretAsync("Find Hondas from 2020", CancellationToken.None);

        intent.Outcome.Should().Be(AssistantIntentOutcome.Search);
        intent.Make.Should().Be("Honda");
        intent.YearFrom.Should().Be(2020);
        handler.RequestUri.Should().Be("http://127.0.0.1:11434/api/generate");
        using var requestBody = JsonDocument.Parse(handler.RequestBody!);
        requestBody.RootElement.GetProperty("format").GetProperty("additionalProperties").GetBoolean().Should().BeFalse();
        requestBody.RootElement.GetProperty("prompt").GetString()
            .Should().Contain("Never guess status, sort field, or sort direction")
            .And.Contain("Find Hondas from 2020");
        requestBody.RootElement.GetProperty("options").GetProperty("num_predict").GetInt32().Should().Be(256);
        requestBody.RootElement.GetProperty("options").GetProperty("num_ctx").GetInt32().Should().Be(2048);
    }

    [Fact]
    public async Task InterpretAsync_RejectsMissingRequiredProperties()
    {
        var handler = new OllamaResponseHandler(
            HttpStatusCode.OK,
            WrapIntent("""{"outcome":"Search","make":"Honda"}"""));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions()));

        var action = () => provider.InterpretAsync("Find a Honda", CancellationToken.None);

        await action.Should().ThrowAsync<AssistantProviderException>();
    }

    [Fact]
    public async Task InterpretAsync_RejectsUnexpectedIntentProperties()
    {
        var handler = new OllamaResponseHandler(
            HttpStatusCode.OK,
            WrapIntent("""
                {"outcome":"Search","clarification":null,"make":"Honda","model":null,
                 "yearFrom":null,"yearTo":null,"mileageFrom":null,"mileageTo":null,
                 "color":null,"status":null,"sortBy":null,"descending":false,
                 "page":1,"pageSize":20,"sql":"SELECT"}
                """));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions()));

        var action = () => provider.InterpretAsync("Find a Honda", CancellationToken.None);

        await action.Should().ThrowAsync<AssistantProviderException>();
    }

    [Fact]
    public async Task InterpretAsync_RejectsNonLocalPlainHttpEndpoint()
    {
        var handler = new OllamaResponseHandler(HttpStatusCode.OK, WrapIntent("{}"));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions
        {
            Endpoint = "http://ollama.example.test/api/generate"
        }));

        var action = () => provider.InterpretAsync("Find a Honda", CancellationToken.None);

        await action.Should().ThrowAsync<AssistantProviderException>();
        handler.RequestUri.Should().BeNull();
    }

    [Fact]
    public async Task InterpretAsync_RejectsRemoteHttpsEndpointWithoutBasicAuth()
    {
        var handler = new OllamaResponseHandler(HttpStatusCode.OK, WrapIntent("{}"));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions
        {
            Endpoint = "https://ollama.example.test/api/generate"
        }));

        var action = () => provider.InterpretAsync("Find a Honda", CancellationToken.None);

        await action.Should().ThrowAsync<AssistantProviderException>();
        handler.RequestUri.Should().BeNull();
    }

    [Fact]
    public async Task InterpretAsync_SendsBasicAuthToRemoteHttpsEndpoint()
    {
        var handler = new OllamaResponseHandler(HttpStatusCode.OK, WrapIntent("""
            {"outcome":"Search","clarification":null,"make":"Honda","model":null,
             "yearFrom":null,"yearTo":null,"mileageFrom":null,"mileageTo":null,
             "color":null,"status":null,"sortBy":null,"descending":false,
             "page":1,"pageSize":20}
            """));
        using var client = new HttpClient(handler);
        var provider = new OllamaAssistantIntentProvider(client, Options.Create(new AssistantSearchOptions
        {
            Endpoint = "https://ollama.example.test/api/generate",
            BasicAuthUsername = "test-user",
            BasicAuthPassword = "test-only-password"
        }));

        await provider.InterpretAsync("Find a Honda", CancellationToken.None);

        var expected = Convert.ToBase64String(Encoding.UTF8.GetBytes("test-user:test-only-password"));
        handler.RequestAuthorization.Should().Be($"Basic {expected}");
    }

    private static string WrapIntent(string intent) =>
        JsonSerializer.Serialize(new { response = intent });

    private sealed class OllamaResponseHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }
        public string? RequestBody { get; private set; }
        public string? RequestAuthorization { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            RequestAuthorization = request.Headers.Authorization?.ToString();
            using var responseDocument = JsonDocument.Parse(body);
            return new HttpResponseMessage(statusCode)
            {
                Content = JsonContent.Create(responseDocument.RootElement.Clone())
            };
        }
    }
}
