using Application.Common.Interfaces.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Api.Modules;

public static class AuthModule
{
    public static IServiceCollection AddClerkAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var settings = configuration
            .GetSection("Clerk")
            .Get<ClerkSettings>() ?? new ClerkSettings();
        var authSettings = configuration
            .GetSection("Auth")
            .Get<AuthSettings>() ?? new AuthSettings();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.Configure<ClerkSettings>(configuration.GetSection("Clerk"));
        services.Configure<AuthSettings>(configuration.GetSection("Auth"));

        var useDevelopmentAuthentication = environment.IsDevelopment() &&
                                           authSettings.UseDevelopmentAuthentication;

        if (useDevelopmentAuthentication)
        {
            services
                .AddAuthentication(defaultScheme: DevelopmentAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                    DevelopmentAuthenticationHandler.SchemeName,
                    _ => { });
        }
        else
        {
            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = settings.Authority;
                    options.Audience = settings.Audience;
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateAudience = !string.IsNullOrWhiteSpace(settings.Audience),
                        ValidAudience = settings.Audience,
                        NameClaimType = "sub",
                        RoleClaimType = "role"
                    };
                });
        }

        services
            .AddAuthorizationBuilder()
            .AddPolicy(
                AuthPolicies.Admin,
                policy => policy.RequireRole("Admin"))
            .AddPolicy(
                AuthPolicies.Manager,
                policy => policy.RequireRole("Admin", "Manager"))
            .AddPolicy(
                AuthPolicies.StaffRead,
                policy => policy.RequireRole(
                    "Admin",
                    "Manager",
                    "Veterinarian",
                    "Receptionist"))
            .AddPolicy(
                AuthPolicies.OwnerManagement,
                policy => policy.RequireRole(
                    "Admin",
                    "Manager",
                    "Receptionist"))
            .AddPolicy(
                AuthPolicies.VeterinarianManagement,
                policy => policy.RequireRole("Admin", "Manager"))
            .AddPolicy(
                AuthPolicies.AppointmentManagement,
                policy => policy.RequireRole(
                    "Admin",
                    "Manager",
                    "Receptionist"))
            .AddPolicy(
                AuthPolicies.AppointmentStatusManagement,
                policy => policy.RequireRole(
                    "Admin",
                    "Manager",
                    "Receptionist",
                    "Veterinarian"))
            .AddPolicy(
                AuthPolicies.MedicalRecordManagement,
                policy => policy.RequireRole(
                    "Admin",
                    "Manager",
                    "Veterinarian"))
            .AddPolicy(
                AuthPolicies.Veterinarian,
                policy => policy.RequireRole("Veterinarian"));

        return services;
    }
}
