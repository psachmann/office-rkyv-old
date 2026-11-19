using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;

namespace OfficeRkyv.Api.Features.Archives.Errors;

internal sealed class ArchiveDeletedErrorHandler : ApiErrorHandler<ArchiveDeletedException>
{
    protected override ApiError? Handle(ArchiveDeletedException exception, ServerCallContext context) =>
        ApiError.FailedPrecondition(InvariantCodes.ArchiveDeleted);
}
