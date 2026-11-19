using Grpc.Core;
using OfficeRkyv.Api.Features.Archives.Errors;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;
using OfficeRkyv.UnitTests.Shared.Errors;

namespace OfficeRkyv.UnitTests.Archives;

public sealed class ArchiveErrorHandlerTests
{
    private static ApiError? Map(Exception failure) =>
        FeatureMapping.ErrorOf(failure, services => services.AddArchiveErrorHandlers());

    [Test]
    public async Task ArchiveNotFound_IsNotFound_WithNoReason()
    {
        var error = Map(new ArchiveNotFoundException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.NotFound);
        await Assert.That(error.Value.Reason).IsNull();
    }

    [Test]
    public async Task ArchiveDeleted_IsFailedPrecondition_WithTheArchiveDeletedReason()
    {
        var error = Map(new ArchiveDeletedException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.FailedPrecondition);
        await Assert.That(error.Value.Reason).IsEqualTo(InvariantCodes.ArchiveDeleted);
    }
}
