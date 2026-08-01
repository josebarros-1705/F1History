using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers.Queries;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.Drivers.Commands;

public static class ImportDrivers
{
    private const int PageSize = 100;

    public sealed record Command : IRequest<Response>;

    public sealed record Response(int TotalFetched, int Inserted, int Updated);

    internal sealed class Handler(AppDbContext db, JolpicaClient jolpica) : IRequestHandler<Command, Response>
    {
        public async ValueTask<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var inserted = 0;
            var updated = 0;
            var offset = 0;

            while (true)
            {
                var page = await jolpica.GetDriversPageAsync(offset, PageSize, cancellationToken);
                var drivers = page.MRData.DriverTable.Drivers;

                if (drivers.Count == 0)
                {
                    break;
                }

                var jolpicaIds = drivers.Select(dto => dto.DriverId).ToList();
                var existingDrivers = await db.Drivers
                    .Where(driver => jolpicaIds.Contains(driver.JolpicaDriverId))
                    .ToDictionaryAsync(driver => driver.JolpicaDriverId, cancellationToken);

                foreach (var dto in drivers)
                {
                    if (existingDrivers.TryGetValue(dto.DriverId, out var entity))
                    {
                        dto.ApplyTo(entity);
                        updated++;
                    }
                    else
                    {
                        db.Drivers.Add(dto.ToEntity());
                        inserted++;
                    }
                }

                await db.SaveChangesAsync(cancellationToken);

                offset += PageSize;
                if (drivers.Count < PageSize)
                {
                    break;
                }
            }

            return new Response(inserted + updated, inserted, updated);
        }
    }
}
