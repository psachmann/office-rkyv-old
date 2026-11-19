using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using OfficeRkyv.Api.Features.Users.Errors;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;
using OfficeRkyv.UnitTests.Extraction;
using OfficeRkyv.UnitTests.Shared.Errors;

namespace OfficeRkyv.UnitTests.Users;

public sealed class UserErrorHandlerTests
{
    private static ApiError? Map(Exception failure) =>
        FeatureMapping.ErrorOf(failure, services => services.AddUserErrorHandlers());

    [Test]
    public async Task UserNotFound_IsNotFound_WithNoReason()
    {
        var error = Map(new UserNotFoundException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.NotFound);
        await Assert.That(error.Value.Reason).IsNull();
    }

    [Test]
    public async Task UserDeleted_IsFailedPrecondition_WithTheUserDeletedReason()
    {
        var error = Map(new UserDeletedException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.FailedPrecondition);
        await Assert.That(error.Value.Reason).IsEqualTo(InvariantCodes.UserDeleted);
    }

    [Test]
    public async Task UserChangeDenied_IsPermissionDenied_WithNoDetails_AndIsNotLogged()
    {
        var services = new ServiceCollection().AddUserErrorHandlers().BuildServiceProvider();
        var logger = new CapturingLogger<ErrorStatusProvider>();
        var provider = new ErrorStatusProvider(new ApiErrorCatalog(services.GetServices<IApiErrorHandler>()), logger);

        var status = provider.BuildStatus(new UserChangeDeniedException(Guid.NewGuid()), new FakeServerCallContext())!;

        await Assert.That(status.Code).IsEqualTo((int)Google.Rpc.Code.PermissionDenied);
        await Assert.That(status.Details).IsEmpty();
        await Assert.That(logger.Entries).IsEmpty();
    }
}
