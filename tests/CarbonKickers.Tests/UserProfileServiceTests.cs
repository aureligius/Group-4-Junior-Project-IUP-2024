using CarbonKickers.Domain.Entities;
using CarbonKickers.Infrastructure.Services;

namespace CarbonKickers.Tests;

public sealed class UserProfileServiceTests
{
    [Fact]
    public async Task GetProfileAsync_FallsBackToCarWhenUnset()
    {
        await using var db = TestDb.Create();

        var bicycle = new TransportMode { ModeName = "Bicycle", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };
        var user = new User { Username = "Alice", Email = "alice@example.com" };

        db.AddRange(bicycle, car, user);
        await db.SaveChangesAsync();

        var service = new UserProfileService(db);

        var profile = await service.GetProfileAsync(user.Id);

        Assert.Equal(car.Id, profile.DefaultBaselineTransportModeId);
        Assert.Equal("Car", profile.DefaultBaselineTransportModeName);
    }

    [Fact]
    public async Task UpdateBaselineModeAsync_PersistsSelectedMode()
    {
        await using var db = TestDb.Create();

        var bicycle = new TransportMode { ModeName = "Bicycle", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };
        var user = new User
        {
            Username = "Alice",
            Email = "alice@example.com",
            DefaultBaselineTransportModeId = car.Id,
        };

        db.AddRange(bicycle, car, user);
        await db.SaveChangesAsync();

        var service = new UserProfileService(db);

        var updated = await service.UpdateBaselineModeAsync(user.Id, bicycle.Id);

        Assert.Equal(bicycle.Id, updated.DefaultBaselineTransportModeId);
        Assert.Equal("Bicycle", updated.DefaultBaselineTransportModeName);
        Assert.Equal(bicycle.Id, db.Users.Single().DefaultBaselineTransportModeId);
    }
}
