using CommunityToolkit.Mvvm.ComponentModel;
using GaussHacking.Domain.Common;

namespace GaussHacking.Presentation.Services
{
    public enum StatusKind
    {
        Info,
        Success,
        Error,
    }

    /// <summary>Canal único de mensagens para a barra de status do shell.</summary>
    public sealed partial class StatusNotifier : ObservableObject
    {
        [ObservableProperty]
        private string _message = string.Empty;

        [ObservableProperty]
        private StatusKind _kind = StatusKind.Info;

        public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

        public bool IsSuccess => Kind == StatusKind.Success;

        public bool IsError => Kind == StatusKind.Error;

        public void Report(string message, StatusKind kind = StatusKind.Info)
        {
            Kind = kind;
            Message = message;
        }

        /// <summary>Publica o desfecho de um caso de uso, escolhendo o tom pela própria operação.</summary>
        public void Report(Result result, string? successFallback = null)
        {
            string message = string.IsNullOrWhiteSpace(result.Message)
                ? successFallback ?? string.Empty
                : result.Message;

            Report(message, result.Succeeded ? StatusKind.Success : StatusKind.Error);
        }

        /// <inheritdoc cref="Report(Result, string?)"/>
        public void Report<TValue>(Result<TValue> result, string? successFallback = null) =>
            Report(new Result(result.Succeeded, result.Message), successFallback);

        partial void OnMessageChanged(string value) => OnPropertyChanged(nameof(HasMessage));

        partial void OnKindChanged(StatusKind value)
        {
            OnPropertyChanged(nameof(IsSuccess));
            OnPropertyChanged(nameof(IsError));
        }
    }
}
