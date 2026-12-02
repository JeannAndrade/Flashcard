using System.Text.Json;

namespace Presentation.Test.Configuracao;

public sealed class ArquivosDeConfiguracaoTests
{
    [Fact]
    public void Configuracao_WhenAppsettings_NaoContemSegredoNemEnderecoDaApi()
    {
        var arquivos = Directory.GetFiles(ObterRaizDaPresentation(), "appsettings*.json");
        Assert.NotEmpty(arquivos);
        foreach (var arquivo in arquivos)
        {
            var texto = File.ReadAllText(arquivo);
            Assert.DoesNotContain("Password=", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ConnectionStrings", texto, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("FlashcardApi", texto, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Configuracao_WhenLaunchSettings_NaoTemPerfilHttps()
    {
        var arquivo = Path.Combine(ObterRaizDaPresentation(), "Properties", "launchSettings.json");
        using var documento = JsonDocument.Parse(File.ReadAllText(arquivo));
        Assert.DoesNotContain(documento.RootElement.GetProperty("profiles").EnumerateObject(), perfil =>
            perfil.Value.TryGetProperty("applicationUrl", out var url) && url.GetString()?.Contains("https://", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static string ObterRaizDaPresentation() => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Presentation"));
}
