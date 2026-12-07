using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Phineas.Application.Calling;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Announcements.Services;
using Phineas.Application.Announcements.Validators;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Clients.Services;
using Phineas.Application.Clients.Validators;
using Phineas.Application.Dashboard.Interfaces;
using Phineas.Application.Dashboard.Services;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Services;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Interfaces;
using Phineas.Application.Listings.Services;
using Phineas.Application.Listings.Validators;
using Phineas.Application.Messaging;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Application.Transactions.Services;
using Phineas.Application.Transactions.Validators;
using Phineas.Application.Users.Interfaces;
using Phineas.Application.Users.Services;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Application.Vehicles.Services;
using Phineas.Application.Vehicles.Validators;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Application.Assistant.Services;

namespace Phineas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPhineasApplication(this IServiceCollection services)
    {
        services.AddScoped<IAppUserService, AppUserService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IVehicleStatusService, VehicleStatusService>();
        services.AddScoped<IVehicleDefectService, VehicleDefectService>();
        services.AddScoped<IVehicleReferenceService, VehicleReferenceService>();
        services.AddScoped<ISiteService, SiteService>();
        services.AddScoped<IVehicleLocationService, VehicleLocationService>();
        services.AddScoped<IVehicleDescriptionService, VehicleDescriptionService>();
        services.AddScoped<IVehicleStatusNotifier, NullVehicleStatusNotifier>();
        services.AddScoped<IValidator<SaveVehicleRequest>, SaveVehicleRequestValidator>();
        services.AddScoped<IValidator<VehicleDefectInput>, VehicleDefectInputValidator>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IValidator<SaveClientRequest>, SaveClientRequestValidator>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ITransactionDecisionService, TransactionDecisionService>();
        services.AddScoped<Phineas.Application.Vehicles.Interfaces.IVehicleDescriptionService, Phineas.Application.Vehicles.Services.VehicleDescriptionService>();
        services.AddScoped<IValidator<RejectTransactionRequest>, RejectTransactionRequestValidator>();
        services.AddScoped<IValidator<CreateTransactionRequest>, CreateTransactionRequestValidator>();
        services.AddScoped<IListingService, ListingService>();
        services.AddScoped<IAssistantSearchService, AssistantSearchService>();
        services.AddScoped<IValidator<GenerateListingRequest>, GenerateListingRequestValidator>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<IValidator<SaveAnnouncementRequest>, SaveAnnouncementRequestValidator>();
        services.AddScoped<IValidator<UpdateAnnouncementRequest>, UpdateAnnouncementRequestValidator>();
        services.AddScoped<IValidator<PublishAnnouncementRequest>, PublishAnnouncementRequestValidator>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IMessageNotifier, NullMessageNotifier>();
        services.AddScoped<ICallService, CallService>();
        services.TryAddScoped<ICallNotifier, NullCallNotifier>();
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);

        return services;
    }
}
