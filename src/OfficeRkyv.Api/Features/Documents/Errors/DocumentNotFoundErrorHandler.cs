using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Documents.Errors;

internal sealed class DocumentNotFoundErrorHandler : ApiErrorHandler<DocumentNotFoundException>
{
    protected override ApiError? Handle(DocumentNotFoundException exception, ServerCallContext context) =>
        ApiError.NotFound;
}
