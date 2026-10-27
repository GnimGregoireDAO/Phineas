using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Users.Interfaces;
using Phineas.Application.Users.Services;

namespace Phineas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPhineasApplication(this IServiceCollection services)
    {
        services.AddScoped<IAppUserService, AppUserService>();

        return services;
    }
}
