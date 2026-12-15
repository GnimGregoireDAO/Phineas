using Microsoft.EntityFrameworkCore;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Dashboard.Interfaces;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Users.Interfaces;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Infrastructure.Persistence.Seeders;
using Phineas.Infrastructure.Calling;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Application.Calling;
namespace Phineas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPhineasInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<PhineasDbContext>(options =>
            options.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());
        services.AddScoped<IAssistantAuditRepository, AssistantAuditRepository>();
        services.AddScoped<IAppUserRepository, AppUserRepository>();
        services.AddScoped<IDashboardReadRepository, DashboardReadRepository>();
        services.AddScoped<IDevelopmentDataSeeder, DevelopmentDataSeeder>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IVehicleStatusRepository, VehicleStatusRepository>();
        services.AddScoped<IVehicleDefectRepository, VehicleDefectRepository>();
        services.AddScoped<IVehicleReferenceRepository, VehicleReferenceRepository>();
        services.AddScoped<IVehicleLocationRepository, VehicleLocationRepository>();
        services.AddScoped<IVehicleDescriptionTranslationRepository, VehicleDescriptionTranslationRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<Phineas.Application.Vehicles.Interfaces.IVehicleDescriptionTranslationRepository, VehicleDescriptionTranslationRepository>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();

        services.AddScoped<ICallRepository, CallRepository>();
        services.AddScoped<
            ICallInvitationRateLimiter,
            CallInvitationRateLimiter>();

        return services;
    }
}
