using F1Portal.Api.Common.Integrations.Jolpica;
using F1Portal.Api.Features.Constructors;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Common.Persistence;

/// <summary>
/// Resolves Jolpica identifiers to entity keys during an import, creating missing
/// drivers and constructors on the way.
/// </summary>
/// <remarks>
/// Race results and standings both reference drivers and constructors, and the payloads
/// carry the full objects. Creating them here keeps the history import self-sufficient
/// rather than dependent on the separate drivers import having run first.
/// Identifier maps are held for the lifetime of one import run to avoid a query per row.
/// </remarks>
public sealed class ReferenceDataWriter(AppDbContext db)
{
    private Dictionary<string, int>? _driverIds;
    private Dictionary<string, int>? _constructorIds;

    public async Task<int> EnsureDriverAsync(JolpicaResultDriverDto dto, CancellationToken cancellationToken)
    {
        _driverIds ??= await db.Drivers.ToDictionaryAsync(
            driver => driver.JolpicaDriverId, driver => driver.Id, cancellationToken);

        if (_driverIds.TryGetValue(dto.DriverId, out var existingId))
        {
            return existingId;
        }

        var driver = new Driver
        {
            JolpicaDriverId = dto.DriverId,
            GivenName = dto.GivenName,
            FamilyName = dto.FamilyName,
            Code = dto.Code,
            PermanentNumber = JolpicaParsing.ToNullableInt(dto.PermanentNumber),
            DateOfBirth = DateOnly.TryParse(dto.DateOfBirth, out var dateOfBirth) ? dateOfBirth : null,
            Nationality = dto.Nationality,
            Url = dto.Url,
        };

        db.Drivers.Add(driver);
        await db.SaveChangesAsync(cancellationToken);

        _driverIds[dto.DriverId] = driver.Id;
        return driver.Id;
    }

    public async Task<int> EnsureConstructorAsync(JolpicaConstructorDto dto, CancellationToken cancellationToken)
    {
        _constructorIds ??= await db.Constructors.ToDictionaryAsync(
            constructor => constructor.JolpicaConstructorId, constructor => constructor.Id, cancellationToken);

        if (_constructorIds.TryGetValue(dto.ConstructorId, out var existingId))
        {
            return existingId;
        }

        var constructor = new Constructor
        {
            JolpicaConstructorId = dto.ConstructorId,
            Name = dto.Name,
            Nationality = dto.Nationality,
            Url = dto.Url,
        };

        db.Constructors.Add(constructor);
        await db.SaveChangesAsync(cancellationToken);

        _constructorIds[dto.ConstructorId] = constructor.Id;
        return constructor.Id;
    }
}
