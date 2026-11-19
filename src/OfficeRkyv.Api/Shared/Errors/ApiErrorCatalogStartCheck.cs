namespace OfficeRkyv.Api.Shared.Errors;

/// <summary>
/// Depends on the catalog so that a duplicate or forbidden registration stops the host when it starts, and not on
/// the first failed call. It does nothing else.
/// </summary>
internal sealed class ApiErrorCatalogStartCheck : IHostedService
{
    // The catalog is built when this service is constructed, so a bad registration fails the host here.
    public ApiErrorCatalogStartCheck(ApiErrorCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
