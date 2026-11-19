using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>A unique value the store refused: the store raises this as its base type, and Fisher's subclass is found through it.</summary>
internal sealed class DuplicateNaturalKeyErrorHandler : ApiErrorHandler<DuplicateNaturalKeyException>
{
    protected override ApiError? Handle(DuplicateNaturalKeyException exception, ServerCallContext context) =>
        ApiError.AlreadyExists;
}
