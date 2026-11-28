using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Trading.Api.Diagnostics;

public sealed record DiagnosticLogEntry(
    DateTimeOffset Timestamp,
    string Level,
    string Category,
    int EventId,
    string Message,
    string? CorrelationId,
    IReadOnlyDictionary<string, object?> Properties);

public sealed class DiagnosticLogBuffer
{
    private const int Capacity = 500;
    private readonly ConcurrentQueue<DiagnosticLogEntry> entries = new();

    internal void Add(DiagnosticLogEntry entry)
    {
        entries.Enqueue(entry);
        while (entries.Count > Capacity) entries.TryDequeue(out _);
    }

    public IReadOnlyList<DiagnosticLogEntry> Read(int take) => entries.ToArray().TakeLast(Math.Clamp(take, 1, 200)).Reverse().ToArray();
}

public sealed class DiagnosticLogProvider(DiagnosticLogBuffer buffer) : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider scopeProvider = new LoggerExternalScopeProvider();

    public ILogger CreateLogger(string categoryName) => new BufferLogger(categoryName, buffer, () => scopeProvider);
    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => this.scopeProvider = scopeProvider;
    public void Dispose() { }

    private sealed class BufferLogger(string category, DiagnosticLogBuffer target, Func<IExternalScopeProvider> getScopes) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => getScopes().Push(state);
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var properties = new Dictionary<string, object?>();
            if (state is IEnumerable<KeyValuePair<string, object?>> values)
                foreach (var pair in values)
                    if (pair.Key != "{OriginalFormat}") properties[pair.Key] = pair.Value;

            getScopes().ForEachScope((scope, targetProperties) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object>> scopeValues)
                    foreach (var pair in scopeValues) targetProperties[pair.Key] = pair.Value;
            }, properties);

            var correlationId = properties.TryGetValue("CorrelationId", out var value) ? value?.ToString() : null;
            target.Add(new DiagnosticLogEntry(DateTimeOffset.UtcNow, logLevel.ToString(), category, eventId.Id,
                formatter(state, null), correlationId, properties));
        }
    }
}
