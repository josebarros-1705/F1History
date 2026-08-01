using F1Portal.Api.Common.Persistence;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.Drivers.Queries;

public static class GetDrivers
{
    public sealed record Query(int Page = 1, int PageSize = 20) : IRequest<Response>;

    public sealed record DriverSummary(
        string DriverId, string GivenName, string FamilyName, string? Code, int? PermanentNumber, string? Nationality);

    public sealed record Response(IReadOnlyList<DriverSummary> Items, int TotalCount, int Page, int PageSize);

    public sealed class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
            RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        }
    }

    internal sealed class Handler(AppDbContext db) : IRequestHandler<Query, Response>
    {
        public async ValueTask<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var baseQuery = db.Drivers.AsNoTracking().OrderBy(driver => driver.FamilyName);

            var totalCount = await baseQuery.CountAsync(cancellationToken);

            var items = await baseQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(driver => new DriverSummary(
                    driver.JolpicaDriverId, driver.GivenName, driver.FamilyName, driver.Code, driver.PermanentNumber, driver.Nationality))
                .ToListAsync(cancellationToken);

            return new Response(items, totalCount, query.Page, query.PageSize);
        }
    }
}
