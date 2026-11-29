using LumiaFoundation.AspNetCore.Api.Commons.Extensions;
using LumiaFoundation.AspNetCore.Api.HealthChecks;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.Logger.Extensions;
using LumiaFoundation.Logger.LoggerService;
using Microsoft.AspNetCore.Mvc;
using NLog;
using NLog.Extensions.Logging;
using Persistence.Database;
using Persistence.Extensions;
using Service.Extensions;
using Service.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// A configuração inclui os arquivos appsettings e as variáveis de ambiente.
// As variáveis FLASHCARD_DB_* devem ser definidas antes da inicialização.
var configuration = builder.Configuration;

#region Persistência
builder.Services.AddPersistence(configuration);
#endregion

#region Aplicação
// Os serviços da Application entram na fase 3, quando houver Commands ou Queries.
#endregion

#region Logs
LoggerManager.LoadConfigurationFromFile(
    Path.Combine(builder.Environment.ContentRootPath, "nlog.config"));

if (builder.Environment.IsDevelopment() && LogManager.Configuration is not null)
{
    LogManager.Configuration.Variables["minLevel"] = "Debug";
    LogManager.ReconfigExistingLoggers();
}

builder.Services.ConfigureLoggerService();
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace);
builder.Logging.AddNLog();
#endregion

#region Saúde
builder.Services.ConfigureHealthChecks();
builder.Services.AddHealthChecks()
    .AddDbContextHealthCheck<FlashcardDbContext>(
        name: "banco-dominio",
        tags: [LumiaHealthCheckTags.Ready]);
#endregion

#region Controllers e validação
builder.Services.AddControllers();
builder.Services.AddValidationFilters();
builder.Services.AdicionarLimiteDeTaxa(configuration);
#endregion

#region Exceções
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});
builder.Services.AddExceptionHandlers();
#endregion

#region OpenAPI
builder.Services.ConfigureOpenApi("Flashcard API", "v1");
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info = new()
        {
            Title = "Flashcard API",
            Version = "v1"
        };
        return Task.CompletedTask;
    });
});
#endregion

var app = builder.Build();

app.UseExceptionHandler(_ => { });

// Ponto reservado para UseAuthentication na fase 2.
app.UseDonoNoLog();

// Ponto reservado para UseAuthorization e, depois, o limitador de taxa.
app.UseRateLimiter();

app.MapControllers();
app.MapLumiaHealthChecks();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApiDevTools();
}

app.Run();

public partial class Program;
