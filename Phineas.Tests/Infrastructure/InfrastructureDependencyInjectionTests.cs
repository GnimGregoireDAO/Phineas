using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Infrastructure;
using Phineas.Infrastructure.Persistence.Repositories;

namespace Phineas.Tests.Infrastructure;

public sealed class InfrastructureDependencyInjectionTests
{
    [Fact]
    public void AddPhineasInfrastructure_RegistersAssistantAuditRepository()
    {
        var services = new ServiceCollection();
        services.AddPhineasInfrastructure(
            "Host=localhost;Database=phineas;Username=phineas;Password=phineas");

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });
        using var scope = provider.CreateScope();

        scope.ServiceProvider
            .GetRequiredService<IAssistantAuditRepository>()
            .Should()
            .BeOfType<AssistantAuditRepository>();
    }
}
