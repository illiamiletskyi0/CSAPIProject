using Application.Common.Interfaces.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Api.Modules;

public static class AuthModule
{
    public static IServiceCollection AddClerkAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration
            .GetSection("Clerk")
            .Get<ClerkSettings>() ?? new ClerkSettings();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.Configure<ClerkSettings>(configuration.GetSection("Clerk"));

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
