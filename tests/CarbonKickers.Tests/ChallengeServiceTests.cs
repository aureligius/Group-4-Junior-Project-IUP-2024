using CarbonKickers.Domain.Entities;
using CarbonKickers.Infrastructure.Services;
using CarbonKickers.Shared.Contracts;

namespace CarbonKickers.Tests;

public sealed class ChallengeServiceTests
{
    [Fact]
    public async Task CreateAsync_RejectsSelfChallenge()
    {
        await using var db = TestDb.Create();

        var user = new User
        {
            Username = "Testing",
            Email = "testing@example.com"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new ChallengeService(db);

        var request = new CreateChallengeRequest
        {
            OpponentUsername = "Testing",
            StartDate = DateTimeOffset.UtcNow.AddHours(1),
            EndDate = DateTimeOffset.UtcNow.AddDays(7)
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(user.Id, request));

        Assert.Equal(
            "You cannot challenge yourself.",
            exception.Message);
    }

    [Fact]
    public async Task AcceptAsync_OnlyAllowsTheOpponent()
    {
        await using var db = TestDb.Create();

        var challenger = new User
        {
            Username = "Challenger",
            Email = "challenger@example.com"
        };

        var opponent = new User
        {
            Username = "Opponent",
            Email = "opponent@example.com"
        };

        db.Users.AddRange(challenger, opponent);
        await db.SaveChangesAsync();

        var service = new ChallengeService(db);

        var createdChallenge = await service.CreateAsync(
            challenger.Id,
            new CreateChallengeRequest
            {
                OpponentUsername = "Opponent",
                StartDate = DateTimeOffset.UtcNow.AddHours(1),
                EndDate = DateTimeOffset.UtcNow.AddDays(7)
            });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.AcceptAsync(
                challenger.Id,
                createdChallenge.Id));

        var acceptedChallenge = await service.AcceptAsync(
            opponent.Id,
            createdChallenge.Id);

        Assert.Equal("Accepted", acceptedChallenge.Status);
    }

    [Fact]
    public async Task CreateAsync_RejectsSecondActiveChallengeWithSameUser()
    {
        await using var db = TestDb.Create();

        var challenger = new User
        {
            Username = "Challenger",
            Email = "challenger@example.com"
        };

        var opponent = new User
        {
            Username = "Opponent",
            Email = "opponent@example.com"
        };

        db.Users.AddRange(challenger, opponent);
        await db.SaveChangesAsync();

        var service = new ChallengeService(db);

        var request = new CreateChallengeRequest
        {
            OpponentUsername = "Opponent",
            StartDate = DateTimeOffset.UtcNow.AddHours(1),
            EndDate = DateTimeOffset.UtcNow.AddDays(7)
        };

        await service.CreateAsync(challenger.Id, request);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(challenger.Id, request));

        Assert.Equal(
            "You already have a pending or active challenge with this user.",
            exception.Message);
    }

    [Fact]
    public async Task GetMineAsync_ScoresChallengeFairlyRegardlessOfPersonalBaseline()
    {
        await using var db = TestDb.Create();

        var walk = new TransportMode { ModeName = "Walk", EmissionFactorPerKm = 0 };
        var bicycle = new TransportMode { ModeName = "Bicycle", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };

        var bikeUser = new User
        {
            Username = "BikeUser",
            Email = "bike@example.com",
            DefaultBaselineTransportMode = bicycle
        };

        var carUser = new User
        {
            Username = "CarUser",
            Email = "car@example.com",
            DefaultBaselineTransportMode = car
        };

        var start = DateTime.UtcNow.AddMinutes(1);
        var end = start.AddDays(7);

        var challenge = new Challenge
        {
            ChallengerId = bikeUser.Id,
            OpponentId = carUser.Id,
            StartDate = start,
            EndDate = end,
            Status = CarbonKickers.Domain.Enums.ChallengeStatus.Accepted
        };

        var emissionService = new ClimatiqEmissionService();

        var bikeUserWalkTrip = new TripLog
        {
            UserId = bikeUser.Id,
            DistanceKm = 5,
            BaselineDistanceKm = 5,
            TransportMode = walk,
            BaselineTransportMode = bicycle,
            LoggedAt = start.AddHours(1)
        };
        bikeUserWalkTrip.CalculateSavings(emissionService, car);

        var carUserWalkTrip = new TripLog
        {
            UserId = carUser.Id,
            DistanceKm = 5,
            BaselineDistanceKm = 5,
            TransportMode = walk,
            BaselineTransportMode = car,
            LoggedAt = start.AddHours(2)
        };
        carUserWalkTrip.CalculateSavings(emissionService, car);

        db.AddRange(walk, bicycle, car, bikeUser, carUser, challenge, bikeUserWalkTrip, carUserWalkTrip);
        await db.SaveChangesAsync();

        var service = new ChallengeService(db);

        var challenges = await service.GetMineAsync(bikeUser.Id);
        var result = Assert.Single(challenges);

        Assert.Equal(9, result.ChallengerXp);
        Assert.Equal(9, result.OpponentXp);
    }

    [Fact]
    public async Task AcceptAsync_StartsChallengeWindowAtAcceptance()
    {
        await using var db = TestDb.Create();

        var walk = new TransportMode { ModeName = "Walk", EmissionFactorPerKm = 0 };
        var car = new TransportMode { ModeName = "Car", EmissionFactorPerKm = 0.192 };

        var challenger = new User { Username = "Challenger", Email = "challenger@example.com" };
        var opponent = new User { Username = "Opponent", Email = "opponent@example.com" };

        var pendingStart = DateTime.UtcNow.AddDays(-2);
        var pendingEnd = pendingStart.AddDays(7);

        var challenge = new Challenge
        {
            ChallengerId = challenger.Id,
            OpponentId = opponent.Id,
            StartDate = pendingStart,
            EndDate = pendingEnd,
            Status = CarbonKickers.Domain.Enums.ChallengeStatus.Pending
        };

        var preAcceptTrip = new TripLog
        {
            UserId = challenger.Id,
            DistanceKm = 10,
            BaselineDistanceKm = 10,
            TransportMode = walk,
            BaselineTransportMode = car,
            LoggedAt = DateTime.UtcNow.AddDays(-1)
        };
        preAcceptTrip.CalculateSavings(new ClimatiqEmissionService(), car);

        db.AddRange(walk, car, challenger, opponent, challenge, preAcceptTrip);
        await db.SaveChangesAsync();

        var service = new ChallengeService(db);
        var accepted = await service.AcceptAsync(opponent.Id, challenge.Id);

        Assert.Equal("Accepted", accepted.Status);
        Assert.True(accepted.StartDate > preAcceptTrip.LoggedAt);
        Assert.Equal(7, (accepted.EndDate - accepted.StartDate).TotalDays, 2);
        Assert.Equal(0, accepted.ChallengerXp);
    }
}