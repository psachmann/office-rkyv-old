using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.UnitTests.Shared.Errors;

/// <summary>
/// Guards the rule that every failure the API declares has a handler, so that a new exception without one is found here
/// and not as an <c>INTERNAL</c> status in production. It reads the handlers of the host the app itself composes.
/// </summary>
public sealed class ApiErrorCoverageTests
{
    [Test]
    public async Task EveryExceptionTheApiDeclares_HasAHandler_InTheComposedHost()
    {
        await using var pipeline = await PipelineHost.StartAsync();

        var mapped = pipeline.ErrorHandlers.Select(handler => handler.ExceptionType).ToHashSet();

        var unmapped = typeof(IApiErrorHandler)
            .Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(Exception).IsAssignableFrom(type))
            .Where(type => !mapped.Contains(type))
            .Select(type => type.FullName)
            .ToList();

        await Assert.That(unmapped).IsEmpty();
    }
}
