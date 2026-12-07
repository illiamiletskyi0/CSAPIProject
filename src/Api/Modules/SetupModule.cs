using System.Text.Json.Serialization;
using Api.Modules.Errors;
using Microsoft.Extensions.Configuration;

namespace Api.Modules;

public static class SetupModule
{
    public static void SetupServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddControllers(options =>
            {
                options.Filters.Add<ValidationExceptionFilter>();
                options.Filters.Add<GuidValidationFilter>();
            })
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddCors(configuration);
    }

    private static void AddCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration
            .GetSection("Cors")
            .Get<CorsSettings>() ?? new CorsSettings();

        services.AddCors(options =>
            options.AddDefaultPolicy(policy =>
            {
                if (settings.AllowedOrigins is not { Length: > 0 })
                {
                    policy
                        .AllowAnyOrigin()
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                    return;
                }

                policy
                    .WithOrigins(settings.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            }));
    }
}
