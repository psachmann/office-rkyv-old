using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Archives.Errors;

public static class ArchiveErrorRegistration
{
    /// <summary>The error handlers of the archives feature. Called by <c>AddOfficeRkyvApi</c>.</summary>
    public static IServiceCollection AddArchiveErrorHandlers(this IServiceCollection services) =>
        services
            .AddApiErrorHandler<ArchiveNotFoundException, ArchiveNotFoundErrorHandler>()
            .AddApiErrorHandler<ArchiveDeletedException, ArchiveDeletedErrorHandler>();
}
