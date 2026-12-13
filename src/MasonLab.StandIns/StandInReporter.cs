using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MasonLab.StandIns;

// One line per stand-in at start: a warning in strict environments (where only allowed ones get this far) and where strict
// mode was lifted, else information.
internal sealed partial class StandInReporter(IStandIns standIns, ILogger<StandInReporter> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var level = standIns.IsStrict || standIns.IsLifted ? LogLevel.Warning : LogLevel.Information;
        foreach (var standIn in standIns.All)
        {
            Log(logger, level, standIn.Key, standIn.Description);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(EventId = 1, Message = "Stand-in in effect ({Key}): {Description}")]
    private static partial void Log(ILogger logger, LogLevel level, string key, string description);
}
