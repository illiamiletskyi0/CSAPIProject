using Application.Common.Interfaces.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Storage;

public static class ConfigureStorageServices
{
    public static void AddStorageServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<BackblazeOptions>(configuration.GetSection("Backblaze"));
        services.AddSingleton<IFileStorage, BackblazeFileStorage>();
    }
}
