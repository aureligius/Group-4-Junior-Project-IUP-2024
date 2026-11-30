using CarbonKickers.Domain.Entities;
using CarbonKickers.Infrastructure.Services;

namespace CarbonKickers.Tests;

public sealed class LeagueServiceTests
{
    [Fact]
    public async Task GetCurrentLeagueAsync_AutomaticallyJoinsEligibleLeague()
    {
        await using var db = TestDb.Create();

        var user = new User
        {
            Username = "Testing",
            Email = "testing@example.com"
        };

        user.AddXp(150);

        var now = DateTime.UtcNow;

        var silverLeague = new League
        {
            TierName = "Silver",
            MinXp = 100,
            MaxXp = 299,
            StartDate = now.AddDays(-1),
            EndDate = now.AddDays(6)
        };

        db.AddRange(user, silverLeague);
        await db.SaveChangesAsync();

        var service = new LeagueService(db);

        var result = await service.GetCurrentLeagueAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal("Silver", result!.TierName);
        Assert.Equal(1, result.ParticipantCount);

        Assert.Single(db.LeagueParticipants);

        Assert.Equal(user.Id, db.LeagueParticipants.Single().UserId);
        Assert.Equal(silverLeague.Id, db.LeagueParticipants.Single().LeagueId);
    }

    [Fact]
    public async Task GetCurrentLeagueAsync_ReturnsNullWhenNoLeagueExists()
    {
        await using var db = TestDb.Create();

        var user = new User
        {
            Username = "Testing",
            Email = "testing@example.com"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new LeagueService(db);

        var result = await service.GetCurrentLeagueAsync(user.Id);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCurrentLeagueAsync_AutomaticallyCreatesWeeklyLeaguesFromTierRules()
    {
        await using var db = TestDb.Create();

        db.LeagueTierRules.AddRange(
            new LeagueTierRule { Id = 1, TierName = "Bronze", MinXp = 0, MaxXp = 99, IsActive = true },
            new LeagueTierRule { Id = 2, TierName = "Silver", MinXp = 100, MaxXp = 299, IsActive = true },
            new LeagueTierRule { Id = 3, TierName = "Gold", MinXp = 300, MaxXp = 699, IsActive = true },
            new LeagueTierRule { Id = 4, TierName = "Diamond", MinXp = 700, MaxXp = null, IsActive = true }
        );

        var user = new User
        {
            Username = "AutoLeagueUser",
            Email = "autoleague@example.com"
        };
        user.AddXp(120);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new LeagueService(db);

        var league = await service.GetCurrentLeagueAsync(user.Id);

        Assert.NotNull(league);
        Assert.Equal("Silver", league!.TierName);
        Assert.Equal(4, db.Leagues.Count());
        Assert.Single(db.LeagueParticipants);
    }

    [Fact]
    public async Task GetCurrentLeagueAsync_RelegatesBottomTwoPlayersNextWeek()
    {
        await using var db = TestDb.Create();

        var walk = new TransportMode { ModeName = "Walk", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };

        var now = DateTime.UtcNow;
        var daysSinceMonday = ((int)now.DayOfWeek + 6) % 7;
        var currentWeekStart = now.Date.AddDays(-daysSinceMonday);
        var previousWeekStart = currentWeekStart.AddDays(-7);

        var prevBronze = new League { TierName = "Bronze", MinXp = 0, MaxXp = 99, StartDate = previousWeekStart, EndDate = currentWeekStart };
        var prevSilver = new League { TierName = "Silver", MinXp = 100, MaxXp = 299, StartDate = previousWeekStart, EndDate = currentWeekStart };

        var curBronze = new League { TierName = "Bronze", MinXp = 0, MaxXp = 99, StartDate = currentWeekStart, EndDate = currentWeekStart.AddDays(7) };
        var curSilver = new League { TierName = "Silver", MinXp = 100, MaxXp = 299, StartDate = currentWeekStart, EndDate = currentWeekStart.AddDays(7) };

        var u1 = new User { Username = "P1", Email = "p1@example.com" };
        var u2 = new User { Username = "P2", Email = "p2@example.com" };
        var u3 = new User { Username = "P3", Email = "p3@example.com" };
        var u4 = new User { Username = "P4", Email = "p4@example.com" };

        foreach (var u in new[] { u1, u2, u3, u4 })
        {
            u.AddXp(150);
        }

        db.AddRange(walk, car, prevBronze, prevSilver, curBronze, curSilver, u1, u2, u3, u4);
        await db.SaveChangesAsync();

        db.LeagueParticipants.AddRange(
            new LeagueParticipant { LeagueId = prevSilver.Id, UserId = u1.Id, Xp = 150, JoinedAt = previousWeekStart },
            new LeagueParticipant { LeagueId = prevSilver.Id, UserId = u2.Id, Xp = 150, JoinedAt = previousWeekStart },
            new LeagueParticipant { LeagueId = prevSilver.Id, UserId = u3.Id, Xp = 150, JoinedAt = previousWeekStart },
            new LeagueParticipant { LeagueId = prevSilver.Id, UserId = u4.Id, Xp = 150, JoinedAt = previousWeekStart }
        );

        var emission = new ClimatiqEmissionService();
        foreach (var (user, km) in new[] { (u1, 10.0), (u2, 8.0), (u3, 4.0), (u4, 1.0) })
        {
            var trip = new TripLog
            {
                UserId = user.Id,
                DistanceKm = km,
                BaselineDistanceKm = km,
                TransportMode = walk,
                BaselineTransportMode = car,
                LoggedAt = previousWeekStart.AddDays(1),
            };
            trip.CalculateSavings(emission, car);
            db.TripLogs.Add(trip);
        }

        await db.SaveChangesAsync();

        var service = new LeagueService(db);

        var p4League = await service.GetCurrentLeagueAsync(u4.Id);
        var p1League = await service.GetCurrentLeagueAsync(u1.Id);

        Assert.NotNull(p4League);
        Assert.Equal("Bronze", p4League!.TierName);
        Assert.NotNull(p1League);
        Assert.Equal("Silver", p1League!.TierName);
    }
}