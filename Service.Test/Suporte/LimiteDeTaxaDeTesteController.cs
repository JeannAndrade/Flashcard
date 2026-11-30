using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Test.Suporte.Api;

namespace Service.Test.Suporte;

[ApiController]
[Route("teste")]
public sealed class LimiteDeTaxaDeTesteController(PortaoDeTeste portao) : ControllerBase
{
    [HttpGet("limitado")]
    public IActionResult Limitado() => Ok();

    [HttpGet("upload")]
    [EnableRateLimiting(Service.Configuracao.LimiteDeTaxaOptions.PoliticaUpload)]
    public IActionResult Upload() => Ok();

    [HttpGet("lento")]
    public async Task<IActionResult> Lento(CancellationToken cancellationToken)
    {
        await portao.EsperarAsync(cancellationToken);
        return Ok();
    }
}
