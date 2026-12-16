using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Lists;
using NerdLandia.Application.Steam;
using NerdLandia.Application.Users;

namespace NerdLandia.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>(ServiceLifetime.Singleton);
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<ICatalogTranslator, CatalogTranslator>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ISteamInfoService, SteamInfoService>();
        services.AddScoped<ISteamImportService, SteamImportService>();
        services.AddScoped<IListService, ListService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        return services;
    }
}
