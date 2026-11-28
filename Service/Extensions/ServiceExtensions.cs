using LumiaFoundation.AspNetCore.Api.HealthChecks;
using LumiaFoundation.EFRepository.Extensions;
using Persistence.Database;

namespace Service.Extensions;

public static class ServiceExtensions
{
    public const string DomainDatabaseCheckName = "banco-dominio";

    public static void ConfigureHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
        .AddDbContextHealthCheck<FlashcardDbContext>(
            DomainDatabaseCheckName,
            tags: [LumiaHealthCheckTags.Ready]);
    }
}
