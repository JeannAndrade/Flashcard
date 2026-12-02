using LumiaFoundation.AspNetCore.Commons.Extensions;
using LumiaFoundation.Logger.Extensions;
using LumiaFoundation.Logger.LoggerService;
using NLog;
using NLog.Extensions.Logging;
using Presentation.Components;
using Presentation.Configuracao;
using Presentation.Saude;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddApiOptions(configuration);
LoggerManager.LoadConfigurationFromFile(Path.Combine(builder.Environment.ContentRootPath, "nlog.config"));
if (builder.Environment.IsDevelopment() && LogManager.Configuration is not null)
{
    LogManager.Configuration.Variables["minLevel"] = "Debug";
    LogManager.ReconfigExistingLoggers();
}
builder.Services.ConfigureLoggerService();
builder.Logging.ClearProviders();
builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Trace);
builder.Logging.AddNLog();
builder.Services.AddSaudeDaPresentation();
builder.Services.ConfigureHealthChecks();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddAntiforgery();

var app = builder.Build();

app.UseExceptionHandler("/Error", createScopeForErrors: true);
app.UseStatusCodePagesWithReExecute("/status/{0}", createScopeForStatusCodePages: true);
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.Remove("Content-Security-Policy");
        return Task.CompletedTask;
    });
    await next();
});
// Ponto reservado para o limite de taxa.
// Pontos reservados para autenticação e associação do dono.

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .DisableAntiforgery();
app.MapLumiaHealthChecks();

app.Run();

public partial class Program;
