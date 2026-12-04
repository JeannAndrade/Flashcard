using LumiaFoundation.Auth.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Database;

public sealed class FlashcardIdentityDbContext(
    DbContextOptions<FlashcardIdentityDbContext> options) : IdentityContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}
