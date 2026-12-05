using Application.Attachments;
using Infrastructure.Notifications;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class ConfigureInfrastructureServices
{
    public static void AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<AttachmentOptions>(configuration.GetSection("Attachments"));

        services.AddPersistenceServices(configuration);
        services.AddStorageServices(configuration);
        services.AddNotificationServices(configuration);
    }
}
