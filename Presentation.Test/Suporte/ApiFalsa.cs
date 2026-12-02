using System.Net;
using System.Net.Http.Headers;

namespace Presentation.Test.Suporte;

public sealed class ApiFalsa : HttpMessageHandler
{
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
    public TimeSpan Atraso { get; set; }
    public bool FalharRede { get; set; }
    public List<RequisicaoApiFalsa> Requisicoes { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requisicoes.Add(new(request.Method, request.RequestUri?.PathAndQuery ?? string.Empty, request.Headers.Authorization is not null));
        await Task.Delay(Atraso, cancellationToken);
        if (FalharRede)
            throw new HttpRequestException("Falha simulada da API.");

        return new HttpResponseMessage(StatusCode) { Content = new StringContent(string.Empty) };
    }
}

public sealed record RequisicaoApiFalsa(HttpMethod Metodo, string Caminho, bool TemAuthorization);
