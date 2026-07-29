using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GaussHacking.Application.Abstractions
{
    public enum LogLevel
    {
        Info,
        Success,
        Warning,
        Error,
    }

    public sealed record LogEntry(DateTimeOffset Timestamp, LogLevel Level, string Message);

    /// <summary>Registro de eventos da aplicação, também exibido na tela de Registro.</summary>
    public interface IAppLogger
    {
        Task WriteAsync(LogLevel level, string message, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LogEntry>> ReadRecentAsync(int maxEntries, CancellationToken cancellationToken = default);

        Task ClearAsync(CancellationToken cancellationToken = default);
    }
}
