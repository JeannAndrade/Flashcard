using System.Net;
using LumiaFoundation.AspNetCore.Commons.Extensions;
using LumiaFoundation.AspNetCore.HealthChecks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Service.Extensions;

namespace Service.Test.Saude;

public sealed class ServiceHealthChecksTests
{
    [Fact]
    public void Saude_WhenConfigureHealthChecksChamado_RegistraUmaVerificacaoDeBancoComTagReady()
    {
        var services = new ServiceCollection();

        services.ConfigureHealthChecks();

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;
        var checks = options.Registrations.Where(registration => registration.Name == ServiceExtensions.DomainDatabaseCheckName).ToList();

        var check = Assert.Single(checks);
        Assert.Contains(LumiaHealthCheckTags.Ready, check.Tags);
    }

    [Fact]
    public async Task Saude_WhenLivenessConsultada_NaoSobeBanco()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services.AddRouting().AddHealthChecks().AddCheck("banco", () =>
                    throw new InvalidOperationException("O banco não deveria ser consultado na liveness."),
                    tags: [LumiaHealthCheckTags.Ready]))
                .Configure(app => app.UseRouting().UseEndpoints(endpoints => endpoints.MapLumiaHealthChecks())))
            .StartAsync();

        var response = await host.GetTestClient().GetAsync(LumiaHealthCheckPaths.Live);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
