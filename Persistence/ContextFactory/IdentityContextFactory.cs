using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Database;
using Persistence.Extensions;

namespace Persistence.ContextFactory;

public sealed class IdentityContextFactory : IDesignTimeDbContextFactory<FlashcardIdentityDbContext>
{
    public FlashcardIdentityDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection();
        services.ConfigureIdentityDatabase(configuration);

        return services.BuildServiceProvider()
            .GetRequiredService<FlashcardIdentityDbContext>();
    }
}
