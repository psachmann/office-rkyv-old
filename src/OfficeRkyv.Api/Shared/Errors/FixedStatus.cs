using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;
using RpcStatus = Google.Rpc.Status;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// Builds the gRPC status for an <see cref="ApiError"/>, and the one table of messages. Every message is our own
/// fixed text for its code: an exception's own message can carry SQL, paths or other internals, so it never
/// reaches a client, and clients explain refusals from the code and the reason, never from these texts.
/// </summary>
internal static class FixedStatus
{
    public static RpcStatus From(ApiError error)
    {
        var status = Plain(error.Code, MessageFor(error.Code));

        if (error.Reason is { } reason)
        {
            status.Details.Add(Any.Pack(new ErrorInfo { Reason = reason, Domain = ErrorDomain.Value }));
        }

        return status;
    }

    public static RpcStatus Unexpected() => Plain(StatusCode.Internal, MessageFor(StatusCode.Internal));

    public static RpcStatus Plain(StatusCode code, string message) => new() { Code = (int)code, Message = message };

    private static string MessageFor(StatusCode code) =>
        code switch
        {
            StatusCode.NotFound => "The resource was not found.",
            StatusCode.AlreadyExists => "The resource already exists.",
            StatusCode.Aborted => "The resource was changed by someone else; reload it and try again.",
            StatusCode.FailedPrecondition => "The resource's current state does not allow this operation.",
            StatusCode.Unauthenticated => "The call needs a signed-in user.",
            StatusCode.PermissionDenied => "The signed-in user may not do this.",
            StatusCode.Cancelled => "The call was cancelled.",
            StatusCode.Internal => "An unexpected error occurred.",
            _ => throw new ArgumentOutOfRangeException(
                nameof(code),
                code,
                "No fixed message is defined for this code."
            ),
        };
}
