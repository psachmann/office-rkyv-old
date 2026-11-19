using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.UnitTests.Shared.Errors;

public sealed class ApiErrorCatalogTests
{
    private static readonly FakeServerCallContext Context = new();

    [Test]
    public async Task AFailure_IsMappedByItsExactType()
    {
        var catalog = new ApiErrorCatalog([new ParentHandler(ApiError.NotFound), new ChildHandler(ApiError.Aborted)]);

        var error = catalog.Map(new ChildFailureException(), Context);

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.Aborted);
    }

    [Test]
    public async Task AFailure_WithNoHandlerForItsType_IsMappedByItsBaseType()
    {
        var catalog = new ApiErrorCatalog([new ParentHandler(ApiError.NotFound)]);

        var error = catalog.Map(new ChildFailureException(), Context);

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.NotFound);
    }

    [Test]
    public async Task AHandlerThatDeclines_PassesTheFailureOnToItsBaseType()
    {
        var catalog = new ApiErrorCatalog([new DecliningChildHandler(), new ParentHandler(ApiError.PermissionDenied)]);

        var error = catalog.Map(new ChildFailureException(), Context);

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.PermissionDenied);
    }

    [Test]
    public async Task AFailure_NoHandlerClaims_IsNull()
    {
        var catalog = new ApiErrorCatalog([new DecliningChildHandler()]);

        await Assert.That(catalog.Map(new ChildFailureException(), Context)).IsNull();
    }

    [Test]
    public async Task TwoHandlersForOneType_RefuseToBuild_NamingTheType()
    {
        var failure = await Assert
            .That(() =>
                new ApiErrorCatalog([new ParentHandler(ApiError.NotFound), new ParentHandler(ApiError.Aborted)])
            )
            .Throws<InvalidOperationException>();

        await Assert.That(failure!.Message).Contains(typeof(ParentFailureException).FullName!);
    }

    [Test]
    public async Task AHandlerForTheRootExceptionType_RefusesToBuild()
    {
        var failure = await Assert
            .That(() => new ApiErrorCatalog([new RootHandler()]))
            .Throws<InvalidOperationException>();

        await Assert.That(failure!.Message).Contains(typeof(Exception).FullName!);
    }

    [Test]
    public async Task AHandlerThatReturnsNoError_IsRefused()
    {
        var catalog = new ApiErrorCatalog([new DefaultErrorHandler()]);

        await Assert.That(() => catalog.Map(new ParentFailureException(), Context)).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task AHostWithTwoHandlersForOneType_FailsToStart()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IApiErrorHandler>(new ParentHandler(ApiError.NotFound));
        services.AddSingleton<IApiErrorHandler>(new ParentHandler(ApiError.Aborted));
        services.AddSingleton<ApiErrorCatalog>();
        services.AddSingleton<IHostedService, ApiErrorCatalogStartCheck>();

        var provider = services.BuildServiceProvider();

        await Assert
            .That(async () => await provider.GetRequiredService<IHostedService>().StartAsync(CancellationToken.None))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task AHostWithOneHandlerPerType_StartsAndMapsEachFailure()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IApiErrorHandler>(new ParentHandler(ApiError.NotFound));
        services.AddSingleton<ApiErrorCatalog>();
        services.AddSingleton<IHostedService, ApiErrorCatalogStartCheck>();

        var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IHostedService>().StartAsync(CancellationToken.None);

        await Assert
            .That(provider.GetRequiredService<ApiErrorCatalog>().Map(new ParentFailureException(), Context)!.Value.Code)
            .IsEqualTo(StatusCode.NotFound);
    }

    public class ParentFailureException : Exception;

    public sealed class ChildFailureException : ParentFailureException;

    private sealed class ParentHandler(ApiError error) : ApiErrorHandler<ParentFailureException>
    {
        protected override ApiError? Handle(ParentFailureException exception, ServerCallContext context) => error;
    }

    private sealed class ChildHandler(ApiError error) : ApiErrorHandler<ChildFailureException>
    {
        protected override ApiError? Handle(ChildFailureException exception, ServerCallContext context) => error;
    }

    private sealed class DecliningChildHandler : ApiErrorHandler<ChildFailureException>
    {
        protected override ApiError? Handle(ChildFailureException exception, ServerCallContext context) => null;
    }

    private sealed class RootHandler : ApiErrorHandler<Exception>
    {
        protected override ApiError? Handle(Exception exception, ServerCallContext context) => ApiError.NotFound;
    }

    private sealed class DefaultErrorHandler : ApiErrorHandler<ParentFailureException>
    {
        protected override ApiError? Handle(ParentFailureException exception, ServerCallContext context) =>
            default(ApiError);
    }
}
