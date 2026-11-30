namespace CarbonKickers.Domain.Entities;

using CarbonKickers.Domain.Interfaces;

public class TripLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Origin { get; set; } = string.Empty;
    public string? OriginPlaceId { get; set; }
    public string Destination { get; set; } = string.Empty;
    public string? DestinationPlaceId { get; set; }
    public double DistanceKm { get; set; }

    public double BaselineDistanceKm { get; set; }

    public string ActualRouteMode { get; set; } = "DRIVE";
    public bool ActualDistanceIsEstimated { get; set; }

    public string BaselineRouteMode { get; set; } = "DRIVE";
    public bool BaselineDistanceIsEstimated { get; set; }

    public int TransportModeId { get; set; }
    public TransportMode TransportMode { get; set; } = null!;

    public int BaselineTransportModeId { get; set; }
    public TransportMode BaselineTransportMode { get; set; } = null!;

    public double Co2EmittedKg { get; private set; }
    public double BaselineCo2EmittedKg { get; private set; }
    public double Co2SavedKg { get; private set; }
    public double StandardizedCo2SavedKg { get; private set; }
    public int XpEarned { get; private set; }
    public DateTime LoggedAt { get; set; } = DateTime.UtcNow;

    public void CalculateSavings(IEmissionService emissionService) =>
        CalculateSavings(emissionService, BaselineTransportMode);

    public void CalculateSavings(
        IEmissionService emissionService,
        TransportMode standardReferenceMode)
    {
        ArgumentNullException.ThrowIfNull(emissionService);
        ArgumentNullException.ThrowIfNull(standardReferenceMode);

        var actualFactor = emissionService.GetEmissionFactor(TransportMode);

        Co2EmittedKg = emissionService.CalculateEmissions(DistanceKm, actualFactor);

        var baselineFactor = emissionService.GetEmissionFactor(BaselineTransportMode);

        BaselineCo2EmittedKg = emissionService.CalculateEmissions(
            BaselineDistanceKm,
            baselineFactor
        );

        Co2SavedKg = Math.Max(0, BaselineCo2EmittedKg - Co2EmittedKg);

        var standardFactor = emissionService.GetEmissionFactor(standardReferenceMode);
        var standardBaselineEmissions = emissionService.CalculateEmissions(
            DistanceKm,
            standardFactor
        );

        StandardizedCo2SavedKg = Math.Max(0, standardBaselineEmissions - Co2EmittedKg);

        if (standardFactor <= 0 || actualFactor >= standardFactor || DistanceKm <= 0)
        {
            XpEarned = 0;
            return;
        }

        // Reward greener modes and apply diminishing returns beyond 10 km so long
        // transit commutes cannot easily outscore shorter active trips.
        var greenRatio = (standardFactor - actualFactor) / standardFactor;
        var effectiveDistanceKm = DistanceKm <= 10.0
            ? DistanceKm
            : 10.0 + Math.Sqrt(DistanceKm - 10.0);
        var effectiveSavedKg = emissionService.CalculateEmissions(
            effectiveDistanceKm,
            standardFactor - actualFactor
        );

        XpEarned = (int)Math.Floor(effectiveSavedKg * 10.0 * greenRatio);
    }
}
