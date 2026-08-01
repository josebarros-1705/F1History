using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Queries;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Fixtures;

public sealed class ImportDriversApiFixture : ApiFixture
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.AddHttpClient<JolpicaClient>(client => client.BaseAddress = new Uri("https://fake-jolpica.test/"))
                .ConfigurePrimaryHttpMessageHandler(() => new FakeJolpicaHandler());
        });
    }
}
