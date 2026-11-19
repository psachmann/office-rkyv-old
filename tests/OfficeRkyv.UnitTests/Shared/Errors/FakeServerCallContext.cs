using Grpc.Core;
using GrpcStatus = Grpc.Core.Status;

namespace OfficeRkyv.UnitTests.Shared.Errors;

/// <summary>A call context that only carries a method and a cancellation token, for the error mapping.</summary>
internal sealed class FakeServerCallContext(CancellationToken cancellation = default) : ServerCallContext
{
    protected override string MethodCore => "/users.UsersService/CreateUser";
    protected override string HostCore => "localhost";
    protected override string PeerCore => "peer";
    protected override DateTime DeadlineCore => DateTime.MaxValue;
    protected override Metadata RequestHeadersCore => [];
    protected override CancellationToken CancellationTokenCore => cancellation;
    protected override Metadata ResponseTrailersCore => [];
    protected override GrpcStatus StatusCore { get; set; }
    protected override WriteOptions? WriteOptionsCore { get; set; }
    protected override AuthContext AuthContextCore => new(null, new Dictionary<string, List<AuthProperty>>());

    protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
        throw new NotSupportedException();

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
}
