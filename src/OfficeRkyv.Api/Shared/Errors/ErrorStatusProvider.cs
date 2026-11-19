using FluentValidation;
using Google.Rpc;
using Grpc.Core;
using Wolverine.Grpc;
using RpcStatus = Google.Rpc.Status;

namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// The one provider of gRPC statuses for failures that validation does not claim. It asks the registered error
/// handlers first (<see cref="ApiErrorCatalog"/>), so a failure's status belongs to the part of the API that owns
/// it, and a failure nothing claims is an unexpected one: logged here, and reported as <c>INTERNAL</c> with no
/// text of the exception.
/// </summary>
internal sealed partial class ErrorStatusProvider(ApiErrorCatalog catalog, ILogger<ErrorStatusProvider> logger)
    : IGrpcStatusDetailsProvider
{
    public RpcStatus? BuildStatus(Exception exception, ServerCallContext context)
    {
        // Claimed by Wolverine's validation provider through ValidationFailureAdapter.
        if (exception is ValidationException)
        {
            return null;
        }

        // Already a deliberate status: pass it through untouched.
        if (exception is RpcException rpc)
        {
            return rpc.GetRpcStatus() ?? FixedStatus.Plain(rpc.StatusCode, rpc.Status.Detail);
        }

        if (catalog.Map(exception, context) is { } error)
        {
            return FixedStatus.From(error);
        }

        LogUnhandledException(logger, exception, context.Method);

        return FixedStatus.Unexpected();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception in gRPC call {Method}")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception, string method);
}
