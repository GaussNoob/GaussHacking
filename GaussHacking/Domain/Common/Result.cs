namespace GaussHacking.Domain.Common
{
    /// <summary>
    /// Resultado de uma operação que pode falhar por motivo esperado, sem usar exceções para fluxo.
    /// </summary>
    public readonly record struct Result(bool Succeeded, string Message)
    {
        public static Result Success(string message = "") => new(true, message);

        public static Result Failure(string message) => new(false, message);
    }

    /// <inheritdoc cref="Result"/>
    public readonly record struct Result<TValue>(bool Succeeded, string Message, TValue? Value)
    {
        public static Result<TValue> Success(TValue value, string message = "") =>
            new(true, message, value);

        public static Result<TValue> Failure(string message) =>
            new(false, message, default);
    }
}
