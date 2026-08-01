using F1Portal.Api.Common.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.Drivers.Queries;

public static class GetDriverById
{
    public sealed record Query(string DriverId) : IRequest<Response?>;

    public sealed record Response(
        string DriverId, string GivenName, string FamilyName, string? Code,
        int? PermanentNumber, DateOnly? DateOfBirth, string? Nationality, string? Url, string? PhotoUrl);

    internal sealed class Handler(AppDbContext db) : IRequestHandler<Query, Response?>
    {
        public async ValueTask<Response?> Handle(Query query, CancellationToken cancellationToken) =>
            await db.Drivers
                .AsNoTracking()
                .Where(driver => driver.JolpicaDriverId == query.DriverId)
                .Select(driver => new Response(
                    driver.JolpicaDriverId, driver.GivenName, driver.FamilyName, driver.Code,
                    driver.PermanentNumber, driver.DateOfBirth, driver.Nationality, driver.Url, driver.PhotoUrl))
                .FirstOrDefaultAsync(cancellationToken);
    }
}
