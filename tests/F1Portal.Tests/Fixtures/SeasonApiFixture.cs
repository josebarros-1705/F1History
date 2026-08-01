using F1Portal.Api.Common.Caching;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace F1Portal.Tests.Fixtures;

/// <summary>A clock the test drives, so race-state rules can be asserted deterministically.</summary>
public sealed class TestTimeProvider : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 8, 20, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}

public sealed class SeasonApiFixture : ApiFixture
{
    public TestTimeProvider Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    /// <summary>
    /// Clears the database and the response caches. Cache keys are season-scoped, not
    /// time-scoped, so without eviction one test's cached response would answer the next
    /// test's request after the clock or the seed data changed.
    /// </summary>
    public async Task ResetAsync()
    {
        await ResetDatabaseAsync();

        var cache = Services.GetRequiredService<HybridCache>();

        foreach (var tag in CacheTags.All)
        {
            await cache.RemoveByTagAsync(tag);
        }
    }
}
