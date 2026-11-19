using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// Maps the failures of one exception type to an <see cref="ApiError"/>. Handlers are registered in DI by the part
/// of the API that owns the exception (a feature, or later a plugin) with <c>AddApiErrorHandler</c>.
/// </summary>
public interface IApiErrorHandler
{
    /// <summary>The exact exception type this handler maps.</summary>
    Type ExceptionType { get; }

    /// <summary>Returns the error for <paramref name="exception"/>, or <c>null</c> to decline it.</summary>
    ApiError? Handle(Exception exception, ServerCallContext context);
}

/// <summary>The base of every error handler: it gives the typed <c>Handle</c> that a handler writes.</summary>
public abstract class ApiErrorHandler<TException> : IApiErrorHandler
    where TException : Exception
{
    public Type ExceptionType => typeof(TException);

    ApiError? IApiErrorHandler.Handle(Exception exception, ServerCallContext context) =>
        Handle((TException)exception, context);

    /// <summary>Returns the error for the exception, or <c>null</c> to decline it so the lookup continues with its base type.</summary>
    protected abstract ApiError? Handle(TException exception, ServerCallContext context);
}
