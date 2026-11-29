namespace Presentation.Configuracao;

public sealed class ApiOptions
{
    public const string Secao = "FlashcardApi";
    public const string ChaveBaseAddress = Secao + ":BaseAddress";
    public string? BaseAddress { get; set; }
}
