using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.ExternalClients.OpenF1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace F1Portal.Tests.Fixtures;

public sealed class ImportDriverPhotosApiFixture : ApiFixture
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.AddHttpClient<OpenF1Client>(client => client.BaseAddress = new Uri("https://fake-openf1.test/"))
                .ConfigurePrimaryHttpMessageHandler(() => new FakeOpenF1Handler());
        });
    }
}
