using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Infrastructure.Persistence;

public static class ConfigurePersistenceServices
{
    public static void AddPersistenceServices(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection");
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson();
        var dataSource = dataSourceBuilder.Build();
        services.AddDbContext<ApplicationDbContext>(options => options
            .UseNpgsql(
                dataSource,
                builder =>
                    builder.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(warnings =>
            {
                warnings.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning);
                warnings.Ignore(RelationalEventId.PendingModelChangesWarning);
            }));
        services.AddScoped<ApplicationDbContextInitialiser>();
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddRepositories();
    }
    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<PetRepository>();
        services.AddScoped<IPetRepository>(provider =>
            provider.GetRequiredService<PetRepository>());
        services.AddScoped<IPetQueries>(provider =>
            provider.GetRequiredService<PetRepository>());
        services.AddScoped<OwnerRepository>();
        services.AddScoped<IOwnerRepository>(provider =>
            provider.GetRequiredService<OwnerRepository>());
        services.AddScoped<IOwnerQueries>(provider =>
            provider.GetRequiredService<OwnerRepository>());
        services.AddScoped<PetCategoryRepository>();
        services.AddScoped<IPetCategoryRepository>(provider =>
            provider.GetRequiredService<PetCategoryRepository>());
        services.AddScoped<IPetCategoryQueries>(provider =>
            provider.GetRequiredService<PetCategoryRepository>());
        services.AddScoped<AttachmentRepository>();
        services.AddScoped<IAttachmentRepository>(provider =>
            provider.GetRequiredService<AttachmentRepository>());
        services.AddScoped<IAttachmentQueries>(provider =>
            provider.GetRequiredService<AttachmentRepository>());
        services.AddScoped<VeterinarianRepository>();
        services.AddScoped<IVeterinarianRepository>(provider =>
            provider.GetRequiredService<VeterinarianRepository>());
        services.AddScoped<IVeterinarianQueries>(provider =>
            provider.GetRequiredService<VeterinarianRepository>());
        services.AddScoped<AppointmentRepository>();
        services.AddScoped<IAppointmentRepository>(provider =>
            provider.GetRequiredService<AppointmentRepository>());
        services.AddScoped<IAppointmentQueries>(provider =>
            provider.GetRequiredService<AppointmentRepository>());
        services.AddScoped<MedicalRecordRepository>();
        services.AddScoped<IMedicalRecordRepository>(provider =>
            provider.GetRequiredService<MedicalRecordRepository>());
        services.AddScoped<IMedicalRecordQueries>(provider =>
            provider.GetRequiredService<MedicalRecordRepository>());
    }
}