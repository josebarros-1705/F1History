using F1Portal.Api.Common.Integrations.F1Circuits;
using F1Portal.Api.Common.Integrations.Jolpica;
using F1Portal.Api.Common.Integrations.OpenF1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace F1Portal.Tests.Fixtures;

/// <summary>
/// Test host wired to fake Jolpica and f1-circuits endpoints, so import behaviour can be
/// exercised without touching either live service.
/// </summary>
public sealed class ImportApiFixture : ApiFixture
{
    public FakeJolpicaApiHandler Jolpica { get; } = new();

    public FakeF1CircuitsHandler F1Circuits { get; } = new();

    public FakeOpenF1TeamHandler OpenF1 { get; } = new();

    public TestTimeProvider Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.AddHttpClient<JolpicaApiClient>(client =>
                client.BaseAddress = new Uri("https://jolpica.test/"))
                .ConfigurePrimaryHttpMessageHandler(() => Jolpica);

            services.AddHttpClient<F1CircuitsClient>(client =>
                client.BaseAddress = new Uri("https://f1circuits.test/"))
                .ConfigurePrimaryHttpMessageHandler(() => F1Circuits);

            services.AddHttpClient<OpenF1TeamClient>(client =>
                client.BaseAddress = new Uri("https://openf1.test/"))
                .ConfigurePrimaryHttpMessageHandler(() => OpenF1);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
