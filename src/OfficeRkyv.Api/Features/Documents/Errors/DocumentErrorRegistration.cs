using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Documents.Errors;

public static class DocumentErrorRegistration
{
    /// <summary>The error handlers of the documents feature. Called by <c>AddOfficeRkyvApi</c>.</summary>
    public static IServiceCollection AddDocumentErrorHandlers(this IServiceCollection services) =>
        services
            .AddApiErrorHandler<DocumentNotFoundException, DocumentNotFoundErrorHandler>()
            .AddApiErrorHandler<DocumentDeletedException, DocumentDeletedErrorHandler>();
}
