using System.Net;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class ApiLocalizationTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task NotFound_KeepsStatusAndCode_AndTranslatesTitlePerLanguage()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var cases = new (string Language, string Title)[]
        {
            ("fr", "Client introuvable"),
            ("en", "Client not found"),
            ("en-US", "Client not found"),
            ("es", "Cliente no encontrado"),
            ("de", "Client introuvable")
        };

        foreach (var (language, title) in cases)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/clients/{Guid.NewGuid()}")
                .AsUser(director.ClerkUserId, director.Email);
            request.Headers.AcceptLanguage.ParseAdd(language);

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.NotFound, language);
            var problem = await JsonResponse.ReadAsync(response);
            problem.RootElement.GetProperty("code").GetString().Should().Be("client.not_found", language);
            problem.RootElement.GetProperty("title").GetString().Should().Be(title, language);
        }
    }

    [PostgresFact]
    public async Task ValidationFailure_KeepsCodeAndErrors_AndTranslatesTitle()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/clients")
            .AsUser(director.ClerkUserId, director.Email)
            .WithJson(new { name = "Client Test", email = "client.test@example.com", phone = "514-ABC-0000" });
        request.Headers.AcceptLanguage.ParseAdd("es");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await JsonResponse.ReadAsync(response);
        problem.RootElement.GetProperty("code").GetString().Should().Be("validation.failed");
        problem.RootElement.GetProperty("title").GetString().Should().Be("Validación fallida");
        problem.RootElement.GetProperty("errors").TryGetProperty("phone", out _).Should().BeTrue();
    }

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
}