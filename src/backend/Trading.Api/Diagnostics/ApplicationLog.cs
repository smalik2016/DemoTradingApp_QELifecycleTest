using Microsoft.Extensions.Logging;

namespace Trading.Api.Diagnostics;

internal static partial class ApplicationLog
{
    [LoggerMessage(EventId = 1101, Level = LogLevel.Information, Message = "Demo trading database initialized. Simulation mode only.")]
    internal static partial void DatabaseInitialized(ILogger logger);

    [LoggerMessage(EventId = 1102, Level = LogLevel.Error, Message = "Database initialization failed")]
    internal static partial void DatabaseInitializationFailed(ILogger logger, Exception exception);
}
