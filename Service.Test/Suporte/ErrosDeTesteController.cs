using LumiaFoundation.Core.Domain.Exceptions;
using LumiaFoundation.Logger.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Service.Test.Suporte;

[ApiController]
[Route("teste")]
public sealed class ErrosDeTesteController(ILoggerManager logger, ILogger<ErrosDeTesteController> frameworkLogger) : ControllerBase
{
    [HttpGet("nao-encontrado")]
    public IActionResult NaoEncontrado() => throw new EntityNotFoundException("recurso não encontrado");

    [HttpGet("em-uso")]
    public IActionResult EmUso() => throw new EntityInUseException("recurso em uso");

    [HttpGet("validacao")]
    public IActionResult Validacao() => throw new CommandValidationException("comando inválido");

    [HttpGet("interno")]
    public IActionResult Interno() => throw new InvalidOperationException("segredo-interno");

    [HttpGet("log-manager")]
    public IActionResult LogManager()
    {
        logger.LogInfo("mensagem do ILoggerManager");
        return Ok();
    }

    [HttpGet("log-framework")]
    public IActionResult LogFramework()
    {
        frameworkLogger.LogInformation("mensagem do ILogger");
        return Ok();
    }

    [HttpGet("requisicao")]
    public object Requisicao() => new { esquema = Request.Scheme, ip = HttpContext.Connection.RemoteIpAddress?.ToString() };

    [HttpGet("dono")]
    public object Dono() => new { dono = System.Diagnostics.Activity.Current?.GetTagItem("lumia.owner_id") };
}
