using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// The client went away, which is not a server fault and is not logged. A cancellation the client did not ask for
/// declines, so it is an unexpected failure like any other.
/// </summary>
internal sealed class CancellationErrorHandler : ApiErrorHandler<OperationCanceledException>
{
    protected override ApiError? Handle(OperationCanceledException exception, ServerCallContext context) =>
        context.CancellationToken.IsCancellationRequested ? ApiError.Cancelled : null;
}
