using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>A write whose expected version is no longer the stream's version: the client should reload and retry.</summary>
internal sealed class ConcurrencyConflictErrorHandler : ApiErrorHandler<EventStreamUnexpectedMaxEventIdException>
{
    protected override ApiError? Handle(
        EventStreamUnexpectedMaxEventIdException exception,
        ServerCallContext context
    ) => ApiError.Aborted;
}
