using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Archives.Errors;

internal sealed class ArchiveNotFoundErrorHandler : ApiErrorHandler<ArchiveNotFoundException>
{
    protected override ApiError? Handle(ArchiveNotFoundException exception, ServerCallContext context) =>
        ApiError.NotFound;
}
