using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Presentation.Saude;

namespace Presentation.Test.Saude;

public sealed class ApiProntaHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_WhenTokenCancelado_NaoEngoleCancelamento()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = new Handler((_, token) =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var check = new ApiProntaHealthCheck(new Factory(new HttpClient(handler) { BaseAddress = new("http://api.teste") }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check.CheckHealthAsync(new HealthCheckContext(), cancellation.Token));
    }

    private sealed class Factory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> responder) : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responder(request, cancellationToken));
    }
}
