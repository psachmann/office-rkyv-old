using OfficeRkyv.Api.Shared.Auth;

namespace OfficeRkyv.Api.Shared.Errors;

public static class ApiErrorRegistration
{
    /// <summary>
    /// Registers the handler for one exception type. The pairing is checked at compile time: the handler must be
    /// the one written for <typeparamref name="TException"/>. Two handlers for one type stop the host at start.
    /// </summary>
    public static IServiceCollection AddApiErrorHandler<TException, THandler>(this IServiceCollection services)
        where TException : Exception
        where THandler : ApiErrorHandler<TException>
    {
        services.AddSingleton<IApiErrorHandler, THandler>();

        return services;
    }

    /// <summary>The handlers of failures that belong to no feature. Called by <c>UseApiErrorMapping</c>.</summary>
    public static IServiceCollection AddCoreApiErrorHandlers(this IServiceCollection services) =>
        services
            .AddApiErrorHandler<EventStreamUnexpectedMaxEventIdException, ConcurrencyConflictErrorHandler>()
            .AddApiErrorHandler<DuplicateNaturalKeyException, DuplicateNaturalKeyErrorHandler>()
            .AddApiErrorHandler<OperationCanceledException, CancellationErrorHandler>()
            .AddApiErrorHandler<UnauthenticatedException, UnauthenticatedErrorHandler>();
}
