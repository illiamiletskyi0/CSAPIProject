using Application.Common.Interfaces.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Notifications;

public static class ConfigureNotificationServices
{
    public static void AddNotificationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
        services.AddSingleton<INotificationQueue, ChannelNotificationQueue>();
        services.AddScoped<INotificationService, SmtpNotificationService>();
        services.AddHostedService<NotificationBackgroundService>();
    }
}
