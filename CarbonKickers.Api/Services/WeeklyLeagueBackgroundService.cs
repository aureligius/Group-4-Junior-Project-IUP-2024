using CarbonKickers.Application.Leagues;

namespace CarbonKickers.Api.Services;

public sealed class WeeklyLeagueBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WeeklyLeagueBackgroundService> _logger;

    public WeeklyLeagueBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<WeeklyLeagueBackgroundService> logger
    )
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var provisioner =
                    scope.ServiceProvider.GetRequiredService<IWeeklyLeagueProvisioner>();

                await provisioner.EnsureCurrentWeekLeaguesAsync(
                    throwOnInvalidRules: false,
                    stoppingToken
                );
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to automatically provision weekly leagues."
                );
            }

            var delay = GetDelayUntilNextCheck();
            await Task.Delay(delay, stoppingToken);
        }
    }

    private static TimeSpan GetDelayUntilNextCheck()
    {
        var now = DateTime.UtcNow;
        var daysSinceMonday = ((int)now.DayOfWeek + 6) % 7;
        var nextMondayUtc = now.Date.AddDays(7 - daysSinceMonday).AddSeconds(5);
        var untilNextMonday = nextMondayUtc - now;
        var oneHour = TimeSpan.FromHours(1);

        return untilNextMonday > TimeSpan.Zero && untilNextMonday < oneHour
            ? untilNextMonday
            : oneHour;
    }
}
