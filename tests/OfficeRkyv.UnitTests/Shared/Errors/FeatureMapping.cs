using Microsoft.Extensions.DependencyInjection;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.UnitTests.Shared.Errors;

/// <summary>Maps a failure through the handlers one registration adds, as the host would.</summary>
internal static class FeatureMapping
{
    public static ApiError? ErrorOf(Exception failure, Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        register(services);

        var catalog = new ApiErrorCatalog(services.BuildServiceProvider().GetServices<IApiErrorHandler>());

        return catalog.Map(failure, new FakeServerCallContext());
    }
}
