using System.Globalization;
using GaussHacking.Application.Abstractions;

namespace GaussHacking.Presentation.ViewModels
{
    public sealed class LogEntryViewModel : ViewModelBase
    {
        public LogEntryViewModel(LogEntry entry)
        {
            Timestamp = entry.Timestamp.ToString("dd/MM HH:mm:ss", CultureInfo.CurrentCulture);
            Message = entry.Message;
            Level = entry.Level;
        }

        public string Timestamp { get; }

        public string Message { get; }

        public LogLevel Level { get; }

        public string LevelText => Level switch
        {
            LogLevel.Success => "OK",
            LogLevel.Warning => "AVISO",
            LogLevel.Error => "ERRO",
            _ => "INFO",
        };

        public bool IsError => Level == LogLevel.Error;

        public bool IsSuccess => Level == LogLevel.Success;

        public bool IsWarning => Level == LogLevel.Warning;
    }
}
