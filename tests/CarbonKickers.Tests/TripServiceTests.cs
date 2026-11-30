using CarbonKickers.Domain.Entities;
using CarbonKickers.Domain.Interfaces;
using CarbonKickers.Domain.Models;
using CarbonKickers.Infrastructure.Services;
using CarbonKickers.Shared.Contracts;

namespace CarbonKickers.Tests;

public sealed class TripServiceTests
{
    [Fact]
    public async Task CreateAsync_UsesProfileBaselineAndStandardizedXp()
    {
        await using var db = TestDb.Create();

        var walk = new TransportMode { ModeName = "Walk", EmissionFactorPerKm = 0 };
        var bicycle = new TransportMode { ModeName = "Bicycle", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };

        db.TransportModes.AddRange(walk, bicycle, car);
        await db.SaveChangesAsync();

        var user = new User
        {
            Username = "Rider",
            Email = "rider@example.com",
            DefaultBaselineTransportModeId = bicycle.Id,
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var maps = new FakeMapsService(5.0);
        var service = new TripService(
            db,
            maps,
            new ClimatiqEmissionService(),
            new BadgeService(db),
            new LeagueService(db)
        );

        var response = await service.CreateAsync(
            user.Id,
            new CreateTripRequest
            {
                Origin = "Home",
                OriginPlaceId = "place-home",
                Destination = "Campus",
                DestinationPlaceId = "place-campus",
                TransportModeId = walk.Id,
            }
        );

        Assert.Equal("Bicycle", response.BaselineTransportModeName);
        Assert.Equal(0, response.Co2SavedKg, 2);
        Assert.Equal(9, response.XpEarned);
        Assert.Equal(0, user.TotalCo2SavedKg, 2);
        Assert.Equal(9, user.GreenXp);
        Assert.Equal(1, maps.CallCount);
    }

    [Fact]
    public async Task CreateAsync_ReusesRouteWhenActualAndProfileBaselineMatch()
    {
        await using var db = TestDb.Create();

        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };
        db.TransportModes.Add(car);
        await db.SaveChangesAsync();

        var user = new User
        {
            Username = "Driver",
            Email = "driver@example.com",
            DefaultBaselineTransportModeId = car.Id,
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var maps = new FakeMapsService(10.0);
        var service = new TripService(
            db,
            maps,
            new ClimatiqEmissionService(),
            new BadgeService(db),
            new LeagueService(db)
        );

        var response = await service.CreateAsync(
            user.Id,
            new CreateTripRequest
            {
                Origin = "A",
                OriginPlaceId = "place-a",
                Destination = "B",
                DestinationPlaceId = "place-b",
                TransportModeId = car.Id,
            }
        );

        Assert.Equal(1, maps.CallCount);
        Assert.Equal(0, response.Co2SavedKg);
        Assert.Equal(0, response.XpEarned);
    }

    private sealed class FakeMapsService(double distanceKm) : IMapsService
    {
        public int CallCount { get; private set; }

        public Task<RouteDistanceResult> CalculateDistanceAsync(
            string originPlaceId,
            string destinationPlaceId,
            string requestedTransportModeName
        )
        {
            CallCount++;
            return Task.FromResult(
                new RouteDistanceResult(distanceKm, requestedTransportModeName.ToUpperInvariant(), false)
            );
        }
    }
}
