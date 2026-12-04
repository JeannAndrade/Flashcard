using LumiaFoundation.Core.Utils;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.EFRepository.Utils;
using LumiaFoundation.Auth.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Configuration;
using Persistence.Database;

namespace Persistence.Extensions;

public static class ServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.ConfigureDatabase(configuration);
        services.ConfigureIdentityDatabase(configuration);
        //services.AddScoped<IRepositoryManager, RepositoryManager>();
        return services;
    }

    public static IServiceCollection ConfigureDatabase(this IServiceCollection services, IConfiguration configuration) =>
    services.ConfigurePostgreSqlDbContext<FlashcardDbContext>(configuration);

    public static IServiceCollection ConfigureIdentityDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.ConfigurePostgreSqlDbContext<FlashcardIdentityDbContext>(configuration);
        services.AddScoped<IdentityContext>(provider =>
            provider.GetRequiredService<FlashcardIdentityDbContext>());

        return services;
    }

    private static IServiceCollection ConfigurePostgreSqlDbContext<TContext>(
    this IServiceCollection services,
    IConfiguration configuration)
    where TContext : DbContext
    {
        var dbConnectionSettings = new DbConnectionSettings(
            Host: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Host),
            Port: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Porta),
            User: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Usuario),
            Password: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Senha),
            Database: ConfigurationHelper.GetRequired(configuration, VariaveisDoBanco.Banco),
            MajorVersion: ParseHelper.ToIntOrDefault(
                ConfigurationHelper.GetOptional(configuration, "DBMAJORVERSION"), 17),
            MinorVersion: ParseHelper.ToIntOrDefault(
                ConfigurationHelper.GetOptional(configuration, "DBMINORVERSION"), 0),
            BuildVersion: ParseHelper.ToIntOrDefault(
                ConfigurationHelper.GetOptional(configuration, "DBBUILDVERSION"), 0));

        var dbConnectionHelper = DbConnectionHelperFactory.BuildDbConnectionHelper(dbConnectionSettings);
        services.ConfigurePostgreSqlDatabase<TContext>(dbConnectionHelper, "Persistence");
        return services;
    }


}
