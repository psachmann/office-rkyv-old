using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Users.Errors;

public static class UserErrorRegistration
{
    /// <summary>The error handlers of the users feature. Called by <c>AddOfficeRkyvApi</c>.</summary>
    public static IServiceCollection AddUserErrorHandlers(this IServiceCollection services) =>
        services
            .AddApiErrorHandler<UserNotFoundException, UserNotFoundErrorHandler>()
            .AddApiErrorHandler<UserDeletedException, UserDeletedErrorHandler>()
            .AddApiErrorHandler<UserChangeDeniedException, UserChangeDeniedErrorHandler>();
}
