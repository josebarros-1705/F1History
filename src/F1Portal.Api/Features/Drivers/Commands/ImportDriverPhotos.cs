using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.Drivers.ExternalClients.OpenF1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Features.Drivers.Commands;

public static class ImportDriverPhotos
{
    public sealed record Command : IRequest<Response>;

    public sealed record Response(int Matched, int Updated);

    internal sealed class Handler(AppDbContext db, OpenF1Client openF1) : IRequestHandler<Command, Response>
    {
        public async ValueTask<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var drivers = await openF1.GetLatestSessionDriversAsync(cancellationToken);

            var numberToPhoto = drivers
                .Where(dto => dto.DriverNumber is not null && dto.HeadshotUrl is not null)
                .GroupBy(dto => dto.DriverNumber!.Value)
                .ToDictionary(group => group.Key, group => group.First().FullResolutionHeadshotUrl);

            if (numberToPhoto.Count == 0)
            {
                return new Response(0, 0);
            }

            var numbers = numberToPhoto.Keys.ToList();
            var matchedDrivers = await db.Drivers
                .Where(driver => driver.PermanentNumber != null && numbers.Contains(driver.PermanentNumber.Value))
                .ToListAsync(cancellationToken);

            var updated = 0;
            foreach (var driver in matchedDrivers)
            {
                driver.PhotoUrl = numberToPhoto[driver.PermanentNumber!.Value];
                updated++;
            }

            await db.SaveChangesAsync(cancellationToken);

            return new Response(matchedDrivers.Count, updated);
        }
    }
}
