using Grpc.Core;
using OfficeRkyv.Api.Features.Documents.Errors;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;
using OfficeRkyv.UnitTests.Shared.Errors;

namespace OfficeRkyv.UnitTests.Documents;

public sealed class DocumentErrorHandlerTests
{
    private static ApiError? Map(Exception failure) =>
        FeatureMapping.ErrorOf(failure, services => services.AddDocumentErrorHandlers());

    [Test]
    public async Task DocumentNotFound_IsNotFound_WithNoReason()
    {
        var error = Map(new DocumentNotFoundException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.NotFound);
        await Assert.That(error.Value.Reason).IsNull();
    }

    [Test]
    public async Task DocumentDeleted_IsFailedPrecondition_WithTheDocumentDeletedReason()
    {
        var error = Map(new DocumentDeletedException(Guid.NewGuid()));

        await Assert.That(error!.Value.Code).IsEqualTo(StatusCode.FailedPrecondition);
        await Assert.That(error.Value.Reason).IsEqualTo(InvariantCodes.DocumentDeleted);
    }
}
