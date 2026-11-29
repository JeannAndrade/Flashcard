namespace Service.Configuracao;

public static class CalculadoraDeRetryAfter
{
    public static int Calcular(TimeSpan espera) => Math.Max(1, (int)Math.Ceiling(espera.TotalSeconds));
}
