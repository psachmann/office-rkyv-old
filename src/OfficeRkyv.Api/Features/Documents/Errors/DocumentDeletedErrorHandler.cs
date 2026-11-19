using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;

namespace OfficeRkyv.Api.Features.Documents.Errors;

internal sealed class DocumentDeletedErrorHandler : ApiErrorHandler<DocumentDeletedException>
{
    protected override ApiError? Handle(DocumentDeletedException exception, ServerCallContext context) =>
        ApiError.FailedPrecondition(InvariantCodes.DocumentDeleted);
}
