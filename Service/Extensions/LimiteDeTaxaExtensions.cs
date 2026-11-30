using System.Text.Json;
using LumiaFoundation.Abstractions.ErrorModel;
using LumiaFoundation.Logger.Contracts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Service.Configuracao;
using Service.Seguranca;
using System.Threading.RateLimiting;

namespace Service.Extensions;

public static class LimiteDeTaxaExtensions
{
    private const string MensagemJanela = "Muitas requisições em pouco tempo. Tente novamente em instantes.";
    private const string MensagemTeto = "O servidor está ocupado. Tente novamente em instantes.";

    public static IServiceCollection AdicionarLimiteDeTaxa(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<LimiteDeTaxaOptions>().Bind(configuration.GetSection("LimiteDeTaxa"))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<LimiteDeTaxaOptions>, LimiteDeTaxaOptionsValidator>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                CriarTetoGlobal(configuration), CriarLimiteGeral(configuration));
            options.AddPolicy(LimiteDeTaxaOptions.PoliticaUpload, context => CriarUpload(context, configuration));
            options.OnRejected = async (context, token) => await Rejeitar(context, token);
        });
        return services;
    }

    private static PartitionedRateLimiter<HttpContext> CriarTetoGlobal(IConfiguration c) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            IsSaude(context) ? RateLimitPartition.GetNoLimiter("health") : RateLimitPartition.Get("global", _ => new ConcurrencyLimiter(new ConcurrencyLimiterOptions
            { PermitLimit = c.GetValue<int>("LimiteDeTaxa:Api:TetoGlobal:Simultaneas"), QueueLimit = 0, QueueProcessingOrder = QueueProcessingOrder.OldestFirst })));

    private static PartitionedRateLimiter<HttpContext> CriarLimiteGeral(IConfiguration c) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            IsSaude(context) || IsUpload(context) ? RateLimitPartition.GetNoLimiter("isento") : LeitorDoDono.TentarObter(context.User, out var dono)
                ? RateLimitPartition.Get(dono.ToString(), _ => CriarJanela(c.GetSection("LimiteDeTaxa:Api:Geral")))
                : RateLimitPartition.GetNoLimiter("anonymous"));

    private static RateLimitPartition<string> CriarUpload(HttpContext context, IConfiguration c) =>
        LeitorDoDono.TentarObter(context.User, out var dono)
            ? RateLimitPartition.Get(dono.ToString(), _ => CriarJanela(c.GetSection("LimiteDeTaxa:Api:Upload")))
            : RateLimitPartition.GetNoLimiter("anonymous");

    private static RateLimiter CriarJanela(IConfigurationSection section) =>
        new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions { PermitLimit = section.GetValue<int>("Limite"), Window = TimeSpan.FromSeconds(section.GetValue<int>("JanelaSegundos")), SegmentsPerWindow = LimiteDeTaxaOptions.SegmentosPorJanela, QueueLimit = 0, QueueProcessingOrder = QueueProcessingOrder.OldestFirst, AutoReplenishment = true });

    private static bool IsSaude(HttpContext context) => context.Request.Path.StartsWithSegments("/health");

    private static bool IsUpload(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName
        == LimiteDeTaxaOptions.PoliticaUpload;

    private static async ValueTask Rejeitar(OnRejectedContext context, CancellationToken token)
    {
        var teto = !context.Lease.TryGetMetadata(MetadataName.RetryAfter, out _);
        var mensagem = teto ? MensagemTeto : MensagemJanela;
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerManager>();
        logger.LogWarn($"Rejeição por {(teto ? "teto global" : "janela")} na rota {context.HttpContext.Request.Path}.");
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry) && retry is TimeSpan espera)
            context.HttpContext.Response.Headers.RetryAfter = CalculadoraDeRetryAfter.Calcular(espera).ToString();
        context.HttpContext.Response.ContentType = "application/json";
        await JsonSerializer.SerializeAsync(context.HttpContext.Response.Body, new ErrorDetails { StatusCode = 429, Message = mensagem, ExceptionType = "RateLimitExceeded" }, cancellationToken: token);
    }

}
