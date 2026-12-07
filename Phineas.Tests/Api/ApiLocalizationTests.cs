using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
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

    [PostgresFact]
    public async Task ConversationNotFound_TranslatesTitleAndDetailPerLanguage()
    {
        await factory.ResetDataAsync();

        var director = await SeedDirectorAsync();
        var conversationId = Guid.NewGuid();

        var cases = new (string Language, string Title, string Detail)[]
        {
            ("fr", "Conversation introuvable", "La conversation demandée est introuvable."),
            ("en", "Conversation not found", "The requested conversation could not be found."),
            ("en-US", "Conversation not found", "The requested conversation could not be found."),
            ("es", "Conversación no encontrada", "No se pudo encontrar la conversación solicitada."),
            ("de", "Conversation introuvable", "La conversation demandée est introuvable.")
        };

        foreach (var (language, title, detail) in cases)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"/api/v1/conversations/{conversationId}")
                .AsUser(director.ClerkUserId, director.Email);

            request.Headers.AcceptLanguage.ParseAdd(language);

            using var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(
                HttpStatusCode.NotFound,
                language);

            using var problem = await JsonResponse.ReadAsync(response);

            problem.RootElement
                .GetProperty("code")
                .GetString()
                .Should().Be("messaging.conversation_not_found", language);

            problem.RootElement
                .GetProperty("title")
                .GetString()
                .Should().Be(title, language);

            problem.RootElement
                .GetProperty("detail")
                .GetString()
                .Should().Be(detail, language);
        }
    }

    [PostgresFact]
    public async Task MessagingAccessDenied_TranslatesTitleAndDetailPerLanguage()
    {
        await factory.ResetDataAsync();

        var director = await SeedDirectorAsync();

        var recipient = await factory.SeedUserAsync(
            "clerk_recipient",
            "recipient@test.local",
            UserRoleNames.SalesAdvisor);

        await using (var db = factory.CreateDbContext())
        {
            var user = await db.AppUsers.SingleAsync(
                user => user.Id == recipient.Id);

            user.IsActive = false;

            await db.SaveChangesAsync();
        }

        var cases = new (string Language, string Title, string Detail)[]
        {
            ("fr", "Accès à la messagerie refusé", "Vous n’êtes pas autorisé à effectuer cette opération de messagerie."),
            ("en", "Messaging access denied", "You are not authorized to perform this messaging operation."),
            ("en-US", "Messaging access denied", "You are not authorized to perform this messaging operation."),
            ("es", "Acceso a la mensajería denegado", "No está autorizado para realizar esta operación de mensajería."),
            ("de", "Accès à la messagerie refusé", "Vous n’êtes pas autorisé à effectuer cette opération de messagerie.")
        };

        foreach (var (language, title, detail) in cases)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "/api/v1/conversations")
                .AsUser(director.ClerkUserId, director.Email)
                .WithJson(new { recipientId = recipient.Id });

            request.Headers.AcceptLanguage.ParseAdd(language);

            using var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(
                HttpStatusCode.Forbidden,
                language);

            using var problem = await JsonResponse.ReadAsync(response);

            problem.RootElement
                .GetProperty("code")
                .GetString()
                .Should().Be("messaging.access_denied", language);

            problem.RootElement
                .GetProperty("title")
                .GetString()
                .Should().Be(title, language);

            problem.RootElement
                .GetProperty("detail")
                .GetString()
                .Should().Be(detail, language);
        }
    }

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
}