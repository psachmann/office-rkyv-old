using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// The registered handlers, one per exception type, built once. A failure is looked up by its exact type and then by
/// each base type in turn, so the most specific handler wins, and a handler that declines passes the failure on.
/// </summary>
internal sealed class ApiErrorCatalog
{
    private readonly Dictionary<Type, IApiErrorHandler> handlers = [];

    /// <exception cref="InvalidOperationException">Two handlers map one type, or a handler maps <see cref="Exception"/> itself.</exception>
    public ApiErrorCatalog(IEnumerable<IApiErrorHandler> registered)
    {
        foreach (var handler in registered)
        {
            var type = handler.ExceptionType;

            if (type == typeof(Exception))
            {
                throw new InvalidOperationException(
                    $"An error handler may not map {typeof(Exception).FullName}: the internal fallback would be unreachable."
                );
            }

            if (!handlers.TryAdd(type, handler))
            {
                throw new InvalidOperationException($"More than one error handler is registered for {type.FullName}.");
            }
        }
    }

    /// <summary>The error for the failure, or <c>null</c> when no handler claims it.</summary>
    public ApiError? Map(Exception exception, ServerCallContext context)
    {
        for (var type = exception.GetType(); type is not null && type != typeof(Exception); type = type.BaseType)
        {
            if (!handlers.TryGetValue(type, out var handler) || handler.Handle(exception, context) is not { } error)
            {
                continue;
            }

            if (error.Code == StatusCode.OK)
            {
                throw new InvalidOperationException($"The error handler for {type.FullName} returned no error.");
            }

            return error;
        }

        return null;
    }
}
