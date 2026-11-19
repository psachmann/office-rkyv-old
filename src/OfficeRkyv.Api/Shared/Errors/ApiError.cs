using Grpc.Core;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// What an error handler may say about a failure: a gRPC status code and, for <c>FAILED_PRECONDITION</c>, the
/// stable reason code. It has no message and no details of its own, so a handler cannot put a failure's text,
/// or a text that depends on the client's language, on the wire. The message of each code is set by
/// <see cref="FixedStatus"/>, and that is what the api-error-mapping spec requires.
/// </summary>
public readonly struct ApiError
{
    private ApiError(StatusCode code, string? reason)
    {
        Code = code;
        Reason = reason;
    }

    public StatusCode Code { get; }

    /// <summary>The reason code, present only for <c>FAILED_PRECONDITION</c>.</summary>
    public string? Reason { get; }

    public static ApiError NotFound { get; } = new(StatusCode.NotFound, null);

    public static ApiError AlreadyExists { get; } = new(StatusCode.AlreadyExists, null);

    public static ApiError Aborted { get; } = new(StatusCode.Aborted, null);

    public static ApiError Unauthenticated { get; } = new(StatusCode.Unauthenticated, null);

    public static ApiError PermissionDenied { get; } = new(StatusCode.PermissionDenied, null);

    public static ApiError Cancelled { get; } = new(StatusCode.Cancelled, null);

    /// <summary>A well-formed request the resource's current state refuses. <paramref name="reason"/> is a stable code.</summary>
    public static ApiError FailedPrecondition(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return new(StatusCode.FailedPrecondition, reason);
    }
}
