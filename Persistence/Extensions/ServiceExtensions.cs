using LumiaFoundation.Core.Utils;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.EFRepository.Utils;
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
        //services.ConfigureIdentityDatabase(configuration);
        //services.AddScoped<IRepositoryManager, RepositoryManager>();
        return services;
    }

    public static IServiceCollection ConfigureDatabase(this IServiceCollection services, IConfiguration configuration) =>
    services.ConfigurePostgreSqlDbContext<FlashcardDbContext>(configuration);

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
                ConfigurationHelper.GetRequired(configuration, "DBMAJORVERSION"), 0),
            MinorVersion: ParseHelper.ToIntOrDefault(
                ConfigurationHelper.GetRequired(configuration, "DBMINORVERSION"), 0),
            BuildVersion: ParseHelper.ToIntOrDefault(
                ConfigurationHelper.GetRequired(configuration, "DBBUILDVERSION"), 0));

        var dbConnectionHelper = DbConnectionHelperFactory.BuildDbConnectionHelper(dbConnectionSettings);
        services.ConfigurePostgreSqlDatabase<FlashcardDbContext>(dbConnectionHelper, "Persistence");
        return services;
    }


}
