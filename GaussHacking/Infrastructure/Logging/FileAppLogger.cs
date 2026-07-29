using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;

namespace GaussHacking.Infrastructure.Logging
{
    /// <summary>Grava o registro em um arquivo de texto, uma linha por evento.</summary>
    public sealed class FileAppLogger : IAppLogger
    {
        private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss";
        private const char FieldSeparator = '|';

        private readonly SemaphoreSlim _fileLock = new(1, 1);
        private readonly string _logFilePath;

        public FileAppLogger(string logFilePath) => _logFilePath = logFilePath;

        public async Task WriteAsync(
            LogLevel level,
            string message,
            CancellationToken cancellationToken = default)
        {
            string line = string.Join(
                FieldSeparator,
                DateTimeOffset.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture),
                level.ToString(),
                message.ReplaceLineEndings(" "));

            await _fileLock.WaitAsync(cancellationToken);

            try
            {
                await File.AppendAllTextAsync(_logFilePath, line + Environment.NewLine, cancellationToken);
            }
            catch (IOException)
            {
                // O registro é auxiliar: falhar aqui não pode derrubar a operação do usuário.
            }
            finally
            {
                _fileLock.Release();
            }
        }

        public async Task<IReadOnlyList<LogEntry>> ReadRecentAsync(
            int maxEntries,
            CancellationToken cancellationToken = default)
        {
            if (!File.Exists(_logFilePath))
                return Array.Empty<LogEntry>();

            await _fileLock.WaitAsync(cancellationToken);

            try
            {
                string[] lines = await File.ReadAllLinesAsync(_logFilePath, cancellationToken);

                return lines
                    .AsEnumerable()
                    .Reverse()
                    .Select(TryParse)
                    .OfType<LogEntry>()
                    .Take(maxEntries)
                    .ToList();
            }
            catch (IOException)
            {
                return Array.Empty<LogEntry>();
            }
            finally
            {
                _fileLock.Release();
            }
        }

        public async Task ClearAsync(CancellationToken cancellationToken = default)
        {
            await _fileLock.WaitAsync(cancellationToken);

            try
            {
                File.Delete(_logFilePath);
            }
            catch (IOException)
            {
                // Idem: manter o arquivo antigo é preferível a interromper o usuário.
            }
            finally
            {
                _fileLock.Release();
            }
        }

        private static LogEntry? TryParse(string line)
        {
            string[] fields = line.Split(FieldSeparator, 3);

            if (fields.Length != 3)
                return null;

            if (!DateTimeOffset.TryParseExact(
                    fields[0],
                    TimestampFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeLocal,
                    out DateTimeOffset timestamp))
            {
                return null;
            }

            LogLevel level = Enum.TryParse(fields[1], out LogLevel parsed) ? parsed : LogLevel.Info;
            return new LogEntry(timestamp, level, fields[2]);
        }
    }
}
