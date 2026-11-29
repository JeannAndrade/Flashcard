using Microsoft.Extensions.Options;

namespace Service.Configuracao;

public sealed class LimiteDeTaxaOptions
{
    public ApiOptions Api { get; set; } = new();
    public const int SegmentosPorJanela = 6;
    public const string PoliticaUpload = "upload";

    public sealed class ApiOptions
    {
        public JanelaOptions Geral { get; set; } = new();
        public JanelaOptions Upload { get; set; } = new();
        public TetoOptions TetoGlobal { get; set; } = new();
    }
    public sealed class JanelaOptions { public int Limite { get; set; } public int JanelaSegundos { get; set; } }
    public sealed class TetoOptions { public int Simultaneas { get; set; } }
}

public sealed class LimiteDeTaxaOptionsValidator : IValidateOptions<LimiteDeTaxaOptions>
{
    public ValidateOptionsResult Validate(string? name, LimiteDeTaxaOptions options)
    {
        var erros = new List<string>();
        Verificar(options.Api.Geral.Limite, "LimiteDeTaxa:Api:Geral:Limite", erros);
        Verificar(options.Api.Geral.JanelaSegundos, "LimiteDeTaxa:Api:Geral:JanelaSegundos", erros);
        Verificar(options.Api.Upload.Limite, "LimiteDeTaxa:Api:Upload:Limite", erros);
        Verificar(options.Api.Upload.JanelaSegundos, "LimiteDeTaxa:Api:Upload:JanelaSegundos", erros);
        Verificar(options.Api.TetoGlobal.Simultaneas, "LimiteDeTaxa:Api:TetoGlobal:Simultaneas", erros);
        return erros.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(erros);
    }
    private static void Verificar(int valor, string chave, List<string> erros)
    { if (valor <= 0) erros.Add($"Configuração inválida: '{chave}' deve ser maior que zero."); }
}
