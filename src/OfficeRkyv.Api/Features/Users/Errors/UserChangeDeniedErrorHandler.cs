using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Users.Errors;

internal sealed class UserChangeDeniedErrorHandler : ApiErrorHandler<UserChangeDeniedException>
{
    protected override ApiError? Handle(UserChangeDeniedException exception, ServerCallContext context) =>
        ApiError.PermissionDenied;
}
