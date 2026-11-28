using Microsoft.EntityFrameworkCore;

namespace Persistence.Database;

/// <summary>
/// Contexto do banco de dados do domínio do Flashcard.
/// As entidades serão adicionadas a partir da fase 3.
/// </summary>
public sealed class FlashcardDbContext(DbContextOptions<FlashcardDbContext> options) : DbContext(options);
